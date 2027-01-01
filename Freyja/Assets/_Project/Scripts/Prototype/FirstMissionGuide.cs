using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
using Freyja.Prototype.Cinematics;
using UnityEngine;
using UnityEngine.AI;

namespace Freyja.Prototype
{
    /// <summary>
    /// Guia da M01 (spec 233): mostra o objetivo quando ele muda, anota os lugares visitados e leva Lara na frente até o largo.
    /// Criado pelo <see cref="CinematicDirector"/>, vive na cena: reiniciar zera tudo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FirstMissionGuide : MonoBehaviour
    {
        private const float CheckSeconds = .25f;
        // Lara espera a partir de uma distância e só retoma mais perto, para não parar e andar a cada passo.
        private const float WaitDistance = 10f, RejoinDistance = 6f;
        // Quem não vem não a prende para sempre.
        private const float PatienceSeconds = 45f;
        private const float GuideSpeed = 2.4f;
        private const string GuideFlag = "m01_lara_guia";
        // A partir desta hora a própria rotina já a leva ao largo.
        private const float RoutineLeavesAt = 9f, RoutineEndsAt = 19f;
        // Ponto vida_vizinha, no largo, para onde a rotina e o sinal a levam.
        internal static readonly Vector3 Square = new Vector3(400f, 7.04f, -3.06f);
        private const float ArrivalDistance = 3f;

        private CinematicDirector scenes;
        private IslandInterfacePanels panels;
        private CoastalDayNight clock;
        private FirstMission.Step step;
        private float nextCheck, lastCheck, waited;
        private bool guided, holding;
        private NpcActivityController lara;
        private NavMeshAgent laraAgent;
        private float laraSpeed;

        /// <summary>Lara já levou Nilo ao largo. No meio do caminho ainda não conta: quem continua daí recomeça a subida.</summary>
        internal bool Guided
        {
            get => guided && lara == null;
            set => guided = value;
        }

        internal void Init(CinematicDirector director, IslandInterfacePanels owner, CoastalDayNight time)
        {
            scenes = director;
            panels = owner;
            clock = time;
        }

        private NpcActivityController nuno;
        private IslandWaypointWalker atPier;

        internal void WaitAtPier()
        {
            var model = panels.Dialogue.NunoModel;
            if (model == null || panels.NoticeAnchor == null) return;
            var routine = model.GetComponentInParent<NpcActivityController>();
            if (routine == null || !routine.IsReady || routine.Suspended ||
                !routine.TryGetComponent(out IslandWaypointWalker walker) || walker.Following) return;
            Vector3 spot = panels.NoticeAnchor.position + new Vector3(1.65f, -.78f, -.9f);
            if (!NavMesh.SamplePosition(spot, out NavMeshHit ground, .85f, NavMesh.AllAreas)) return;
            nuno = routine;
            atPier = walker;
            nuno.Suspend("desembarque");
            atPier.BeginFollowing(55);
            if (!atPier.PlaceAt(ground.position, Quaternion.Euler(0, -118, 0))) ResumeNuno();
        }

        /// <summary>Nuno deixa o píer e volta à rotina. Na chuva, ele também corre (spec 245).</summary>
        internal void LeavePier() => ResumeNuno();

        private void ResumeNuno()
        {
            if (atPier != null) atPier.EndFollowing();
            if (nuno != null) nuno.EndSuspension();
            nuno = null;
            atPier = null;
        }

        private void Update()
        {
            if (panels == null || panels.Dialogue == null || panels.Player == null || clock == null ||
                Time.unscaledTime < nextCheck) return;
            float elapsed = Mathf.Min(Time.unscaledTime - lastCheck, 2f * CheckSeconds);
            lastCheck = Time.unscaledTime;
            nextCheck = Time.unscaledTime + CheckSeconds;

            IslandDialogue dialogue = panels.Dialogue;
            FirstMission.Step current = dialogue.MissionStep;
            if (nuno != null && (current >= FirstMission.Step.Luana || clock.Hour >= RoutineLeavesAt ||
                Flat(panels.Player.position - nuno.transform.position) > 18f)) ResumeNuno();
            if (current >= FirstMission.Step.Harbour) scenes.MarkPlayed(FirstMission.WalkDone);
            if (!dialogue.FirstMissionStarted) return;
            if (current != step)
            {
                step = current;
                dialogue.NamePlace(FirstMission.Place(step, clock.Hour));
                panels.RemindObjective();
            }

            if (dialogue.ReadyForCinematic)
            {
                // Quem demora ouve uma dica de Lara ou Breno (CompanionVoice).
                if (dialogue.VisitPlace(panels.Player.position)) panels.RemindObjective();
                if (!guided && step == FirstMission.Step.Luana) StartGuiding();
                if (lara != null) Guide(elapsed);
            }
        }

        private void StartGuiding()
        {
            guided = true;
            if (clock.Hour < CoastalDayNight.DayStart || clock.Hour >= RoutineEndsAt) return;
            Animator model = panels.Dialogue.ResidentModel("Lara");
            lara = model != null ? model.GetComponentInParent<NpcActivityController>() : null;
            if (lara == null || !lara.isActiveAndEnabled || Arrived)
            {
                lara = null;
                return;
            }
            scenes.Party.Lend("Lara");
            if (clock.Hour < RoutineLeavesAt)
            {
                var routines = FindFirstObjectByType<NpcWorldRuntimeDriver>();
                if (routines != null) routines.RaiseForToday(GuideFlag);
            }
            if (lara.TryGetComponent(out laraAgent))
            {
                laraSpeed = laraAgent.speed;
                laraAgent.speed = GuideSpeed;
            }
            scenes.Voice.Say("Lara", "Vem, o largo é lá em cima. O Breno já tá reclamando.");
        }

        private bool Arrived => Flat(lara.transform.position - Square) <= ArrivalDistance;

        private void Guide(float elapsed)
        {
            if (!lara.isActiveAndEnabled || Arrived || step != FirstMission.Step.Luana ||
                waited >= PatienceSeconds || clock.Hour >= RoutineEndsAt)
            {
                StopGuiding();
                return;
            }
            Vector3 player = panels.Player.position;
            bool behind = Flat(player - Square) > Flat(lara.transform.position - Square);
            float gap = Flat(player - lara.transform.position);
            if (behind && gap > (holding ? RejoinDistance : WaitDistance))
            {
                // Uma conversa com ela retoma a rotina no fim; por isso a pausa se repete enquanto ele não chega.
                holding = true;
                waited += elapsed;
                lara.CancelExternal("guide");
            }
            else if (holding) Release();
        }

        private void Release()
        {
            holding = false;
            waited = 0f;
            if (lara.isActiveAndEnabled && lara.CurrentIntent != null) lara.Resume(lara.CurrentIntent);
        }

        private void StopGuiding()
        {
            if (holding) Release();
            if (laraAgent != null) laraAgent.speed = laraSpeed;
            laraAgent = null;
            lara = null;
            // Daqui em diante ela volta a andar com Nilo (spec 244).
            if (scenes != null && scenes.Party != null) scenes.Party.Recall("Lara");
        }

        private static float Flat(Vector3 offset) => new Vector2(offset.x, offset.z).magnitude;

        private void OnDisable()
        {
            ResumeNuno();
            if (lara != null) StopGuiding();
        }
    }
}
