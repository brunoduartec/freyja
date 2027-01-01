using System.Collections.Generic;
using System.Text.RegularExpressions;
using Freyja.Prototype.Missions;
using UnityEngine;

namespace Freyja.Prototype
{
    public sealed partial class IslandDialogue
    {
        private readonly struct Landmark
        {
            public readonly string Name, Description;
            /// <summary>O nome como sai no desenho; os longos ocupam duas linhas.</summary>
            public readonly string Written;
            public readonly Vector3 Position;
            /// <summary>Do ponto até o nome, em unidades da tela. Negativo põe o nome à esquerda.</summary>
            public readonly Vector2 Label;

            public Landmark(string name, string description, Vector3 position, float labelX, float labelY, string written = null)
            {
                Name = name;
                Description = description;
                Position = position;
                Written = written ?? name;
                Label = new Vector2(labelX, labelY);
            }
        }

        private const string Mine = "Entrada da mina";
        private const string Islet = "Ilhota";

        // Posições na cena Ilha_Principal.
        private static readonly Landmark[] Landmarks =
        {
            new("Píer", "O ponto de desembarque fica na ponta do cais.", new(363f, 1.4f, -57f), 26f, 4f),
            new("Cais", "Da saída do píer, o caminho sobe em direção ao largo.", new(367.5f, 1.6f, -41.5f), 52f, 2f),
            new("Largo", "A praça fica no alto da subida do cais.", new(396f, 7f, -5f), 14f, 42f),
            new("Venda", "A banca fica no lado oeste do largo.", new(391.4f, 6.8f, 1.3f), -26f, 16f),
            new("Degraus", "A escadaria sobe do largo para a igreja.", new(405.5f, 8f, 7f), 10f, -34f),
            new("Cisterna", "Osvaldo vigia a água ao lado da escadaria da igreja.", new(410f, 10.8f, 12f), 18f, 12f),
            new("Horta", "Mauro cuida dos canteiros ao lado da casa dos Neves.", new(380.8f, 18.5f, 28.7f), -62f, -8f),
            new("Salão comunitário", "A escola e o salão ficam no lado leste do largo.", new(413.2f, 6.8f, -5f), 70f, 10f, "Salão\ncomunitário"),
            new("Casa dos Batista", "Ivo, Helena e Luana moram no alto da trilha a oeste do largo.", new(369.2f, 15.4f, 23f), -80f, 26f, "Casa dos\nBatista"),
            new("Igreja", "Fica no alto dos degraus, acima do largo.", new(395.2f, 13.8f, 21f), 8f, -58f),
            new("Padaria", "Fica a sudeste do largo, ao lado da casa dos Nogueira.", new(411.1f, 3.9f, -17.3f), 44f, 42f),
            new("Mirante", "A plataforma da luneta fica no alto da ilha, ao lado do farol.", new(410f, 25.9f, 50f), -12f, -28f),
            new("Farol", "Fica na ponta norte da ilha.", new(426.3f, 23f, 50.4f), 40f, -24f),
            new("Praia", "A faixa de areia fica a leste do cais. Caranguejos se enterram na parte seca.", new(417f, 1.7f, -36f), 10f, 34f),
            new(Mine, "A mina se abre na encosta, abaixo da ruína dos mineiros.", new(405.9f, 19.3f, 37.7f), -40f, -20f, "Entrada\nda mina"),
            new(Islet, "Joaquim mora aqui. O caminho passa por dentro da mina.", new(406f, 3f, 95f), -2f, -36f)
        };

        private static readonly Color32 PlayerInk = new Color32(135, 55, 38, 255);
        private static readonly Color32 DestinationInk = new Color32(24, 98, 152, 255);
        private static readonly Color32 MapPaper = new Color32(241, 229, 207, 255);
        private int selectedLandmark;
        private Texture2D islandDrawing, isletDrawing;

