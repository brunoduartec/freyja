using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Freyja.NpcScheduling.Execution;
using Freyja.Prototype;
using Freyja.SmartObjects;
using Freyja.Studio.Actions;
using UnityEngine;
using UnityEngine.AI;

namespace Freyja.NpcScheduling.Unity
{
    [DisallowMultipleComponent]
    public sealed class NpcUnityActivityPorts : MonoBehaviour, IActivityPorts, ITargetlessActivityPointProvider, IActivityExecutionCleanup, IActivityStopPorts, IActivityLastingPorts, ITargetDiagnosticPorts, IPoseRestorePorts
    {
        [SerializeField] private StudioAction[] studioActions = Array.Empty<StudioAction>();
        internal Transform HomePosition { get; set; }
        internal StudioActionLibrary Library => studioActionLibrary;
        // spec 115: biblioteca única de ações Studio, consultada depois da lista local.
        [SerializeField] private StudioActionLibrary studioActionLibrary;
        [SerializeField,Min(0.01f)] private float moveTimeoutSeconds = 90f;
        [SerializeField,Min(0.01f)] private float arrivalTolerance = 0.3f;
        [SerializeField,Min(0.01f)] private float alignmentTolerance = 1.35f;
        [SerializeField] private string idleDestinationPointId;
        [SerializeField] private GameObject activityPropPrefab;
        [SerializeField] private HumanBodyBones activityPropHand=HumanBodyBones.RightHand;
        [SerializeField] private Vector3 activityPropLocalPosition;
        [SerializeField] private Vector3 activityPropLocalEulerAngles;
        [SerializeField] private Vector3 activityPropLocalScale=Vector3.one;
        [SerializeField] private bool fishActivityPropOverrideEnabled;
        [SerializeField] private GameObject fishRodPrefab;
        [SerializeField] private HumanBodyBones fishRodHand=HumanBodyBones.RightHand;
        [SerializeField] private Vector3 fishRodLocalPosition;
        [SerializeField] private Vector3 fishRodLocalEulerAngles;
        [SerializeField] private Vector3 fishRodLocalScale=Vector3.one;
        [SerializeField,HideInInspector] private string fishRodAppliedRevision;
        [SerializeField,HideInInspector] private string fishRodAppliedStateHash;
        [SerializeField] private GameObject collectWaterBucketPrefab;
        [SerializeField] private HumanBodyBones collectWaterBucketHand=HumanBodyBones.RightHand;
        [SerializeField] private Vector3 collectWaterBucketLocalPosition;
        [SerializeField] private Vector3 collectWaterBucketLocalEulerAngles;
        [SerializeField] private Vector3 collectWaterBucketLocalScale=Vector3.one;
        [SerializeField,HideInInspector] private string collectWaterBucketAppliedRevision;
        [SerializeField,HideInInspector] private string collectWaterBucketAppliedStateHash;

        private sealed class Claim
        {
            public ReservationHandle Handle;
            public SmartObjectReservationOwner Owner;
            public string NpcId, ExecutionId;
            public string ActivityId;
            public Transform Pose;
            public bool IsOccupied;
        }
        private sealed class Operation
        {
            public ActivityOperation Value;
            public string NpcId, ExecutionId;
            public Transform Target;
            public long MoveTicket;
            public float MoveLimit;
            public bool AllowsNearbyArrival;
            public NpcAnimationTicket AnimationTicket;
            public string StudioActionToken;
            // spec 128: chave do prop da ação na execução (ExecutionId/studio/<actionId>) e se o prop sobrevive ao trecho.
            public string PropKey;
            public bool KeepsProp;
            // spec 114: ação até o término não tem prazo de tempo limite; termina pela saída ou por cancelamento.
            public bool UntilStop;
            // Levantar de um objeto que sumiu: a reserva já não vale, mas a animação precisa terminar.
            public bool RestoresPose;
            public OperationStatus Status;
            public string Reason;
        }

        private readonly Dictionary<string,SmartObjectCandidate> candidates=new Dictionary<string,SmartObjectCandidate>(StringComparer.Ordinal);
        private readonly Dictionary<string,Transform> smartObjectPoints=new Dictionary<string,Transform>(StringComparer.Ordinal);
        private readonly Dictionary<string,Claim> claims=new Dictionary<string,Claim>(StringComparer.Ordinal);
        private readonly Dictionary<string,GameObject> equippedProps=new Dictionary<string,GameObject>(StringComparer.Ordinal);
        // Props de ações v3, chaveados pelo token da operação (executionId/operationId).
        private readonly Dictionary<string,GameObject> actionProps=new Dictionary<string,GameObject>(StringComparer.Ordinal);
        private readonly Dictionary<string,Operation> operations=new Dictionary<string,Operation>(StringComparer.Ordinal);
        private readonly ConditionalWeakTable<ActivityOperation,TerminalOperation> terminalOperations =
            new ConditionalWeakTable<ActivityOperation,TerminalOperation>();
        private string npcId;
        private SmartObjectReservationOwner owner;
        private NpcLocationRegistry locations;
        private NpcAnimatorBindings animations;
        private IslandWaypointWalker walker;
        private Transform actor;
        private long candidateSequence,operationSequence,claimSequence;

        internal bool HoldsSmartObject => claims.Count > 0;

        private sealed class TerminalOperation
        {
            public string ExecutionId;
        }

