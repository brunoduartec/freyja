using Freyja.Audio;
using UnityEngine;

namespace Freyja.Prototype
{
    internal sealed class PoliceHud
    {
        private const float Earshot = 19f;
        private GUIStyle label;
        private static readonly string[] Direction = { "↑", "↗", "→", "↘", "↓", "↙", "←", "↖" };

        internal void Draw(PolicePatrol.Mode mode, Vector3 player, Vector3 officer, string reply = null)
        {
            Vector3 offset = officer - player;
            if ((mode is PolicePatrol.Mode.Patrol or PolicePatrol.Mode.Question) && offset.sqrMagnitude > Earshot * Earshot) return;
            if (Event.current.type != EventType.Repaint) return;

            string state = mode switch
            {
                PolicePatrol.Mode.Suspect => "Apontaram para cá. Recue!",
                PolicePatrol.Mode.Chase => "Estão atrás de você!",
                PolicePatrol.Mode.Search => "Procuram onde viram você",
                PolicePatrol.Mode.Recovery => "O trio voltou ao abrigo",
                PolicePatrol.Mode.Question => reply == null ? "Dois policiais parados" : "Policial: “Três jovens, num bote. Viu?”  " + reply,
                _ => "Passos da patrulha"
            };
            if (mode != PolicePatrol.Mode.Recovery)
            {
                Vector2 towards = Bearing(offset);
                int index = Mathf.RoundToInt(Mathf.Atan2(towards.x, towards.y) * (4f / Mathf.PI));
                state = Direction[(index + 8) % 8] + "  " + state;
            }

            label ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                font = IslandUiArt.Serif,
                fontSize = 18,
                normal = { textColor = IslandUiArt.Tone(HudPlate.Ink) }
            };
            var content = new GUIContent(state);
            float width = label.CalcSize(content).x + 36f;
            var rect = new Rect((Screen.width - width) * .5f, Screen.height * .18f, width, 36f);
            Color old = GUI.color;
            GUI.color = IslandUiArt.Tone(HudPlate.Fill);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(rect, content, label);
            GUI.color = old;
        }

        internal static void Step(Vector3 player, Vector3 officer, bool running)
        {
            Vector3 offset = officer - player;
            if (offset.sqrMagnitude > Earshot * Earshot) return;
            float gain = Mathf.Clamp01(1f - offset.magnitude / Earshot) * (running ? .22f : .14f);
            string clip = Physics.Raycast(officer + Vector3.up * .35f, Vector3.down, out var floor, .85f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? "Passo_" + PlayerFootsteps.Classify(floor.transform) : "Passo_Pedra";
            FreyjaAudio.Play(clip, AudioBus.Effects, gain, .07f, Mathf.Clamp(Bearing(offset).normalized.x, -.8f, .8f));
        }

        private static Vector2 Bearing(Vector3 offset)
        {
            var camera = Camera.main;
            if (camera == null) return new Vector2(offset.x, offset.z);
            var view = camera.transform.InverseTransformDirection(CompanionTrail.Flat(offset));
            return new Vector2(view.x, view.y);
        }
    }
}
