using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>Planta que treme quando algo se mexe atrás das folhas (spec 236).</summary>
    [DisallowMultipleComponent]
    public sealed class RustlingPlant : MonoBehaviour
    {
        private const float Degrees = 7f;
        private static readonly List<RustlingPlant> active = new List<RustlingPlant>();

        private Quaternion rest;
        private float left, total;

        /// <summary>Sacode as plantas a até <paramref name="radius"/> de <paramref name="point"/>.</summary>
        public static void Stir(Vector3 point, float radius, float seconds)
        {
            foreach (RustlingPlant plant in active)
                if ((plant.transform.position - point).sqrMagnitude <= radius * radius)
                    plant.left = plant.total = Mathf.Max(seconds, .1f);
        }

        private void OnEnable()
        {
            rest = transform.localRotation;
            active.Add(this);
        }

        private void OnDisable()
        {
            active.Remove(this);
            transform.localRotation = rest;
            left = 0f;
        }

        private void Update()
        {
            if (left <= 0f) return;
            left -= Time.deltaTime;
            float strength = Degrees * Mathf.Sin(Mathf.PI * Mathf.Clamp01(left / total));
            transform.localRotation = rest * Quaternion.Euler(
                strength * Mathf.Sin(Time.time * 23f), 0f, strength * Mathf.Sin(Time.time * 31f));
        }
    }
}
