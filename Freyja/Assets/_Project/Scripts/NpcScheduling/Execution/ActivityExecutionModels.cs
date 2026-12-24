using System;
using System.Collections.Generic;

namespace Freyja.NpcScheduling.Execution
{
    public enum ActivityState { Pending, Preparing, Moving, Executing, CleaningUp, Completed, Cancelled, Failed }
    public enum OperationStatus { Running, Succeeded, Failed, Cancelled }
    public enum ExecutionEventKind { ActivityStarted, StepStarted, StepCompleted, ActivityCompleted, ActivityCancelled, ActivityFailed, ResourceReserved, ResourceReleased }

    public sealed class ActivityStep
    {
        public string Action { get; set; }
        public string Capability { get; set; }
        public string Target { get; set; }
        public string Point { get; set; }
        public string Animation { get; set; }
        public string Until { get; set; }
        public int DurationSeconds { get; set; }
    }

    public sealed class ActivityRecipeFile
    {
        public int SchemaVersion { get; set; }
        public List<ActivityRecipe> Recipes { get; set; }
    }

    public sealed class ActivityRecipe
    {
        public string ActivityId { get; set; }
        public List<ActivityStep> Steps { get; set; }
        public string CleanupAnimation { get; set; }
        // spec 115: origem da receita publicada pelo Studio. Metadado para publicação e detecção de edição manual;
        // a execução não lê este campo.
        public ActivityRecipeSource Source { get; set; }
    }

    public sealed class ActivityRecipeSource
    {
        public string ActionId { get; set; }
        public string Revision { get; set; }
        public string Template { get; set; }
        public string Hash { get; set; }
    }

    public sealed class ActivitySnapshot
    {
        public string NpcId { get; internal set; }
        public string ExecutionId { get; internal set; }
        public string IntendedActivityId { get; internal set; }
        public string ExecutedActivityId { get; internal set; }
        public string TargetId { get; internal set; }
        public string EffectiveTargetId { get; internal set; }
        public ActivityState State { get; internal set; }
        public string CurrentOperation { get; internal set; }
        public string ReasonCode { get; internal set; }
        public double StartedAtSeconds { get; internal set; }
        public double FinishedAtSeconds { get; internal set; }
        public string ResourceId { get; internal set; }
        public string ResidualOperationId { get; internal set; }
        public bool HasResidualOwnership { get { return ResourceId!=null || ResidualOperationId!=null; } }
        public bool IsFallback { get; internal set; }
    }

    public sealed class ActivityExecutionEvent
    {
        public long Sequence { get; internal set; }
        public ExecutionEventKind Kind { get; internal set; }
        public string NpcId { get; internal set; }
        public string ExecutionId { get; internal set; }
        public string IntendedActivityId { get; internal set; }
        public string ExecutedActivityId { get; internal set; }
        public string TargetId { get; internal set; }
        public string Step { get; internal set; }
        public string ReasonCode { get; internal set; }
        public int AbsoluteDay { get; internal set; }
        public int MinuteOfDay { get; internal set; }
        public double OperationalSeconds { get; internal set; }
        public bool Simulated { get { return true; } }
    }

    public sealed class ActivityOperation
    {
        public readonly string Id;
        public readonly string Action;
        public readonly string Target;
        public readonly string Point;
        public readonly string Animation;
        public readonly double StartedAt;
        public ActivityOperation(string id, string action, string target, string point, string animation, double startedAt)
        { Id=id; Action=action; Target=target; Point=point; Animation=animation; StartedAt=startedAt; }
    }

    public sealed class ActivityOperationResult
    {
        public readonly OperationStatus Status;
        public readonly string ReasonCode;
        public readonly string EffectiveTargetId;
        public ActivityOperationResult(OperationStatus status, string reasonCode, string effectiveTargetId = null)
        { Status=status; ReasonCode=reasonCode; EffectiveTargetId=effectiveTargetId; }
        public static ActivityOperationResult Running { get { return new ActivityOperationResult(OperationStatus.Running, null); } }
        public static ActivityOperationResult Succeeded(string effectiveTargetId = null) { return new ActivityOperationResult(OperationStatus.Succeeded, null, effectiveTargetId); }
        public static ActivityOperationResult Failed(string reason) { return new ActivityOperationResult(OperationStatus.Failed, reason); }
    }

    public sealed class ActivityCandidate
    {
        public readonly string Id, TargetId, ApproachPoint, PosePoint;
        public readonly double Distance;
        public ActivityCandidate(string id, string targetId, string approachPoint, string posePoint, double distance)
        { Id=id; TargetId=targetId; ApproachPoint=approachPoint; PosePoint=posePoint; Distance=distance; }
    }

    // spec 132 (FR-005): diagnóstico opcional de find_target; não altera IActivityPorts nem o código de razão.
    public interface ITargetDiagnosticPorts
    {
        string DescribeTarget(string targetId, string capability);
    }

    public interface IActivityPorts
    {
        IList<ActivityCandidate> FindTargets(string targetId, string capability, string npcId);
        IList<string> FindWaypoints(string regionId, string npcId);
        bool TryReserve(ActivityCandidate candidate, string npcId, string executionId, out string token);
        bool IsReservationValid(string token, string npcId, string executionId);
        bool Occupy(string token, string npcId, string executionId);
        bool Release(string token, string npcId, string executionId);
        ActivityOperation Begin(string action, string npcId, string executionId, string targetId, string point, string animation, double nowSeconds);
        ActivityOperationResult Poll(ActivityOperation operation, string npcId, string executionId, double nowSeconds);
        bool Cancel(ActivityOperation operation, string npcId, string executionId, double nowSeconds);
    }

    /// <summary>Optional adapter hook for targetless move steps such as an NPC's configured home.</summary>
    public interface ITargetlessActivityPointProvider
    {
        bool TryGetTargetlessPoint(string activityId, string action, string npcId, out string pointId);
    }

    public interface IActivityEventSink { void Emit(ActivityExecutionEvent activityEvent); }

    /// <summary>Optional cleanup for execution-owned props that outlive a Smart Object reservation.</summary>
    public interface IActivityExecutionCleanup { void CleanupExecution(string npcId, string executionId); }

    /// <summary>Optional: plays the animation that leaves an occupied pose, even after the object and its reservation are gone.</summary>
    public interface IPoseRestorePorts
    { ActivityOperation BeginPoseRestore(string npcId, string executionId, string targetId, string animation, double nowSeconds); }

    /// <summary>
    /// Optional (spec 114): play_animation with until "schedule_end" on a Studio action that ends by stop request.
    /// The schedule end becomes a stop request (a finish through the action's exit), never a cancellation.
    /// </summary>
    public interface IActivityStopPorts
    {
        /// <summary>True when the animation is a Studio action with repeat until_stop and therefore needs until "schedule_end".</summary>
        bool RequiresScheduleEnd(string animation);
        /// <summary>Asks the running operation to finish at its next safe point. Repeated calls are no-ops and return true.</summary>
        bool RequestStop(ActivityOperation operation, string npcId, string executionId, double nowSeconds);
    }

    /// <summary>
    /// Optional (spec 245): a workplace can keep a play-once action going, so the craft lasts for the whole shift.
    /// The schedule end then asks it to stop, as with until "schedule_end".
    /// </summary>
    public interface IActivityLastingPorts
    { bool LastsUntilStop(ActivityOperation operation); }
}
