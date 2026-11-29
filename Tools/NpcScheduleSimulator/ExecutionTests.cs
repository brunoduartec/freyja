using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Freyja.NpcScheduling;
using Freyja.NpcScheduling.Execution;

internal static class ExecutionTests
{
    private static int count;
    private static void Is(bool value,string name){count++;if(!value)throw new Exception("FAIL execution: "+name);}
    private static readonly GameTimeSnapshot AtStart=new GameTimeSnapshot(1,480,0);

    public static int Run(ResolvedScheduleData data)
    {
        count=0;TestWorldClockProjection();TestWorldIntegrationSchedules();var recipes=RecipeCatalog.Load(Program.DataPath,data.Activities);
        Is(recipes.Count==5&&recipes.ContainsKey("idle")&&recipes.ContainsKey("wander")&&recipes.ContainsKey("sit")&&recipes.ContainsKey("fish")&&recipes.ContainsKey("collect_water"),"fish and collect_water recipes join the activity catalog");
        Is(RecipeCatalogRejectsUnknownOperation(data),"recipe whitelist rejects unknown operation");

        var sink=new RecordingActivitySink();var ports=new FakeActivityPorts();var coordinator=new ActivityCoordinator("npc_a",recipes,ports,sink);
        var idle=Intent("npc_a","idle",null,1,0,60,"idle_block");
        var first=coordinator.Tick(idle,new GameTimeSnapshot(1,1,0),0);var second=coordinator.Tick(idle,new GameTimeSnapshot(1,2,0),1);
        Is(first.ExecutionId==second.ExecutionId,"same intent does not restart");
        var refreshed=Intent("npc_a","idle",null,1,0,90,"idle_block");
        var third=coordinator.Tick(refreshed,new GameTimeSnapshot(1,50,0),2);
        Is(third.ExecutionId==first.ExecutionId&&third.State!=ActivityState.Completed,"validity refresh keeps running commitment");
        Is(ports.ActiveClaims==0,"idle without target does not reserve resources");
        var homePorts=new FakeActivityPorts{EnableTargetlessHomeMapping=true,IdleDestinationPointId="npc_home_a"};
        var homeRunner=new ActivityCoordinator("home_npc",recipes,homePorts,new RecordingActivitySink());
        homeRunner.Tick(Intent("home_npc","idle",null,1,0,60,"home_idle"),new GameTimeSnapshot(1,1,0),0);
        Is(homePorts.LastOperation!=null&&homePorts.LastOperation.Action=="move_to"&&
            homePorts.LastOperation.Point=="npc_home_a"&&homePorts.LastOperation.Target=="npc_home_a",
            "targetless idle asks its adapter for the configured home point");
        var minuteSchedule=new ResolvedScheduleData(data.Activities,
            new Dictionary<string,IList<ScheduleEntry>>{{"minute_npc",new[]{new ScheduleEntry("all_morning",0,60,"idle",null)}}},
            new List<ScheduleOverride>());
        var minuteResolver=new ScheduleResolver(minuteSchedule);ports=new FakeActivityPorts();sink=new RecordingActivitySink();
        var minuteRunner=new ActivityCoordinator("minute_npc",recipes,ports,sink);string stableExecution=null;
        for(int minute=0;minute<10;minute++)
        {
            var resolved=minuteResolver.Resolve("minute_npc",new GameTimeSnapshot(1,minute,0),new WorldContextSnapshot("clear",null)).Intent;
            var observed=minuteRunner.Tick(resolved,new GameTimeSnapshot(1,minute,0),minute);
            if(stableExecution==null)stableExecution=observed.ExecutionId;
            Is(observed.ExecutionId==stableExecution,"resolver ValidFrom minute "+minute+" does not restart occurrence");
        }
        Is(sink.Events.Count(x=>x.Kind==ExecutionEventKind.ActivityStarted)==1,"one activity_started across per-minute resolver calls");

        var fishPorts=new FakeActivityPorts();var fishRunner=new ActivityCoordinator("npc_fish",recipes,fishPorts,new RecordingActivitySink());
        var fish=Intent("npc_fish","fish","pier",1,60,120,"fish");
        fishRunner.Tick(fish,new GameTimeSnapshot(1,60,0),3);
        var unsupported=fishRunner.Tick(fish,new GameTimeSnapshot(1,61,0),4);
        Is(unsupported.IsFallback&&unsupported.IntendedActivityId=="fish"&&unsupported.ExecutedActivityId=="idle","fish recipe falls back when the adapter has no fish target");
        var badClockRunner=new ActivityCoordinator("clock",recipes,new FakeActivityPorts(),new RecordingActivitySink());
        var clockIntent=Intent("clock","idle",null,1,0,60,"clock");badClockRunner.Tick(clockIntent,new GameTimeSnapshot(1,1,0),5);
        var regressed=badClockRunner.Tick(clockIntent,new GameTimeSnapshot(1,2,0),4);
        Is(regressed.State==ActivityState.Failed&&regressed.ReasonCode=="clock_regressed","monotonic time regression fails explicitly");

        TestSitSuccess(recipes);
        TestCollectWaterTransport(recipes);
        TestPropHandRouting(recipes);
        TestFullBankAndOtherBank(recipes);
        TestPathAndInvalidReservation(recipes);
        TestCleanupRetry(recipes);
        TestPoseRestoreRetry(recipes);
        TestRunningTerminalCleanupRetry(recipes);
        TestOperationCancelFailure(recipes);
        TestReplacementAndNormalExit(recipes);
        TestWanderAndMovementExpiry(recipes);
        TestOperationToken(recipes);
        TestWeek(data);
        return count;
    }

