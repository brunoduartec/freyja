using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    public sealed partial class IslandDialogue
    {
        private readonly struct Landmark
        {
            public readonly string Name, Description;
            public readonly Vector2 Position;
            /// <summary>Nome no mapa: deslocamento em relação ao ponto e largura.</summary>
            public readonly Rect Label;

            public Landmark(string name, string description, float x, float z,
                float labelX = 8f, float labelY = 1f, float labelWidth = 78f)
            {
                Label = new Rect(labelX, labelY, labelWidth, 25f);
                Name = name;
                Description = description;
                Position = new Vector2(x, z);
            }
        }

        // Só aparece no mapa depois que a planta ou uma visita a revela.
        private const string Mine = "Mina";

        private static readonly Landmark[] Landmarks =
        {
            new("Píer", "O ponto de desembarque fica na ponta do cais.", -37f, -55f),
            new("Cais", "Da saída do píer, o caminho sobe em direção ao largo.", -32f, -41f),
            new("Largo", "A praça fica no alto da subida do cais.", -2f, -3f, -82f, 4f),
            new("Venda", "A banca fica no lado oeste do largo.", -8f, 0f, -78f, -30f),
            new("Degraus", "A escadaria sobe do largo para a igreja.", 5.5f, 5f, 8f, -30f, 94f),
            new("Horta", "Mauro cuida dos canteiros ao lado da casa dos Neves.", -19f, 28f, 8f, -14f),
            new("Salão comunitário", "A escola e o salão ficam no lado leste do largo.", 13f, -5f, 8f, 1f, 134f),
            new("Casa dos Batista", "Ivo, Helena e Luana moram no alto da trilha a oeste do largo.", -35f, 22f, -40f, 3f, 124f),
            new("Praia", "A faixa de areia fica a leste do cais. Caranguejos se enterram na parte seca.", 17f, -36f),
            new(Mine, "A entrada fica na encosta, logo abaixo da ruína.", 6f, 38f)
        };

        // The routes are simplified from the scene roads and their navigation waypoints.
        private static readonly Vector2[][] Routes =
        {
            new Vector2[] { new(-37, -55), new(-32, -41), new(-39, -32), new(-29, -24), new(-15, -19), new(-2, -3) },
            new Vector2[] { new(-15, -19), new(6, -24), new(27, -22), new(37, -12), new(42, 12), new(29, 22), new(-2, 25) },
            new Vector2[] { new(-15, -19), new(-18, -5), new(-28, 5), new(-33, 16), new(-43, 30) },
            new Vector2[] { new(-2, -3), new(6, 0), new(7, 11), new(-2, 25), new(10, 35), new(19, 41), new(5, 50) }
        };

        // Positions of the occupied plots and the church in Ilha_Principal (world X/Z).
        private static readonly Vector2[] Roofs =
        {
            new(-26, -29), new(-27, -13), new(-35, 1), new(-22, 7),
            new(-16, 21), new(25, 12), new(16, 3), new(41, -1),
            new(34, -26), new(-5, -30), new(41, 22), new(-44, 31),
            new(-2, 25)
        };

        // A ilha fica 400 m a leste da origem da cena; o mapa conta a partir do centro dela.
        private const float IslandEast = 400f;
        private const float MapWest = -73f, MapEast = 72f, MapSouth = -69f, MapNorth = 70f;
        private static readonly Color32 PlayerInk = new Color32(135, 55, 38, 255);
        private int selectedLandmark;
        private Texture2D mapDrawing;

        private const float VisitDistance = 7f;
        // Lugares que o jogador já sabe nomear, por ter ido ou por alguém ter citado (spec 233).
        private readonly HashSet<string> namedPlaces = new() { "Píer", "Cais" };
        private readonly HashSet<string> visitedPlaces = new() { "Píer", "Cais" };

        internal void NamePlace(string place)
        {
            if (place != null) namedPlaces.Add(place);
        }

        /// <summary>Anota o lugar onde o jogador está. Verdadeiro na primeira visita.</summary>
        internal bool VisitPlace(Vector3 position)
        {
            Landmark place = FindNearestLandmark(position);
            var spot = new Vector2(position.x - IslandEast, position.z);
            if ((place.Position - spot).sqrMagnitude > VisitDistance * VisitDistance || !visitedPlaces.Add(place.Name)) return false;
            namedPlaces.Add(place.Name);
            return true;
        }

        private static string MentionedPlace(EntryId entry) => entry switch
        {
            EntryId.NextBoat => "Largo",
            EntryId.Helena => "Degraus",
            EntryId.IvoDeparture => "Horta",
            EntryId.RosaGarden => "Horta",
            EntryId.CrabPlea => "Praia",
            _ => null
        };

        private int Destination => PierObjective == null ? -1 :
            System.Array.FindIndex(Landmarks, landmark => landmark.Name == FirstMission.Place(MissionStep));

        private void SelectDestination()
        {
            int destination = Destination;
            if (destination < 0) return;
            NamePlace(Landmarks[destination].Name);
            selectedLandmark = destination;
        }

        private static Landmark FindNearestLandmark(Vector3 origin)
        {
            var position = new Vector2(origin.x - IslandEast, origin.z);
            Landmark closest = Landmarks[0];
            float distance = float.PositiveInfinity;
            foreach (Landmark landmark in Landmarks)
            {
                float candidate = (landmark.Position - position).sqrMagnitude;
                if (candidate >= distance) continue;
                closest = landmark;
                distance = candidate;
            }
            return closest;
        }

        private void DrawMap(Rect bounds)
        {
            var map = new Rect(bounds.x + 26f, bounds.y + 73f, 337f, 367f);
            int destination = Destination;
            if (Event.current.type == EventType.Repaint)
            {
                if (mapDrawing == null && Terrain.activeTerrain != null)
                    mapDrawing = BuildMapDrawing(Terrain.activeTerrain);

                Fill(map, BlueInk);
                var paper = new Rect(map.x + 1f, map.y + 1f, map.width - 2f, map.height - 2f);
                if (mapDrawing != null)
                    GUI.DrawTexture(paper, mapDrawing);
                else
                    Fill(paper, PaperLight);

                var roadInk = new Color32(135, 91, 58, 220);
                foreach (Vector2[] route in Routes)
                {
                    for (int i = 1; i < route.Length; i++)
                    {
                        Vector2 start = Project(map, route[i - 1]);
                        Vector2 end = Project(map, route[i]);
                        DrawInkLine(start, end, 3.8f, PaperLight);
                        DrawInkLine(start, end, 1.6f, roadInk);
                    }
                }

                foreach (Vector2 roof in Roofs)
                    DrawRoof(Project(map, roof));

                for (int i = 0; i < Landmarks.Length; i++)
                {
                    if (Landmarks[i].Name == Mine && !namedPlaces.Contains(Mine)) continue;
                    Vector2 point = Project(map, Landmarks[i].Position);
                    float radius = i == selectedLandmark ? 5f : 3f;
                    Fill(new Rect(point.x - radius - 1f, point.y - radius - 1f, 2f * radius + 2f, 2f * radius + 2f), PaperLight);
                    Fill(new Rect(point.x - radius, point.y - radius, 2f * radius, 2f * radius), BlueInk);
                }

                if (destination >= 0) DrawInkRing(Project(map, Landmarks[destination].Position), 11f);

                Vector3 position = player.position;
                Vector2 playerPoint = Project(map, new Vector2(position.x - IslandEast, position.z));
                Fill(new Rect(playerPoint.x - 5f, playerPoint.y - 5f, 10f, 10f), PaperLight);
                Fill(new Rect(playerPoint.x - 3.5f, playerPoint.y - 3.5f, 7f, 7f), PlayerInk);
                DrawCats(map);
            }

            GUI.Label(new Rect(map.x + 10f, map.y + 10f, 39f, 26f), "N", paperSmall);
            DrawNorthArrow(new Vector2(map.x + 31f, map.y + 29f));

            int option = 1;
            for (int i = 0; i < Landmarks.Length; i++)
            {
                Vector2 point = Project(map, Landmarks[i].Position);
                if (!namedPlaces.Contains(Landmarks[i].Name)) continue;
                Rect label = Landmarks[i].Label;
                label.position += point;
                // Do tamanho do nome, dentro do mapa e com fundo próprio sobre casas e caminhos.
                label.width = paperTabSelected.CalcSize(new GUIContent(Landmarks[i].Name)).x + 8f;
                label.x = Mathf.Min(label.x, map.xMax - label.width - 4f);
                Fill(label, MapLabelFill);
                // Passar pelo nome já mostra o lugar.
                int place = i;
                PaperOption(label, Landmarks[i].Name, selectedLandmark == i, () => selectedLandmark = place, true);
                if (screenFocus.Focused == option++) selectedLandmark = i;
            }

            var detail = new Rect(bounds.center.x + 31f, map.y + 4f, 292f, 218f);
            GUILayout.BeginArea(detail);
            GUILayout.Label(Landmarks[selectedLandmark].Name, paperHeading);
            GUILayout.Space(7f);
            GUILayout.Label(Landmarks[selectedLandmark].Description, paperBody);
            GUILayout.EndArea();

            Fill(new Rect(detail.x + 4f, map.yMax - 88f, 8f, 8f), PlayerInk);
            GUI.Label(new Rect(detail.x + 21f, map.yMax - 96f, 155f, 22f), "Sua posição", paperSmall);
            if (destination >= 0)
            {
                if (Event.current.type == EventType.Repaint) DrawInkRing(new Vector2(detail.x + 8f, map.yMax - 106f), 6f);
                GUI.Label(new Rect(detail.x + 21f, map.yMax - 118f, 155f, 22f), "Destino", paperSmall);
            }
            DrawCatLegend(new Vector2(detail.xMax - 146f, map.yMax - 118f));
            var cats = new Rect(detail.x, map.yMax - 66f, 200f, 30f);
            PaperOption(cats, catsShown ? "Esconder gatos" : "Mostrar gatos", false, () => ShowCats(!catsShown));
            if (!IslandInput.GamepadActive)
                KeyGlyph.Draw(new Vector2(cats.xMax - 32f, cats.y + 4f), 22f, IslandInput.Button.Cats);
            PaperOption(new Rect(detail.x, map.yMax - 34f, 200f, 34f), "‹  Voltar ao caderno", false,
                () => SelectNotebookView(NotebookView.Questions));
        }

        private static readonly Color MapLabelFill = new Color32(226, 226, 209, 235);

        private int NamedPlacesBefore(int landmark)
        {
            int count = 0;
            for (int i = 0; i < landmark; i++)
                if (namedPlaces.Contains(Landmarks[i].Name)) count++;
            return count;
        }

        private static void DrawNorthArrow(Vector2 foot)
        {
            if (Event.current.type != EventType.Repaint) return;
            Vector2 tip = foot + Vector2.down * 14f;
            DrawInkLine(foot, tip, 1.5f, BlueInk);
            DrawInkLine(tip, tip + new Vector2(-4f, 5f), 1.5f, BlueInk);
            DrawInkLine(tip, tip + new Vector2(4f, 5f), 1.5f, BlueInk);
        }

        private static Texture2D BuildMapDrawing(Terrain terrain)
        {
            Rect worldBounds = Rect.MinMaxRect(IslandEast + MapWest, MapSouth, IslandEast + MapEast, MapNorth);
            const int size = 288;
            var heights = new float[size * size];
            var pixels = new Color32[heights.Length];
            var sea = new Color32(218, 223, 214, 255);
            var shallows = new Color32(179, 199, 195, 255);
            var shoreline = new Color32(92, 126, 132, 255);
            var beach = new Color32(241, 223, 181, 255);
            var highland = new Color32(207, 194, 155, 255);
            var contour = new Color32(155, 145, 112, 255);
            Vector3 origin = terrain.transform.position;
            Vector3 extent = terrain.terrainData.size;

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float worldX = Mathf.Lerp(worldBounds.xMin, worldBounds.xMax, x / (size - 1f));
                float worldZ = Mathf.Lerp(worldBounds.yMin, worldBounds.yMax, y / (size - 1f));
                bool inside = worldX >= origin.x && worldX <= origin.x + extent.x &&
                    worldZ >= origin.z && worldZ <= origin.z + extent.z;
                heights[y * size + x] = inside ? terrain.SampleHeight(new Vector3(worldX, 0f, worldZ)) + origin.y : -4f;
            }

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int index = y * size + x;
                float height = heights[index];
                float left = heights[y * size + Mathf.Max(0, x - 1)];
                float below = heights[Mathf.Max(0, y - 1) * size + x];
                if (height <= 0f)
                {
                    float depth = Mathf.InverseLerp(-3f, 0f, height);
                    pixels[index] = left > 0f || below > 0f ? shoreline : Color32.Lerp(sea, shallows, depth);
                    continue;
                }

                int band = Mathf.FloorToInt(height / 3f);
                bool crossesContour = band > 0 &&
                    (band != Mathf.FloorToInt(left / 3f) || band != Mathf.FloorToInt(below / 3f));
                Color32 ground = Color32.Lerp(beach, highland, height / 21f);
                pixels[index] = left <= 0f || below <= 0f ? shoreline :
                    crossesContour ? Color32.Lerp(ground, contour, 0.6f) : ground;
            }

            var drawing = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Ilha Principal – croqui",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            IslandUiArt.Tone(pixels);
            drawing.SetPixels32(pixels);
            drawing.Apply(false, true);
            return drawing;
        }

        private static Vector2 Project(Rect map, Vector2 position) => new(
            Mathf.Lerp(map.x + 1f, map.xMax - 1f, Mathf.InverseLerp(MapWest, MapEast, position.x)),
            Mathf.Lerp(map.yMax - 1f, map.y + 1f, Mathf.InverseLerp(MapSouth, MapNorth, position.y)));

        private static void DrawRoof(Vector2 position)
        {
            var roof = new Vector2(position.x, position.y - 6f);
            var left = new Vector2(position.x - 6f, position.y);
            var right = new Vector2(position.x + 6f, position.y);
            var ink = new Color32(93, 76, 56, 245);
            Fill(new Rect(position.x - 4.5f, position.y, 9f, 6f), ink);
            Fill(new Rect(position.x - 3.3f, position.y + 1f, 6.6f, 3.5f), PaperLight);
            DrawInkLine(left, roof, 1.8f, ink);
            DrawInkLine(roof, right, 1.8f, ink);
        }

        private static void DrawInkRing(Vector2 center, float radius)
        {
            const int sides = 16;
            Vector2 previous = center + Vector2.right * radius;
            for (int i = 1; i <= sides; i++)
            {
                float angle = i * 2f * Mathf.PI / sides;
                Vector2 next = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                DrawInkLine(previous, next, 2f, PlayerInk);
                previous = next;
            }
        }

        private static void DrawInkLine(Vector2 start, Vector2 end, float width, Color color)
        {
            Vector2 direction = end - start;
            Matrix4x4 matrix = GUI.matrix;
            Quaternion rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            GUI.matrix = matrix * Matrix4x4.TRS(start, rotation, Vector3.one);
            Fill(new Rect(0f, -width / 2f, direction.magnitude, width), color);
            GUI.matrix = matrix;
        }
    }
}
