using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>Traços do caderno do Nilo (spec 241): fio azul, papéis dos registros, moldura e seta.</summary>
    internal static class NotebookArt
    {
        internal const float SheetWidth = 24f, SheetHeight = 30f;

        private static readonly Color ThreadInk = new Color32(62, 108, 142, 255);
        private static readonly Color SheetInk = new Color32(39, 48, 52, 255);
        private static Texture2D thread, lined, quoted, arrow;

        /// <summary>Pincelada azul debaixo de um título: cheia no começo, some no fim.</summary>
        internal static void Thread(float x, float y, float width)
        {
            if (thread == null) thread = KeyGlyph.Mask(512, 16, StrokeDistance);
            Draw(new Rect(x, y, width, 6f), thread, ThreadInk);
        }

        /// <summary>Papel dobrado no canto. Com linhas, algo que Nilo viu; com aspas, algo que alguém disse.</summary>
        internal static void Sheet(float x, float y, bool spoken)
        {
            if (lined == null) lined = KeyGlyph.Mask(72, 90, point => Mathf.Min(SheetDistance(point), LinesDistance(point)));
            if (quoted == null) quoted = KeyGlyph.Mask(72, 90, point => Mathf.Min(SheetDistance(point), QuoteDistance(point)));
            Draw(new Rect(x, y, SheetWidth, SheetHeight), spoken ? quoted : lined, SheetInk);
        }

        internal static void Arrow(float x, float y, float size)
        {
            if (arrow == null)
                arrow = KeyGlyph.Mask(48, point => Mathf.Max(-.5f - point.x, (.7f * (point.x - .7f) + 1.2f * Mathf.Abs(point.y)) / 1.389f));
            Draw(new Rect(x, y, size, size), arrow, SheetInk);
        }

        /// <summary>Retângulo de cantos redondos. Sem espessura, sai cheio.</summary>
        internal static void Card(Rect area, Color color, float thickness = 0f)
        {
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, IslandUiArt.Tone(color), thickness, 5f);
        }

        private static void Draw(Rect area, Texture2D mask, Color color)
        {
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(area, mask, ScaleMode.StretchToFill, true, 0f, IslandUiArt.Tone(color), 0f, 0f);
        }

        // Na máscara da pincelada, x vai de -32 a 32 e y de -1 a 1.
        private static float StrokeDistance(Vector2 point)
        {
            float along = (point.x + 32f) / 64f;
            float drift = .16f * Mathf.Sin(along * 8f) + .08f * Mathf.Sin(along * 21f + 1f);
            float grain = (Mathf.PerlinNoise(along * 46f, .3f) - .5f) * .3f;
            float weight = Mathf.Min(Mathf.Clamp01(along * 60f), 1f - .9f * Mathf.SmoothStep(.5f, 1f, along));
            return Mathf.Abs(point.y - drift) - (.6f + grain) * weight + (weight <= 0f ? 1f : 0f);
        }

        // Nas máscaras do papel, x vai de -1 a 1 e y de -1,25 a 1,25.
        private static float SheetDistance(Vector2 point)
        {
            const float side = .84f, top = 1.1f, fold = .46f;
            float outline = Mathf.Min(Line(point, -side, -top, side, -top), Line(point, side, -top, side, top - fold));
            outline = Mathf.Min(outline, Mathf.Min(Line(point, side, top - fold, side - fold, top), Line(point, side - fold, top, -side, top)));
            outline = Mathf.Min(outline, Line(point, -side, top, -side, -top));
            outline = Mathf.Min(outline, Mathf.Min(Line(point, side - fold, top, side - fold, top - fold), Line(point, side - fold, top - fold, side, top - fold)));
            return outline - .065f;
        }

        private static float LinesDistance(Vector2 point) => Mathf.Min(Line(point, -.44f, .26f, .44f, .26f),
            Mathf.Min(Line(point, -.44f, -.16f, .44f, -.16f), Line(point, -.44f, -.58f, .44f, -.58f))) - .055f;

        private static float QuoteDistance(Vector2 point)
        {
            float Comma(float x) => Mathf.Min((point - new Vector2(x, .02f)).magnitude - .17f,
                Mathf.Min(Line(point, x - .1f, .08f, x - .06f, .3f), Line(point, x - .06f, .3f, x + .12f, .44f)) - .065f);
            return Mathf.Min(Mathf.Min(Comma(-.28f), Comma(.28f)), Line(point, -.44f, -.58f, .44f, -.58f) - .055f);
        }

        private static float Line(Vector2 point, float x0, float y0, float x1, float y1) =>
            KeyGlyph.Segment(point, new Vector2(x0, y0), new Vector2(x1, y1));
    }
}
