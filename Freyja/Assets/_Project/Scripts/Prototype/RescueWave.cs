using UnityEngine;

namespace Freyja.Prototype
{
    // A folga permite recolher. É preciso largar o comando antes do repuxo.
    public sealed class RescueWave
    {
        public const float Period = 4.2f;
        public const float Warning = 2.15f;
        public const float Surge = 2.95f;
        private const float GripTime = .85f;
        private float grip;
        public float Phase { get; private set; }
        public int Pulls { get; private set; }
        public bool Slipped { get; private set; }
        public enum Cue { Pull, Release, Wait, Secured, Slip }
        public Cue Signal { get; private set; }
        public bool Done => Pulls == 2;
        public bool Bracing => Phase >= Warning || grip >= GripTime;
        public float Effort => Mathf.Clamp01(grip / GripTime);
        public float Distance => Done ? 0f : 1f - .5f * Pulls - Effort * .34f;

        public void Advance(float seconds, bool held)
        {
            while (seconds > 0 && !Done)
            {
                float next = Mathf.Min(Period, Phase + seconds);
                seconds -= next - Phase;
                if (held && Phase < Warning)
                    grip += Mathf.Min(next, Warning) - Phase;
                if (Phase < Surge && next >= Surge)
                {
                    Slipped = held;
                    Signal = held ? Cue.Slip : grip >= GripTime ? Cue.Secured : Cue.Wait;
                    if (held) Pulls = Mathf.Max(0, Pulls - 1);
                    else if (grip >= GripTime) Pulls++;
                    grip = 0;
                }
                Phase = next;
                if (Phase < Period) break;
                Phase = 0;
                Slipped = false;
            }
            if (Phase < Surge)
                Signal = !Bracing ? Cue.Pull : held ? Cue.Release : Cue.Wait;
        }
    }
}