        public void Initialize(string actorId,SmartObjectReservationOwner reservationOwner,
            NpcLocationRegistry locationRegistry,NpcAnimatorBindings animatorBindings,Transform actorTransform)
        {
            npcId=actorId; owner=reservationOwner; locations=locationRegistry; animations=animatorBindings; actor=actorTransform;
            walker=actorTransform!=null?actorTransform.GetComponent<IslandWaypointWalker>():null;
            if(String.IsNullOrWhiteSpace(idleDestinationPointId))
                throw new InvalidOperationException("missing_idle_destination_point_id");
            if(String.IsNullOrWhiteSpace(npcId)||owner==null||locations==null||animations==null||actor==null||walker==null)
                throw new InvalidOperationException("activity_ports_dependency_missing: requires owner, location registry, animator bindings, actor and existing IslandWaypointWalker");
            if(!locations.UsesNetwork(walker.Network))
                throw new InvalidOperationException("location_registry_waypoint_network_mismatch");
            if(!owner.isActiveAndEnabled||!walker.isActiveAndEnabled)throw new InvalidOperationException("activity_ports_component_disabled");
        }

        internal void ResetForActorDeactivation()
        {
            CleanupEquippedProps();
            candidates.Clear();
            smartObjectPoints.Clear();
            claims.Clear();
            operations.Clear();
            npcId=null;
            owner=null;
            locations=null;
            animations=null;
            walker=null;
            actor=null;
        }

        private void OnDestroy(){CleanupEquippedProps();}

        // spec 115 (FR-009): desativar o NPC libera os props da ação; nenhum fica para voltar com a reativação.
        private void OnDisable()
        {
            foreach(GameObject prop in actionProps.Values)DestroyEquippedProp(prop);
            actionProps.Clear();
        }

        private void CleanupEquippedProps()
        {
            foreach(GameObject prop in equippedProps.Values)DestroyEquippedProp(prop);
            equippedProps.Clear();
            foreach(GameObject prop in actionProps.Values)DestroyEquippedProp(prop);
            actionProps.Clear();
        }

        public bool TryGetTargetlessPoint(string activityId,string action,string requestedNpcId,out string pointId)
        {
            pointId=null;
            if(!IsNpc(requestedNpcId)||!String.Equals(activityId,"idle",StringComparison.Ordinal)||
                !String.Equals(action,"move_to",StringComparison.Ordinal)||String.IsNullOrWhiteSpace(idleDestinationPointId))return false;
            pointId=idleDestinationPointId;
            return true;
        }

        public IList<ActivityCandidate> FindTargets(string targetId,string capability,string requestedNpcId)
        {
            var results=new List<ActivityCandidate>();
            if(!IsNpc(requestedNpcId)||actor==null||String.IsNullOrWhiteSpace(targetId)||String.IsNullOrWhiteSpace(capability))return results;
            candidates.Clear(); smartObjectPoints.Clear();
            // spec 132 (FR-005): targetId é ObjectId de instância quando há SmartObject registrado com ele; senão é região (legado).
            bool byInstance=SmartObjectRegistry.HasObjectId(targetId);
            IReadOnlyList<SmartObjectCandidate> found=SmartObjectRegistry.FindCandidates(actor.position,new[]{capability},
                byInstance?null:targetId,byInstance?targetId:null);
            foreach(SmartObjectCandidate item in found)
            {
                if(item.Object==null||item.Slot==null||item.Slot.Approach==null||item.Slot.Pose==null)continue;
                if(!HasCompletePath(item.Slot.Approach))continue;
                string key="candidate_"+(++candidateSequence).ToString("D8");
                string approach=key+"_approach",pose=key+"_pose";
                candidates.Add(key,item);
                smartObjectPoints.Add(approach,item.Slot.Approach);
                smartObjectPoints.Add(pose,item.Slot.Pose);
                results.Add(new ActivityCandidate(key,item.Object.ObjectId,approach,pose,Math.Sqrt(item.DistanceSquared)));
            }
            return results;
        }

        // spec 132 (FR-005): explica por que find_target não achou candidato: qual interpretação foi usada e por quê.
        public string DescribeTarget(string targetId,string capability)
        {
            if(String.IsNullOrWhiteSpace(targetId))return "alvo vazio";
            if(String.IsNullOrWhiteSpace(capability))return "capability vazia";
            if(SmartObjectRegistry.HasObjectId(targetId))
            {
                IReadOnlyList<SmartObject> byId=SmartObjectRegistry.GetRegisteredObjects(objectId:targetId);
                if(byId.Count>1)return "alvo interpretado como instância '"+targetId+"': ID duplicado ("+byId.Count+" objetos); o runtime não desambigua";
                return "alvo interpretado como instância '"+targetId+"': "+DescribeSlots(byId,capability);
            }
            return "alvo interpretado como região '"+targetId+"' (nenhum SmartObject registrado com este ObjectId): "+
                DescribeSlots(SmartObjectRegistry.GetRegisteredObjects(regionId:targetId),capability);
        }

        private static string DescribeSlots(IReadOnlyList<SmartObject> objects,string capability)
        {
            if(objects.Count==0)return "nenhum Smart Object registrado e ativo";
            bool declared=false;
            foreach(SmartObject obj in objects)
            {
                if(obj==null)continue;
                foreach(InteractionSlot slot in obj.Slots)
                {
                    if(slot==null||!ListHasActivity(slot.ActivityIds,capability))continue;
                    declared=true;
                    if(slot.SupportsActivity(capability))return "capability '"+capability+"' compatível com slot, mas indisponível (reservado, ocupado ou sem caminho)";
                }
            }
            return declared?"capability '"+capability+"' existe em ActivityIds, mas o slot está desabilitado"
                :"capability '"+capability+"' ausente de ActivityIds de todos os slots";
        }

