using System;
using System.Collections.Generic;
using Freyja.NpcAnimation;
using Freyja.Prototype;
using Freyja.NpcScheduling.Execution;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Freyja.Studio.Actions;
using Freyja.Studio.ToolUse;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Freyja.NpcScheduling.Unity
{
    [Serializable]
    public sealed class NpcAnimatorBinding
    {
        [SerializeField] private string recipeAnimationId;
        [SerializeField] private string stateFullPath;
        [SerializeField] private int layer;
        [SerializeField,Min(0f)] private float transitionSeconds = 0.1f;
        [SerializeField,Min(0.1f)] private float timeoutSeconds = 8f;
        public string RecipeAnimationId => recipeAnimationId;
        public string StateFullPath => stateFullPath;
        public int Layer => layer;
        public float TransitionSeconds => transitionSeconds;
        public float TimeoutSeconds => timeoutSeconds;
    }

    public sealed class NpcAnimationTicket
    {
        internal readonly NpcAnimationOperationIdentity Identity;
        internal readonly int StateHash, Layer;
        internal readonly int CancelStateHash;
        internal readonly double StartedAt;
        internal readonly float TimeoutSeconds;
        internal readonly string AnimationId;
        internal readonly float TransitionSeconds;
        internal NpcAnimationTicket(ActivityOperation operation,string npcId,string executionId,int stateHash,
            int cancelStateHash,int layer,double startedAt,float timeout,float transition,string animationId)
        {
            Identity=new NpcAnimationOperationIdentity(operation,npcId,executionId);
            StateHash=stateHash;CancelStateHash=cancelStateHash;Layer=layer;StartedAt=startedAt;TimeoutSeconds=timeout;
            TransitionSeconds=transition;AnimationId=animationId;
        }
    }

    [DisallowMultipleComponent]
    public sealed class NpcAnimatorBindings : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private NpcAnimationProfile profile;
        // Kept as a migration fallback for serialized actors not yet assigned a profile.
        [SerializeField] private NpcAnimatorBinding[] bindings = Array.Empty<NpcAnimatorBinding>();
        [Tooltip("Do eixo da coxa ao alto da roupa, sentado, em metros. As mãos apoiam nessa altura.")]
        [SerializeField, Range(.05f, .25f)] private float thighTop = .11f;
        private readonly Dictionary<string,NpcAnimatorBinding> byId = new Dictionary<string,NpcAnimatorBinding>(StringComparer.Ordinal);
        private readonly HashSet<string> duplicateIds = new HashSet<string>(StringComparer.Ordinal);
        private NpcAnimationTicket activeTicket;
        private ActivityOperation poseHoldOwner;
        private string poseHoldNpcId, poseHoldExecutionId, poseHoldAnimationId;
        private NpcAnimationDriver animationDriver;
        private PlayableGraph actionGraph;
        private AnimationClipPlayable actionClip;
        private AnimationPlayableOutput actionOutput;
        private StudioPoseGrounding actionGrounding;
        private StudioAction activeStudioAction;
        private string actionExecutionId;
        private float actionElapsed, actionDuration;
        private int actionSegmentIndex = -1;
        private bool actionRootMotion, actionCleanupPending;
        private int actionEventCursor;
        // v4 (spec 114): ciclo de fases e repetição; null para ações v1–v3, que seguem o caminho linear.
        private StudioActionLifecycle actionLifecycle;
        private double lifecycleElapsed;
        private float segmentTime;
        // spec 128: segmentos tocados (índices no asset, na ordem do ciclo) e eventos do trecho em execução.
        private int[] actionIndices = Array.Empty<int>();
        private IReadOnlyList<StudioActionEvent> actionEvents = Array.Empty<StudioActionEvent>();
        // Recebe cada evento attach/detach cruzado na ordem do tempo global; retorna motivo de falha ou null.
        public Func<StudioActionEvent,string> ActionEventSink { get; set; }
        // spec 115: leitura do Avatar humanoide válido do animator deste NPC; não altera o Animator.
        internal void BindAnimator(Animator value) => animator = value;
        public bool HasHumanoidAvatar => animator && animator.avatar && animator.avatar.isValid && animator.isHuman;
        public string ActionState { get; private set; } = "idle";
        public string ActionFailure { get; private set; }
        public int ActionSegmentIndex => actionSegmentIndex;

        // Ação sem deslocamento (v1–v5 e v6 sem goto): toca a sequência inteira.
        public bool TryBeginAction(StudioAction action, string executionId, out string reason) =>
            BeginCore(action, executionId, -1, out reason);

        // spec 128: `studio:<id>#k` toca só o trecho k. Ação com deslocamento não toca sem trecho.
        // spec 245: `lasts` repete a execução até o pedido de término, mesmo em ação publicada para tocar uma vez.
        public bool TryBeginActionPiece(StudioAction action, int piece, string executionId, out string reason, bool lasts = false) =>
            BeginCore(action, executionId, piece, out reason, lasts);

        private bool BeginCore(StudioAction action, string executionId, int piece, out string reason, bool lasts = false)
        {
            reason = null;
            if (!isActiveAndEnabled || !animator || !animator.isActiveAndEnabled) { reason="animator_unavailable"; return false; }
            if (activeTicket != null || poseHoldOwner != null || actionGraph.IsValid() || actionCleanupPending) { reason="animation_operation_in_progress"; return false; }
            if (!action || string.IsNullOrWhiteSpace(executionId) || action.SegmentCount < 1 || action.SegmentCount > (action.IsLifecycle ? 6 : 3))
            { reason="action_invalid"; return false; }
            if (piece < 0 && action.HasGoto) { reason="action_requires_piece"; return false; }
            if (piece >= 0 && (!action.HasGoto || piece >= action.PieceCount)) { reason="action_piece_invalid"; return false; }
            // spec 115 (FR-006): sem Avatar humanoide a ação é recusada; rig diferente do de autoria só avisa,
            // porque os clips são Humanoid e retargetam.
            if (!animator.isHuman) { reason="studio_action_not_humanoid"; return false; }
            if (RigSignature(animator.transform) != action.RigSignature)
                Debug.LogWarning("Ação Studio '"+action.ActionId+"' foi autorada em outro rig; executando por retarget humanoide.", this);
            var indices = SegmentIndicesOf(action, piece);
            var totalDuration=0f;
            foreach (var index in indices)
            {
                var segment=action.GetSegment(index);
                if(segment==null || !segment.Clip || !segment.Clip.isHumanMotion ||
                    float.IsNaN(segment.DurationSeconds) || float.IsInfinity(segment.DurationSeconds) || segment.DurationSeconds<=0 ||
                    !SegmentTimingValid(action,segment))
                {reason="action_segment_invalid";return false;}
                totalDuration+=segment.DurationSeconds;
            }
            StudioActionLifecycle lifecycle = null;
            var events = action.Events;
            if (action.IsLifecycle)
            {
                try { lifecycle = BuildLifecycle(action, indices, piece, lasts, out events); }
                catch (ArgumentException) { reason="action_invalid"; return false; }
            }
            try
            {
                actionRootMotion=animator.applyRootMotion;
                actionCleanupPending=true;
                poseBlend ??= new PoseBlend(animator);
                poseBlend.Capture();
                actionExecutionId=executionId;
                activeStudioAction=action;
                actionIndices=indices; actionEvents=events;
                actionLifecycle=lifecycle; lifecycleElapsed=0; reachBlend=0f; segmentTime=0f;
                actionDuration=totalDuration; actionElapsed=0; actionSegmentIndex=-1;
                actionGraph=PlayableGraph.Create("Freyja action " + executionId);
                actionGraph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                actionOutput=AnimationPlayableOutput.Create(actionGraph,"Action",animator);
                SetActionSegment(lifecycle != null ? lifecycle.Resolve(0).SegmentIndex : 0, 0f);
                animator.applyRootMotion=false;
                SetAnimationOperationActive(true);
                ActionFailure=null; ActionState="running";
                actionEventCursor=0;
                if(!(lifecycle != null ? DeliverLifecycle(0d) : DeliverActionEvents(0f))){reason=ActionFailure;return false;}
                actionGraph.Play();
                return true;
            }
            catch (Exception e)
            {
                reason="action_start_failed: "+e.Message;
                EndAction("failed",reason);
                return false;
            }
        }

        // Índices de segmento tocados: todos (legado) ou só os de clip do trecho `piece` (spec 128).
        private static int[] SegmentIndicesOf(StudioAction action, int piece)
        {
            if (piece >= 0) return action.PieceSegmentIndices(piece);
            var all = new int[action.SegmentCount];
            for (var i = 0; i < all.Length; i++) all[i] = i;
            return all;
        }

        // Segmento do índice do ciclo (ou da sequência) no asset, pelo mapeamento do trecho em execução.
        private StudioActionSegment SegmentAt(int cycleIndex) => activeStudioAction.GetSegment(actionIndices[cycleIndex]);

        // Pedido de término (spec 114): o primeiro vale; repetidos são no-op. Não cancela nem interrompe a saída.
        public bool RequestActionStop(string executionId)
        {
            if (executionId != actionExecutionId) return false;
            if (ActionState != "running") return true;
            if (actionLifecycle == null) return false;
            actionLifecycle.RequestStop(lifecycleElapsed);
            return true;
        }

        public bool CancelAction(string executionId)
        {
            if (executionId != actionExecutionId) return false;
            // A failure can already have released its resources; report cleanup, not action success.
            if (ActionState == "failed") return !actionCleanupPending || EndAction("failed",ActionFailure);
            if (ActionState != "running") return true;
            return EndAction("cancelled",null);
        }

        private void Update()
        {
            if (ActionState != "running") return;
            if (!animator || !animator.isActiveAndEnabled || !actionGraph.IsValid()) { EndAction("failed","animator_unavailable"); return; }
            AdvanceAction(Time.deltaTime);
        }

        private HandReach leftReach, rightReach;
        private SeatedHands seatedHands;
        private Transform spine;
        private float reachBlend;
        // spec 245: transição entre clipes, pés de quem trabalha em pé e chegada das mãos à coxa.
        private const float SeatedHandsSeconds = .45f, LastingStopSeconds = 5f;
        private PoseBlend poseBlend;
        private NaturalStance stance;
        private float seatedBlend;
        private readonly DisplayedPose displayed = new DisplayedPose();
        private CraftPerformer craft;
        private CraftCarry carry;
        private CraftMotion pendingLoad;
        private Transform craftActor;

        /// <summary>
        /// Toca o gesto do ofício no lugar do clipe. O clipe continua contando o tempo da ação; quando o gesto parte da
        /// pose de espera, ele só deixa de aparecer.
        /// </summary>
        internal void BindCraft(CraftPost post, CraftMotion motion, Transform actor)
        {
            craft ??= new CraftPerformer(animator);
            craftActor = actor;
            craft.Begin(motion, post, actor);
            carry?.End();
            pendingLoad = null;
            if (motion.keepsClip) return;
            actionOutput.SetWeight(0f);
            actionGrounding?.Dispose();
            actionGrounding = null;
        }

        // Com o clipe escondido não há emenda. Com ele à vista, a transição parte da pose do clipe, sem o gesto.
        private void SoftenSeam()
        {
            if (craft is { HidesClip: true }) return;
            craft?.Rewind();
            poseBlend.Capture();
        }

        // Quem sai com uma entrega leva a peça só quando o próximo posto é o destino dela.
        private void StartCarrying()
        {
            CraftMotion from = pendingLoad;
            pendingLoad = null;
            var controller = GetComponentInParent<NpcActivityController>();
            if (!controller || !craftActor || controller.CurrentIntent?.TargetId != from.carriesTo) return;
            if (!CraftLibrary.TryGet(from.carries, out CraftMotion load)) return;
            carry ??= new CraftCarry(animator);
            carry.Begin(load, craftActor);
        }

        private bool HasEnterPhase()
        {
            if (activeStudioAction == null) return false;
            for (int i = 0; i < activeStudioAction.SegmentCount; i++)
                if (activeStudioAction.GetSegment(i).Phase == "enter") return true;
            return false;
        }

        internal void BindWorkplace(Transform pose)
        {
            leftReach = HandReach.Create(animator, pose.Find("Contato_E"), true);
            rightReach = HandReach.Create(animator, pose.Find("Contato_D"), false);
            spine = animator.GetBoneTransform(HumanBodyBones.Spine);
        }

        private void LateUpdate()
        {
            poseBlend?.Advance(Time.deltaTime);
            // Fora da câmera o Animator pode não escrever os ossos. Corrigir de novo somaria o ajuste sobre ele mesmo.
            if (displayed.IsStale(animator)) return;
            bool acting = actionClip.IsValid() && actionSegmentIndex >= 0;
            CorrectPose(acting);
            displayed.Remember(acting || poseBlend is { Active: true } || carry is { IsActive: true });
        }

        private void CorrectPose(bool acting)
        {
            bool crafting = acting && craft is { IsActive: true }, hidden = crafting && craft.HidesClip;
            if (!acting && pendingLoad != null) StartCarrying();
            if (actionGrounding != null) actionGrounding.Apply();
            else if (acting && !hidden) (stance ??= new NaturalStance(animator)).Apply();
            // Sem clipe à vista, o corpo começa junto com a entrada da ação e volta a ficar de pé na saída.
            if (hidden) craft.Apply(Time.deltaTime, SegmentAt(actionSegmentIndex).Phase != "exit");
            else if (!acting) carry?.Apply(Time.deltaTime);
            poseBlend?.Apply();
            // Sentado ou ajoelhado, o clipe muda primeiro e a mão continua no trabalho.
            if (crafting && !hidden) craft.Apply(Time.deltaTime, !HasEnterPhase() || SegmentAt(actionSegmentIndex).Phase == "execute");
            float weight = acting && (leftReach != null || rightReach != null) ? ReachWeight() : 0f;
            var reach = leftReach ?? rightReach;
            if (weight > 0f && spine && reach.Target)
            {
                float excess = reach.Excess;
                if (excess > 0f)
                    spine.rotation = Quaternion.AngleAxis(weight * Mathf.Min(29f, excess * 155f), transform.right) * spine.rotation;
            }
            // Depois da coluna, que leva os braços junto. A mão livre descansa na coxa; a que trabalha segue para o contato.
            bool sitting = HasHumanoidAvatar && !hidden &&
                (acting ? SeatedHands.IsSitting(actionClip.GetAnimationClip()) : SeatedHands.IsSitting(animator));
            seatedBlend = sitting ? Mathf.MoveTowards(seatedBlend, 1f, Time.deltaTime / SeatedHandsSeconds) : 0f;
            if (sitting)
            {
                seatedHands ??= new SeatedHands(animator, thighTop);
                float rest = Mathf.SmoothStep(0f, 1f, seatedBlend);
                float left = leftReach == null ? 1f : 1f - weight, right = rightReach == null ? 1f : 1f - weight;
                if (crafting)
                {
                    left *= craft.FreeHand(true);
                    right *= craft.FreeHand(false);
                }
                seatedHands.Apply(left * rest, right * rest);
            }
            if (weight <= 0f) return;
            leftReach?.Apply(weight);
            rightReach?.Apply(weight);
        }

        private float ReachWeight()
        {
            var segment = SegmentAt(actionSegmentIndex);
            if (HasEnterPhase())
            {
                // Com entrada e saída próprias, o trecho de execução repete em laço: a mão chega depois
                // da entrada, fica no ponto entre as repetições e só sai quando começa a saída.
                reachBlend = Mathf.MoveTowards(reachBlend, segment.Phase == "execute" ? 1f : 0f, Time.deltaTime / .45f);
                return Mathf.SmoothStep(0f, 1f, reachBlend);
            }
            if (segment.Phase != "execute") return 0f;
            float progress = ((float)actionClip.GetTime() - segment.ClipIn) / (segment.ClipOut - segment.ClipIn);
            // Aproximar e retirar a mão sem prender o braço nas trocas de trecho.
            return Mathf.SmoothStep(0f, 1f, Mathf.Min(progress, 1f - progress) * 4f);
        }

        private void AdvanceAction(float deltaSeconds)
        {
            if(ActionState!="running" || activeStudioAction==null)return;
            if(float.IsNaN(deltaSeconds)||float.IsInfinity(deltaSeconds)||deltaSeconds<0f)
            {EndAction("failed","action_time_invalid");return;}
            if(actionLifecycle!=null){AdvanceLifecycle(deltaSeconds);return;}
            var nextElapsed=actionElapsed+deltaSeconds;
            if(nextElapsed>=actionDuration)
            {
                actionElapsed=actionDuration;
                if(!DeliverActionEvents(actionDuration)) return;
                EndAction("completed",null);
                return;
            }
            actionElapsed=nextElapsed;
            if(!DeliverActionEvents(actionElapsed)) return;
            var segmentStart=0f;
            for(var i=0;i<activeStudioAction.SegmentCount;i++)
            {
                var segment=activeStudioAction.GetSegment(i);
                var segmentEnd=segmentStart+segment.DurationSeconds;
                if(actionElapsed<segmentEnd)
                {
                    try
                    {
                        if(i!=actionSegmentIndex){SoftenSeam();SetActionSegment(i,actionElapsed-segmentStart);}
                        else actionClip.SetTime(activeStudioAction.GetSegment(i).ClipTimeAt(actionElapsed-segmentStart));
                    }
                    catch(Exception e) { EndAction("failed","action_segment_failed: "+e.Message); }
                    return;
                }
                segmentStart=segmentEnd;
            }
            EndAction("failed","action_segment_unavailable");
        }

        // Ciclo v4: tempo da animação em precisão dupla; segmento pelo cursor; eventos entregues na ordem devida.
        private void AdvanceLifecycle(float deltaSeconds)
        {
            lifecycleElapsed += deltaSeconds;
            if(!DeliverLifecycle(lifecycleElapsed)) return;
            var cursor=actionLifecycle.Resolve(lifecycleElapsed);
            if(cursor.Finished){EndAction("completed",null);return;}
            try
            {
                // Um só trecho em laço também recomeça: o tempo volta e a pose saltaria.
                if(cursor.SegmentIndex!=actionSegmentIndex||cursor.LocalTime<segmentTime)SoftenSeam();
                segmentTime=cursor.LocalTime;
                if(cursor.SegmentIndex!=actionSegmentIndex)SetActionSegment(cursor.SegmentIndex,cursor.LocalTime);
                else actionClip.SetTime(SegmentAt(cursor.SegmentIndex).ClipTimeAt(cursor.LocalTime));
            }
            catch(Exception e){EndAction("failed","action_segment_failed: "+e.Message);}
        }

        private bool DeliverLifecycle(double now)
        {
            while(actionLifecycle.NextDelivery(now,out StudioActionLifecycle.Delivery delivery))
            {
                // Desanexo sintético do corte não existe no asset: um detach por instância anexada na execução (spec 119).
                var ev=delivery.EventIndex>=0?actionEvents[delivery.EventIndex]
                    :new StudioActionEvent("cut-detach",delivery.Instance,"detach",null,0f);
                var failure=ActionEventSink?.Invoke(ev);
                if(failure!=null){EndAction("failed",failure);return false;}
            }
            return true;
        }

        // v5 (spec 118): o trecho precisa caber no clip e a duração efetiva deve ser (fim − início) / velocidade.
        private static bool SegmentTimingValid(StudioAction action,StudioActionSegment segment)
        {
            if(action.SchemaVersion<5) return Math.Abs(segment.Clip.length-segment.DurationSeconds)<=0.0001f;
            if(segment.Speed<0.25f-1e-6f||segment.Speed>4f+1e-6f) return false;
            if(segment.ClipIn<0f||segment.ClipOut<=segment.ClipIn||segment.ClipOut>segment.Clip.length+0.0001f) return false;
            return Math.Abs(segment.DurationSeconds-(segment.ClipOut-segment.ClipIn)/segment.Speed)<=0.0001f;
        }

        // Ciclo do trecho (spec 128). Trecho sem execução roda uma vez como execução (o tempo é o mesmo da sequência).
        // Repetição só no último trecho; os trechos anteriores tocam uma vez. Eventos fora do trecho ficam para o seu trecho.
        private static StudioActionLifecycle BuildLifecycle(StudioAction action, int[] indices, int piece, bool lasts, out IReadOnlyList<StudioActionEvent> usedEvents)
        {
            var count=indices.Length;
            var durations=new double[count]; var phases=new int[count];
            var index=new Dictionary<string,int>(StringComparer.Ordinal);
            var hasExecute=false;
            for(var i=0;i<count;i++)
            {
                var segment=action.GetSegment(indices[i]);
                durations[i]=segment.DurationSeconds;
                phases[i]=segment.Phase=="enter"?StudioActionLifecycle.Enter:segment.Phase=="exit"?StudioActionLifecycle.Exit:StudioActionLifecycle.Execute;
                hasExecute|=phases[i]==StudioActionLifecycle.Execute;
                index[segment.Id ?? string.Empty]=i;
            }
            var pieced=piece>=0;
            if(pieced&&!hasExecute)for(var i=0;i<count;i++)phases[i]=StudioActionLifecycle.Execute;
            var events=new List<StudioActionLifecycle.EventSpec>(); var used=new List<StudioActionEvent>();
            foreach(var ev in action.Events)
            {
                if(!index.TryGetValue(ev.SegmentId ?? string.Empty,out int segmentIndex))
                {
                    if(pieced) continue;
                    throw new ArgumentException("evento sem segmento");
                }
                events.Add(new StudioActionLifecycle.EventSpec{SegmentIndex=segmentIndex,Attach=ev.Type=="attach",Transfer=ev.Type=="transfer",LocalSeconds=ev.LocalTimeSeconds,Instance=ev.PropInstanceId??""});
                used.Add(ev);
            }
            usedEvents=used;
            var last=!pieced||action.IsLifecycle&&action.IsLastPiece(piece);
            var mode=!last||(pieced&&!hasExecute)?"once":lasts?"until_stop":action.RepeatMode;
            var untilStop=mode=="until_stop";
            var natural=mode=="count"?action.RepeatCount:mode=="once"?1:-1;
            return new StudioActionLifecycle(durations,phases,events.ToArray(),untilStop,natural,lasts?LastingStopSeconds:action.StopMaxWaitSeconds);
        }

        // Entrega, em ordem, os eventos com tempo global até upTo; cada evento ocorre uma única vez por execução.
        private bool DeliverActionEvents(float upTo)
        {
            var events=actionEvents;
            while(actionEventCursor<events.Count && events[actionEventCursor].GlobalTimeSeconds<=upTo+0.00001f)
            {
                var ev=events[actionEventCursor];
                actionEventCursor++;
                var failure=ActionEventSink?.Invoke(ev);
                if(failure!=null){EndAction("failed",failure);return false;}
            }
            return true;
        }

        public Transform ResolveHumanBone(HumanBodyBones bone)
        {
            return animator && animator.isHuman ? animator.GetBoneTransform(bone) : null;
        }

        private void SetActionSegment(int index,float localTime)
        {
            var segment=SegmentAt(index);
            if(segment==null||!segment.Clip)throw new InvalidOperationException("clip_missing:"+index);
            var previous=actionClip;
            var next=AnimationClipPlayable.Create(actionGraph,segment.Clip);
            if(!next.IsValid())throw new InvalidOperationException("playable_invalid:"+index);
            next.SetApplyFootIK(false); next.SetApplyPlayableIK(false);
            // v5: velocidade do Playable e tempo inicial do trecho; v1–v4 têm velocidade 1 e trecho inteiro.
            next.SetSpeed(segment.Speed); next.SetTime(segment.ClipTimeAt(localTime));
            actionOutput.SetSourcePlayable(next);
            actionClip=next;
            actionSegmentIndex=index;
            stance?.Reset();
            actionGrounding?.Dispose();
            actionGrounding=craft is { HidesClip: true }?null:StudioPoseGrounding.ForClip(animator,segment.Clip);
            if(previous.IsValid())actionGraph.DestroyPlayable(previous);
        }

        private bool EndAction(string state,string failure)
        {
            actionLifecycle=null;
            try
            {
                if (animator && isActiveAndEnabled) poseBlend?.Capture();
                actionGrounding?.Dispose();
                actionGrounding=null;
                string load = craft?.Motion?.carries;
                pendingLoad = string.IsNullOrEmpty(load) ? null : craft.Motion;
                craft?.End();
                leftReach = rightReach = null;
                spine = null;
                if (actionGraph.IsValid()) actionGraph.Destroy();
                if (animator) animator.applyRootMotion=actionRootMotion;
                SetAnimationOperationActive(false);
                activeStudioAction=null;
                actionIndices=Array.Empty<int>(); actionEvents=Array.Empty<StudioActionEvent>();
                actionSegmentIndex=-1;
                actionEventCursor=0;
                ActionEventSink=null;
                actionCleanupPending=false;
                ActionFailure=failure; ActionState=state;
                return true;
            }
            catch (Exception e) { ActionFailure="action_cleanup_failed: "+e.Message; ActionState="failed"; Debug.LogError(ActionFailure,this); return false; }
        }

        private static string RigSignature(Transform root)
        {
            string hierarchy=string.Join("\n",root.GetComponentsInChildren<Transform>(true).Select(t => {
                var parts=new Stack<string>(); for(var c=t;c && c!=root;c=c.parent) parts.Push(c.name); return string.Join("/",parts);
            }));
            using var sha=SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(hierarchy))).Replace("-","").ToLowerInvariant();
        }

        private void OnEnable()
        {
            animationDriver = GetComponentInParent<NpcAnimationDriver>();
            if(profile==null)profile=NpcAnimationProfile.LoadSharedDefault();
            Rebuild();
        }
        private void OnDisable()
        {
            carry?.End();
            if (ActionState == "running") EndAction("cancelled",null);
            else if (actionCleanupPending) EndAction("failed",ActionFailure);
            byId.Clear();duplicateIds.Clear();
            if(activeTicket!=null)
            {
                activeTicket.Identity.TryCancel(activeTicket.Identity.Operation,activeTicket.Identity.NpcId,
                    activeTicket.Identity.ExecutionId);
                activeTicket=null;
            }
            ClearPoseHold();
            if(animationDriver!=null)animationDriver.SetAnimationOperationActive(false);
        }

        public bool TryBegin(string animationId,ActivityOperation operation,string npcId,string executionId,double now,
            out NpcAnimationTicket ticket,out string reason)
        {
            ticket=null; reason=null;
            if(operation==null||String.IsNullOrWhiteSpace(npcId)||String.IsNullOrWhiteSpace(executionId))
            {reason="animation_operation_missing";return false;}
            if(Double.IsNaN(now)||Double.IsInfinity(now)){reason="animation_time_invalid";return false;}
            if(actionGraph.IsValid() || actionCleanupPending) {reason="animation_operation_in_progress";return false;}
            if(activeTicket!=null&&activeTicket.Identity.State==NpcAnimationOperationState.Running)
            {reason="animation_operation_in_progress";return false;}
            if(animator==null||!animator.isActiveAndEnabled){reason="animator_unavailable";return false;}
            int layer;string statePath;float transition;float timeout;
            if(profile!=null)
            {
                if(!profile.TryGetAction(animationId,out NpcAnimationActionBinding action,out reason))return false;
                if(action.Mode==NpcAnimationActionMode.Continuous){reason="animation_binding_continuous";return false;}
                layer=action.Layer;statePath=action.StateFullPath;transition=action.TransitionSeconds;timeout=action.TimeoutSeconds;
            }
            else
            {
                if(duplicateIds.Contains(animationId??String.Empty)){reason="animation_binding_duplicate";return false;}
                if(!byId.TryGetValue(animationId??String.Empty,out NpcAnimatorBinding binding))
                {reason="animation_binding_missing";return false;}
                layer=binding.Layer;statePath=binding.StateFullPath;transition=binding.TransitionSeconds;timeout=binding.TimeoutSeconds;
            }
            if(layer<0||layer>=animator.layerCount){reason="animator_layer_missing";return false;}
            if(String.IsNullOrWhiteSpace(statePath)){reason="animator_state_missing";return false;}
            if(!IsFinite(timeout)||timeout<=0f||!IsFinite(transition)||transition<0f)
            {reason="animation_binding_invalid";return false;}
            int stateHash=Animator.StringToHash(statePath);
            if(!animator.HasState(layer,stateHash)){reason="animator_state_missing";return false;}
            int cancelStateHash=ResolveCancelStateHash(layer);
            if(poseHoldOwner!=null)
            {
                bool sameExecution=poseHoldNpcId==npcId&&poseHoldExecutionId==executionId;
                if(!sameExecution){reason="animation_pose_hold_active";return false;}
                ClearPoseHold();
            }
            ticket=new NpcAnimationTicket(operation,npcId,executionId,stateHash,cancelStateHash,layer,now,timeout,
                transition,animationId);
            activeTicket=ticket;
            SetAnimationOperationActive(true);
            animator.CrossFadeInFixedTime(stateHash,transition,layer,0f);
            return true;
        }

        public bool TryStartPoseHold(string animationId,ActivityOperation owningOperation,string npcId,string executionId,
            out string reason)
        {
            reason=null;
            if(owningOperation==null||String.IsNullOrWhiteSpace(npcId)||String.IsNullOrWhiteSpace(executionId))
            {reason="animation_operation_missing";return false;}
            if(animator==null||!animator.isActiveAndEnabled){reason="animator_unavailable";return false;}
            if(profile==null||!profile.TryGetAction(animationId,out NpcAnimationActionBinding binding,out reason))
            {if(String.IsNullOrEmpty(reason))reason="animation_binding_missing";return false;}
            if(binding.Mode!=NpcAnimationActionMode.Continuous){reason="animation_binding_not_continuous";return false;}
            if(actionGraph.IsValid() || actionCleanupPending) {reason="animation_operation_in_progress";return false;}
            if(activeTicket!=null&&activeTicket.Identity.State==NpcAnimationOperationState.Running)
            {reason="animation_operation_in_progress";return false;}
            if(poseHoldOwner!=null)
            {
                if(ReferenceEquals(poseHoldOwner,owningOperation)&&poseHoldNpcId==npcId&&
                    poseHoldExecutionId==executionId&&poseHoldAnimationId==animationId)return true;
                reason="animation_pose_hold_active";
                return false;
            }
            if(binding.Layer<0||binding.Layer>=animator.layerCount){reason="animator_layer_missing";return false;}
            if(String.IsNullOrWhiteSpace(binding.StateFullPath)){reason="animator_state_missing";return false;}
            if(!IsFinite(binding.TransitionSeconds)||binding.TransitionSeconds<0f)
            {reason="animation_binding_invalid";return false;}
            int stateHash=Animator.StringToHash(binding.StateFullPath);
            if(!animator.HasState(binding.Layer,stateHash)){reason="animator_state_missing";return false;}

            animator.CrossFadeInFixedTime(stateHash,binding.TransitionSeconds,binding.Layer,0f);
            poseHoldOwner=owningOperation;
            poseHoldNpcId=npcId;
            poseHoldExecutionId=executionId;
            poseHoldAnimationId=animationId;
            SetAnimationOperationActive(true);
            return true;
        }

        public bool TryPoll(NpcAnimationTicket ticket,ActivityOperation operation,string npcId,string executionId,double now,
            out bool completed,out string reason)
        {
            completed=false; reason=null;
            if(ticket==null){reason="animation_operation_missing";return false;}
            if(!Owns(ticket,operation,npcId,executionId)){reason="animation_operation_stale";return false;}
            if(Double.IsNaN(now)||Double.IsInfinity(now)||now<ticket.StartedAt)
            {reason="animation_time_invalid";FailTicket(ticket);return false;}
            if(animator==null||!animator.isActiveAndEnabled)
            {reason="animator_unavailable";FailTicket(ticket);return false;}
            if(now-ticket.StartedAt>ticket.TimeoutSeconds){reason="animation_timeout";FailTicket(ticket);return false;}
            if(ticket.Layer<0||ticket.Layer>=animator.layerCount)
            {reason="animator_layer_missing";FailTicket(ticket);return false;}
            if(animator.IsInTransition(ticket.Layer))return true;
            AnimatorStateInfo state=animator.GetCurrentAnimatorStateInfo(ticket.Layer);
            if(state.fullPathHash!=ticket.StateHash)return true;
            if(state.loop){reason="animation_state_loops";FailTicket(ticket);return false;}
            completed=state.normalizedTime>=1f;
            if(completed)
            {
                // The seated loop owns the layer until stand_up completes. Return to the shared
                // locomotion blend tree before the Activity Core releases the Smart Object claim.
                if(String.Equals(ticket.AnimationId,"stand_up",StringComparison.Ordinal)&&
                    ticket.CancelStateHash!=0&&animator.HasState(ticket.Layer,ticket.CancelStateHash))
                    animator.CrossFadeInFixedTime(ticket.CancelStateHash,ticket.TransitionSeconds,ticket.Layer,0f);
                if(!ticket.Identity.TrySucceed(operation,npcId,executionId))
                {completed=false;reason="animation_operation_stale";return false;}
                if(ReferenceEquals(activeTicket,ticket))activeTicket=null;
                SetAnimationOperationActive(poseHoldOwner!=null);
            }
            return true;
        }

        public bool TryCancel(NpcAnimationTicket ticket,ActivityOperation operation,string npcId,string executionId,
            double now,bool preservePose)
        {
            if(ticket==null)return operation==null;
            if(!ticket.Identity.MatchesOwner(operation,npcId,executionId))return false;
            if(ticket.Identity.State!=NpcAnimationOperationState.Running)return true;
            if(!ReferenceEquals(activeTicket,ticket))return false;
            if(animator==null||!animator.isActiveAndEnabled||ticket.Layer<0||ticket.Layer>=animator.layerCount)
                return MarkCancelled(ticket);
            if(preservePose)
            {
                // Keep the operation's layer locked through cleanup. The Activity Core will
                // start stand_up for this execution before it releases the occupied resource.
                poseHoldOwner=operation;
                poseHoldNpcId=npcId;
                poseHoldExecutionId=executionId;
                poseHoldAnimationId=ticket.AnimationId;
                return MarkCancelled(ticket);
            }

            int cancelHash=ticket.CancelStateHash;
            if(cancelHash==0||!animator.HasState(ticket.Layer,cancelHash))return false;
            // The operation owns this layer until cancellation; also replace a transition that has not entered yet.
            animator.CrossFadeInFixedTime(cancelHash,ticket.TransitionSeconds,ticket.Layer,0f);
            return MarkCancelled(ticket);
        }

        private bool MarkCancelled(NpcAnimationTicket ticket)
        {
            bool cancelled=ticket.Identity.TryCancel(ticket.Identity.Operation,ticket.Identity.NpcId,
                ticket.Identity.ExecutionId);
            if(cancelled&&ReferenceEquals(activeTicket,ticket))activeTicket=null;
            if(cancelled)SetAnimationOperationActive(poseHoldOwner!=null);
            return cancelled;
        }

        private void ClearPoseHold()
        {
            poseHoldOwner=null;
            poseHoldNpcId=null;
            poseHoldExecutionId=null;
            poseHoldAnimationId=null;
            if(activeTicket==null)SetAnimationOperationActive(false);
        }

        private void FailTicket(NpcAnimationTicket ticket)
        {
            if(animator!=null&&animator.isActiveAndEnabled&&ticket.Layer>=0&&ticket.Layer<animator.layerCount&&
                ticket.CancelStateHash!=0&&animator.HasState(ticket.Layer,ticket.CancelStateHash))
            {
                animator.CrossFadeInFixedTime(ticket.CancelStateHash,ticket.TransitionSeconds,ticket.Layer,0f);
            }
            ticket.Identity.TryFail(ticket.Identity.Operation,ticket.Identity.NpcId,ticket.Identity.ExecutionId);
            if(ReferenceEquals(activeTicket,ticket))activeTicket=null;
            SetAnimationOperationActive(poseHoldOwner!=null);
        }

        private void SetAnimationOperationActive(bool active)
        {
            if(animationDriver==null&&animator!=null)animationDriver=animator.GetComponentInParent<NpcAnimationDriver>();
            if(animationDriver!=null)animationDriver.SetAnimationOperationActive(active);
        }

        private bool Owns(NpcAnimationTicket ticket,ActivityOperation operation,string npcId,string executionId)
        {return ReferenceEquals(ticket,activeTicket)&&ticket.Identity.IsCurrent(operation,npcId,executionId);}

        private int ResolveCancelStateHash(int layer)
        {
            if(profile!=null&&!String.IsNullOrWhiteSpace(profile.CancelStateFullPath))
            {
                int configured=Animator.StringToHash(profile.CancelStateFullPath);
                if(animator.HasState(layer,configured))return configured;
            }
            if(animator.IsInTransition(layer))
            {
                AnimatorStateInfo next=animator.GetNextAnimatorStateInfo(layer);
                if(next.fullPathHash!=0&&animator.HasState(layer,next.fullPathHash))return next.fullPathHash;
            }
            AnimatorStateInfo current=animator.GetCurrentAnimatorStateInfo(layer);
            return current.fullPathHash!=0&&animator.HasState(layer,current.fullPathHash)?current.fullPathHash:0;
        }

        private static bool IsFinite(float value)=>!Single.IsNaN(value)&&!Single.IsInfinity(value);

        private void Rebuild()
        {
            byId.Clear();duplicateIds.Clear();
            if(bindings==null)return;
            foreach(NpcAnimatorBinding binding in bindings)
            {
                if(binding==null||String.IsNullOrWhiteSpace(binding.RecipeAnimationId)||String.IsNullOrWhiteSpace(binding.StateFullPath))
                { Debug.LogError("Animator binding has a missing animation ID or state path.",this); continue; }
                if(byId.ContainsKey(binding.RecipeAnimationId)||duplicateIds.Contains(binding.RecipeAnimationId))
                { byId.Remove(binding.RecipeAnimationId); duplicateIds.Add(binding.RecipeAnimationId); Debug.LogError("Duplicate Animator binding '"+binding.RecipeAnimationId+"'.",this); continue; }
                byId.Add(binding.RecipeAnimationId,binding);
            }
        }
    }
}