        private const float VisitDistance = 8f;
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
            if ((place.Position - position).sqrMagnitude > VisitDistance * VisitDistance || !visitedPlaces.Add(place.Name)) return false;
            namedPlaces.Add(place.Name);
            return true;
        }

        private static string[] MentionedPlaces(EntryId entry) => entry switch
        {
            EntryId.NextBoat => new[] { "Largo", "Salão comunitário" },
            EntryId.Helena => new[] { "Degraus", "Igreja" },
            EntryId.IvoDeparture => new[] { "Horta" },
            EntryId.RosaGarden => new[] { "Horta" },
            EntryId.CrabPlea => new[] { "Praia" },
            _ => System.Array.Empty<string>()
        };

        /// <summary>O que Nilo ouviu ou leu ganha nome no mapa (specs 233 e 241).</summary>
        internal void NameCited(string text)
        {
            foreach (string place in SpokenPlaces.Cited(text)) NamePlace(place);
        }

        private int Destination => PierObjective == null ? -1 :
            System.Array.FindIndex(Landmarks, landmark => landmark.Name == (SeekingWedge ? "Horta" : FirstMission.Place(MissionStep, MissionHour)));

        /// <summary>Entre os caminhos abertos depois de Nuno, o jogador escolheu o degrau de Ivo.</summary>
        private bool SeekingWedge => MissionStep == FirstMission.Step.Luana && Missions?.Get<StepMission>() is { SeekingWedge: true };

        /// <summary>Abre o mapa no destino da missão ou, sem destino, no lugar mais perto de Nilo.</summary>
        private void SelectDestination()
        {
            int place = Destination;
            if (place >= 0) NamePlace(Landmarks[place].Name);
            else place = NearestLandmark(player.position);
            if (namedPlaces.Contains(Landmarks[place].Name)) selectedLandmark = place;
        }

        private static Landmark FindNearestLandmark(Vector3 origin) => Landmarks[NearestLandmark(origin)];

        /// <summary>O lugar conhecido mais perto de um ponto, como a vila o chama.</summary>
        internal static string PlaceNear(Vector3 origin) => FindNearestLandmark(origin).Name;

        private static int NearestLandmark(Vector3 origin)
        {
            int closest = 0;
            for (int i = 1; i < Landmarks.Length; i++)
                if ((Landmarks[i].Position - origin).sqrMagnitude < (Landmarks[closest].Position - origin).sqrMagnitude)
                    closest = i;
            return closest;
        }

        private void DrawMap(Rect bounds)
        {
            var map = new Rect(bounds.x + 12f, bounds.y + 60f, 528f, 396f);
            int destination = Destination;
            bool repaint = Event.current.type == EventType.Repaint;
            if (repaint)
            {
                if (islandDrawing == null) islandDrawing = Resources.Load<Texture2D>("IslandUI/Mapa_Ilha");
                if (isletDrawing == null) isletDrawing = Resources.Load<Texture2D>("IslandUI/Mapa_Ilhota");
                DrawInk(map, islandDrawing);
                // A ilhota só entra no papel depois que Nilo chega lá.
                if (visitedPlaces.Contains(Islet)) DrawInk(map, isletDrawing);
                DrawNorthArrow(new Vector2(bounds.x + 74f, bounds.yMax - 50f));
                for (int i = 0; i < Landmarks.Length; i++) DrawLandmark(map, i);
            }

            int option = 1;
            for (int i = 0; i < Landmarks.Length; i++)
            {
                if (!namedPlaces.Contains(Landmarks[i].Name)) continue;
                Rect label = LabelArea(map, i);
                Fill(label, MapPaper);
                // Passar pelo nome já mostra o lugar.
                int place = i;
                PaperOption(label, Landmarks[i].Written, selectedLandmark == i, () => selectedLandmark = place, true);
                if (screenFocus.Focused == option++) selectedLandmark = i;
            }

            bool covered = false;
            if (repaint)
            {
                if (destination >= 0) DrawDestination(OnMap(map, Landmarks[destination].Position), 13f);
                bool catCovered = DrawCats(map);
                DrawPlayer(OnMap(map, player.position, out covered), covered);
                covered |= catCovered;
            }

            var detail = new Rect(bounds.x + 562f, bounds.y + 72f, 178f, 176f);
            GUILayout.BeginArea(detail);
            GUILayout.Label(Landmarks[selectedLandmark].Name, paperHeading);
            GUILayout.Space(4f);
            GUILayout.Label(Landmarks[selectedLandmark].Description, paperBody);
            GUILayout.EndArea();

            DrawLegend(new Vector2(detail.x, bounds.yMax - 98f), destination >= 0, covered);
            var cats = new Rect(detail.x, bounds.yMax - 92f, 178f, 30f);
            PaperOption(cats, catsShown ? "Esconder gatos" : "Mostrar gatos", false, () => ShowCats(!catsShown));
            if (!IslandInput.GamepadActive)
                KeyGlyph.Draw(new Vector2(cats.xMax - 32f, cats.y + 4f), 22f, IslandInput.Button.Cats);
            PaperOption(new Rect(detail.x, bounds.yMax - 58f, 178f, 34f), "‹  Voltar ao caderno", false,
                () => SelectNotebookView(NotebookView.Questions));
        }