        private static bool ListHasActivity(IReadOnlyList<string> activityIds,string capability)
        {
            if(activityIds==null)return false;
            foreach(string activity in activityIds)
                if(String.Equals(activity?.Trim(),capability.Trim(),StringComparison.Ordinal))return true;
            return false;
        }

        private bool HasCompletePath(Transform destination)
        {
            if(destination==null||walker==null)return false;
            return walker.HasCompleteRoute(actor.position,destination.position);
        }

        public IList<string> FindWaypoints(string regionId,string requestedNpcId)
        {
            if(!IsNpc(requestedNpcId)||locations==null)return new List<string>();
            if(String.Equals(regionId,"home",StringComparison.Ordinal)&&
                locations.TryGetPoint(idleDestinationPointId,out _))
                return new List<string>{idleDestinationPointId};
            return locations.FindWaypointIds(regionId);
        }

        public bool TryReserve(ActivityCandidate candidate,string requestedNpcId,string executionId,out string token)
        {
            token=null;
            if(!IsNpc(requestedNpcId)||owner==null||String.IsNullOrWhiteSpace(executionId)||candidate==null||
                !candidates.TryGetValue(candidate.Id,out SmartObjectCandidate source)||source.Object==null||source.Slot==null)return false;
            if(!String.Equals(candidate.TargetId,source.Object.ObjectId,StringComparison.Ordinal))return false;
            if(!SmartObjectRegistry.TryReserve(source.Object,source.Slot.SlotId,source.ActivityId,owner,out ReservationHandle handle,out _))return false;
            if(!handle.IsValid)
            {
                owner.Release(handle);
                return false;
            }
            token=npcId+"/"+executionId+"/claim_"+(++claimSequence).ToString("D8");
            claims.Add(token,new Claim{Handle=handle,Owner=owner,NpcId=npcId,ExecutionId=executionId,ActivityId=source.ActivityId,Pose=source.Slot.Pose});
            return true;
        }

        public bool IsReservationValid(string token,string requestedNpcId,string executionId)
        { return TryGetClaim(token,requestedNpcId,executionId,out Claim claim)&&claim.Handle.IsValid; }

        public bool Occupy(string token,string requestedNpcId,string executionId)
        {
            if(!TryGetClaim(token,requestedNpcId,executionId,out Claim claim)||!claim.Handle.IsValid)return false;
            bool occupied=claim.Handle.TryOccupy();
            if(occupied)claim.IsOccupied=true;
            return occupied;
        }

        public bool Release(string token,string requestedNpcId,string executionId)
        {
            if(!TryGetClaim(token,requestedNpcId,executionId,out Claim claim))return false;
            // Handle já invalidado (objeto desativado/slot reiniciado pelo registro): a reserva já foi liberada, então a limpeza é idempotente.
            if(!claim.Owner.Release(claim.Handle)&&claim.Handle.IsValid)return false;
            claims.Remove(token);
            return true;
        }

        public ActivityOperation Begin(string action,string requestedNpcId,string executionId,
            string targetId,string point,string animation,double nowSeconds)
        {
            if(!IsNpc(requestedNpcId)||String.IsNullOrWhiteSpace(executionId))return null;
            foreach(Operation active in operations.Values)
                if(active.Status==OperationStatus.Running)return null;
            var value=new ActivityOperation("npcop_"+(++operationSequence).ToString("D8"),action,targetId,point,animation,nowSeconds);
            var operation=new Operation{Value=value,NpcId=npcId,ExecutionId=executionId,Status=OperationStatus.Running};
            operations.Add(value.Id,operation);
            switch(action)
            {
                case "move_to": BeginMove(operation,targetId,point); break;
                case "align_to": Align(operation,point); break;
                case "equip_prop": EquipProp(operation); break;
                case "unequip_prop": UnequipProp(operation); break;
                case "play_animation": BeginAnimation(operation,animation,nowSeconds); break;
                case "hold_animation": BeginPoseHold(operation,animation); break;
                default: SetFailed(operation,"unsupported_operation"); break;
            }
            return value;
        }

        public ActivityOperation BeginPoseRestore(string requestedNpcId,string executionId,string targetId,
            string animation,double nowSeconds)
        {
            ActivityOperation value=Begin("play_animation",requestedNpcId,executionId,targetId,null,animation,nowSeconds);
            if(value!=null&&operations.TryGetValue(value.Id,out Operation operation))operation.RestoresPose=true;
            return value;
        }

