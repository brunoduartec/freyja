using UnityEngine;

namespace Freyja.Prototype.Cinematics
{
    public sealed partial class CinematicDirector
    {
        private PoliceLanding dock;
        private PolicePatrol patrol;
        private PoliceCast officers;
        private GameObject patrolRoot;
        private float patrolStep;
        private bool leavingPier;

        internal bool Pursued => patrol != null && patrol.Chasing && !Staged;

        internal void StartPatrol(bool atPier)
        {
            StopPatrol();
            var dialogue = panels.Dialogue;
            patrolRoot = new GameObject("Patrulha do continente");
            patrolRoot.transform.position = PoliceDock.Lead;
            PoliceDock.StackCrates(patrolRoot.transform);
            officers = new PoliceCast(patrolRoot.transform, dialogue.OfficerTemplate, dialogue.HarbourMaster);
            patrol = new PolicePatrol(officers.First, officers.Second, panels.Player, Recover);
            patrol.SetHouseAccess(name => !dialogue.HouseClosed(name));
            patrol.SetWitnesses(dialogue.NunoModel?.transform, dialogue.HarbourMaster?.transform,
                dialogue.ResidentModel("Amélia Faria")?.transform);
            if (!atPier) return;
            leavingPier = true;
            Recover(PoliceDock.Cover);
            StartCoroutine(ShowEscapeRoute(patrol));
        }

        private System.Collections.IEnumerator ShowEscapeRoute(PolicePatrol current)
        {
            // Deixa aparecer primeiro a confirmação do registro no caderno.
            yield return new WaitForSeconds(.85f);
            if (current == patrol && leavingPier && !Pursued)
                panels.Dialogue.Announce("Espere a dupla passar ou vá pelos fundos até a escola.");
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
            patrolStep = Free && !Staged ? Time.deltaTime : 0;
            patrol.Tick(patrolStep);
            if (leavingPier && panels.Player.position.z > -34f)
            {
                leavingPier = false;
                panels.Dialogue.CloseLead("PatrulhaNoCais");
            }
        }

        private void LateUpdate()
        {
            if (patrol == null) return;
            patrol.LateTick(IsPlaying ? 0 : patrolStep);
            officers.Wear();
        }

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
