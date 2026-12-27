using System.Collections.Generic;
using Freyja.Prototype.Cinematics;
using UnityEngine;

namespace Freyja.Prototype
{
    // Mesmos intérpretes, uniformes e proporções no continente e na ilha.
    internal sealed partial class PoliceCast : System.IDisposable
    {
        internal readonly HotelActor First, Second;
        private readonly Cap cap, secondCap;
        private readonly List<Object> owned = new List<Object>();
        private T Own<T>(T value) where T : Object { owned.Add(value); return value; }

        internal static HotelActor Copy(Transform parent, Animator source, string role, bool female = false)
        {
            var body = CinematicTake.CloneVisual(source, parent.position, 0, role, true);
            body.transform.SetParent(parent, true);
            body.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>(female ? "Hotel248/ElencoF" : "Hotel248/Elenco");
            body.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            body.Rebind();
            body.Update(0);
            return female ? new HotelActor(body, 1.97f, 3.85f, 6) : new HotelActor(body, 1.86f, 3.7f, 5.45f);
        }

        internal PoliceCast(Transform parent, Animator guard, Animator partner)
        {
            First = Copy(parent, guard, "Polícia");
            Second = Copy(parent, partner, "Patrulha");
            var hat = Resources.Load<GameObject>("Hotel248/Detalhes").transform.Find("Quepe");
            cap = new Cap(First, Object.Instantiate(hat, parent), .118f, .135f, new Vector3(.003f, .062f, .012f), 8);
            secondCap = new Cap(Second, Object.Instantiate(hat, parent), .137f, .149f, new Vector3(.002f, .049f, .002f), 13.5f);
            Enlist(First, cap, .001f, false);
            Enlist(Second, secondCap, -.012f, true);
        }

        internal void ShowCaps(bool visible)
        {
            cap.gameObject.SetActive(visible);
            secondCap.gameObject.SetActive(visible);
        }

        internal void Wear() { cap.Wear(); secondCap.Wear(); }

        internal IEnumerable<Transform> Bodies()
        {
            yield return First.transform;
            yield return Second.transform;
            yield return cap.gameObject.transform;
            yield return secondCap.gameObject.transform;
        }

        public void Dispose()
        {
            foreach (var item in owned) Object.Destroy(item);
            owned.Clear();
        }
    }
}