        public ActivityOperationResult Poll(ActivityOperation operation,string requestedNpcId,string executionId,double nowSeconds)
        {
            if(!TryGetOperation(operation,requestedNpcId,executionId,out Operation active))return ActivityOperationResult.Failed("operation_owner_mismatch");
            if(active.Status==OperationStatus.Failed)return FailAndForget(active,active.Reason);
            if(active.Status==OperationStatus.Cancelled){operations.Remove(active.Value.Id);return new ActivityOperationResult(OperationStatus.Cancelled,"operation_cancelled");}
            if(active.Value.Action=="move_to"&&(active.Target==null||!active.Target.gameObject.activeInHierarchy))
                return FailMovementAndForget(active,"destination_unavailable");
            if(active.Status==OperationStatus.Succeeded)return SucceedAndForget(active);
            if(!active.RestoresPose&&HasOwnedClaim(executionId)&&!IsOwnedClaimValid(executionId))
                return active.Value.Action=="move_to"?FailMovementAndForget(active,"reservation_invalid"):FailOperation(active,"reservation_invalid");
            if(active.Value.Action=="move_to")
            {
                WaypointMoveStatus status=walker.GetMoveStatus(active.MoveTicket);
                // Use the same unscaled runtime clock as the walker's progress watchdog and mine passage.
                if(status==WaypointMoveStatus.Running)
                    return walker.ElapsedSeconds>active.MoveLimit?
                        FailMovementAndForget(active,"operation_timeout"):ActivityOperationResult.Running;
                if(status!=WaypointMoveStatus.Succeeded){SetFailed(active,status==WaypointMoveStatus.Unknown?"movement_operation_stale":"path_unreachable");return FailAndForget(active,active.Reason);}
                Vector3 arrival=active.Target.position;
                if(active.AllowsNearbyArrival&&walker.LastReason=="arrived_nearby")
                {
                    if(Vector3.Distance(arrival,walker.RequestedPosition)>arrivalTolerance)
                        return FailAndForgetAfterSet(active,"destination_moved");
                    arrival=walker.EffectivePosition;
                }
                if(Vector3.Distance(actor.position,arrival)>arrivalTolerance){SetFailed(active,"arrival_tolerance_not_met");return FailAndForget(active,active.Reason);}
                active.Status=OperationStatus.Succeeded;
                return SucceedAndForget(active);
            }

            if(nowSeconds-active.Value.StartedAt>moveTimeoutSeconds&&!active.UntilStop)
                return FailOperation(active,"operation_timeout");

            if(active.Value.Action=="align_to")
            {
                if(walker.IsStepping)return ActivityOperationResult.Running;
                if(!active.Target)return FailOperation(active,"pose_point_unavailable");
                actor.SetPositionAndRotation(active.Target.position,active.Target.rotation);
                active.Status=OperationStatus.Succeeded;
                return SucceedAndForget(active);
            }

            if(active.Value.Action=="play_animation")
            {
                if(active.StudioActionToken!=null)
                {
                    if(animations.ActionState=="running")return ActivityOperationResult.Running;
                    if(animations.ActionState=="completed")return SucceedAndForget(active);
                    return FailOperation(active,animations.ActionFailure??"studio_action_interrupted");
                }
                if(!animations.TryPoll(active.AnimationTicket,active.Value,active.NpcId,active.ExecutionId,
                    nowSeconds,out bool completed,out string reason))
                {SetFailed(active,reason??"animation_failed");return FailAndForget(active,active.Reason);}
                if(!completed)return ActivityOperationResult.Running;
                if(active.Value.Animation=="sit_down"&&
                    !animations.TryStartPoseHold("sit_idle",active.Value,active.NpcId,active.ExecutionId,out reason))
                {
                    SetFailed(active,reason??"animation_binding_missing");
                    return FailAndForget(active,active.Reason);
                }
                active.Status=OperationStatus.Succeeded;
                return SucceedAndForget(active);
            }

            return FailAndForget(active,"operation_state_invalid");
        }

        public bool Cancel(ActivityOperation operation,string requestedNpcId,string executionId,double nowSeconds)
        {
            if(!TryGetOperation(operation,requestedNpcId,executionId,out Operation active))
                return operation==null||IsNpc(requestedNpcId)&&terminalOperations.TryGetValue(operation,out TerminalOperation terminal)&&
                    String.Equals(terminal.ExecutionId,executionId,StringComparison.Ordinal);
            if(active.StudioActionToken!=null)
            {
                if(!animations.CancelAction(active.StudioActionToken))return false;
                ReleaseActionProp(active);
                active.Status=OperationStatus.Cancelled; operations.Remove(active.Value.Id); RememberTerminal(active); return true;
            }
            if(active.Status!=OperationStatus.Running)
            {operations.Remove(active.Value.Id);RememberTerminal(active);return true;}
            if(active.Value.Action=="move_to")
            {
                // The walker can finish between the last poll and a schedule change.
                var status = walker.GetMoveStatus(active.MoveTicket);
                if (status == WaypointMoveStatus.Unknown) return false;
                if (status == WaypointMoveStatus.Running && !walker.CancelMove(active.MoveTicket)) return false;
                // spec 128: cancelar no caminho entre trechos solta o prop da execução na hora.
                ReleaseExecutionActionProps(executionId);
                active.Status=OperationStatus.Cancelled; operations.Remove(active.Value.Id); RememberTerminal(active); return true;
            }
            if(active.Value.Action=="play_animation")
            {
                bool preservePose=HasOccupiedClaim(executionId);
                if(!animations.TryCancel(active.AnimationTicket,active.Value,active.NpcId,active.ExecutionId,
                    nowSeconds,preservePose))return false;
                active.Status=OperationStatus.Cancelled; operations.Remove(active.Value.Id); RememberTerminal(active); return true;
            }
            if(active.Value.Action=="align_to")walker.StopStep();
            active.Status=OperationStatus.Cancelled; operations.Remove(active.Value.Id); RememberTerminal(active);
            return true;
        }

