using UnityEngine;

namespace Freyja.Prototype
{
    internal static class IslandUiArt
    {
        internal static readonly Color Ink = new Color32(25, 38, 48, 255);
        internal static readonly Color Ivory = new Color32(249, 238, 218, 255);
        internal static readonly Color Blue = new Color32(111, 166, 190, 255);
        private static readonly Color Paper = new Color32(241, 224, 189, 255);
        private static Font serif;
        private static Texture2D notebook;
        private static Texture2D notebookCover;
        private static Texture2D bottom;
        private static Texture2D side;
        private static GUISkin skin;

        // Em espaço linear o IMGUI entrega a cor já codificada e a tela a codifica de novo: tudo clareia.
        // Toda cor e imagem da interface passa por aqui antes de ser desenhada.
        internal static Color Tone(Color color) => Linear ? color.linear : color;

        private static bool Linear => QualitySettings.activeColorSpace == ColorSpace.Linear;

        internal static void Tone(Color32[] pixels)
        {
            if (!Linear) return;
            var table = new byte[256];
            for (int i = 0; i < table.Length; i++)
                table[i] = (byte)Mathf.RoundToInt(Mathf.GammaToLinearSpace(i / 255f) * 255f);
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 pixel = pixels[i];
                pixels[i] = new Color32(table[pixel.r], table[pixel.g], table[pixel.b], pixel.a);
            }
        }