        private static void DrawInk(Rect map, Texture2D drawing)
        {
            if (drawing == null) return;
            Color color = GUI.color;
            GUI.color = IslandUiArt.Tone(BlueInk);
            GUI.DrawTexture(map, drawing);
            GUI.color = color;
        }

        private static Vector2 OnMap(Rect map, Vector3 world)
        {
            Vector2 point = IslandMapView.Project(world);
            return new Vector2(map.x + point.x * map.width, map.yMax - point.y * map.height);
        }

        /// <summary>Lugar de alguém no mapa. Quem anda na gruta aparece no chão acima dela.</summary>
        /// <param name="covered">Está atrás de um morro ou debaixo da terra.</param>
        private static Vector2 OnMap(Rect map, Vector3 world, out bool covered)
        {
            covered = false;
            Terrain ground = Terrain.activeTerrain;
            if (ground == null) return OnMap(map, world);
            float surface = ground.SampleHeight(world) + ground.transform.position.y;
            if (world.y < surface - 3f)
            {
                covered = true;
                world.y = Mathf.Max(surface, 0f);
            }
            else if (ground.TryGetComponent(out TerrainCollider relief))
                covered = relief.Raycast(new Ray(world + Vector3.up * 1.2f, -IslandMapView.Forward), out _, 200f);
            return OnMap(map, world);
        }

        private Rect LabelArea(Rect map, int index)
        {
            Landmark landmark = Landmarks[index];
            GUIStyle style = index == selectedLandmark ? paperTabSelected : paperTab;
            Vector2 size = style.CalcSize(new GUIContent(landmark.Written)) + new Vector2(4f, 0f);
            Vector2 near = OnMap(map, landmark.Position) + landmark.Label;
            return new Rect(landmark.Label.x < 0f ? near.x - size.x : near.x, near.y - size.y / 2f, size.x, size.y);
        }

        private void DrawLandmark(Rect map, int index)
        {
            Landmark landmark = Landmarks[index];
            bool named = namedPlaces.Contains(landmark.Name);
            if (landmark.Name == Islet && !named) return;
            Vector2 point = OnMap(map, landmark.Position);
            if (!named)
            {
                DrawUnnamed(point);
                return;
            }

            Rect label = LabelArea(map, index);
            var end = new Vector2(Mathf.Clamp(point.x, label.x, label.xMax), Mathf.Clamp(point.y, label.y, label.yMax));
            DrawInkLine(point, end, 3.4f, MapPaper);
            DrawInkLine(point, end, 1.4f, BlueInk);
            float radius = index == selectedLandmark ? 5f : 3.5f;
            Disc(point, radius + 1.2f, MapPaper);
            Disc(point, radius, BlueInk);
        }