        private void BeginMove(Operation operation,string targetId,string pointId)
        {
            string resolved=pointId=="target"?
                (String.IsNullOrWhiteSpace(targetId)?idleDestinationPointId:targetId):pointId;
            if(!TryResolvePoint(resolved,out Transform target)){SetFailed(operation,"destination_unavailable");return;}
            operation.AllowsNearbyArrival=!smartObjectPoints.ContainsKey(resolved);
            if(!walker.TryBeginMove(target,out long ticket,operation.AllowsNearbyArrival)){SetFailed(operation,"path_unavailable");return;}
            operation.Target=target;operation.MoveTicket=ticket;
            // Uma rota longa, do cais à horta, precisa de folga para os desvios (spec 232).
            operation.MoveLimit=Mathf.Max(moveTimeoutSeconds,walker.RouteSeconds*1.6f);
        }

        private void Align(Operation operation,string pointId)
        {
            if(!TryResolvePoint(pointId,out Transform pose)){SetFailed(operation,"pose_point_unavailable");return;}
            if(Vector3.Distance(actor.position,pose.position)>alignmentTolerance){SetFailed(operation,"pose_alignment_out_of_range");return;}
            if(!walker.CancelMove(GetCurrentMovementTicket()))
            {
                // A completed movement has already stopped the walker; a stale ticket cannot move it.
                if(walker.IsWalking){SetFailed(operation,"movement_owner_mismatch");return;}
            }
            operation.Target=pose;
            // O último trecho é andado (spec 245). Sem distância a vencer, encaixa na hora.
            if(walker.TryStepTo(pose.position,pose.rotation))return;
            actor.SetPositionAndRotation(pose.position,pose.rotation);
            operation.Status=OperationStatus.Succeeded;
        }

        private void BeginAnimation(Operation operation,string animationId,double nowSeconds)
        {
            const string prefix="studio:";
            if(animationId != null && animationId.StartsWith(prefix,StringComparison.Ordinal))
            {
                if(!TryParseStudioReference(animationId,out string id,out int piece)){SetFailed(operation,"studio_action_piece_invalid");return;}
                StudioAction selected=ResolveStudioAction(id,out string resolveReason);
                if(!selected) { SetFailed(operation,resolveReason); return; }
                // spec 115: Avatar humanoide válido é exigido antes de qualquer toque no Animator.
                if(!HasHumanoidAvatar()) { SetFailed(operation,"studio_action_not_humanoid"); return; }
                string token=operation.ExecutionId+"/"+operation.Value.Id;
                string executionId=operation.ExecutionId;
                // spec 128: o prop e a reserva pertencem à execução e à ação, não à operação: atravessam os trechos.
                string propKey=executionId+"/studio/"+selected.ActionId;
                bool owned=TryGetOwnedClaim(executionId,out var claim)&&claim.IsOccupied&&claim.Pose;
                CraftPost craftPost=null;CraftMotion craft=null;
                // O gesto do ofício traz as próprias peças: as da ação não entram (spec 245).
                bool crafted=owned&&CraftLibrary.TryFind(claim.Handle.ObjectId,claim.ActivityId,npcId,out craftPost,out craft);
                bool handsBusy=crafted&&craft.UsesHands;
                animations.ActionEventSink=handsBusy?_=>null:ev=>ApplyActionEvent(propKey,executionId,selected,ev);
                operation.UntilStop=selected.IsLifecycle&&selected.RepeatMode=="until_stop"&&(!selected.HasGoto||piece>=0&&selected.IsLastPiece(piece));
                operation.PropKey=propKey;
                operation.KeepsProp=selected.HasGoto&&piece>=0&&!selected.IsLastPiece(piece);
                // Quem está no posto trabalha o turno todo, mesmo que a ação publicada toque uma vez só.
                bool lasts=crafted&&selected.IsLifecycle&&selected.RepeatMode=="once"&&!selected.HasGoto;
                operation.UntilStop|=lasts;
                if(!animations.TryBeginActionPiece(selected,piece,token,out string failure,lasts)) { SetFailed(operation,failure??"studio_action_not_started"); return; }
                if(crafted)animations.BindCraft(craftPost,craft,actor);
                if(!handsBusy && !selected.HasProp && owned)animations.BindWorkplace(claim.Pose);
                operation.StudioActionToken=token;
                return;
            }
            if(!animations.TryBegin(animationId,operation.Value,operation.NpcId,operation.ExecutionId,nowSeconds,
                out NpcAnimationTicket ticket,out string reason))
            {SetFailed(operation,reason??"animation_not_started");return;}
            operation.AnimationTicket=ticket;
        }


        private void BeginPoseHold(Operation operation,string animationId)
        {
            if(!animations.TryStartPoseHold(animationId,operation.Value,operation.NpcId,operation.ExecutionId,out string reason))
            {SetFailed(operation,reason??"animation_not_started");return;}
            operation.Status=OperationStatus.Succeeded;
        }

