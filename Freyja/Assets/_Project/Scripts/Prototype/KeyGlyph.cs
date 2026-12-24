using UnityEngine;
using Button = Freyja.Prototype.IslandInput.Button;

namespace Freyja.Prototype
{
    /// <summary>
    /// Tecla ou botão desenhado, igual no HUD e nas telas de OnGUI (spec 241). A forma segue o último
    /// aparelho usado: tecla retangular, botão de ação redondo, botão de ombro alongado.
    /// </summary>
    internal static class KeyGlyph
    {
        internal enum Shape { Key, Round, Shoulder }
        internal enum Mark { Text, Cross, Circle, Triangle, Up }

        internal static readonly Color Edge = new Color32(132, 112, 82, 255);
        internal static readonly Color Face = new Color32(249, 238, 218, 255);
        internal static readonly Color Letter = new Color32(25, 38, 48, 255);
        /// <summary>Altura da borda de baixo em relação à tecla: é ela que dá o relevo.</summary>
        internal const float Lip = .11f;
        internal const float LetterSize = .66f;

        private const int MaskSize = 64;
        private static readonly Texture2D[] marks = new Texture2D[5];
        private static GUIStyle letter;

        internal static Shape ShapeOf(Button button, bool gamepad) => !gamepad || button == Button.Hint ? Shape.Key :
            button is Button.Map or Button.Inventory ? Shape.Shoulder : Shape.Round;

        internal static Mark MarkOf(string name) => name switch
        {
            "Cruz" => Mark.Cross, "Círculo" => Mark.Circle, "Triângulo" => Mark.Triangle, "Cima" => Mark.Up, _ => Mark.Text
        };

        /// <param name="letters">Largura do nome escrito na altura pedida.</param>
        internal static float Width(Shape shape, float height, float letters) => shape switch
        {
            Shape.Round => height,
            Shape.Shoulder => Mathf.Max(height * 1.5f, letters + height * .7f),
            _ => Mathf.Max(height, letters + height * .5f)
        };

        internal static float Radius(Shape shape, float height) => height * (shape == Shape.Key ? .2f : .5f);

        /// <summary>Largura da tecla em uma tela de OnGUI.</summary>
        internal static float Width(Button button, float height) =>
            Width(ShapeOf(button, IslandInput.GamepadActive), height, LetterWidth(IslandInput.Name(button), height));

        /// <summary>Desenha a tecla em OnGUI com o canto de cima à esquerda em <paramref name="corner"/> e devolve a largura.</summary>
        internal static float Draw(Vector2 corner, float height, Button button, float alpha = 1f)
        {
            Shape shape = ShapeOf(button, IslandInput.GamepadActive);
            string name = IslandInput.Name(button);
            float width = Width(shape, height, LetterWidth(name, height));
            if (Event.current.type != EventType.Repaint) return width;

            float rim = Mathf.Max(1f, height * .05f), lip = height * Lip, radius = Radius(shape, height);
            var face = new Rect(corner.x + rim, corner.y + rim, width - 2f * rim, height - rim - lip);
            Rounded(new Rect(corner.x, corner.y, width, height), Edge, alpha, radius);
            Rounded(face, Face, alpha, Mathf.Max(0f, radius - rim));

            Mark mark = MarkOf(name);
            if (mark != Mark.Text)
            {
                float size = height * .5f;
                var area = new Rect(face.center.x - size * .5f, face.center.y - size * .5f, size, size);
                GUI.DrawTexture(area, MarkTexture(mark), ScaleMode.StretchToFill, true, 0f, Tint(Letter, alpha), 0f, 0f);
                return width;
            }
            // Na altura do nome já escolhida por LetterWidth.
            letter.normal.textColor = Tint(Letter, alpha);
            GUI.Label(face, name, letter);
            return width;
        }

        internal static Texture2D MarkTexture(Mark mark)
        {
            int index = (int)mark;
            if (marks[index] == null)
                marks[index] = Mask(MaskSize, point => mark switch
                {
                    Mark.Cross => Mathf.Min(Segment(point, new Vector2(-.7f, -.7f), new Vector2(.7f, .7f)),
                        Segment(point, new Vector2(-.7f, .7f), new Vector2(.7f, -.7f))) - .13f,
                    Mark.Circle => Mathf.Abs(point.magnitude - .72f) - .13f,
                    // Cheio, para não se confundir com o triângulo do controle.
                    Mark.Up => Mathf.Max(-.62f - point.y, (Mathf.Abs(point.x) * 1.4f + point.y - .74f) / 1.72f),
                    _ => Mathf.Min(Segment(point, new Vector2(-.78f, -.6f), new Vector2(.78f, -.6f)), Mathf.Min(
                        Segment(point, new Vector2(-.78f, -.6f), new Vector2(0f, .74f)),
                        Segment(point, new Vector2(.78f, -.6f), new Vector2(0f, .74f)))) - .12f
                });
            return marks[index];
        }

        /// <summary>Máscara branca a partir de uma distância com sinal, medida de -1 a 1 na área.</summary>
        internal static Texture2D Mask(int size, System.Func<Vector2, float> distance) => Mask(size, size, distance);

        internal static Texture2D Mask(int width, int height, System.Func<Vector2, float> distance)
        {
            var pixels = new Color32[width * height];
            float half = Mathf.Min(width, height) * .5f;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var point = new Vector2((x + .5f - width * .5f) / half, (y + .5f - height * .5f) / half);
                float cover = Mathf.Clamp01(.5f - distance(point) * half);
                pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(cover * 255f));
            }
            var mask = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
            };
            mask.SetPixels32(pixels);
            mask.Apply(false, true);
            return mask;
        }

        internal static float Segment(Vector2 point, Vector2 start, Vector2 end)
        {
            Vector2 along = end - start;
            return (point - start - along * Mathf.Clamp01(Vector2.Dot(point - start, along) / along.sqrMagnitude)).magnitude;
        }

        private static float LetterWidth(string name, float height)
        {
            letter ??= new GUIStyle { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow };
            letter.font = IslandUiArt.Serif;
            letter.fontSize = Mathf.RoundToInt(height * LetterSize);
            return MarkOf(name) == Mark.Text ? letter.CalcSize(new GUIContent(name)).x : 0f;
        }

        private static void Rounded(Rect area, Color color, float alpha, float radius) =>
            GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, Tint(color, alpha), 0f, radius);

        private static Color Tint(Color color, float alpha)
        {
            color.a *= alpha;
            return IslandUiArt.Tone(color);
        }
    }
}