    private static void TestWorldClockProjection()
    {
        var projection=new WorldClockProjection();
        Is(projection.TryProject(12.75,out GameTimeSnapshot midday,out string reason)&&reason==null&&
            midday.AbsoluteDay==1&&midday.MinuteOfDay==765&&midday.Weekday==0,"clock projection starts on session day one and floors minutes");
        Is(projection.TryProject(12.75,out GameTimeSnapshot same,out reason)&&same.AbsoluteDay==1&&same.MinuteOfDay==765,
            "unchanged hour does not create a new day");
        Is(projection.TryProject(23.999,out GameTimeSnapshot late,out reason)&&late.MinuteOfDay==1439,
            "late-day hour clamps to the final valid minute");
        Is(projection.TryProject(0.01,out GameTimeSnapshot midnight,out reason)&&midnight.AbsoluteDay==2&&midnight.MinuteOfDay==0,
            "late-evening to early-morning wrap increments the session day");
        Is(projection.TryProject(8,out GameTimeSnapshot morning,out reason)&&morning.AbsoluteDay==2&&morning.MinuteOfDay==480,
            "clock advances normally after midnight");
        Is(!projection.TryProject(7,out _,out reason)&&reason=="clock_regressed",
            "backward set outside midnight is diagnosed without replay");
        Is(projection.TryProject(8.1,out GameTimeSnapshot afterReset,out reason)&&afterReset.AbsoluteDay==2&&afterReset.MinuteOfDay==486,
            "valid forward time resumes after a rejected backward set");
        Is(!projection.TryProject(Double.NaN,out _,out reason)&&reason=="invalid_clock_hour"&&
            !projection.TryProject(Double.PositiveInfinity,out _,out reason)&&reason=="invalid_clock_hour"&&
            !projection.TryProject(-0.01,out _,out reason)&&reason=="invalid_clock_hour"&&
            !projection.TryProject(24,out _,out reason)&&reason=="invalid_clock_hour",
            "invalid or unnormalized clock hours are rejected");
    }

    private static void TestWorldIntegrationSchedules()
    {
        string fixtureDirectory=Path.Combine(Program.DataPath,"npcs","world_integration");
        string[] files=Directory.GetFiles(fixtureDirectory,"*.json");
        Is(files.Length==3,"three world integration routine JSON files exist");
        ResolvedScheduleData fixtures=Program.Load(Program.DataPath,files);
        string[] ids={"world_ivo","world_helena","world_luana"};
        Is(ids.All(fixtures.NpcSchedules.ContainsKey),"all world integration NPC IDs load without C# changes");
        IList<ScheduleEntry>[] schedules=ids.Select(id=>fixtures.NpcSchedules[id]).ToArray();
        Is(schedules.Select(entries=>String.Join("|",entries.Select(entry=>entry.Id+":"+entry.Start+"-"+entry.End+":"+entry.ActivityId+":"+(entry.TargetId??"-"))))
            .Distinct(StringComparer.Ordinal).Count()==3,"world integration schedules are individually distinct");
        Is(ids.SelectMany((id,index)=>schedules[index].Select(entry=>new{id,entry})).All(item=>
            (item.entry.ActivityId=="idle"&&item.entry.TargetId==null)||
            ((item.entry.ActivityId=="wander"||item.entry.ActivityId=="sit")&&(item.entry.TargetId=="village_square"||item.entry.TargetId=="beach"))||
            (item.id=="world_ivo"&&item.entry.ActivityId=="collect_water"&&item.entry.TargetId=="water_source_square"&&item.entry.DeliveryTargetId=="home")),
            "world integration routines use supported activities and explicit regions");
        ScheduleEntry[] sitEntries=schedules.Select(entries=>entries.Single(entry=>entry.ActivityId=="sit")).ToArray();
        Is(sitEntries.Max(entry=>entry.Start)<sitEntries.Min(entry=>entry.End),"all three sit windows overlap for contention");
    }

