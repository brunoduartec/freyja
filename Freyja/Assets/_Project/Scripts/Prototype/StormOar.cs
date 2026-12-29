using Freyja.Audio;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// O remo que o mar leva (248). Sem motor, Nilo rema por bombordo. A onda prende a pá quando Lara grita, uma mão
    /// escapa, depois a outra, e o remo cai e fica para trás. Mover em Update: as mãos o seguem em LateUpdate.
    /// </summary>
    internal sealed class StormOar
    {
        // Segundos de tempestade. A fala de Lara entra em 3,65.
        private const float Snag = 3.3f, LeftSlip = 4.42f, Lost = 4.82f;
        private const float Stroke = 1.22f;
        // Onde o cabo cruza a borda, no eixo do bote.
        private static readonly Vector3 Gunwale = new Vector3(-.665f, .64f, -.1f);

        private readonly Transform oar, boat;
        private readonly SeaSpray spray;
        private float nextWave = .5f;
        private readonly BoatPassenger rower, caller, lookout;
        private Vector3 speed, spin;
        private float beat;
        private bool afloat;

        /// <summary>0 a 1: quanto a câmera deve procurar o remo.</summary>
        internal float Pull { get; private set; }
        internal Vector3 Place => oar.position;

        internal StormOar(Transform vessel, BoatPassenger nilo, BoatPassenger lara, BoatPassenger breno)
        {
            boat = vessel;
            rower = nilo;
            caller = lara;
            lookout = breno;
            oar = Object.Instantiate(Resources.Load<GameObject>("Hotel248/Remo"), vessel.parent).transform;
            oar.name = "Remo de Nilo";
            foreach (Transform part in oar.GetComponentsInChildren<Transform>()) part.gameObject.layer = vessel.gameObject.layer;
            rower.Oar = oar;
            spray = SeaSpray.Make(vessel.parent);
        }

        private static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);

        /// <param name="water">Altura média do mar.</param>
        internal void Tick(float t, float dt, float water)
        {
            float snag = Ease((t - Snag) / .42f), drag = Ease((t - Snag - .3f) / (LeftSlip - Snag));
            Bow(t, water);
            if (t < Lost) Row(t, snag, drag);
            else Fall(dt, water);

            rower.LeftHold = 1f - Ease((t - LeftSlip) / .13f);
            rower.RightHold = t < Lost ? 1f : 0f;
            // Ele se dobra sobre a borda atrás do remo.
            float chase = Ease((t - LeftSlip - .06f) / .42f);
            rower.Reaching = chase;
            rower.Grab = Above(.70f);
            rower.Shift = Vector3.left * (.19f * chase);
            float tug = Mathf.Sin(t * 23f) * snag * (1f - chase);
            rower.Sway = new Vector2(Mathf.Lerp(7f * Mathf.Cos(beat), 6f, snag) + 9f * chase, 13f * drag + 13f * chase + tug * 1.6f);

            foreach (BoatPassenger one in new[] { rower, caller, lookout }) one.Gaze = oar.position;
            rower.Attention = .5f + .5f * snag;
            caller.Attention = Ease((t - Snag + .1f) / .3f);
            lookout.Attention = Ease((t - 4.05f) / .4f);
            // Lara aponta do banco da popa e só depois volta a se segurar.
            caller.Grab = Above(1.12f);
            caller.Reaching = Ease((t - Snag - .15f) / .3f) * (1f - .25f * Ease((t - 5.9f) / .5f));
            Pull = Ease((t - LeftSlip + .1f) / .9f);
        }

        private void Row(float t, float snag, float drag)
        {
            float before = Mathf.Sin(beat);
            beat = t * (2f * Mathf.PI / Stroke);
            // Pá na água na remada, no ar na volta.
            float sweep = 15f * Mathf.Cos(beat), dip = 21f + 5f * Mathf.Sin(beat);
            if (snag <= 0f && before < .55f && Mathf.Sin(beat) >= .55f)
            {
                FreyjaAudio.Play("Remada", AudioBus.Effects, .5f);
                spray.Splash(Blade, .55f, 9);
            }
            // A onda ergue a pá e a leva para trás. O cabo corre para fora entre as mãos.
            float shake = Mathf.Sin(t * 27f) * 2.4f * snag;
            sweep = Mathf.Lerp(sweep, -19f, snag) + shake;
            dip = Mathf.Lerp(dip, 9f, snag) - 12f * drag + shake * .6f;
            float slide = Mathf.Lerp(.1f, -.24f, drag);
            Vector3 way = Quaternion.Euler(0f, sweep, 0f) * Quaternion.Euler(0f, 0f, dip) * Vector3.left;
            Quaternion turn = Quaternion.LookRotation(way, Quaternion.Euler(0f, sweep, 0f) * Vector3.forward);
            Vector3 from = oar.position;
            // Presa na água, a pá arrasta o apoio pela borda, para trás.
            oar.SetPositionAndRotation(boat.TransformPoint(Gunwale + Vector3.back * (.13f * snag)) - boat.rotation * turn * Vector3.forward * slide,
                boat.rotation * turn);
            // Mãos paradas no ar e cabo correndo: cada uma escorrega em direção ao punho.
            rower.RightGrasp = Mathf.Lerp(-.72f, -.78f, drag);
            rower.LeftGrasp = Mathf.Lerp(-.41f, -.5f, drag);
            if (t < Lost - .02f) return;
            float dt = Mathf.Max(Time.deltaTime, .001f);
            speed = Vector3.ClampMagnitude((oar.position - from) / dt, 1.2f) + boat.rotation * new Vector3(-1.7f, 1.35f, -.35f);
            spin = boat.rotation * new Vector3(24f, -46f, -72f);
        }

        // O braço passa por cima da borda, não através dela.
        private Vector3 Above(float height)
        {
            Vector3 local = boat.InverseTransformPoint(oar.position);
            return boat.TransformPoint(Mathf.Min(local.x, -.9f), height, local.z);
        }

        // De tempos em tempos a proa entra na onda.
        private void Bow(float t, float water)
        {
            if (t < nextWave) return;
            nextWave = t + Random.Range(.55f, .95f);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 3; i++)
                {
                    Vector3 at = boat.TransformPoint(side * (.3f + .19f * i), .2f + water, 1.62f - .4f * i);
                    spray.Splash(at, Random.Range(.6f, 1f), 9, false);
                }
        }

        private Vector3 Blade => oar.TransformPoint(0f, 0f, 1.42f);

        private void Fall(float dt, float water)
        {
            if (!afloat)
            {
                speed += Vector3.down * (9.2f * dt);
                oar.position += speed * dt;
                oar.rotation = Quaternion.AngleAxis(spin.magnitude * dt, spin.normalized) * oar.rotation;
                float level = boat.position.y + water;
                if (Middle.y > level + .02f) return;
                afloat = true;
                FreyjaAudio.Play("Remada", AudioBus.Effects, 1f);
                for (int i = 0; i < 4; i++) spray.Splash(oar.TransformPoint(0f, 0f, -.6f + i * .65f), i == 3 ? 1.2f : .75f, 14);
                speed = new Vector3(speed.x, 0f, speed.z) * .45f;
                return;
            }
            // Boia deitado e fica para trás com a corrente.
            speed = Vector3.Lerp(speed, boat.rotation * new Vector3(-.5f, 0f, -.95f), dt * 1.6f);
            float top = boat.position.y + water + .06f + .05f * Mathf.Sin(Time.time * 4.1f);
            Vector3 lift = speed * dt;
            lift.y = (top - Middle.y) * Mathf.Min(1f, dt * 7f);
            oar.position += lift;
            Vector3 along = Vector3.ProjectOnPlane(oar.forward, Vector3.up).normalized + Vector3.up * (.09f * Mathf.Sin(Time.time * 3.3f));
            oar.rotation = Quaternion.Slerp(oar.rotation, Quaternion.LookRotation(along) * Quaternion.Euler(0f, 0f, 12f * Mathf.Sin(Time.time * 2.7f)), dt * 5f);
        }

        private Vector3 Middle => oar.TransformPoint(0f, 0f, .33f);

        internal void Clear()
        {
            foreach (BoatPassenger one in new[] { rower, caller, lookout })
            {
                one.Oar = null;
                one.Reaching = one.Attention = one.LeftHold = one.RightHold = 0f;
                one.Sway = Vector2.zero;
                one.Shift = Vector3.zero;
            }
            Object.Destroy(oar.gameObject);
            Object.Destroy(spray.gameObject);
        }
    }
}
