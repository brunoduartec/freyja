using UnityEngine;

namespace Freyja.Prototype
{
    // Os gatos da ilha no mapa do caderno (spec 241). G abre o mapa já com eles; no mapa há uma opção igual.
    public sealed partial class IslandDialogue
    {
        private static readonly (string Name, string Symbol, Color32 Ink)[] CatPins =
        {
            (CatWander.Salim, "S", new Color32(145, 67, 30, 255)),
            (CatWander.Rute, "R", new Color32(38, 35, 46, 255)),
            (CatWander.Tonho, "To", new Color32(245, 236, 214, 255)),
            (CatWander.Tina, "Ti", new Color32(94, 57, 41, 255))
        };

        private readonly CatWander[] catsOnMap = new CatWander[CatPins.Length];
        private bool catsShown;
        private GUIStyle catPinLabel;

        private void ShowCats(bool shown)
        {
            catsShown = shown;
            if (!shown) return;

            System.Array.Clear(catsOnMap, 0, catsOnMap.Length);
            foreach (CatWander cat in FindObjectsByType<CatWander>(FindObjectsSortMode.None))
                for (int i = 0; i < CatPins.Length; i++)
                    if (cat.name == CatPins[i].Name) catsOnMap[i] = cat;
        }

        /// <summary>G com o caderno aberto: vai ao mapa dos gatos ou, se ele já está à vista, fecha.</summary>
        private void ToggleCatsOnMap()
        {
            if (notebookView == NotebookView.Map && catsShown)
            {
                ClosePanel();
                return;
            }
            ShowCats(true);
            if (notebookView != NotebookView.Map) SelectNotebookView(NotebookView.Map);
        }

        /// <summary>Verdadeiro se algum gato à vista no mapa está encoberto pelo relevo.</summary>
        private bool DrawCats(Rect map)
        {
            bool anyCovered = false;
            if (!catsShown) return false;
            for (int i = 0; i < CatPins.Length; i++)
            {
                CatWander cat = catsOnMap[i];
                if (cat == null || !cat.isActiveAndEnabled) continue;
                Vector2 point = OnMap(map, cat.transform.position, out bool covered);
                if (covered) DrawDashes(point, 13f);
                DrawCatPin(point, CatPins[i].Ink, CatPins[i].Symbol);
                anyCovered |= covered;
            }
            return anyCovered;
        }

        /// <summary>Duas linhas de gatos acima de <paramref name="foot"/>. Devolve a altura onde começam.</summary>
        private float DrawCatLegend(Vector2 foot)
        {
            float top = foot.y - 46f;
            for (int i = 0; i < CatPins.Length; i++)
            {
                var row = new Vector2(foot.x + i % 2 * 88f, top + i / 2 * 22f);
                DrawCatPin(row + new Vector2(9f, 11f), CatPins[i].Ink, CatPins[i].Symbol);
                GUI.Label(new Rect(row.x + 23f, row.y, 62f, 22f), CatPins[i].Name, paperSmall);
            }
            return top;
        }

        private void DrawCatPin(Vector2 center, Color32 ink, string symbol)
        {
            const float size = 17f;
            catPinLabel ??= new GUIStyle(paperSmall)
            {
                alignment = TextAnchor.MiddleCenter, fontSize = 12, fontStyle = FontStyle.Bold, wordWrap = false,
                padding = new RectOffset()
            };
            var box = new Rect(center.x - size * .5f, center.y - size * .5f, size, size);
            Fill(box, PaperLight);
            Fill(new Rect(box.x + 1f, box.y + 1f, size - 2f, size - 2f), BlueInk);
            Fill(new Rect(box.x + 2f, box.y + 2f, size - 4f, size - 4f), ink);
            IslandUiArt.SetInk(catPinLabel, ink.r > 210 ? BlueInk : PaperLight);
            GUI.Label(box, symbol, catPinLabel);
        }
    }
}