    private static void TestSitSuccess(IDictionary<string,ActivityRecipe> recipes)
    {
        var ports=new FakeActivityPorts();var sink=new RecordingActivitySink();var runner=new ActivityCoordinator("sit_a",recipes,ports,sink);
        var intent=Intent("sit_a","sit","village_square",1,480,600,"sit_morning");
        var snapshot=DriveToAction(runner,intent,ports,"wait",AtStart,0);
        Is(snapshot.State==ActivityState.Executing&&ports.ActiveClaims==1,"sit reserves, moves, aligns, occupies and waits");
        Is(sink.Events.Any(x=>x.Kind==ExecutionEventKind.ResourceReserved)&&ports.ReservedSlotIds.Count==1,"reservation is correlated and exclusive");
        var ended=runner.Cancel("dialogue_interruption",AtStart,10);
        Is(ended.State==ActivityState.Cancelled&&ended.HasResidualOwnership&&ports.ActiveClaims==1,"cancel retains sit claim while stand_up runs");
        Is(ports.StandUpStarts==1&&ended.ResidualOperationId!=null,"cancel starts pollable stand_up cleanup");
        Is(!runner.RetryResidualCleanup(AtStart,10.25)&&ports.ActiveClaims==1,"claim remains while stand_up is running");
        Is(ports.ReleaseBeforeStandUp==0,"adapter never releases occupied claim before stand_up completion");
        var blocked=runner.Tick(Intent("sit_a","idle",null,1,600,660,"after_sit"),new GameTimeSnapshot(1,600,0),10.3);
        Is(blocked.ExecutionId==ended.ExecutionId&&ports.ActiveClaims==1,"replacement waits while stand_up cleanup owns the seat");
        var blockedAgain=runner.Tick(Intent("sit_a","idle",null,1,600,660,"after_sit"),new GameTimeSnapshot(1,600,0),10.4);
        Is(blockedAgain.ResidualOperationId==ended.ResidualOperationId&&ports.StandUpStarts==1&&ports.ActiveClaims==1,
            "repeated coordinator ticks retain the same stand_up ticket and occupied claim");
        Is(!runner.RetryResidualCleanup(AtStart,10.49)&&ports.ActiveClaims==1&&ports.ReleaseBeforeStandUp==0,
            "running restoration cannot release the claim before stand_up completes");
        Is(runner.RetryResidualCleanup(AtStart,10.5)&&ports.ActiveClaims==0,"confirmed stand_up releases exact claim");
        var replacement=runner.Tick(Intent("sit_a","idle",null,1,600,660,"after_sit"),new GameTimeSnapshot(1,600,0),10.6);
        Is(replacement!=null&&replacement.ExecutionId!=ended.ExecutionId,"replacement starts only after stand_up and release");

        foreach(string phase in new[]{"move_to","align_to","play_animation","wait"})
        {
            var phasePorts=new FakeActivityPorts();var phaseRunner=new ActivityCoordinator("phase_"+phase,recipes,phasePorts,new RecordingActivitySink());
            var phaseIntent=Intent("phase_"+phase,"sit","beach",1,480,600,"phase");
            DriveToAction(phaseRunner,phaseIntent,phasePorts,phase,AtStart,0);
            var cancelled=phaseRunner.Cancel("phase_cancel",AtStart,20);
            if(cancelled.HasResidualOwnership)CompleteResidual(phaseRunner,AtStart,20);
            Is(cancelled.State==ActivityState.Cancelled&&phasePorts.ActiveClaims==0,"cancel during "+phase+" releases resource");
        }

        var fullPorts=new FakeActivityPorts();var fullSink=new RecordingActivitySink();var a=new ActivityCoordinator("a",recipes,fullPorts,fullSink);var b=new ActivityCoordinator("b",recipes,fullPorts,fullSink);var c=new ActivityCoordinator("c",recipes,fullPorts,fullSink);
        a.Tick(Intent("a","sit","village_square",1,480,600,"seat"),AtStart,0);b.Tick(Intent("b","sit","village_square",1,480,600,"seat"),AtStart,0);c.Tick(Intent("c","sit","village_square",1,480,600,"seat"),AtStart,0);
        Is(fullPorts.ActiveClaims==2&&fullPorts.ReservedSlotIds.Distinct().Count()==2,"two bank A slots arbitrate exclusive claims");
        Is(fullSink.Events.Any(x=>x.NpcId=="c"&&x.Kind==ExecutionEventKind.ActivityFailed),"third claimant fails when bank A is full");
    }

