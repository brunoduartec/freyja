using UnityEngine;

namespace Freyja.Prototype
{
    public sealed partial class IslandDialogue
    {
        private readonly struct Landmark
        {
            public readonly string Name, Description;
            public readonly Vector2 Position;

            public Landmark(string name, string description, float x, float z)
            {
                Name = name;
                Description = description;
                Position = new Vector2(x, z);
            }
        }

        private static readonly Landmark[] Landmarks =
        {
            new("Píer", "O ponto de desembarque fica na ponta do cais.", -37f, -55f),
            new("Cais", "Da saída do píer, o caminho sobe em direção ao largo.", -32f, -41f),
            new("Largo", "A praça fica no alto da subida do cais.", -2f, -3f),
            new("Venda", "A banca fica no lado oeste do largo.", -8f, 0f),
            new("Degraus", "Os degraus de pedra ficam a leste do largo.", 11f, 3f)
        };

        private static readonly Vector2[] Coast =
        {
            new(-58, 70), new(-62, 44), new(-56, 24), new(-61, 9), new(-48, -3),
            new(-47, -19), new(-39, -25), new(-32, -37), new(-17, -43),
            new(-7, -37), new(10, -42), new(25, -35), new(36, -19), new(52, -14),
            new(62, 8), new(58, 29), new(49, 50), new(43, 70)
        };

        private static readonly Vector2[] MainRoute =
        {
            new(-37, -55), new(-32, -41), new(-25, -34), new(-21, -26),
            new(-13, -20), new(-15, -13), new(-8, -8), new(-2, -3)
        };

        private int selectedLandmark;

        private static Landmark FindNearestLandmark(Vector3 origin)
        {
            var position = new Vector2(origin.x, origin.z);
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
            var map = new Rect(bounds.x + 24f, bounds.y + 68f, 510f, 370f);
            Fill(map, new Color32(239, 225, 194, 255));
            var border = new Color32(98, 120, 121, 145);
            Fill(new Rect(map.x, map.y, map.width, 1f), border);
            Fill(new Rect(map.x, map.yMax, map.width, 1f), border);
            GUI.Label(new Rect(map.x + 10f, map.y + 9f, 42f, 25f), "N ↑", paperHeading);

            if (Event.current.type == EventType.Repaint)
            {
                for (int i = 1; i < Coast.Length; i++)
                {
                    Vector2 start = Project(map, Coast[i - 1]);
                    Vector2 end = Project(map, Coast[i]);
                    DrawInkLine(start, end, 1.8f, BlueInk);
                    DrawInkLine(start + Vector2.down * -5f, end + Vector2.down * -5f, 1f, border);
                }
                for (int i = 1; i < MainRoute.Length; i++)
                    DrawInkLine(Project(map, MainRoute[i - 1]), Project(map, MainRoute[i]), 2.5f, BlueInk);

                for (int i = 0; i < 12; i++)
                {
                    float y = map.y + 34f + i * 14f;
                    float x = map.x + 263f + ((i * 23) % 49) - i * 5f;
                    DrawInkLine(new Vector2(x - 72f, y + 16f), new Vector2(x - 29f, y - 4f), 1f, border);
                    DrawInkLine(new Vector2(x + 16f, y + 10f), new Vector2(x + 75f, y + 33f), 1f, border);
                    DrawInkLine(new Vector2(map.x + 20f + i * 11f, map.yMax - 28f - (i % 3) * 12f),
                        new Vector2(map.x + 30f + i * 11f, map.yMax - 29f - (i % 3) * 12f), 1f, border);
                }

                for (int i = 0; i < Landmarks.Length; i++)
                {
                    Vector2 point = Project(map, Landmarks[i].Position);
                    int size = i == selectedLandmark ? 12 : 7;
                    Fill(new Rect(point.x - size / 2f, point.y - size / 2f, size, size), BlueInk);
                }

                Vector3 position = player.position;
                Vector2 playerPoint = Project(map, new Vector2(position.x, position.z));
                Fill(new Rect(playerPoint.x - 3f, playerPoint.y - 3f, 6f, 6f), new Color32(178, 86, 51, 255));
            }

            for (int i = 0; i < Landmarks.Length; i++)
            {
                Vector2 point = Project(map, Landmarks[i].Position);
                float offsetX = i == 3 ? -86f : 10f;
                float offsetY = i == 4 ? -34f : -15f;
                if (GUI.Button(new Rect(point.x + offsetX, point.y + offsetY, 81f, 29f),
                    Landmarks[i].Name, selectedLandmark == i ? paperSelected : paperButton))
                    selectedLandmark = i;
            }

            var detail = new Rect(map.xMax + 23f, map.y + 4f, 184f, 218f);
            GUILayout.BeginArea(detail);
            GUILayout.Label(Landmarks[selectedLandmark].Name, paperHeading);
            GUILayout.Label(Landmarks[selectedLandmark].Description, paperBody);
            GUILayout.Space(16);
            GUILayout.Label("■  Sua posição", paperSmall);
            GUILayout.EndArea();

            if (GUI.Button(new Rect(map.xMax + 23f, map.yMax - 34f, 184f, 34f),
                "‹  Voltar ao caderno", paperButton))
                SelectNotebookView(NotebookView.Questions);
        }

        private static Vector2 Project(Rect map, Vector2 position) => new(
            Mathf.Lerp(map.x + 15f, map.xMax - 15f, Mathf.InverseLerp(-75f, 75f, position.x)),
            Mathf.Lerp(map.yMax - 15f, map.y + 15f, Mathf.InverseLerp(-65f, 75f, position.y)));

        private static void DrawInkLine(Vector2 start, Vector2 end, float width, Color color)
        {
            Vector2 direction = end - start;
            Matrix4x4 matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg, start);
            Fill(new Rect(start.x, start.y - width / 2f, direction.magnitude, width), color);
            GUI.matrix = matrix;
        }
    }
}
