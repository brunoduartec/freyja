using System.Collections;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>Como uma peça responde ao toque: balança, pula, gira. Sempre volta ao lugar exato.</summary>
    internal static class TouchMotion
    {
        internal enum Kind { None, Sway, Rock, Hop, Spin }

        /// <summary>A pose de repouso de uma peça, para mexer sem acumular erro.</summary>
        internal readonly struct Rest
        {
            private readonly Transform thing;
            private readonly Vector3 place;
            private readonly Quaternion turn;

            internal Rest(Transform thing)
            {
                this.thing = thing;
                place = thing.position;
                turn = thing.rotation;
            }

            /// <summary>Gira em torno de um ponto do mundo, a partir do repouso.</summary>
            internal void Turn(Vector3 pivot, Vector3 axis, float degrees)
            {
                Quaternion by = Quaternion.AngleAxis(degrees, axis);
                thing.SetPositionAndRotation(pivot + by * (place - pivot), by * turn);
            }

            internal void Lift(float height) => thing.SetPositionAndRotation(place + Vector3.up * height, turn);
            internal void Back() => thing.SetPositionAndRotation(place, turn);
        }

        /// <summary>Peça juntada às vizinhas pelo Unity: mexer no transform não muda o desenho.</summary>
        internal static bool Fixed(Transform thing)
        {
            foreach (Renderer part in thing.GetComponentsInChildren<Renderer>(true))
                if (part.isPartOfStaticBatch) return true;
            return false;
        }

        internal static Bounds Box(Transform thing)
        {
            bool any = false;
            var box = new Bounds(thing.position, Vector3.one * .2f);
            foreach (Renderer part in thing.GetComponentsInChildren<Renderer>())
            {
                if (!any) box = part.bounds;
                else box.Encapsulate(part.bounds);
                any = true;
            }
            return box;
        }

        /// <summary>Por onde a peça está pendurada.</summary>
        internal static Vector3 Top(Transform thing)
        {
            Bounds box = Box(thing);
            return new Vector3(box.center.x, box.max.y, box.center.z);
        }

        internal static IEnumerator Play(Transform thing, Kind kind, Vector3 toward)
        {
            if (kind == Kind.None || thing == null || Fixed(thing)) yield break;
            var rest = new Rest(thing);
            Bounds box = Box(thing);
            Vector3 foot = new Vector3(box.center.x, box.min.y, box.center.z), top = new Vector3(foot.x, box.max.y, foot.z);
            toward.y = 0f;
            Vector3 side = Vector3.Cross(Vector3.up, toward.sqrMagnitude > .001f ? toward.normalized : Vector3.forward);
            float seconds = kind == Kind.Hop ? .4f : kind == Kind.Spin ? 2.4f : 1.5f;
            // Peça alta inclina menos: o que conta é quanto a ponta anda.
            float lean = Mathf.Min(14f, .09f / Mathf.Max(.15f, box.size.y) * Mathf.Rad2Deg);
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                if (thing == null) yield break;
                float left = (1f - t) * (1f - t);
                switch (kind)
                {
                    case Kind.Sway: rest.Turn(top, side, lean * 1.6f * left * Mathf.Sin(t * 20f)); break;
                    case Kind.Rock: rest.Turn(foot, side, lean * left * Mathf.Sin(t * 20f)); break;
                    case Kind.Hop: rest.Lift(.05f * Mathf.Sin(t * Mathf.PI)); break;
                    case Kind.Spin: rest.Turn(foot, Vector3.up, 720f * (1f - (1f - t) * (1f - t) * (1f - t))); break;
                }
                yield return null;
            }
            if (thing != null) rest.Back();
        }
    }
}
