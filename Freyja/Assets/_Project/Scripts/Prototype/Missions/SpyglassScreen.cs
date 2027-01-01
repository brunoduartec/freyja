using UnityEngine;
using UnityEngine.InputSystem;

namespace Freyja.Prototype.Missions
{
    /// <summary>A luneta do mirante: a ilha de perto, em perspectiva. Parar num lugar anota o nome dele no mapa.</summary>
    internal sealed class SpyglassScreen : MissionScreen
    {
        private const float Field = 13f, Degrees = 26f, MouseDegrees = .05f, NoteSeconds = .9f;
        private const int MineLayer = 11;

        private readonly Camera view;
        private float yaw, pitch = 12f, held;
        private string sighted, noted;
        private static Texture2D tube;

        internal SpyglassScreen(Vector3 eye, Vector3 toward)
        {
            Vector3 way = toward - eye;
            yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            Camera main = Camera.main;
            view = new GameObject("Luneta — vista").AddComponent<Camera>();
            if (main != null)
            {
                view.CopyFrom(main);
                // A cor do mar depende da profundidade.
                view.depthTextureMode = main.depthTextureMode;
            }
            view.targetTexture = null;
            view.orthographic = false;
            view.ResetProjectionMatrix();
            view.rect = new Rect(0f, 0f, 1f, 1f);
            view.fieldOfView = Field;
            view.nearClipPlane = 1.6f;
            view.farClipPlane = 420f;
            view.cullingMask &= ~(1 << MineLayer);
            view.depth = (main != null ? main.depth : 0f) + 5f;
            view.transform.position = eye;
            Aim();
            Closed = Dropped;
        }

        internal override void Dropped()
        {
            if (view != null) Object.Destroy(view.gameObject);
        }

        private void Aim() => view.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

        internal override void Tick()
        {
            if (view == null) return;
            Vector2 turn = Vector2.zero;
            Keyboard keys = Keyboard.current;
            if (keys != null)
            {
                turn.x += (keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1f : 0f) - (keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1f : 0f);
                turn.y += (keys.wKey.isPressed || keys.upArrowKey.isPressed ? 1f : 0f) - (keys.sKey.isPressed || keys.downArrowKey.isPressed ? 1f : 0f);
            }
            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue() + pad.rightStick.ReadValue();
                if (stick.sqrMagnitude > .04f) turn += stick;
            }
            turn = Vector2.ClampMagnitude(turn, 1f) * (Degrees * Time.unscaledDeltaTime);
            if (Mouse.current != null) turn += Mouse.current.delta.ReadValue() * MouseDegrees;
            yaw = Mathf.Repeat(yaw + turn.x, 360f);
            pitch = Mathf.Clamp(pitch - turn.y, -2f, 42f);
            Aim();

            string now = Owner.Sighted(view.transform.position, view.transform.forward);
            held = now != null && now == sighted ? held + Time.unscaledDeltaTime : 0f;
            sighted = now;
            if (now == null || held < NoteSeconds || Owner.KnowsPlace(now)) return;
            Owner.Reveal(now);
            noted = now;
            MissionBoard.Sound("Lapis_Escrever", .6f);
        }

        internal override void Draw(float width, float height)
        {
            if (tube == null) tube = Tube();
            Color old = GUI.color;
            float side = (width - height) * .5f;
            GUI.color = Color.black;
            if (side > 0f)
            {
                GUI.DrawTexture(new Rect(0f, 0f, side + 1f, height), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(width - side - 1f, 0f, side + 1f, height), Texture2D.whiteTexture);
            }
            GUI.DrawTexture(new Rect(side, 0f, height, height), tube, ScaleMode.StretchToFill);
            GUI.color = old;

            string caption = sighted == null ? "Mova a luneta para procurar. Parar num lugar mostra o nome dele."
                : sighted == noted ? sighted + ". Anotado no mapa." : sighted;
            float tall = Owner.ScreenTextHeight(caption, 420f) + 24f;
            var note = new Rect(width * .5f - 240f, height - tall - 60f, 480f, tall);
            IslandUiArt.Page(note, false);
            Owner.ScreenText(new Rect(note.x + 30f, note.y + 12f, 420f, 0f), caption);
            KeyGlyph.Draw(new Vector2(width * .5f - 11f, height - 44f), 22f, IslandInput.Button.Back);
        }

        // Preto com um furo redondo, de borda em degraus como o resto do jogo.
        private static Texture2D Tube()
        {
            const int size = 160;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave };
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float far = new Vector2(i % size + .5f - size * .5f, i / size + .5f - size * .5f).magnitude / (size * .5f);
                pixels[i] = new Color32(255, 255, 255, (byte)(far > .94f ? 255 : far > .9f ? 150 : far > .86f ? 60 : 0));
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }
    }
}