    private static void TestCollectWaterTransport(IDictionary<string,ActivityRecipe> recipes)
    {
        var steps=new List<ActivityStep>
        {
            new ActivityStep{Action="find_target",Capability="collect_water",Target="intent_target"},
            new ActivityStep{Action="reserve_slot"},
            new ActivityStep{Action="equip_prop"},
            new ActivityStep{Action="move_to",Point="approach"},
            new ActivityStep{Action="align_to",Point="pose"},
            new ActivityStep{Action="occupy_slot"},
            new ActivityStep{Action="play_animation",Animation="water_collect"},
            new ActivityStep{Action="move_to",Point="approach"},
            new ActivityStep{Action="release_slot"},
            new ActivityStep{Action="find_waypoints",Target="delivery_target"},
            new ActivityStep{Action="move_to",Point="next"},
            new ActivityStep{Action="unequip_prop"}
        };
        var waterRecipe=new ActivityRecipe{ActivityId="collect_water",Steps=steps};
        var extendedRecipes=new Dictionary<string,ActivityRecipe>(recipes,StringComparer.Ordinal){["collect_water"]=waterRecipe};
        var ports=new FakeActivityPorts();var sink=new RecordingActivitySink();
        var runner=new ActivityCoordinator("water_npc",extendedRecipes,ports,sink);
        var intent=new ActivityIntent("water_npc","collect_water","water_source",1,480,600,30,ScheduleOrigin.Base,"tests","collect_once","delivery_region");
        ActivitySnapshot snapshot=null;
        for(int i=0;i<40&&ports.ClaimsAtDelivery<0;i++)snapshot=runner.Tick(intent,AtStart,i*.25);
        Is(ports.PropEquippedAtFirstApproach&&ports.ClaimsAtDelivery==0&&ports.PropEquippedAtDelivery&&ports.PropGenerationAtDelivery==1,
            "collect_water equips before walking to the source, releases the source reservation, then carries the same prop to delivery (approach="+ports.PropEquippedAtFirstApproach+", claims="+ports.ClaimsAtDelivery+", prop="+ports.PropEquippedAtDelivery+", generation="+ports.PropGenerationAtDelivery+", state="+snapshot?.State+", step="+snapshot?.CurrentOperation+", reason="+snapshot?.ReasonCode+")");
        Is(sink.Events.FindIndex(x=>x.Kind==ExecutionEventKind.ResourceReleased)>-1&&
            sink.Events.FindIndex(x=>x.Kind==ExecutionEventKind.ResourceReleased)<sink.Events.FindIndex(x=>x.Kind==ExecutionEventKind.StepStarted&&x.Step=="find_waypoints"),
            "source release is observable before resolving the delivery region");
        for(int i=40;i<100&&snapshot?.State!=ActivityState.Completed&&snapshot?.State!=ActivityState.Failed;i++)
            snapshot=runner.Tick(intent,AtStart,i*.25);
        Is(snapshot!=null&&snapshot.State==ActivityState.Completed&&ports.ActiveClaims==0&&!ports.PropEquipped,
            "delivery completes and removes the transported prop");
        runner.Tick(intent,AtStart,100);
        Is(sink.Events.Count(x=>x.Kind==ExecutionEventKind.ActivityStarted)==1,
            "a completed collect_water occurrence does not restart on the next tick");

        var failedPorts=new FakeActivityPorts();var failedRunner=new ActivityCoordinator("water_missing_destination",extendedRecipes,failedPorts,new RecordingActivitySink());
        var missingDestination=new ActivityIntent("water_missing_destination","collect_water","water_source",1,480,600,30,ScheduleOrigin.Base,"tests","collect_once",null);
        ActivitySnapshot failed=null;
        for(int i=0;i<60&&failed?.State!=ActivityState.Failed&&failed?.State!=ActivityState.Completed;i++)
            failed=failedRunner.Tick(missingDestination,AtStart,i*.25);
        Is(failed!=null&&failed.State==ActivityState.Failed&&failed.ReasonCode=="target_unavailable"&&failedPorts.ActiveClaims==0&&!failedPorts.PropEquipped,
            "missing delivery destination fails explicitly and cleans execution-owned resources");
    }

    private static void TestPropHandRouting(IDictionary<string,ActivityRecipe> recipes)
    {
        var waterPorts=new FakeActivityPorts{CollectWaterBucketHand="LeftHand"};
        var waterRunner=new ActivityCoordinator("water_hand",recipes,waterPorts,new RecordingActivitySink());
        var waterIntent=new ActivityIntent("water_hand","collect_water","water_source",1,480,600,30,ScheduleOrigin.Base,"tests","left_bucket_hand","delivery_region");
        var water=DriveToAction(waterRunner,waterIntent,waterPorts,"move_to",AtStart,0);
        Is(water.State==ActivityState.Moving&&waterPorts.PropEquipped&&waterPorts.EquippedHand=="LeftHand",
            "collect_water equips the bucket on its configured left hand");
        var waterCancelled=waterRunner.Cancel("hand_test_cleanup",AtStart,20);
        if(waterCancelled.HasResidualOwnership)CompleteResidual(waterRunner,AtStart,20);
        Is(waterPorts.ActiveClaims==0&&!waterPorts.PropEquipped,"collect_water hand test cleans its prop and reservation");

        var fishPorts=new FakeActivityPorts{EnableFishingTarget=true,CollectWaterBucketHand="LeftHand",ActivityPropHand="RightHand"};
        var fishRunner=new ActivityCoordinator("fish_hand",recipes,fishPorts,new RecordingActivitySink());
        var fishIntent=new ActivityIntent("fish_hand","fish","pier",1,480,600,30,ScheduleOrigin.Base,"tests","right_fishing_hand");
        var fish=DriveToAction(fishRunner,fishIntent,fishPorts,"wait",AtStart,0);
        Is(fish.State==ActivityState.Executing&&fishPorts.PropEquipped&&fishPorts.EquippedHand=="RightHand",
            "fish keeps the generic right-hand binding when the bucket hand is left");
        var fishCancelled=fishRunner.Cancel("hand_test_cleanup",AtStart,20);
        if(fishCancelled.HasResidualOwnership)CompleteResidual(fishRunner,AtStart,20);
        Is(fishPorts.ActiveClaims==0&&!fishPorts.PropEquipped&&fishPorts.AnimationRequests.Contains("fish_stop"),
            "fish hand regression cleanup restores the pose, prop and reservation");
    }

