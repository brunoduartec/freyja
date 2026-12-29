using UnityEngine;
using UnityEngine.UI;

namespace Freyja.Prototype.Missions
{
    /// <summary>Contador do desafio em andamento e faixa de vitória, no alto da tela (spec 243).</summary>
    internal sealed class MissionHud
    {
        private const float Height = 52f, IconSize = 40f, Pad = 14f, WarningSeconds = 10f;
        // Dentro de uma construção o alto da tela já mostra o nome do lugar.
        private const float Top = -20f, UnderPlace = -68f;
        private static readonly Color Warning = new Color32(243, 126, 86, 255);
        private static readonly Color Gold = new Color32(243, 196, 104, 255);

        private readonly RectTransform bounds, banner;
        private readonly CanvasGroup group, bannerGroup;
        private readonly RawImage icon;
        private readonly Text text, title, detail;
        private readonly Image rail, bar;
        private string shownIcon, shownText;
        private float pop;

        internal MissionHud(Transform parent)
        {
            bounds = HudPlate.Area("Desafio", parent, new Vector2(.5f, 1f), new Vector2(0f, Top), new Vector2(200f, Height));
            group = Quiet(bounds);
            HudPlate.Rounded(bounds, HudPlate.Fill, 5f);
            icon = HudPlate.Area("Ícone", bounds, new Vector2(0f, .5f), new Vector2(Pad, 2f), Vector2.one * IconSize).gameObject.AddComponent<RawImage>();
            icon.raycastTarget = false;
            icon.enabled = false;
            text = HudPlate.Label("Texto", bounds, 24, HudPlate.Ink);
            rail = Bar("Trilho", new Color(HudPlate.Ink.r, HudPlate.Ink.g, HudPlate.Ink.b, .2f));
            bar = Bar("Barra", Gold);
            bounds.gameObject.SetActive(false);

            banner = HudPlate.Area("Vitória", parent, new Vector2(.5f, 1f), new Vector2(0f, -118f), new Vector2(460f, 86f));
            bannerGroup = Quiet(banner);
            HudPlate.Rounded(banner, HudPlate.Fill, 6f);
            title = HudPlate.Label("Título", banner, 33, Gold);
            title.rectTransform.offsetMin = new Vector2(0f, 26f);
            detail = HudPlate.Label("Detalhe", banner, 19, HudPlate.Ink);
            detail.rectTransform.offsetMax = new Vector2(0f, -44f);
            banner.gameObject.SetActive(false);
        }

        internal void Refresh(MissionBoard board, bool exploring, bool indoors)
        {
            MissionMeter? now = board != null && board.isActiveAndEnabled ? board.Meter : null;
            if (bounds.gameObject.activeSelf != now.HasValue) bounds.gameObject.SetActive(now.HasValue);
            if (now is MissionMeter meter) Show(meter, exploring, indoors);

            bool won = board != null && board.BannerVisible && exploring;
            if (banner.gameObject.activeSelf != won) banner.gameObject.SetActive(won);
            if (!won) return;
            float t = board.BannerShare, enter = Mathf.Clamp01(t * 9f), leave = Mathf.Clamp01((1f - t) * 6f);
            title.text = board.BannerTitle;
            detail.text = board.BannerDetail;
            float width = Mathf.Max(title.preferredWidth, detail.preferredWidth) + 64f;
            banner.sizeDelta = new Vector2(width, 86f);
            // Entra passando um pouco do tamanho e assenta.
            banner.localScale = Vector3.one * (Mathf.Sin(enter * Mathf.PI * .62f) / Mathf.Sin(Mathf.PI * .62f));
            bannerGroup.alpha = Mathf.Min(enter * 2f, leave);
        }

        private void Show(MissionMeter meter, bool exploring, bool indoors)
        {
            group.alpha = exploring ? 1f : .45f;
            bounds.anchoredPosition = new Vector2(0f, indoors ? UnderPlace : Top);
            if (meter.Icon != shownIcon)
            {
                shownIcon = meter.Icon;
                icon.texture = shownIcon != null ? Resources.Load<Texture2D>("IslandUI/" + shownIcon) : null;
                icon.enabled = icon.texture != null;
            }
            bool timed = meter.Seconds >= 0f;
            string words = timed ? meter.Text + "   " + CrabCounter.Clock(Mathf.CeilToInt(meter.Seconds)) : meter.Text;
            if (words != shownText)
            {
                if (shownText != null && !timed) pop = 1f;
                shownText = words;
                text.text = words;
            }
            pop = Mathf.MoveTowards(pop, 0f, Time.unscaledDeltaTime * 4f);
            text.rectTransform.localScale = Vector3.one * (1f + .16f * pop);
            float left = icon.enabled ? Pad + IconSize + 8f : Pad;
            text.rectTransform.offsetMin = new Vector2(left, 2f);
            text.rectTransform.offsetMax = new Vector2(-Pad, 0f);
            bounds.sizeDelta = new Vector2(Mathf.Ceil(left + text.preferredWidth + Pad), Height);

            bool hurry = timed && meter.Seconds <= WarningSeconds;
            text.color = hurry ? Warning : HudPlate.Ink;
            bar.color = hurry ? Warning : Gold;
            rail.enabled = bar.enabled = meter.Share >= 0f;
            float room = bounds.sizeDelta.x - 2f * Pad;
            rail.rectTransform.sizeDelta = new Vector2(room, 3f);
            bar.rectTransform.sizeDelta = new Vector2(room * Mathf.Clamp01(meter.Share), 3f);
        }

        internal void Hide()
        {
            bounds.gameObject.SetActive(false);
            banner.gameObject.SetActive(false);
        }

        private static CanvasGroup Quiet(RectTransform area)
        {
            var group = area.gameObject.AddComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;
            return group;
        }

        private Image Bar(string name, Color color)
        {
            var image = HudPlate.Area(name, bounds, Vector2.zero, new Vector2(Pad, 6f), new Vector2(10f, 3f)).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
    }
}