        /// <summary>Imagem de Resources/IslandUI pronta para o IMGUI. Precisa de Read/Write ligado no import.</summary>
        internal static Texture2D Image(string resource)
        {
            var source = Resources.Load<Texture2D>("IslandUI/" + resource);
            if (source == null) return null;

            Color32[] pixels = source.GetPixels32();
            Tone(pixels);
            var toned = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false)
            {
                name = source.name, wrapMode = TextureWrapMode.Clamp
            };
            toned.SetPixels32(pixels);
            toned.Apply(false, true);
            Resources.UnloadAsset(source);
            return toned;
        }

        internal static Font Serif => serif != null ? serif : serif = Resources.Load<Font>("IslandUI/CrimsonText-Regular");

        /// <summary>Letra e barra de rolagem do jogo no lugar das da Unity. Chamar no começo de cada OnGUI.</summary>
        internal static void UseSkin()
        {
            if (skin == null)
            {
                skin = Object.Instantiate(GUI.skin);
                skin.name = "Freyja";
                skin.hideFlags = HideFlags.HideAndDontSave;
                skin.font = Serif;
                foreach (GUIStyle style in skin) style.font = null;
                skin.settings.cursorColor = Tone(Ink);
                skin.settings.selectionColor = Tone(new Color(Blue.r, Blue.g, Blue.b, .55f));
                skin.horizontalScrollbar = new GUIStyle();
                skin.verticalScrollbar = new GUIStyle { name = "verticalscrollbar", fixedWidth = 5f, margin = new RectOffset(8, 0, 0, 0) };
                skin.verticalScrollbar.normal.background = Swatch(new Color(Blue.r, Blue.g, Blue.b, .28f));
                skin.verticalScrollbarThumb = new GUIStyle { name = "verticalscrollbarthumb", fixedWidth = 5f };
                skin.verticalScrollbarThumb.normal.background = Swatch(Blue);
                skin.verticalScrollbarUpButton = new GUIStyle { name = "verticalscrollbarupbutton" };
                skin.verticalScrollbarDownButton = new GUIStyle { name = "verticalscrollbardownbutton" };
            }
            GUI.skin = skin;
        }

        /// <summary>Mesma cor em todos os estados: sem isso, o texto fica branco sob o ponteiro.</summary>
        internal static void SetInk(GUIStyle style, Color color)
        {
            color = Tone(color);
            style.normal.textColor = style.hover.textColor = style.active.textColor = style.focused.textColor = color;
        }

        internal static Texture2D Swatch(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixel(0, 0, Tone(color));
            texture.Apply(false, true);
            return texture;
        }

        /// <summary>Contorno por dentro da área, para marcar o foco sem mexer no fundo.</summary>
        internal static void Frame(Rect area, Color color, float thickness = 2f)
        {
            Fill(new Rect(area.x, area.y, area.width, thickness), color);
            Fill(new Rect(area.x, area.yMax - thickness, area.width, thickness), color);
            Fill(new Rect(area.x, area.y + thickness, thickness, area.height - 2f * thickness), color);
            Fill(new Rect(area.xMax - thickness, area.y + thickness, thickness, area.height - 2f * thickness), color);
        }

        internal static void Page(Rect area, bool spread)
        {
            if (notebook == null)
                notebook = Image("FieldNotebook");
            Fill(new Rect(area.x + 4, area.y + 6, area.width, area.height), new Color(0, 0, 0, .43f));
            if (notebook == null)
                Fill(area, Paper);
            else if (spread)
                GUI.DrawTexture(area, notebook);
            else
                GUI.DrawTextureWithTexCoords(area, notebook, new Rect(0, 0, .497f, 1));
        }

        internal static void OpeningBook(Rect resting, float viewportHeight, float progress)
        {
            if (notebook == null)
                notebook = Image("FieldNotebook");
            if (notebookCover == null)
                notebookCover = Image("FieldNotebookCover");

            float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .44f, progress));
            float turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.24f, 1f, progress));
            float angle = turn * Mathf.PI;
            float pageWidth = resting.width * .5f;
            float hinge = Mathf.Lerp(resting.center.x - pageWidth * .5f, resting.center.x, turn);
            float top = Mathf.Lerp(viewportHeight + 6f, resting.y, rise);
            var right = new Rect(hinge, top, pageWidth, resting.height);
            Fill(new Rect(right.x + 4f, right.y + 6f, right.width, right.height), new Color(0, 0, 0, .43f));
            DrawLeaf(right, true);

            // Projeta a folha rígida no plano da tela, com sua aresta presa à lombada.
            float projected = Mathf.Cos(angle);
            float outerEdge = pageWidth * projected;
            float elevation = Mathf.Sin(angle);
            if (Mathf.Abs(outerEdge) < 2f)
            {
                Fill(new Rect(hinge - 1f, top, 2f, right.height), Ink);
                return;
            }

            var leaf = new Rect(Mathf.Min(0f, outerEdge), 0f, Mathf.Abs(outerEdge), right.height);
            Matrix4x4 previous = GUI.matrix;
            Matrix4x4 projection = Matrix4x4.Translate(new Vector3(hinge, top, 0));
            projection.m10 = -.105f * elevation / projected;
            GUI.matrix = previous * projection;

            if (projected > 0f)
            {
                if (notebookCover != null) GUI.DrawTexture(leaf, notebookCover);
                else Fill(leaf, new Color32(29, 44, 58, 255));
            }
            else
            {
                DrawLeaf(leaf, false);
                Fill(leaf, new Color(.11f, .09f, .064f, elevation * .18f));
            }

            GUI.matrix = previous;
        }

        private static void DrawLeaf(Rect area, bool right)
        {
            if (notebook == null) Fill(area, Paper);
            else GUI.DrawTextureWithTexCoords(area, notebook, new Rect(right ? .5f : 0f, 0f, .5f, 1f));
        }

        internal static void Fill(Rect rect, Color tint)
        {
            Color color = GUI.color;
            GUI.color = Tone(tint);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = color;
        }

        internal static void BottomShade(Rect rect)
        {
            if (bottom == null) bottom = Gradient(false);
            GUI.DrawTexture(rect, bottom);
        }

        internal static void SideShade(Rect rect, float strength = 1f)
        {
            if (side == null) side = Gradient(true);
            Color color = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, strength);
            GUI.DrawTexture(rect, side);
            GUI.color = color;
        }

        private static Texture2D Gradient(bool horizontal)
        {
            const int size = 64;
            var image = new Texture2D(horizontal ? size : 1, horizontal ? 1 : size,
                TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < size; i++)
            {
                float alpha = 0.93f * (1f - Mathf.SmoothStep(0, 1, i / (size - 1f)));
                image.SetPixel(horizontal ? i : 0, horizontal ? 0 : i, Tone(new Color(.026f, .038f, .05f, alpha)));
            }
            image.Apply(false, true);
            return image;
        }
    }
}