    private static void TestFullBankAndOtherBank(IDictionary<string,ActivityRecipe> recipes)
    {
        var ports=new FakeActivityPorts();var sink=new RecordingActivitySink();
        var a=new ActivityCoordinator("a",recipes,ports,sink);var b=new ActivityCoordinator("b",recipes,ports,sink);var c=new ActivityCoordinator("c",recipes,ports,sink);
        a.Tick(Intent("a","sit","village_square",1,480,600,"seat"),AtStart,0);b.Tick(Intent("b","sit","village_square",1,480,600,"seat"),AtStart,0);c.Tick(Intent("c","sit","beach",1,480,600,"seat"),AtStart,0);
        Is(ports.ActiveClaims==3&&ports.ReservedSlotIds.Any(x=>x.StartsWith("bank_b",StringComparison.Ordinal)),"third NPC uses independent bank B");
    }

    private static void TestPathAndInvalidReservation(IDictionary<string,ActivityRecipe> recipes)
    {
        var ports=new FakeActivityPorts{FailPath=true};var sink=new RecordingActivitySink();var runner=new ActivityCoordinator("path",recipes,ports,sink);
        var result=runner.Tick(Intent("path","sit","beach",1,480,600,"path"),AtStart,0);
        Is(result.State==ActivityState.Failed&&result.ReasonCode=="path_unreachable"&&ports.ActiveClaims==0,"path failure cleans reservation");

        ports=new FakeActivityPorts{InvalidateNextReservation=true};sink=new RecordingActivitySink();runner=new ActivityCoordinator("invalid",recipes,ports,sink);
        result=DriveToTerminal(runner,Intent("invalid","sit","beach",1,480,600,"invalid"),ports,AtStart,0);
        Is(result.State==ActivityState.Failed&&result.ReasonCode=="reservation_invalid"&&ports.ActiveClaims==0,"invalid reservation rejected before occupy and cleaned");

        ports=new FakeActivityPorts{RejectAnimation=true};runner=new ActivityCoordinator("anim",recipes,ports,new RecordingActivitySink());
        result=DriveToTerminal(runner,Intent("anim","sit","beach",1,480,600,"anim"),ports,AtStart,0);
        Is(result.State==ActivityState.Failed&&result.ReasonCode=="animation_rejected"&&result.HasResidualOwnership&&ports.ActiveClaims==1,"sit animation rejection retains occupied claim for stand_up");
        ports.RejectAnimation=false;CompleteResidual(runner,AtStart,20);
        Is(ports.ActiveClaims==0,"confirmed stand_up releases claim after sit animation rejection");

        ports=new FakeActivityPorts{OperationDurationSeconds=10,OperationTimeoutSeconds=1};runner=new ActivityCoordinator("timeout",recipes,ports,new RecordingActivitySink());
        result=runner.Tick(Intent("timeout","sit","beach",1,480,600,"timeout"),AtStart,0);
        result=runner.Tick(Intent("timeout","sit","beach",1,480,600,"timeout"),AtStart,2);
        Is(result.State==ActivityState.Failed&&result.ReasonCode=="operation_timeout"&&ports.ActiveClaims==0,"operation timeout is deterministic and cleans resource");
    }

    private static void TestCleanupRetry(IDictionary<string,ActivityRecipe> recipes)
    {
        var ports=new FakeActivityPorts();var runner=new ActivityCoordinator("cleanup",recipes,ports,new RecordingActivitySink());
        var intent=Intent("cleanup","sit","home",1,480,600,"cleanup");DriveToAction(runner,intent,ports,"wait",AtStart,0);
        ports.FailCleanup=true;var failed=runner.Cancel("external",AtStart,10);
        Is(failed.ResourceId!=null&&ports.ActiveClaims==1,"cleanup failure remains owned");
        Is(!runner.Resume(intent),"resume is refused while the execution still owns a residual handle");
        runner.Remove(AtStart,11);
        Is(runner.Snapshot!=null&&runner.Snapshot.ResourceId==failed.ResourceId&&ports.ActiveClaims==1,"remove keeps detached cleanup pending and retains token");
        Is(runner.Tick(intent,AtStart,12)!=null&&ports.ActiveClaims==1,"detached NPC rejects new intents while retaining cleanup state");
        ports.FailCleanup=false;
        Is(runner.RetryResidualCleanup(AtStart,13)&&ports.ActiveClaims==0&&runner.Snapshot==null,"confirmed cleanup retry clears residual before discard");
        Is(runner.Tick(intent,AtStart,14)==null,"removed NPC remains detached after cleanup");
    }

