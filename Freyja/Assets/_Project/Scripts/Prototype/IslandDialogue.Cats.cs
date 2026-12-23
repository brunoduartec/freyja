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

        private void DrawCats(Rect map)
        {
            if (!catsShown) return;
            for (int i = 0; i < CatPins.Length; i++)
            {
                CatWander cat = catsOnMap[i];
                if (cat == null || !cat.isActiveAndEnabled) continue;
                Vector3 position = cat.transform.position;
                Vector2 point = Project(map, new Vector2(position.x - IslandEast, position.z));
                point.x = Mathf.Clamp(point.x, map.x + 11f, map.xMax - 11f);
                point.y = Mathf.Clamp(point.y, map.y + 11f, map.yMax - 11f);
                DrawCatPin(point, CatPins[i].Ink, CatPins[i].Symbol);
            }
        }

        private void DrawCatLegend(Vector2 corner)
        {
            if (!catsShown) return;
            for (int i = 0; i < CatPins.Length; i++)
            {
                var row = new Vector2(corner.x + i % 2 * 72f, corner.y + i / 2 * 22f);
                if (Event.current.type == EventType.Repaint)
                    DrawCatPin(row + new Vector2(8f, 11f), CatPins[i].Ink, CatPins[i].Symbol);
                GUI.Label(new Rect(row.x + 21f, row.y, 52f, 22f), CatPins[i].Name, paperSmall);
            }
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