        private static void DrawUnnamed(Vector2 point)
        {
            Disc(point, 4.6f, MapPaper);
            Disc(point, 3.6f, BlueInk, 1.4f);
        }

        private static void DrawDestination(Vector2 point, float radius)
        {
            Disc(point, radius + 1f, MapPaper, 4.4f);
            Disc(point, radius, DestinationInk, 2.4f);
        }

        private static void DrawPlayer(Vector2 point, bool covered)
        {
            if (covered) DrawDashes(point, 9f);
            Disc(point, 6.2f, MapPaper);
            Disc(point, 4.8f, PlayerInk, covered ? 1.8f : 0f);
        }

        /// <summary>Círculo tracejado de quem está encoberto pelo relevo.</summary>
        private static void DrawDashes(Vector2 center, float radius)
        {
            const int dashes = 9;
            for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < dashes; i++)
            {
                float start = i * 2f * Mathf.PI / dashes, end = start + 1.15f * Mathf.PI / dashes;
                DrawInkLine(center + new Vector2(Mathf.Cos(start), Mathf.Sin(start)) * radius,
                    center + new Vector2(Mathf.Cos(end), Mathf.Sin(end)) * radius,
                    pass == 0 ? 4.2f : 2f, pass == 0 ? MapPaper : PlayerInk);
            }
        }

        private void DrawLegend(Vector2 foot, bool destination, bool covered)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (catsShown) foot.y = DrawCatLegend(foot);
            bool unnamed = System.Array.Exists(Landmarks, place => place.Name != Islet && !namedPlaces.Contains(place.Name));
            if (unnamed) DrawUnnamed(LegendRow(ref foot, "Ainda sem nome"));
            if (covered)
                DrawDashes(LegendRow(ref foot, player.position.y < -3f ? "Debaixo da terra" : "Atrás do morro"), 6f);
            if (destination) DrawDestination(LegendRow(ref foot, "Destino"), 6.5f);
            DrawPlayer(LegendRow(ref foot, "Sua posição"), false);
        }

        /// <summary>Escreve uma linha da legenda, de baixo para cima, e devolve o lugar do símbolo.</summary>
        private Vector2 LegendRow(ref Vector2 foot, string text)
        {
            foot.y -= 22f;
            GUI.Label(new Rect(foot.x + 23f, foot.y, 155f, 22f), text, paperSmall);
            return new Vector2(foot.x + 9f, foot.y + 11f);
        }

        private int NamedPlacesBefore(int landmark)
        {
            int count = 0;
            for (int i = 0; i < landmark; i++)
                if (namedPlaces.Contains(Landmarks[i].Name)) count++;
            return count;
        }

        private void DrawNorthArrow(Vector2 foot)
        {
            // O norte da ilha, visto da mesma direção do desenho.
            var north = new Vector2(IslandMapView.Right.z, -IslandMapView.Up.z).normalized;
            var side = new Vector2(-north.y, north.x);
            Vector2 tip = foot + north * 30f;
            DrawInkLine(foot, tip, 1.5f, BlueInk);
            DrawInkLine(tip, tip - north * 7f + side * 4f, 1.5f, BlueInk);
            DrawInkLine(tip, tip - north * 7f - side * 4f, 1.5f, BlueInk);
            GUI.Label(new Rect(tip.x - 17f, tip.y - 17f, 20f, 22f), "N", paperSmall);
        }

        /// <summary>Círculo cheio ou, com espessura, só o contorno.</summary>
        private static void Disc(Vector2 center, float radius, Color color, float thickness = 0f) =>
            GUI.DrawTexture(new Rect(center.x - radius, center.y - radius, 2f * radius, 2f * radius), Texture2D.whiteTexture,
                ScaleMode.StretchToFill, true, 0f, IslandUiArt.Tone(color), thickness, radius);

        internal static void DrawInkLine(Vector2 start, Vector2 end, float width, Color color)
        {
            Vector2 direction = end - start;
            Matrix4x4 matrix = GUI.matrix;
            Quaternion rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            GUI.matrix = matrix * Matrix4x4.TRS(start, rotation, Vector3.one);
            Fill(new Rect(0f, -width / 2f, direction.magnitude, width), color);
            GUI.matrix = matrix;
        }
    }

    /// <summary>Lugares do mapa ditos numa fala, num aviso ou num próximo passo.</summary>
    internal static class SpokenPlaces
    {
        // Como o texto do jogo chama cada lugar. A horta das casas altas não é a de Mauro.
        private static readonly (string Place, Regex Name)[] Spoken = System.Array.ConvertAll(new[]
        {
            ("Largo", "(o|no|do|ao|pelo) largo"), ("Venda", "(na|da|pela) venda"), ("Degraus", "escadaria"), ("Cisterna", "cisterna"),
            ("Horta", "horta(?! das casas altas)"), ("Salão comunitário", "salão"), ("Casa dos Batista", "casa dos Batista"),
            ("Igreja", "igreja"), ("Padaria", "padaria"), ("Mirante", "mirante"), ("Farol", "farol"), ("Praia", "praia"),
            ("Entrada da mina", "(a|na|da|pela|à) mina")
        }, name => (name.Item1, new Regex(@"\b" + name.Item2 + @"\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)));

        // Para apontar, valem também os que já nascem com nome no mapa e as duas construções do cais.
        private static readonly (string Place, Regex Name)[] Shown = System.Array.ConvertAll(new[]
        {
            ("Cais", "cais"), ("Píer", "píer"), ("Galpão", "galpão"), ("Armazém", "armazém"), ("Ilhota", "ilhota"),
            ("Salão comunitário", "(a|na|da|à) escola")
        }, name => (name.Item1, new Regex(@"\b" + name.Item2 + @"\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)));
        private static readonly Regex Quoted = new("“[^”]*”");

        /// <summary>O primeiro lugar que a fala cita, ou nulo. Título de registro, entre aspas, não conta.</summary>
        internal static string First(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            text = Quoted.Replace(text, " ");
            string first = null;
            int start = int.MaxValue;
            foreach (var names in new[] { Shown, Spoken })
                foreach (var (place, name) in names)
                {
                    Match match = name.Match(text);
                    // “No Armazém do cais” é o Armazém, e não o cais.
                    if (!match.Success || match.Index >= start) continue;
                    first = place;
                    start = match.Index;
                }
            return first;
        }

        /// <summary>A primeira pessoa que a fala cita pelo primeiro nome, ou -1. “Rosa!”, a cor do lagarto, não é ninguém.</summary>
        internal static int FirstPerson(string text, IReadOnlyList<string> people)
        {
            if (string.IsNullOrEmpty(text)) return -1;
            text = Quoted.Replace(text, " ");
            int found = -1, start = int.MaxValue;
            for (int i = 0; i < people.Count; i++)
            {
                Match match = Regex.Match(text, @"\b" + Regex.Escape(people[i].Split(' ')[0]) + @"\b(?!!)");
                if (!match.Success || match.Index >= start) continue;
                found = i;
                start = match.Index;
            }
            return found;
        }

        /// <summary>Lugares do mapa que um texto cita. A ilhota só conta quando ele também diz o caminho, pela mina.</summary>
        internal static IEnumerable<string> Cited(string text)
        {
            if (string.IsNullOrEmpty(text)) yield break;
            bool mine = false;
            foreach (var (place, name) in Spoken)
            {
                if (!name.IsMatch(text)) continue;
                mine |= place == "Entrada da mina";
                yield return place;
            }
            if (mine && text.IndexOf("Ilhota", System.StringComparison.OrdinalIgnoreCase) >= 0) yield return "Ilhota";
        }
    }
}