    private static void TestPoseRestoreRetry(IDictionary<string,ActivityRecipe> recipes)
    {
        var ports=new FakeActivityPorts();var runner=new ActivityCoordinator("pose_cleanup",recipes,ports,new RecordingActivitySink());
        var intent=Intent("pose_cleanup","sit","home",1,480,600,"pose_cleanup");
        DriveToAction(runner,intent,ports,"wait",AtStart,0);
        ports.FailPoseRestore=true;
        var cancelled=runner.Cancel("external",AtStart,10);
        Is(cancelled.ResourceId!=null&&cancelled.ReasonCode=="pose_restore_failed"&&ports.ActiveClaims==1,
            "rejected stand_up keeps occupied reservation owned");
        Is(!runner.RetryResidualCleanup(AtStart,11)&&ports.ActiveClaims==1,
            "residual cleanup does not release before pose restore succeeds");
        ports.FailPoseRestore=false;
        Is(!runner.RetryResidualCleanup(AtStart,12.25)&&ports.ActiveClaims==1,"retry polls stand_up rather than releasing early");
        Is(!runner.RetryResidualCleanup(AtStart,12.5)&&ports.ActiveClaims==1&&runner.RetryResidualCleanup(AtStart,12.75)&&ports.ActiveClaims==0&&runner.Snapshot==null,
            "confirmed pose restore permits exact reservation cleanup");

        ports=new FakeActivityPorts{StandUpDurationSeconds=2,OperationTimeoutSeconds=1};
        runner=new ActivityCoordinator("pose_timeout",recipes,ports,new RecordingActivitySink());
        DriveToAction(runner,Intent("pose_timeout","sit","home",1,480,600,"timeout"),ports,"wait",AtStart,0);
        var timedOut=runner.Cancel("external",AtStart,10);
        Is(timedOut.HasResidualOwnership&&ports.ActiveClaims==1&&!runner.RetryResidualCleanup(AtStart,12),"stand_up timeout preserves residual claim");
        ports.StandUpDurationSeconds=.5;ports.OperationTimeoutSeconds=10;
        Is(!runner.RetryResidualCleanup(AtStart,13)&&ports.ActiveClaims==1&&runner.RetryResidualCleanup(AtStart,13.5)&&ports.ActiveClaims==0,"timed-out stand_up retries and releases after completion");
    }

    private static void TestRunningTerminalCleanupRetry(IDictionary<string,ActivityRecipe> recipes)
    {
        var ports=new FakeActivityPorts{RejectAnimation=true,StandUpDurationSeconds=2};
        var runner=new ActivityCoordinator("running_cleanup",recipes,ports,new RecordingActivitySink());
        var intent=Intent("running_cleanup","sit","home",1,480,600,"sit");
        var failed=DriveToTerminal(runner,intent,ports,AtStart,0);
        Is(failed.State==ActivityState.Failed&&failed.ResourceId!=null&&failed.ResidualOperationId!=null&&ports.ActiveClaims==1,
            "failed sit keeps its occupied claim and active stand_up ticket");
        Is(ports.StandUpStarts==1&&ports.ReleaseBeforeStandUp==0,
            "stand_up restoration owns the failed execution without early release");

        double retryAt=failed.FinishedAtSeconds+.25;
        var retryRunning=runner.Tick(intent,AtStart,retryAt);
        Is(retryRunning.ResidualOperationId==failed.ResidualOperationId&&ports.ActiveClaims==1,
            "a Running cleanup retry preserves the same ticket and claim");
        var blocked=runner.Tick(intent,AtStart,retryAt+.25);
        Is(blocked.ResidualOperationId==failed.ResidualOperationId&&ports.StandUpStarts==1&&ports.ActiveClaims==1,
            "blocked coordinator ticks do not replace or release the cleanup operation");

        Is(runner.RetryResidualCleanup(AtStart,failed.FinishedAtSeconds+2)&&ports.ActiveClaims==0&&runner.Snapshot==null,
            "explicit residual retry polls Running stand_up to completion and clears the blocked coordinator");
    }

