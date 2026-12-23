using UnityEngine;

namespace Freyja.Prototype
{
    public sealed partial class IslandDialogue
    {
        private static readonly (string Name, string Symbol, Color32 Ink)[] CatPins =
        {
            (CatWander.Salim, "S", new Color32(145, 67, 30, 255)),
            (CatWander.Rute, "R", new Color32(38, 35, 46, 255)),
            (CatWander.Tonho, "To", new Color32(245, 236, 214, 255)),
            (CatWander.Tina, "Ti", new Color32(94, 57, 41, 255))
        };

        private static readonly (string Label, Vector2 World)[] CatMapLandmarks =
        {
            ("Igreja", new Vector2(395f, 24f)),
            ("Largo", new Vector2(395f, 1f)),
            ("Padaria", new Vector2(410f, -24f)),
            ("Cais", new Vector2(371f, -47f))
        };

        private static readonly Color32 CatMapPlayerInk = new Color32(24, 93, 132, 255);
        private readonly CatWander[] catsOnMap = new CatWander[CatPins.Length];
        private bool catMinimapOpen;
        private Texture2D catMinimapDrawing;
        private Rect catMapWorld;
        private GUIStyle catPinLabel;

        private void ToggleCatMinimap()
        {
            catMinimapOpen = !catMinimapOpen;
            if (!catMinimapOpen) return;

            System.Array.Clear(catsOnMap, 0, catsOnMap.Length);
            foreach (CatWander cat in FindObjectsByType<CatWander>(FindObjectsSortMode.None))
            {
                for (int i = 0; i < CatPins.Length; i++)
                {
                    if (cat.name == CatPins[i].Name)
                        catsOnMap[i] = cat;
                }
            }
        }

        private void DrawCatMinimap()
        {
            if (Event.current.type != EventType.Repaint || gameObject.scene.name != "Ilha_Principal")
                return;

            InitializeNotebookStyles();
            if (!catMinimapOpen)
            {
                Fill(new Rect(20f, 18f, 87f, 24f), PaperLight);
                GUI.Label(new Rect(27f, 18f, 78f, 24f), "[G] Gatos", paperSmall);
                return;
            }

            if (catMinimapDrawing == null)
            {
                Terrain terrain = Terrain.activeTerrain;
                if (terrain == null) return;
                Vector3 origin = terrain.GetPosition();
                Vector3 size = terrain.terrainData.size;
                catMapWorld = new Rect(origin.x, origin.z, size.x, size.z);
                catMinimapDrawing = BuildMapDrawing(terrain, catMapWorld);
            }

            catPinLabel ??= new GUIStyle(paperSmall)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 10,
                fontStyle = FontStyle.Bold
            };

            var panel = new Rect(20f, 18f, 238f, 354f);
            var map = new Rect(panel.x + 11f, panel.y + 37f, 216f, 252f);
            Fill(new Rect(panel.x + 2f, panel.y + 3f, panel.width, panel.height), new Color(0f, 0f, 0f, 0.31f));
            Fill(panel, BlueInk);
            Fill(new Rect(panel.x + 1f, panel.y + 1f, panel.width - 2f, panel.height - 2f), PaperLight);
            GUI.Label(new Rect(panel.x + 10f, panel.y + 2f, 170f, 31f), "Gatos da ilha", paperHeading);
            GUI.Label(new Rect(panel.xMax - 32f, panel.y + 6f, 28f, 22f), "[G]", paperSmall);
            Fill(new Rect(map.x - 1f, map.y - 1f, map.width + 2f, map.height + 2f), BlueInk);
            GUI.DrawTexture(map, catMinimapDrawing);

            foreach (Vector2[] route in Routes)
            {
                for (int i = 1; i < route.Length; i++)
                    DrawInkLine(ProjectCatMap(map, RouteWorld(route[i - 1])),
                        ProjectCatMap(map, RouteWorld(route[i])), 1.1f, new Color32(139, 103, 68, 185));
            }

            foreach (var landmark in CatMapLandmarks)
            {
                Vector2 point = ProjectCatMap(map, landmark.World);
                GUI.Label(new Rect(point.x + 6f, point.y - 10f, 75f, 20f), landmark.Label, paperSmall);
            }
            GUI.Label(new Rect(map.x + 7f, map.y + 4f, 34f, 21f), "N", paperSmall);
            DrawNorthArrow(new Vector2(map.x + 27f, map.y + 22f));

            Vector2 playerPin = ProjectCatMap(map, WorldXZ(player.position));
            DrawCatMapPin(playerPin, CatMapPlayerInk, "+", 20f);
            DrawCatLegend(map.x, map.yMax + 9f, CatMapPlayerInk, "+", "Você");
            for (int i = 0; i < CatPins.Length; i++)
            {
                var pin = CatPins[i];
                CatWander cat = catsOnMap[i];
                if (cat != null && cat.isActiveAndEnabled)
                    DrawCatMapPin(ProjectCatMap(map, WorldXZ(cat.transform.position)), pin.Ink, pin.Symbol, 15f);
                int slot = i + 1;
                DrawCatLegend(map.x + (slot % 2) * 105f, map.yMax + 9f + (slot / 2) * 17f,
                    pin.Ink, pin.Symbol, pin.Name);
            }
        }

        private Vector2 RouteWorld(Vector2 route) => new(route.x + catMapWorld.center.x, route.y);

        private Vector2 ProjectCatMap(Rect map, Vector2 world) => new(
            Mathf.Clamp(map.x + map.width * Mathf.InverseLerp(catMapWorld.xMin, catMapWorld.xMax, world.x),
                map.x + 10f, map.xMax - 10f),
            Mathf.Clamp(map.yMax - map.height * Mathf.InverseLerp(catMapWorld.yMin, catMapWorld.yMax, world.y),
                map.y + 10f, map.yMax - 10f));

        private static Vector2 WorldXZ(Vector3 position) => new(position.x, position.z);

        private void DrawCatMapPin(Vector2 center, Color32 ink, string symbol, float diameter)
        {
            var box = new Rect(center.x - diameter * 0.5f, center.y - diameter * 0.5f, diameter, diameter);
            Fill(box, PaperLight);
            Fill(new Rect(box.x + 2f, box.y + 2f, diameter - 4f, diameter - 4f), BlueInk);
            Fill(new Rect(box.x + 3f, box.y + 3f, diameter - 6f, diameter - 6f), ink);
            catPinLabel.normal.textColor = IslandUiArt.Tone(ink.r > 210 ? BlueInk : PaperLight);
            GUI.Label(box, symbol, catPinLabel);
        }

        private void DrawCatLegend(float x, float y, Color32 ink, string symbol, string label)
        {
            DrawCatMapPin(new Vector2(x + 8f, y), ink, symbol, 15f);
            GUI.Label(new Rect(x + 20f, y - 9f, 90f, 18f), label, paperSmall);
        }
    }
}
