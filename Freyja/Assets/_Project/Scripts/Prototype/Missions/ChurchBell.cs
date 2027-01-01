using System.Collections;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>A corda da torre da igreja: puxar toca o sino, que balança lá em cima.</summary>
    public sealed class ChurchBell : CampaignMission
    {
        private const int Strokes = 3;
        private const float StrokeSeconds = 1.7f, Pull = .42f, Swing = 30f, CallHours = 1f;

        private Transform rope, bell;
        private bool ringing, joked;
        private float calledUntil;

        /// <summary>No segundo dia, o sino faz a dupla largar a escola e subir à igreja por uma hora (spec 256).</summary>
        internal bool Calling => Campaign.Day == 2 && Clock.Hour < calledUntil;

        internal override void Restore(SavedPage page) => calledUntil = 0f;

        protected override void Prepare()
        {
            rope = Board.Locate("corda_sino_01");
            bell = Board.Locate("sino_01");
            if (rope == null || bell == null) return;
            Spot(rope.position + Vector3.up, 1.75f, () => ringing ? null : "Puxar a corda do sino", () => StartCoroutine(Ring()), reaching: true)
                .Thing = () => rope;
        }

        private IEnumerator Ring()
        {
            ringing = true;
            if (Campaign.Day == 2) calledUntil = Clock.Hour + CallHours;
            Vector3 rest = rope.localPosition;
            var swing = new TouchMotion.Rest(bell);
            Vector3 hook = TouchMotion.Top(bell);
            MissionBoard.Sound("Item_Pano", .5f);
            for (int i = 0; i < Strokes; i++)
            {
                bool struck = false;
                for (float t = 0f; t < 1f; t += Time.deltaTime / StrokeSeconds)
                {
                    rope.localPosition = rest + Vector3.down * (Pull * Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 2f)));
                    float fade = i == Strokes - 1 ? 1f - t : 1f;
                    swing.Turn(hook, bell.forward, Swing * fade * Mathf.Sin(t * Mathf.PI * 2f));
                    if (!struck && t > .2f)
                    {
                        struck = true;
                        MissionBoard.Sound("Sino_Perto", .85f, 0f);
                    }
                    yield return null;
                }
            }
            rope.localPosition = rest;
            swing.Back();
            float hour = Clock.Hour;
            Dialogue.Announce(Calling && Campaign.Police.Present ? "O sino corre a ilha. A dupla do continente sobe para ver quem tocou."
                : hour < 5.5f || hour >= 20f ? "O sino corre a ilha escura. Com isso, ninguém dorme." : "O sino corre a ilha inteira e volta do mar.");
            if (!joked && Scenes.Party != null && Scenes.Party.CanTalk(CompanionHints.Breno, Player.position, 12f))
            {
                joked = true;
                Scenes.Voice.Say(CompanionHints.Breno, "Pronto. Agora até os peixes sabem que a gente chegou.");
            }
            ringing = false;
        }
    }
}