    private static void TestOperationCancelFailure(IDictionary<string,ActivityRecipe> recipes)
    {
        var timedPorts=new FakeActivityPorts{SitAnimationDurationSeconds=30,OperationTimeoutSeconds=10};
        var timedRunner=new ActivityCoordinator("animation_cancel_timeout",recipes,timedPorts,new RecordingActivitySink());
        DriveToAction(timedRunner,Intent("animation_cancel_timeout","sit","home",1,480,600,"sit"),timedPorts,"play_animation",AtStart,0);
        var interruptedAnimation=timedPorts.LastOperation;
        var pendingStandUp=timedRunner.Cancel("external",AtStart,interruptedAnimation.StartedAt+.25);
        Is(pendingStandUp.ResidualOperationId==interruptedAnimation.Id&&timedPorts.StandUpStarts==0&&timedPorts.ActiveClaims==1,"running sit animation remains owned until bounded cancellation timeout");
        Is(!timedRunner.RetryResidualCleanup(AtStart,interruptedAnimation.StartedAt+10.1)&&timedPorts.LastOperation.Id!=interruptedAnimation.Id&&timedPorts.StandUpStarts==1&&timedPorts.ActiveClaims==1,"expired animation ticket advances to retained stand_up cleanup");
        Is(timedRunner.RetryResidualCleanup(AtStart,interruptedAnimation.StartedAt+10.6)&&timedPorts.ActiveClaims==0,"stand_up completion releases after expired operation is retired");

        var ports=new FakeActivityPorts{FailOperationCancel=true};var runner=new ActivityCoordinator("cancel_op",recipes,ports,new RecordingActivitySink());
        var sit=Intent("cancel_op","sit","home",1,480,600,"sit");
        var moving=runner.Tick(sit,AtStart,0);string oldOperation=ports.LastOperation.Id;
        Is(moving.CurrentOperation=="move_to"&&ports.ActiveOperationCount==1,"movement operation is active before external cancellation");
        var cancelled=runner.Cancel("external",AtStart,1);
        Is(cancelled.ResidualOperationId==oldOperation&&cancelled.HasResidualOwnership&&ports.ActiveOperationCount==1&&ports.ActiveClaims==1,"failed port cancellation remains an owned operation and keeps its slot");
        Is(!runner.Resume(sit),"resume refuses operation cancellation residue");
        runner.Remove(AtStart,2);
        Is(runner.Snapshot.ResidualOperationId==oldOperation&&ports.ActiveOperationCount==1,"remove does not discard a running operation");
        Is(runner.Tick(Intent("cancel_op","idle",null,1,481,600,"new"),new GameTimeSnapshot(1,481,0),3).ResidualOperationId==oldOperation,"detached coordinator rejects new intent during operation cleanup");
        ports.FailOperationCancel=false;
        Is(runner.RetryResidualCleanup(new GameTimeSnapshot(1,481,0),4)&&runner.Snapshot==null&&ports.ActiveOperationCount==0&&ports.ActiveClaims==0,"retry confirms operation cancel then releases slot before discard");
        Is(ports.Poll(ports.LastOperation,"cancel_op","old",5).Status==OperationStatus.Failed,"old operation token remains inert after cleanup");

        ports=new FakeActivityPorts{FailOperationCancel=true};runner=new ActivityCoordinator("replace_op",recipes,ports,new RecordingActivitySink());
        runner.Tick(Intent("replace_op","sit","home",1,480,600,"sit"),AtStart,0);var stale=ports.LastOperation;
        var next=Intent("replace_op","idle",null,1,481,600,"next");var nextTime=new GameTimeSnapshot(1,481,0);
        runner.Tick(next,nextTime,1);var blocked=runner.Tick(next,new GameTimeSnapshot(1,482,0),2);
        Is(blocked.ResidualOperationId==stale.Id&&!runner.Resume(next),"replacement remains blocked until active operation cancellation is confirmed");
        ports.FailOperationCancel=false;Is(runner.RetryResidualCleanup(nextTime,3),"replacement cleanup retry succeeds");
        var fresh=runner.Tick(next,nextTime,4);
        Is(fresh.ExecutionId!=blocked.ExecutionId&&ports.ActiveOperationCount==0,"new activity starts after old operation ownership is cleared");
        Is(ports.Poll(stale,"replace_op","old",5).Status==OperationStatus.Failed,"late old token cannot affect the replacement");
    }

    private static void TestReplacementAndNormalExit(IDictionary<string,ActivityRecipe> recipes)
    {
        var ports=new FakeActivityPorts();var sink=new RecordingActivitySink();var runner=new ActivityCoordinator("replace",recipes,ports,sink);
        var sit=Intent("replace","sit","village_square",1,480,483,"short_sit");
        DriveToAction(runner,sit,ports,"wait",AtStart,0);
        var idle=Intent("replace","idle",null,1,483,600,"next");var changedTime=new GameTimeSnapshot(1,483,0);
        runner.Tick(idle,changedTime,5);
        for(int i=1;i<8;i++)runner.Tick(idle,changedTime,5+i*.25);
        Is(sink.Events.Any(x=>x.Step=="play_animation"&&x.Kind==ExecutionEventKind.StepStarted),"normal expiry starts the sit exit animation");
        Is(ports.AnimationRequests.Contains("stand_up"),"normal expiry waits for stand_up adapter completion");
        Is(ports.ActiveClaims==0,"normal expiry releases sit slot after exit");
        var started=runner.Tick(idle,changedTime,8);Is(started!=null&&started.IntendedActivityId=="idle","replacement starts only after cleanup");
    }

    private static void TestWanderAndMovementExpiry(IDictionary<string,ActivityRecipe> recipes)
    {
        var ports=new FakeActivityPorts();var sink=new RecordingActivitySink();var runner=new ActivityCoordinator("wander",recipes,ports,sink);
        var intent=Intent("wander","wander","village_square",1,480,600,"wander");
        ActivitySnapshot snapshot=null;
        for(int i=0;i<30;i++)snapshot=runner.Tick(intent,AtStart,i*.25);
        Is(snapshot.ExecutedActivityId=="wander"&&ports.ActiveClaims==0&&sink.Events.Any(x=>x.Kind==ExecutionEventKind.StepCompleted&&x.Step=="move_to"),"wander moves over region waypoints without reserving slots");

        ports=new FakeActivityPorts();runner=new ActivityCoordinator("moving_cancel",recipes,ports,new RecordingActivitySink());
        var sit=Intent("moving_cancel","sit","home",1,480,483,"moving");
        var moving=runner.Tick(sit,AtStart,0);Is(moving.CurrentOperation=="move_to"&&ports.ActiveClaims==1,"sit is moving after reservation");
        moving=runner.Tick(sit,new GameTimeSnapshot(1,483,0),1);
        Is(moving.State==ActivityState.Cancelled&&ports.ActiveClaims==0,"schedule expiration during movement cancels and releases");
    }

