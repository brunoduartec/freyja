using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
using Freyja.Prototype.Cinematics;
using UnityEngine;
using UnityEngine.AI;

namespace Freyja.Prototype
{
    /// <summary>
    /// Guia da M01 (spec 233): repete o objetivo, anota os lugares visitados e leva Lara na frente até o largo.
    /// Criado pelo <see cref="CinematicDirector"/>, vive na cena: reiniciar zera tudo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FirstMissionGuide : MonoBehaviour
    {
        private const float CheckSeconds = .25f;
        private const float RemindSeconds = 40f;
        // Lara espera a partir de uma distância e só retoma mais perto, para não parar e andar a cada passo.
        private const float WaitDistance = 10f, RejoinDistance = 6f;
        // Quem não vem não a prende para sempre.
        private const float PatienceSeconds = 45f;
        private const float GuideSpeed = 2.4f;
        private const string GuideFlag = "m01_lara_guia";
        // Enquanto o recado não chega, Mauro espera na horta de casa em vez de ir para a roça (spec 245).
        private const string GardenFlag = "m01_mauro_horta";
        // A partir desta hora a própria rotina já a leva ao largo.
        private const float RoutineLeavesAt = 9f, RoutineEndsAt = 19f;
        // Ponto vida_vizinha, no largo, para onde a rotina e o sinal a levam.
        private static readonly Vector3 Square = new Vector3(400f, 7.04f, -3.06f);
        private const float ArrivalDistance = 3f;

        private CinematicDirector scenes;
        private IslandInterfacePanels panels;
        private CoastalDayNight clock;
        private NpcWorldRuntimeDriver residents;
        private FirstMission.Step step;
        private float nextCheck, lastCheck, sinceReminder, waited;
        private bool guided, holding;
        private NpcActivityController lara;
        private NavMeshAgent laraAgent;
        private float laraSpeed;

        internal void Init(CinematicDirector director, IslandInterfacePanels owner, CoastalDayNight time)
        {
            scenes = director;
            panels = owner;
            clock = time;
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
            if (current >= FirstMission.Step.Harbour) scenes.MarkPlayed(FirstMission.WalkDone);
            if (!dialogue.FirstMissionStarted) return;
            if (current != step)
            {
                step = current;
                dialogue.NamePlace(FirstMission.Place(step));
                Remind();
            }
            // O sinal cai à meia-noite. Se o recado demorar, sobe de novo no dia seguinte.
            if (step <= FirstMission.Step.Mauro)
            {
                if (residents == null) residents = FindFirstObjectByType<NpcWorldRuntimeDriver>();
                if (residents != null) residents.RaiseForToday(GardenFlag);
            }

            if (dialogue.ReadyForCinematic)
            {
                // O tempo de conversa, leitura, cena e menu não conta como estar perdido.
                sinceReminder += elapsed;
                if (dialogue.VisitPlace(panels.Player.position) || sinceReminder >= RemindSeconds) Remind();
                if (!guided && step == FirstMission.Step.Luana) StartGuiding();
                if (lara != null) Guide(elapsed);
            }
        }

        private void Remind()
        {
            sinceReminder = 0f;
            panels.RemindObjective();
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
            panels.Dialogue.Announce("Lara: “Vem, o largo é lá em cima.”");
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
            if (lara != null) StopGuiding();
        }
    }
}