        private void EquipProp(Operation operation)
        {
            if(!TryGetOwnedClaim(operation.ExecutionId,out Claim claim)||!claim.Handle.IsValid||
                (!claim.IsOccupied&&!String.Equals(claim.ActivityId,"collect_water",StringComparison.Ordinal)))
            {SetFailed(operation,"prop_requires_owned_reservation");return;}
            bool isCollectWater=String.Equals(claim.ActivityId,"collect_water",StringComparison.Ordinal);
            bool isFishing=String.Equals(claim.ActivityId,"fish",StringComparison.Ordinal);
            bool useFishOverride=isFishing&&fishActivityPropOverrideEnabled;
            if(!TrySelectActivityProp(claim.ActivityId,fishActivityPropOverrideEnabled,collectWaterBucketPrefab,
                fishRodPrefab,activityPropPrefab,out GameObject propPrefab,out string propFailure))
            {SetFailed(operation,propFailure);return;}
            if(equippedProps.TryGetValue(operation.ExecutionId,out GameObject equipped)&&equipped!=null)
            {operation.Status=OperationStatus.Succeeded;return;}
            Animator animator=actor!=null?actor.GetComponentInChildren<Animator>():null;
            if(animator==null||!animator.isActiveAndEnabled||animator.avatar==null||!animator.avatar.isValid||!animator.avatar.isHuman)
            {SetFailed(operation,"prop_avatar_incompatible");return;}
            HumanBodyBones handBone=isCollectWater?collectWaterBucketHand:
                useFishOverride?fishRodHand:activityPropHand;
            Transform hand=animator.GetBoneTransform(handBone);
            if(hand==null||!hand.IsChildOf(actor))
            {SetFailed(operation,isCollectWater?"water_bucket_hand_unavailable":
                useFishOverride?"fish_rod_hand_unavailable":"prop_hand_unavailable");return;}
            GameObject instance=Instantiate(propPrefab,hand,false);
            if(instance==null){SetFailed(operation,"prop_instantiation_failed");return;}
            instance.transform.localScale=isCollectWater?collectWaterBucketLocalScale:
                useFishOverride?fishRodLocalScale:activityPropLocalScale;
            instance.transform.localPosition=isCollectWater?collectWaterBucketLocalPosition:
                useFishOverride?fishRodLocalPosition:activityPropLocalPosition;
            instance.transform.localRotation=Quaternion.Euler(isCollectWater?collectWaterBucketLocalEulerAngles:
                useFishOverride?fishRodLocalEulerAngles:activityPropLocalEulerAngles);
            equippedProps[operation.ExecutionId]=instance;
            operation.Status=OperationStatus.Succeeded;
        }

        internal static bool TrySelectActivityProp(string activityId,bool fishOverrideEnabled,
            GameObject waterPrefab,GameObject fishPrefab,GameObject genericPrefab,out GameObject selected,out string reason)
        {
            bool isWater=String.Equals(activityId,"collect_water",StringComparison.Ordinal);
            bool isFish=String.Equals(activityId,"fish",StringComparison.Ordinal);
            bool useFishOverride=isFish&&fishOverrideEnabled;
            selected=isWater?waterPrefab:useFishOverride?fishPrefab:genericPrefab;
            reason=selected?null:isWater?"water_bucket_prefab_missing":useFishOverride?"fish_rod_prefab_missing":"prop_prefab_missing";
            return selected!=null;
        }

        private void UnequipProp(Operation operation)
        {
            if(!equippedProps.TryGetValue(operation.ExecutionId,out GameObject prop)||prop==null)
            {SetFailed(operation,"prop_not_equipped");return;}
            DestroyEquippedProp(prop);
            equippedProps.Remove(operation.ExecutionId);
            operation.Status=OperationStatus.Succeeded;
        }

        // spec 114: play_animation de ação Studio até o término exige until "schedule_end" na receita.
        public bool RequiresScheduleEnd(string animation)
        {
            const string prefix="studio:";
            if(animation==null||!animation.StartsWith(prefix,StringComparison.Ordinal))return false;
            if(!TryParseStudioReference(animation,out string id,out int piece))return false;
            StudioAction selected=ResolveStudioAction(id,out _);
            if(selected==null||!selected.IsLifecycle||selected.RepeatMode!="until_stop")return false;
            // spec 128: com deslocamento, só o trecho final de repetição termina pela agenda.
            return !selected.HasGoto||piece>=0&&selected.IsLastPiece(piece);
        }

        // studio:<id> ou studio:<id>#k (spec 128). Sem '#', o trecho é -1 (ação inteira).
        private static bool TryParseStudioReference(string animationId,out string id,out int piece)
        {
            const string prefix="studio:";
            string rest=animationId.Substring(prefix.Length);
            int hash=rest.IndexOf('#');
            id=hash<0?rest:rest.Substring(0,hash); piece=-1;
            if(hash<0)return true;
            return Int32.TryParse(rest.Substring(hash+1),System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out piece);
        }

        // spec 115: lista local primeiro (compatibilidade com 109/114); depois a biblioteca única. Duplicata local é recusada.
        private StudioAction ResolveStudioAction(string id,out string reason)
        {
            reason=null;
            StudioAction selected=null;
            foreach(var candidate in studioActions ?? Array.Empty<StudioAction>())
            {
                if(!candidate||candidate.ActionId!=id)continue;
                if(selected){reason="studio_action_duplicate";return null;}
                selected=candidate;
            }
            if(selected)return selected;
            selected=studioActionLibrary!=null?studioActionLibrary.Find(id):null;
            if(!selected)reason="studio_action_missing";
            return selected;
        }

        // Avatar humanoide válido no NPC (spec 115 FR-006). Rig diferente do de autoria não entra aqui: só avisa.
        private bool HasHumanoidAvatar()=>animations!=null&&animations.HasHumanoidAvatar;

        public bool LastsUntilStop(ActivityOperation operation)=>
            operation!=null&&operations.TryGetValue(operation.Id,out Operation active)&&active.UntilStop;

        public bool RequestStop(ActivityOperation operation,string requestedNpcId,string executionId,double nowSeconds)
        {
            if(!TryGetOperation(operation,requestedNpcId,executionId,out Operation active)||active.StudioActionToken==null)return false;
            return animations!=null&&animations.RequestActionStop(active.StudioActionToken);
        }

