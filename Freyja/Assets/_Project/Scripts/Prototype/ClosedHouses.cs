using System.Collections.Generic;
using Freyja.Environment;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Com a casa fechada, deixa de desenhar o interior que a câmera não mostra. De longe, também os móveis
    /// que mal se percebem pelas janelas e a luz interna (spec 242).
    /// Usa um LODGroup porque o corte das casas e a janela circular já disputam forceRenderingOff e as sombras.
    /// </summary>
    internal sealed class ClosedHouses
    {
        private const float DoorMargin = 0.6f;
        private const float CameraMargin = 0.5f;
        // Fração da altura da tela que um metro ocupa. Abaixo disso, o que há atrás de uma janela não se percebe.
        private const float NearDetail = 0.04f;
        // BuildingReveal.Concealed só vale para a direção fixa da câmera do jogo.
        private static readonly Vector3 GameView = Quaternion.Euler(35.26f, 45f, 0f) * Vector3.forward;

        private readonly Camera camera;
        private readonly List<House> houses = new List<House>();
        private bool active;

        internal ClosedHouses(Camera camera)
        {
            this.camera = camera;
            foreach (BuildingReveal reveal in Object.FindObjectsByType<BuildingReveal>(FindObjectsSortMode.None))
                if (reveal.Floors.Length > 0) houses.Add(new House(reveal));
            Camera.onPreCull += BeforeCull;
        }

        internal Transform Target { private get; set; }
        internal bool Enabled { private get; set; } = true;

        internal void Dispose()
        {
            Camera.onPreCull -= BeforeCull;
            foreach (House house in houses) house.Dispose();
            houses.Clear();
        }

        // Depois de todos os ajustes da câmera no quadro, inclusive os das cenas.
        private void BeforeCull(Camera rendering)
        {
            if (rendering != camera) return;
            if (!Enabled)
            {
                if (active) foreach (House house in houses) house.Show(true, true, true);
                active = false;
                return;
            }
            active = true;
            Vector3 eye = camera.transform.position;
            float lens = 0.5f / (camera.orthographic ? camera.orthographicSize
                : Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad));
            bool gameView = camera.orthographic && Vector3.Dot(camera.transform.forward, GameView) > 0.9999f;
            foreach (House house in houses)
            {
                bool open = house.IsOpen(eye, Target);
                float detail = camera.orthographic ? lens : lens / Mathf.Max(1f, Mathf.Sqrt(house.Bounds.SqrDistance(eye)));
                bool near = open || detail >= NearDetail;
                house.Show(open || near && !gameView, near, near);
            }
        }

        private sealed class House
        {
            internal readonly Bounds Bounds;
            private readonly BuildingReveal reveal;
            private readonly LODGroup concealed, distant;
            private readonly List<Light> lights = new List<Light>();
            private bool lit = true;

            internal House(BuildingReveal reveal)
            {
                this.reveal = reveal;
                Bounds = new Bounds(reveal.transform.position, Vector3.zero);
                foreach (Renderer part in reveal.GetComponentsInChildren<Renderer>()) Bounds.Encapsulate(part.bounds);
                foreach (Light light in reveal.GetComponentsInChildren<Light>())
                    if (light.enabled && light.type == LightType.Point && reveal.ContainsColumn(light.transform.position, 0f) &&
                        light.GetComponentInParent<VillageNightLights>() == null) lights.Add(light);
                concealed = Group("Interior fora da vista", reveal.Concealed);
                distant = Group("Interior à vista só de perto", reveal.Distant);
            }

            // Um grupo minúsculo fica sempre abaixo do limite; desligado, desenha tudo.
            private LODGroup Group(string name, Renderer[] parts)
            {
                parts = System.Array.FindAll(parts, part => part != null);
                if (parts.Length == 0) return null;
                LODGroup group = new GameObject(name) { hideFlags = HideFlags.DontSave }.AddComponent<LODGroup>();
                group.transform.SetParent(reveal.transform, false);
                group.fadeMode = LODFadeMode.None;
                group.SetLODs(new[] { new LOD(1f, parts) });
                group.size = 0.0001f;
                group.enabled = false;
                return group;
            }

            internal bool IsOpen(Vector3 eye, Transform target)
            {
                if (reveal == null) return false;
                if (reveal.RevealAmount > 0f || Contains(eye, CameraMargin)) return true;
                return target != null && reveal.ContainsColumn(target.position, DoorMargin) &&
                    Bounds.min.y - 1f <= target.position.y && target.position.y <= Bounds.max.y;
            }

            private bool Contains(Vector3 point, float margin) => Bounds.Contains(point) && reveal.ContainsColumn(point, margin);

            internal void Show(bool all, bool furniture, bool light)
            {
                if (concealed != null && concealed.enabled == all) concealed.enabled = !all;
                if (distant != null && distant.enabled == furniture) distant.enabled = !furniture;
                if (light == lit) return;
                lit = light;
                foreach (Light source in lights) if (source != null) source.enabled = light;
            }

            internal void Dispose()
            {
                Show(true, true, true);
                if (concealed != null) Object.Destroy(concealed.gameObject);
                if (distant != null) Object.Destroy(distant.gameObject);
            }
        }
    }
}