    private static void TestOperationToken(IDictionary<string,ActivityRecipe> recipes)
    {
        var ports=new FakeActivityPorts();var old=ports.Begin("move_to","n","old","home","target",null,0);
        ports.Cancel(old,"n","old",1);var fresh=ports.Begin("move_to","n","new","home","target",null,0);
        var stale=ports.Poll(old,"n","old",1);var current=ports.Poll(fresh,"n","new",1);
        Is(stale.Status==OperationStatus.Failed&&stale.ReasonCode=="operation_cancelled"&&current.Status==OperationStatus.Succeeded,"stale operation token cannot affect current one");

        var r=recipes["wander"];var runner=new ActivityCoordinator("walk",recipes,ports,new RecordingActivitySink());
        var intent=Intent("walk","wander","missing_region",1,480,600,"bad_region");
        var result=runner.Tick(intent,AtStart,0);
        Is(result.State==ActivityState.Failed&&result.ReasonCode=="target_unavailable","unknown wander region fails explicitly");
    }

    private static void TestWeek(ResolvedScheduleData data)
    {
        string first,second;ExecutionWeekResult a,b;
        using(var w=new StringWriter())a=ExecutionWeekSimulator.Run(data,Program.DataPath,w);
        using(var w=new StringWriter()){b=ExecutionWeekSimulator.Run(data,Program.DataPath,w);second=w.ToString();}
        using(var w=new StringWriter()){ExecutionWeekSimulator.Run(data,Program.DataPath,w);first=w.ToString();}
        Is(first==second,"seven-day executor simulation repeats byte-for-byte");
        Is(first.Split('\n').Count(x=>x.StartsWith("SIM_INTENT ",StringComparison.Ordinal))>=84,"seven-day resolver log records schedule block transitions, not per-minute refreshes");
        Is(first.Contains("activity=repair")&&first.Contains("activity=secret_meeting"),"week passes real rain and narrative overrides through the resolver");
        Is(a.ActiveClaims==0&&b.ActiveClaims==0,"seven-day simulation shutdown releases all resources");
        Is(a.Reservations>=3&&a.Releases>=a.Reservations,"weekly scenario includes banks A/B and confirmed releases");
        Is(a.Cancellations>0&&a.Failures>0,"weekly scenario includes schedule changes, cancellation and injected failures");
        Is(first.Contains("SIM_SCENARIO full_bank target=village_square claimed=2 capacity=2 thirdFailed=True")&&first.Contains("SIM_WEEK days=7 npc=3"),"weekly output includes contention and seven full days");
    }

    private static ActivitySnapshot DriveToAction(ActivityCoordinator runner,ActivityIntent intent,FakeActivityPorts ports,string action,GameTimeSnapshot time,double start)
    {
        ActivitySnapshot snapshot=null;
        for(int i=0;i<40;i++){snapshot=runner.Tick(intent,time,start+i*.25);if(snapshot!=null&&snapshot.CurrentOperation==action)return snapshot;}
        throw new Exception("execution never reached "+action+"; last="+(snapshot==null?"null":snapshot.State+"/"+snapshot.CurrentOperation));
    }
    private static void CompleteResidual(ActivityCoordinator runner,GameTimeSnapshot time,double start)
    {for(int i=1;i<=8&&runner.Snapshot!=null&&runner.Snapshot.HasResidualOwnership;i++)runner.RetryResidualCleanup(time,start+i*.25);}
    private static ActivitySnapshot DriveToTerminal(ActivityCoordinator runner,ActivityIntent intent,FakeActivityPorts ports,GameTimeSnapshot time,double start)
    {
        ActivitySnapshot snapshot=null;for(int i=0;i<40;i++){snapshot=runner.Tick(intent,time,start+i*.25);if(snapshot!=null&&(snapshot.State==ActivityState.Failed||snapshot.State==ActivityState.Completed))return snapshot;}
        return snapshot;
    }
    private static ActivityIntent Intent(string npc,string activity,string target,int day,int from,int until,string entry)
    {return new ActivityIntent(npc,activity,target,day,from,until,30,ScheduleOrigin.Base,"tests",entry);}
    private static bool RecipeCatalogRejectsUnknownOperation(ResolvedScheduleData data)
    {
        string root=Path.Combine(Path.GetTempPath(),"npc-recipes-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(Path.Combine(root,"execution"));
        try{string json=File.ReadAllText(Path.Combine(Program.DataPath,"execution","recipes.json")).Replace("find_waypoints","run_script");File.WriteAllText(Path.Combine(root,"execution","recipes.json"),json);try{RecipeCatalog.Load(root,data.Activities);return false;}catch(InvalidDataException){return true;}}
        finally{Directory.Delete(root,true);}
    }
}
