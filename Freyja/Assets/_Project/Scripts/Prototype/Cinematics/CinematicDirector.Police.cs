using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Freyja.Prototype.Cinematics
{
    public sealed partial class CinematicDirector
    {
        internal const string PierLead = "PatrulhaNoCais";
        private PoliceLanding dock;
        private PolicePatrol patrol;
        private PoliceCast officers;
        private GameObject patrolRoot;
        private float patrolStep;
        private bool leavingPier;
        private readonly List<QuietZone> quiet = new List<QuietZone>();

        internal bool Pursued => patrol != null && patrol.Chasing && !Staged;

        /// <summary>A dupla está em terra e a menos desta distância do lugar.</summary>
        internal bool PatrolWithin(Vector3 place, float distance) => patrol != null && patrol.Distance(place) <= distance;

        internal void StartPatrol(bool atPier)
        {
            StopPatrol();
            var dialogue = panels.Dialogue;
            patrolRoot = new GameObject("Patrulha do continente");
            patrolRoot.transform.position = PoliceDock.Lead;
            PoliceDock.StackCrates(patrolRoot.transform);
            MooredLaunch.Tie(patrolRoot.transform, opening);
            officers = new PoliceCast(patrolRoot.transform, dialogue.OfficerTemplate, dialogue.HarbourMaster);
            patrol = new PolicePatrol(officers.First, officers.Second, panels.Player, Recover)
            {
                Choose = ChooseRound,
                Guarded = Guarded,
                Reply = dialogue.ReplyToPolice
            };
            patrol.SetHouseAccess(name => !dialogue.HouseClosed(name));
            patrol.SetWitnesses(KnownFaces.Notes.Keys.Where(name => name is not ("Lara" or "Breno"))
                .Select(name => (name, dialogue.ResidentModel(name)?.transform)).Where(person => person.Item2 != null).ToArray());
            if (!atPier) return;
            leavingPier = true;
            Recover(PoliceDock.Cover);
            StartCoroutine(ShowEscapeRoute(patrol));
        }

        /// <summary>A ronda recomeça pela hora, longe de quem acabou de voltar à partida (spec 245).</summary>
        internal void ResumePatrol()
        {
            if (AtNight || !Campaign.Police.Present || Campaign.Day > Prototype.Campaign.LastDay) return;
            StartPatrol(false);
            patrol.StartAwayFrom(panels.Player.position);
            leavingPier = panels.Dialogue.HasLead(PierLead);
        }

        private PoliceRounds.Round ChooseRound()
        {
            GatherQuiet();
            // O sino tocado há pouco leva a dupla à igreja (spec 256).
            bool bell = Missions != null && Missions.Get<Prototype.Missions.ChurchBell>() is { Calling: true };
            return PoliceRounds.Choose(bell ? PoliceRounds.Round.Church : PoliceRounds.Planned(Campaign.Day, clock.Hour, Campaign.Police.Called), quiet);
        }

        private void GatherQuiet()
        {
            quiet.Clear();
            if (Missions != null) Missions.GatherQuiet(quiet);
        }

        private bool Guarded(Vector3 feet)
        {
            GatherQuiet();
            foreach (QuietZone zone in quiet)
                if (zone.Hides && zone.Contains(feet)) return true;
            return false;
        }

        private System.Collections.IEnumerator ShowEscapeRoute(PolicePatrol current)
        {
            // Deixa aparecer primeiro a confirmação do registro no caderno.
            yield return new WaitForSeconds(.85f);
            if (current == patrol && leavingPier && !Pursued)
                panels.Dialogue.Announce(panels.Dialogue.HasEntry(Prototype.Missions.StepMission.Shortcut)
                    ? "Espere a dupla passar ou suba pela praia, por trás da padaria, como Ivo ensinou."
                    : "Espere a dupla passar ou vá pelos fundos até a escola.");
        }

        private void Recover(Vector3 feet)
        {
            panels.Player.GetComponent<CaisPlayerController>().ResetTo(feet, Quaternion.Euler(0, 70, 0));
            Party.RegroupAfterCapture();
            session.CameraRig.Tick(1f);
        }

        private void TickPatrol()
        {
            if (patrol == null) return;
            // Um desafio cronometrado também segura as cenas, mas a dupla continua a se afastar dele.
            bool challenge = (Crabs != null && Crabs.Running && !Crabs.Paused) || Missions != null && Missions.Running && !Missions.Paused;
            patrolStep = (Free || challenge) && !Staged ? Time.deltaTime : 0;
            patrol.Tick(patrolStep);
            if (leavingPier && panels.Player.position.z > -34f)
            {
                leavingPier = false;
                panels.Dialogue.CloseLead(PierLead);
            }
        }

        private void LateUpdate()
        {
            if (patrol == null) return;
            patrol.LateTick(IsPlaying ? 0 : patrolStep);
            officers.Wear();
        }

        // Nas cenas da vila, a dupla da ronda sai do quadro. Quem tem papel nelas aparece pela cópia.
        private IEnumerable<Transform> PatrolBodies() => officers == null ? Enumerable.Empty<Transform>() : officers.Bodies();

        internal void StopPatrol()
        {
            if (patrol == null) return;
            leavingPier = false;
            patrol.Dispose();
            officers.Dispose();
            patrol = null;
            officers = null;
            if (!patrolRoot) return;
            patrolRoot.SetActive(false);
            Destroy(patrolRoot);
        }
    }
}