        public void CleanupExecution(string requestedNpcId,string executionId)
        {
            if(!String.Equals(npcId,requestedNpcId,StringComparison.Ordinal)||String.IsNullOrWhiteSpace(executionId))return;
            // spec 119: cancela a ação Studio pelo token da operação e solta TODAS as instâncias de prop da execução.
            foreach(Operation operation in operations.Values)
                if(operation.ExecutionId==executionId&&operation.StudioActionToken!=null)animations?.CancelAction(operation.StudioActionToken);
            ReleaseExecutionActionProps(executionId);
            if(!equippedProps.TryGetValue(executionId,out GameObject prop))return;
            DestroyEquippedProp(prop);
            equippedProps.Remove(executionId);
        }

        private bool TryGetOwnedClaim(string executionId,out Claim result)
        {
            result=null;
            if(String.IsNullOrWhiteSpace(executionId))return false;
            foreach(Claim claim in claims.Values)
            {
                if(claim.NpcId!=npcId||claim.ExecutionId!=executionId||claim.Owner!=owner)continue;
                if(result!=null)return false;
                result=claim;
            }
            return result!=null;
        }

        private static void DestroyEquippedProp(GameObject prop)
        {
            if(prop==null)return;
            prop.SetActive(false);
            if(Application.isPlaying)Destroy(prop);else DestroyImmediate(prop);
        }

        private long GetCurrentMovementTicket()
        {
            foreach(Operation operation in operations.Values)
                if(operation.Value.Action=="move_to"&&operation.MoveTicket!=0)return operation.MoveTicket;
            return 0;
        }

        private bool TryResolvePoint(string pointId,out Transform point)
        {
            if (HomePosition && pointId == idleDestinationPointId)
            {
                point = HomePosition;
                return true;
            }
            if(smartObjectPoints.TryGetValue(pointId??String.Empty,out point)&&point!=null&&point.gameObject.activeInHierarchy)return true;
            return locations!=null&&locations.TryGetPoint(pointId,out point);
        }

        private bool TryGetClaim(string token,string requestedNpcId,string executionId,out Claim claim)
        {
            claim=null;
            return IsNpc(requestedNpcId)&&!String.IsNullOrWhiteSpace(token)&&!String.IsNullOrWhiteSpace(executionId)&&
                claims.TryGetValue(token,out claim)&&claim.NpcId==npcId&&claim.ExecutionId==executionId&&claim.Owner==owner;
        }

        private bool HasOwnedClaim(string executionId)
        {
            foreach(Claim claim in claims.Values)if(claim.NpcId==npcId&&claim.ExecutionId==executionId)return true;
            return false;
        }

        private bool HasOccupiedClaim(string executionId)
        {
            foreach(Claim claim in claims.Values)
                if(claim.NpcId==npcId&&claim.ExecutionId==executionId&&claim.IsOccupied)return true;
            return false;
        }

        private bool IsOwnedClaimValid(string executionId)
        {
            foreach(Claim claim in claims.Values)if(claim.NpcId==npcId&&claim.ExecutionId==executionId)return claim.Handle.IsValid;
            return false;
        }

        private bool TryGetOperation(ActivityOperation value,string requestedNpcId,string executionId,out Operation operation)
        {
            operation=null;
            return value!=null&&IsNpc(requestedNpcId)&&!String.IsNullOrWhiteSpace(executionId)&&operations.TryGetValue(value.Id,out operation)&&
                ReferenceEquals(operation.Value,value)&&operation.NpcId==npcId&&operation.ExecutionId==executionId;
        }

        private bool IsNpc(string value)=>String.Equals(value,npcId,StringComparison.Ordinal);
        private void RememberTerminal(Operation operation)
        {
            if(operation?.Value==null||terminalOperations.TryGetValue(operation.Value,out _))return;
            terminalOperations.Add(operation.Value,new TerminalOperation{ExecutionId=operation.ExecutionId});
        }
        private static void SetFailed(Operation operation,string reason){operation.Status=OperationStatus.Failed;operation.Reason=reason;}
        private ActivityOperationResult FailMovementAndForget(Operation operation,string reason)
        {
            if(walker!=null&&operation.MoveTicket!=0)walker.CancelMove(operation.MoveTicket);
            return FailAndForgetAfterSet(operation,reason);
        }
        private ActivityOperationResult FailOperation(Operation operation,string reason)
        {
            if(operation.StudioActionToken!=null && !animations.CancelAction(operation.StudioActionToken))
            {
                SetFailed(operation,reason);
                return ActivityOperationResult.Failed(reason);
            }
            if(operation.Value.Action=="align_to")walker.StopStep();
            // Sem isto o bilhete fica ativo e nenhuma outra animação, nem a de levantar, começa.
            if(operation.AnimationTicket!=null)
                animations.TryCancel(operation.AnimationTicket,operation.Value,operation.NpcId,operation.ExecutionId,
                    operation.Value.StartedAt,HasOccupiedClaim(operation.ExecutionId));
            return FailAndForgetAfterSet(operation,reason);
        }
        private ActivityOperationResult FailAndForgetAfterSet(Operation operation,string reason)
        {SetFailed(operation,reason);return FailAndForget(operation,reason);}
        // Falha encerra a execução: o prop da execução inteira sai (spec 128), não só o da operação.
        private ActivityOperationResult FailAndForget(Operation operation,string reason)
        { ReleaseExecutionActionProps(operation.ExecutionId); operations.Remove(operation.Value.Id); RememberTerminal(operation); return ActivityOperationResult.Failed(reason??"operation_failed"); }
        // Trecho que não é o último mantém o prop (ele atravessa o deslocamento seguinte).
        private ActivityOperationResult SucceedAndForget(Operation operation)
        { if(!operation.KeepsProp)ReleaseActionProp(operation); operations.Remove(operation.Value.Id); RememberTerminal(operation); return ActivityOperationResult.Succeeded(operation.Value.Target); }

