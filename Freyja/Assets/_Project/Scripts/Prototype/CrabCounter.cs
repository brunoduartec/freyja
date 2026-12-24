using UnityEngine;
using UnityEngine.UI;

namespace Freyja.Prototype
{
    /// <summary>
    /// Contador e cronômetro da coleta de caranguejos (spec 243), no alto da tela. Completa a coleta, a mesma placa
    /// lembra aonde voltar.
    /// </summary>
    internal sealed class CrabCounter
    {
        private const float Width = 232f, Height = 56f;
        private const float WarningSeconds = 10f;
        private static readonly Color Warning = new Color32(243, 126, 86, 255);
        private static readonly Color Gold = new Color32(243, 196, 104, 255);

        private readonly RectTransform bounds;
        private readonly CanvasGroup group;
        private readonly Text count, time;
        private readonly Image left;
        private readonly HudPlate errand;
        private int shownCount = -1, shownSecond = -1;
        private float pop;

        internal CrabCounter(Transform parent)
        {
            bounds = HudPlate.Area("Caranguejos", parent, new Vector2(.5f, 1f), new Vector2(0f, -20f), new Vector2(Width, Height));
            group = bounds.gameObject.AddComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;
            HudPlate.Rounded(bounds, HudPlate.Fill, 5f);

            var icon = HudPlate.Area("Ícone", bounds, new Vector2(0f, .5f), new Vector2(12f, 2f), new Vector2(46f, 46f))
                .gameObject.AddComponent<RawImage>();
            icon.texture = Resources.Load<Texture2D>("IslandUI/CrabCounter");
            icon.raycastTarget = false;
            count = Figure("Contagem", new Vector2(62f, 2f), 62f);
            time = Figure("Tempo", new Vector2(140f, 2f), 80f);
            Bar("Trilho", new Color(HudPlate.Ink.r, HudPlate.Ink.g, HudPlate.Ink.b, .2f));
            left = Bar("Tempo restante", Gold);
            bounds.gameObject.SetActive(false);
            errand = new HudPlate(parent, "Volta a Tomás", new Vector2(.5f, 1f), new Vector2(0f, -20f), 40f, 22);
        }

        internal void Refresh(CrabHunt hunt, bool exploring, bool indoors)
        {
            bool running = hunt != null && hunt.Running;
            // Fica à vista também com o menu aberto por cima: o tempo está parado, não perdido.
            if (bounds.gameObject.activeSelf != running)
            {
                bounds.gameObject.SetActive(running);
                shownCount = shownSecond = -1;
                pop = 0f;
            }
            errand.Refresh(hunt != null && hunt.Stage == CrabChallenge.Stage.Full && hunt.NearShore && !indoors
                ? $"{hunt.Goal}/{hunt.Goal}  ·  Volte a Tomás" : null, exploring);
            if (!running) return;

            group.alpha = exploring ? 1f : .45f;
            if (hunt.Caught != shownCount)
            {
                if (shownCount >= 0) pop = 1f;
                shownCount = hunt.Caught;
                count.text = $"{shownCount}/{hunt.Goal}";
            }
            pop = Mathf.MoveTowards(pop, 0f, Time.unscaledDeltaTime * 4f);
            count.rectTransform.localScale = Vector3.one * (1f + .3f * pop);

            int second = Mathf.CeilToInt(hunt.Remaining);
            if (second != shownSecond)
            {
                shownSecond = second;
                time.text = Clock(second);
                time.color = second <= WarningSeconds ? Warning : HudPlate.Ink;
                left.color = second <= WarningSeconds ? Warning : Gold;
            }
            left.rectTransform.sizeDelta = new Vector2((Width - 24f) * Mathf.Clamp01(hunt.Remaining / hunt.Settings.Seconds), 3f);
        }

        internal static string Clock(int seconds) => $"{seconds / 60}:{seconds % 60:00}";

        internal void Hide()
        {
            bounds.gameObject.SetActive(false);
            errand.Hide();
        }

        private Text Figure(string name, Vector2 position, float width)
        {
            RectTransform area = HudPlate.Area(name, bounds, new Vector2(0f, .5f), position, new Vector2(width, Height));
            area.pivot = new Vector2(.5f, .5f);
            area.anchoredPosition = position + new Vector2(width * .5f, 0f);
            return HudPlate.Label("Texto", area, 31, HudPlate.Ink);
        }

        private Image Bar(string name, Color color)
        {
            var bar = HudPlate.Area(name, bounds, Vector2.zero, new Vector2(12f, 6f), new Vector2(Width - 24f, 3f))
                .gameObject.AddComponent<Image>();
            bar.color = color;
            bar.raycastTarget = false;
            return bar;
        }
    }
}
