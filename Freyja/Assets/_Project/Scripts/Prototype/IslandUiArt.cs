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
        private static Texture2D bottom;
        private static Texture2D side;

        internal static Font Serif => serif != null ? serif : serif = Resources.Load<Font>("IslandUI/CrimsonText-Regular");

        internal static void Page(Rect area, bool spread)
        {
            if (notebook == null)
                notebook = Resources.Load<Texture2D>("IslandUI/FieldNotebook");
            Fill(new Rect(area.x + 4, area.y + 6, area.width, area.height), new Color(0, 0, 0, .43f));
            if (notebook == null)
                Fill(area, Paper);
            else if (spread)
                GUI.DrawTexture(area, notebook);
            else
                GUI.DrawTextureWithTexCoords(area, notebook, new Rect(0, 0, .497f, 1));
        }

        internal static void Fill(Rect rect, Color tint)
        {
            Color color = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = color;
        }

        internal static void BottomShade(Rect rect)
        {
            if (bottom == null) bottom = Gradient(false);
            GUI.DrawTexture(rect, bottom);
        }

        internal static void SideShade(Rect rect)
        {
            if (side == null) side = Gradient(true);
            GUI.DrawTexture(rect, side);
        }

        private static Texture2D Gradient(bool horizontal)
        {
            const int size = 64;
            var image = new Texture2D(horizontal ? size : 1, horizontal ? 1 : size,
                TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < size; i++)
            {
                float alpha = 0.93f * (1f - Mathf.SmoothStep(0, 1, i / (size - 1f)));
                image.SetPixel(horizontal ? i : 0, horizontal ? 0 : i, new Color(.026f, .038f, .05f, alpha));
            }
            image.Apply(false, true);
            return image;
        }
    }
}