        // spec 119: cada instância de prop tem chave própria na execução: propKey/prop/<instanceId>.
        private static string PropInstanceKey(string propKey,string instanceId)=>propKey+"/prop/"+instanceId;
        private static HumanBodyBones HandFor(string semanticId)=>String.Equals(semanticId,"LeftHand",StringComparison.Ordinal)?HumanBodyBones.LeftHand:HumanBodyBones.RightHand;

        // Ajuste do encaixe (spec 129, T008): mesma conta do ToolUseTemplate.AttachProp e da prévia. O pivô desloca a raiz
        // por R*(pivô*escala); o modelo fica com identidade e escala 1 (sem a rotação de raiz do prefab).
        private static void PlaceActionPropRoot(Transform root,Vector3 position,Quaternion rotation,Vector3 scale,Vector3 pivot)
        {
            root.localRotation=rotation;
            root.localScale=scale;
            root.localPosition=position+rotation*Vector3.Scale(pivot,scale);
        }

        // Aplica um evento de uma instância (attach cria, detach remove, transfer reparenta para o novo encaixe).
        private string ApplyActionEvent(string propKey,string executionId,StudioAction action,StudioActionEvent ev)
        {
            if(!action.HasProp) return "prop_missing";
            string key=PropInstanceKey(propKey,ev.PropInstanceId??string.Empty);
            if(ev.Type=="attach")
            {
                StudioActionProp prop=action.FindProp(ev.PropInstanceId);
                if(prop==null||prop.Prefab==null) return "prop_missing";
                if(actionProps.ContainsKey(key)) return "prop_already_attached";
                // spec 115 (decisão fora do plano): modelo in_place não reserva objeto. Sem reserva, o prop pertence
                // só ao ExecutionId e sai em CleanupExecution; com reserva, ela tem de estar válida e ser da execução.
                if(HasOwnedClaim(executionId)&&!IsOwnedClaimValid(executionId)) return "prop_requires_owned_reservation";
                var hand=animations.ResolveHumanBone(HandFor(prop.AnchorSemanticId));
                if(!hand) return "prop_hand_unavailable";
                var root=new GameObject("FreyjaActionProp");
                root.transform.SetParent(hand,false);
                float factor=action.HandFitFactor(HandFor(prop.AnchorSemanticId),hand,animations.transform);
                PlaceActionPropRoot(root.transform,prop.LocalPosition*factor,prop.LocalRotation,prop.LocalScale*factor,prop.LocalPivot);
                var instance=Instantiate(prop.Prefab,root.transform,false);
                if(instance==null){DestroyEquippedProp(root);return "prop_instantiation_failed";}
                // O modelo fica deslocado por -pivô dentro da raiz, com identidade e escala 1, como no Player de template.
                instance.transform.SetLocalPositionAndRotation(-prop.LocalPivot,Quaternion.identity);
                instance.transform.localScale=Vector3.one;
                actionProps[key]=root;
                return null;
            }
            if(ev.Type=="detach")
            {
                if(!actionProps.TryGetValue(key,out GameObject prop)) return "prop_not_attached";
                DestroyEquippedProp(prop);
                actionProps.Remove(key);
                return null;
            }
            if(ev.Type=="transfer")
            {
                // spec 119 (T010): a Unity só recebe transfer aprovado pela capacidade `transfer` (importador recusa antes).
                if(!actionProps.TryGetValue(key,out GameObject root)) return "prop_not_attached";
                if(HasOwnedClaim(executionId)&&!IsOwnedClaimValid(executionId)) return "prop_requires_owned_reservation";
                var hand=animations.ResolveHumanBone(HandFor(ev.ToAnchorSemanticId));
                if(!hand) return "prop_hand_unavailable";
                root.transform.SetParent(hand,false);
                float factor=action.HandFitFactor(HandFor(ev.ToAnchorSemanticId),hand,animations.transform);
                PlaceActionPropRoot(root.transform,ev.ToLocalPosition*factor,ev.ToLocalRotation,ev.ToLocalScale*factor,ev.ToLocalPivot);
                return null;
            }
            return "prop_event_invalid";
        }

        private void ReleaseActionProp(Operation operation)
        {
            if(operation?.PropKey==null)return;
            ReleaseKeysWithPrefix(operation.PropKey+"/prop/");
        }

        // Props de ações da execução (qualquer ação Studio dela). Usado em falha e cancelamento, inclusive entre trechos.
        private void ReleaseExecutionActionProps(string executionId)
        {
            if(String.IsNullOrWhiteSpace(executionId))return;
            ReleaseKeysWithPrefix(executionId+"/studio/");
        }

        // Remoção idempotente: destrói e esquece cada instância cuja chave tem o prefixo.
        private void ReleaseKeysWithPrefix(string prefix)
        {
            foreach(string key in new List<string>(actionProps.Keys))
            {
                if(!key.StartsWith(prefix,StringComparison.Ordinal))continue;
                DestroyEquippedProp(actionProps[key]);
                actionProps.Remove(key);
            }
        }
    }
}
