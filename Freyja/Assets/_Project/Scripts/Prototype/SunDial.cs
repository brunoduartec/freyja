using Freyja.Environment;
using UnityEngine;
using UnityEngine.UI;

namespace Freyja.Prototype
{
    /// <summary>
    /// Relógio do HUD (spec 241): o sol percorre o arco do amanhecer ao pôr do sol, com as 18h marcadas.
    /// O dia e a hora continuam escritos embaixo.
    /// </summary>
    internal sealed class SunDial
    {
        private const float Width = 172f, Height = 92f, WarningHeight = 114f;
        private const float Radius = 41f, HorizonDepth = 55f;
        private const float WarningHour = CoastalDayNight.DayEnd - .5f;
        private static readonly Color Gold = new Color32(243, 196, 104, 255);
        private static readonly Color Dusk = new Color32(243, 146, 86, 255);
        private static readonly Color Ahead = new Color(HudPlate.Ink.r, HudPlate.Ink.g, HudPlate.Ink.b, .55f);

        private static Sprite track, walked, sun;

        private readonly RectTransform bounds;
        private readonly CanvasGroup group;
        private readonly Image ahead, behind, disc;
        private readonly Text label, warning;
        private int shownDay, shownMinute = -1;

        internal SunDial(Transform parent)
        {
            bounds = HudPlate.Area("Relógio", parent, Vector2.one, new Vector2(-22f, -20f), new Vector2(Width, Height));
            group = bounds.gameObject.AddComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;
            HudPlate.Rounded(bounds, HudPlate.Fill, 5f);

            track ??= Arc(true);
            walked ??= Arc(false);
            sun ??= Picture(KeyGlyph.Mask(64, SunShape));
            ahead = Picture("Arco", track, new Vector2(0f, -HorizonDepth + Radius * .5f), new Vector2(Radius * 2f, Radius), Ahead);
            behind = Picture("Percorrido", walked, ahead.rectTransform.anchoredPosition, ahead.rectTransform.sizeDelta, Gold);
            behind.type = Image.Type.Filled;
            behind.fillMethod = Image.FillMethod.Radial180;
            behind.fillOrigin = (int)Image.Origin180.Bottom;
            behind.fillClockwise = true;
            Picture("Horizonte", null, new Vector2(0f, -HorizonDepth - .75f), new Vector2(Radius * 2f + 34f, 1.5f), Ahead);
            Picture("Marca das 18h", null, new Vector2(Radius, -HorizonDepth), new Vector2(2f, 9f), HudPlate.Ink);
            disc = Picture("Sol", sun, Vector2.zero, new Vector2(24f, 24f), Gold);

            Text end = HudPlate.Label("18h", bounds, 15, HudPlate.Ink);
            end.text = "18h";
            Place(end, new Vector2(Radius + 21f, -HorizonDepth + 10f), new Vector2(34f, 18f));
            label = HudPlate.Label("Dia e hora", bounds, 22, HudPlate.Ink);
            Place(label, new Vector2(0f, -HorizonDepth - 19f), new Vector2(Width, 28f));
            warning = HudPlate.Label("Aviso do anoitecer", bounds, 18, Dusk);
            Place(warning, new Vector2(0f, -HorizonDepth - 42f), new Vector2(Width, 24f));
            warning.text = "Anoitecendo";
            bounds.gameObject.SetActive(false);
        }

        /// <summary>0 no amanhecer, 1 no pôr do sol. À noite fica na ponta mais próxima.</summary>
        internal static float Progress(float hour) => Mathf.InverseLerp(CoastalDayNight.DayStart, CoastalDayNight.DayEnd, hour);

        internal static bool IsDay(float hour) => hour >= CoastalDayNight.DayStart && hour < CoastalDayNight.DayEnd;

        internal static bool IsEnding(float hour) => IsDay(hour) && hour >= WarningHour;

        /// <summary>Posição do sol em relação ao meio do horizonte, com raio 1.</summary>
        internal static Vector2 Position(float progress) =>
            new Vector2(-Mathf.Cos(progress * Mathf.PI), Mathf.Sin(progress * Mathf.PI));

        internal void Refresh(bool visible, int day, float hour)
        {
            if (bounds.gameObject.activeSelf != visible) bounds.gameObject.SetActive(visible);
            if (!visible) return;

            int minute = Mathf.FloorToInt(hour * 60f);
            if (minute == shownMinute && day == shownDay) return;
            shownMinute = minute;
            shownDay = day;

            float progress = Progress(hour);
            bool ending = IsEnding(hour);
            behind.enabled = disc.enabled = IsDay(hour);
            behind.fillAmount = progress;
            behind.color = disc.color = ending ? Dusk : Gold;
            disc.rectTransform.anchoredPosition = Position(progress) * (Radius * .96f) + new Vector2(0f, -HorizonDepth);
            warning.enabled = ending;
            bounds.sizeDelta = new Vector2(Width, ending ? WarningHeight : Height);
            label.text = $"Dia {day} · {minute / 60:00}:{minute % 60:00}";
        }

        private Image Picture(string name, Sprite sprite, Vector2 position, Vector2 size, Color color)
        {
            RectTransform area = HudPlate.Area(name, bounds, new Vector2(.5f, 1f), position, size);
            area.pivot = new Vector2(.5f, .5f);
            var image = area.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void Place(Text text, Vector2 position, Vector2 size)
        {
            RectTransform area = text.rectTransform;
            area.anchorMin = area.anchorMax = new Vector2(.5f, 1f);
            area.pivot = new Vector2(.5f, .5f);
            area.anchoredPosition = position;
            area.sizeDelta = size;
        }

        // O que falta do dia é tracejado; o que já passou é linha cheia por cima.
        private static Sprite Arc(bool dashed)
        {
            const int height = 128;
            const float line = 5f, dashes = 19f;
            return Picture(KeyGlyph.Mask(height * 2, height, point =>
            {
                // A máscara mede de -1 a 1 na altura: o centro do arco fica no meio da borda de baixo.
                var fromCenter = new Vector2(point.x * .5f, (point.y + 1f) * .5f);
                float edge = Mathf.Abs(fromCenter.magnitude - 1f + line / height) - line * .5f / height;
                if (dashed)
                {
                    float along = Mathf.Atan2(fromCenter.y, fromCenter.x) / Mathf.PI * dashes;
                    if (Mathf.Repeat(along, 1f) > .58f) return 1f;
                }
                return edge * 2f;
            }));
        }

        private static float SunShape(Vector2 point)
        {
            float shape = point.magnitude - .52f;
            for (int ray = 0; ray < 8; ray++)
            {
                float angle = ray * Mathf.PI / 4f;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                shape = Mathf.Min(shape, KeyGlyph.Segment(point, direction * .7f, direction * .88f) - .065f);
            }
            return shape;
        }

        private static Sprite Picture(Texture2D mask)
        {
            Sprite picture = Sprite.Create(mask, new Rect(0f, 0f, mask.width, mask.height), Vector2.one * .5f, 100f, 0, SpriteMeshType.FullRect);
            picture.hideFlags = HideFlags.HideAndDontSave;
            return picture;
        }
    }
}
