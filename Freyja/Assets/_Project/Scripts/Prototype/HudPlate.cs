using UnityEngine;
using UnityEngine.UI;
using Button = Freyja.Prototype.IslandInput.Button;

namespace Freyja.Prototype
{
    /// <summary>Placa escura do HUD, no tamanho do texto, com a tecla desenhada quando pede um botão (spec 241).</summary>
    internal sealed class HudPlate
    {
        internal static readonly Color Fill = new Color32(18, 34, 43, 235);
        internal static readonly Color Ink = new Color32(249, 238, 218, 255);
        private const float FadeSeconds = .12f;
        private const float Rise = 7f;
        private const float MaxText = 560f;
        private static Sprite rounded;

        private readonly RectTransform bounds;
        private readonly CanvasGroup group;
        private readonly Text label;
        private readonly Vector2 offset;
        private readonly Button? key;
        private readonly Image keyEdge, keyFace;
        private readonly RawImage keyMark;
        private readonly Text keyLetter;
        private string shownKey;
        private bool shownGamepad;
        private float keyWidth;

        /// <param name="anchor">Canto ou borda da tela onde a placa fica presa.</param>
        internal HudPlate(Transform parent, string name, Vector2 anchor, Vector2 offset, float height, int fontSize,
            Button? key = null)
        {
            this.offset = offset;
            this.key = key;
            bounds = Area(name, parent, anchor, offset, new Vector2(height, height));
            group = bounds.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = group.blocksRaycasts = false;
            Rounded(bounds, Fill, 5f);

            float padding = height * .34f;
            if (key != null)
            {
                float size = height * .74f;
                RectTransform cap = Area("Tecla", bounds, new Vector2(0f, .5f), new Vector2(padding, 0f), new Vector2(size, size));
                keyEdge = Rounded(cap, KeyGlyph.Edge, 1f);
                RectTransform face = Stretch("Face", cap, 1.4f, size * KeyGlyph.Lip, 1.4f, 1.4f);
                keyFace = Rounded(face, KeyGlyph.Face, 1f);
                RectTransform mark = Area("Símbolo", face, new Vector2(.5f, .5f), Vector2.zero, Vector2.one * size * .5f);
                keyMark = mark.gameObject.AddComponent<RawImage>();
                keyMark.color = KeyGlyph.Letter;
                keyMark.raycastTarget = false;
                keyLetter = Label("Letra", face, Mathf.RoundToInt(size * KeyGlyph.LetterSize), KeyGlyph.Letter);
                keyLetter.fontStyle = FontStyle.Bold;
            }
            label = Label("Texto", bounds, fontSize, Ink);
            bounds.gameObject.SetActive(false);
        }

        /// <summary>Mostra o texto ou, com nulo, some. Fora da exploração some na hora, sem ficar sobre a tela que abriu.</summary>
        internal void Refresh(string text, bool exploring)
        {
            bool visible = text != null && exploring;
            if (visible)
            {
                if (!bounds.gameObject.activeSelf) bounds.gameObject.SetActive(true);
                bool keyChanged = RefreshKey();
                if (keyChanged || label.text != text)
                {
                    label.text = text;
                    Fit();
                }
            }
            else if (!bounds.gameObject.activeSelf) return;

            group.alpha = exploring ? Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime / FadeSeconds) : 0f;
            bounds.anchoredPosition = offset + new Vector2(0f, (group.alpha - 1f) * Rise * (bounds.pivot.y > .5f ? -1f : 1f));
            if (group.alpha <= 0f && !visible) bounds.gameObject.SetActive(false);
        }

        internal void Hide() => Refresh(null, false);

        private void Fit()
        {
            float height = bounds.sizeDelta.y, padding = height * .34f;
            float left = key != null ? padding + keyWidth + height * .26f : padding * 1.3f;
            float right = key != null ? padding * 1.2f : padding * 1.3f;
            float width = Mathf.Min(label.preferredWidth, MaxText);
            label.rectTransform.offsetMin = new Vector2(left, 0f);
            label.rectTransform.offsetMax = new Vector2(-right, 0f);
            bounds.sizeDelta = new Vector2(Mathf.Ceil(left + width + right + 1f), height);
        }

        private bool RefreshKey()
        {
            if (key == null) return false;
            string name = IslandInput.Name(key.Value);
            if (shownKey == name && shownGamepad == IslandInput.GamepadActive) return false;
            shownKey = name;
            shownGamepad = IslandInput.GamepadActive;

            var cap = keyEdge.rectTransform;
            float size = cap.sizeDelta.y;
            KeyGlyph.Shape shape = KeyGlyph.ShapeOf(key.Value, shownGamepad);
            KeyGlyph.Mark mark = KeyGlyph.MarkOf(name);
            keyLetter.text = mark == KeyGlyph.Mark.Text ? name : string.Empty;
            keyMark.enabled = mark != KeyGlyph.Mark.Text;
            if (keyMark.enabled) keyMark.texture = KeyGlyph.MarkTexture(mark);
            keyWidth = KeyGlyph.Width(shape, size, keyLetter.preferredWidth);
            cap.sizeDelta = new Vector2(keyWidth, size);
            SetRadius(keyEdge, KeyGlyph.Radius(shape, size));
            SetRadius(keyFace, KeyGlyph.Radius(shape, size) - 1.4f);
            return true;
        }

        internal static RectTransform Area(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var area = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            area.SetParent(parent, false);
            area.anchorMin = area.anchorMax = area.pivot = anchor;
            area.anchoredPosition = position;
            area.sizeDelta = size;
            return area;
        }

        private static RectTransform Stretch(string name, Transform parent, float left, float bottom, float right, float top)
        {
            RectTransform area = Area(name, parent, Vector2.zero, Vector2.zero, Vector2.zero);
            area.anchorMax = Vector2.one;
            area.pivot = new Vector2(.5f, .5f);
            area.offsetMin = new Vector2(left, bottom);
            area.offsetMax = new Vector2(-right, -top);
            return area;
        }

        internal static Text Label(string name, Transform parent, int fontSize, Color color)
        {
            Text text = Stretch(name, parent, 0f, 0f, 0f, 0f).gameObject.AddComponent<Text>();
            text.font = IslandUiArt.Serif;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = color;
            text.raycastTarget = false;
            text.supportRichText = false;
            return text;
        }

        internal static Image Rounded(RectTransform area, Color color, float radius)
        {
            const int size = 64;
            const float corner = 24f;
            if (rounded == null)
            {
                Texture2D mask = KeyGlyph.Mask(size, point =>
                {
                    const float round = corner / (size * .5f);
                    var beyond = new Vector2(Mathf.Abs(point.x) - 1f + round, Mathf.Abs(point.y) - 1f + round);
                    return Vector2.Max(beyond, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(beyond.x, beyond.y), 0f) - round;
                });
                rounded = Sprite.Create(mask, new Rect(0f, 0f, size, size), Vector2.one * .5f, 100f, 0,
                    SpriteMeshType.FullRect, Vector4.one * (corner + 1f));
                rounded.hideFlags = HideFlags.HideAndDontSave;
            }
            var image = area.gameObject.AddComponent<Image>();
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
            SetRadius(image, radius);
            return image;
        }

        private static void SetRadius(Image image, float radius) => image.pixelsPerUnitMultiplier = 25f / Mathf.Max(1f, radius);
    }
}
