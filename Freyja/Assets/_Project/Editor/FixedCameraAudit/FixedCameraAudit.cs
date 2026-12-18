using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Freyja.NpcScheduling.Unity;
using Freyja.Prototype;
using Freyja.SmartObjects;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Freyja.EditorTools
{
    // Spec 223: auditoria só de leitura para a câmera isométrica fixa. Grava um relatório Markdown na spec.
    public static class FixedCameraAudit
    {
        private const float Yaw = 45f;
        private const float Pitch = 35.26f;
        private const float CellSize = 15f;
        private const float GridStep = 1.5f;
        private const float RayLength = 60f;
        private const int MinSamplesPerCell = 15;
        private const int MaxListedPoints = 40;
        private const string ConstructionPrefix = "Construção — ";

        private static readonly CultureInfo Pt = new CultureInfo("pt-BR");

        // Direção do chão até a câmera: a câmera olha do sudoeste, então aponta para nordeste-cima.
        private static readonly Vector3 ToCamera = -(Quaternion.Euler(Pitch, Yaw, 0f) * Vector3.forward);
        private static readonly Vector3 ToCameraFlat = new Vector3(ToCamera.x, 0f, ToCamera.z).normalized;

        [MenuItem("Freyja/Câmera fixa/Auditar cenário")]
        private static void Run()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Câmera fixa] Saia do Play Mode antes de auditar o cenário.");
                return;
            }

            WriteReport("specs/224-portas-visiveis", "auditoria.md");
        }

        // Grava o relatório em <raiz do repositório>/<pasta>/<arquivo>. Usado pelo menu e pela ferramenta da spec 224.
        public static string WriteReport(string relativeFolder, string fileName)
        {
            string report = Build(out string summary);
            string root = Directory.GetParent(Application.dataPath).Parent.FullName;
            string dir = Path.Combine(root, relativeFolder);
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, fileName);
            File.WriteAllText(path, report, new UTF8Encoding(false));
            Debug.Log($"[Câmera fixa] {summary} Relatório: {path}");
            return path;
        }

        public static string BuildReport() => Build(out _);

        private static string Build(out string summary)
        {
            var buildings = UnityEngine.Object.FindObjectsByType<BuildingReveal>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .OrderBy(b => b.name, StringComparer.Ordinal)
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine("# Auditoria da câmera fixa (spec 224)");
            sb.AppendLine();
            sb.AppendLine($"Gerado em {DateTime.Now:dd/MM/yyyy} · Cena: {EditorSceneManager.GetActiveScene().name} · Construções: {buildings.Count}");
            sb.AppendLine($"Câmera: yaw {Yaw.ToString("0", Pt)}°, inclinação {Pitch.ToString("0.00", Pt)}°, ortográfica. Direção até a câmera: sudoeste.");
            sb.AppendLine();
            int summaryAt = sb.Length;

            // 1) Portas
            sb.AppendLine("## 1. Portas por face e visão");
            sb.AppendLine();
            sb.AppendLine("| Construção | Melhor | Ângulo | Visão | Tapado por | Portas encontradas |");
            sb.AppendLine("|---|---|---|---|---|---|");
            var classCounts = new Dictionary<string, int>
            {
                { "visível", 0 }, { "de lado", 0 }, { "de costas", 0 }, { "sem porta", 0 }
            };
            var rows = new List<DoorRow>();
            Terrain terrainComponent = FindLargestTerrain();
            foreach (BuildingReveal b in buildings)
            {
                var row = new DoorRow { Building = b };
                MeasureDoors(b, out row.Count, out row.Best);
                row.HasMain = TryGetMainDoor(b, out row.DoorPos, out row.Outward);
                if (row.HasMain)
                    row.View = DoorView(b, row.DoorPos, row.Outward, out row.Blockers);
                row.Face = row.Count == 0 ? "sem porta" : DoorClass(row.Best);
                classCounts[row.Face]++;
                rows.Add(row);

                string angle = row.Count == 0 ? "—" : row.Best.ToString("0", Pt) + "°";
                string view = row.HasMain ? $"{row.View}/3" : "—";
                string tapado = row.Blockers == null || row.Blockers.Count == 0 ? "—" : string.Join(", ", row.Blockers);
                sb.AppendLine($"| {b.name} | {row.Face} | {angle} | {view} | {tapado} | {row.Count} |");
            }
            sb.AppendLine();
            sb.AppendLine("Totais por classe (face):");
            foreach (var kv in classCounts) sb.AppendLine($"- {kv.Key}: {kv.Value}");
            int doorCount = rows.Count(r => r.HasMain);
            int visibleCount = rows.Count(r => r.HasMain && r.Best <= 60f && r.View >= 2);
            sb.AppendLine($"- Portas visíveis (face ≤ 60° e visão ≥ 2/3): {visibleCount} de {doorCount}.");
            sb.AppendLine();

            // 5) Caminho até a porta (usa o alphamap uma vez)
            sb.AppendLine("## 2. Caminho até a porta");
            sb.AppendLine();
            int linkedCount = 0;
            if (terrainComponent == null)
            {
                sb.AppendLine("Sem Terrain ativo.");
            }
            else
            {
                PathNetwork net = BuildPathNetwork(terrainComponent);
                sb.AppendLine($"Redes de caminho (≥ {NetworkMinCells} células): {net.NetworkCount}. Caminho = terra ou calçado (peso acima de 0,5).");
                sb.AppendLine();
                foreach (DoorRow row in rows.Where(r => r.HasMain))
                {
                    row.Linked = IsDoorLinked(net, row.DoorPos, row.Outward);
                    if (row.Linked) linkedCount++;
                    sb.AppendLine($"- {row.Building.name}: {(row.Linked ? "ligada" : "sem caminho")}");
                }
                sb.AppendLine();
                sb.AppendLine($"{linkedCount}/{doorCount} portas ligadas por caminho.");
            }
            sb.AppendLine();

            // 2) Chão
            sb.AppendLine("## 3. Chão escondido por célula de 15 m");
            sb.AppendLine();
            TerrainCollider terrain = UnityEngine.Object.FindObjectsByType<TerrainCollider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(t => t.enabled)
                .OrderByDescending(t => t.bounds.size.x * t.bounds.size.z)
                .FirstOrDefault();
            GroundStats ground = terrain == null ? null : SampleGround(terrain, buildings);
            if (ground == null)
            {
                sb.AppendLine("Sem TerrainCollider ativo.");
            }
            else
            {
                double pctWalk = ground.Total == 0 ? 0 : 100.0 * ground.Walkable / ground.Total;
                double pctCov = ground.Walkable == 0 ? 0 : 100.0 * ground.Covered / ground.Walkable;
                sb.AppendLine($"- Terreno: {terrain.name}; x de {ground.Area.min.x.ToString("0", Pt)} a {ground.Area.max.x.ToString("0", Pt)}, z de {ground.Area.min.z.ToString("0", Pt)} a {ground.Area.max.z.ToString("0", Pt)}.");
                sb.AppendLine($"- Caminhável: {ground.Walkable} de {ground.Total} amostras ({pctWalk.ToString("0.0", Pt)}%).");
                sb.AppendLine($"- Encoberto: {ground.Covered} de {ground.Walkable} caminháveis ({pctCov.ToString("0.0", Pt)}%).");
                sb.AppendLine();
                sb.AppendLine($"Mapa (norte no topo; cada célula é o % encoberto; \" . \" = menos de {MinSamplesPerCell} amostras; x do oeste ao leste a partir de {ground.Area.min.x.ToString("0", Pt)}):");
                sb.AppendLine();
                AppendMap(sb, ground);
            }
            sb.AppendLine();

            // 3) Pontos
            sb.AppendLine("## 4. Pontos de interação e de NPC");
            sb.AppendLine();
            List<(string Label, Transform T)> points = CollectPoints(out int semPosicao);
            var coveredPoints = new List<string>();
            foreach (var item in points)
            {
                if (IsCovered(item.T.position, out Collider blocker))
                    coveredPoints.Add($"{item.Label} — encoberto por {BlockerKey(blocker.transform)}");
            }
            sb.AppendLine($"- Total: {points.Count}; encobertos: {coveredPoints.Count}; sem posição (pulados): {semPosicao}.");
            foreach (string line in coveredPoints.Take(MaxListedPoints)) sb.AppendLine($"  - {line}");
            if (coveredPoints.Count > MaxListedPoints) sb.AppendLine($"  - ... e mais {coveredPoints.Count - MaxListedPoints}.");
            sb.AppendLine();

            // 4) Encobridores
            sb.AppendLine("## 5. Encobridores (top 15, amostras de chão)");
            sb.AppendLine();
            if (ground == null || ground.Blockers.Count == 0)
            {
                sb.AppendLine("Nenhum encobridor registrado.");
            }
            else
            {
                sb.AppendLine("| # | Encobridor | Amostras |");
                sb.AppendLine("|---|---|---|");
                int rank = 0;
                foreach (var kv in ground.Blockers
                    .OrderByDescending(k => k.Value)
                    .ThenBy(k => k.Key, StringComparer.Ordinal)
                    .Take(15))
                {
                    rank++;
                    sb.AppendLine($"| {rank} | {kv.Key} | {kv.Value} |");
                }
            }
            sb.AppendLine();

            // 5) Limitações
            sb.AppendLine("## 6. Limitações");
            sb.AppendLine();
            sb.AppendLine("- A amostra depende de colisores: árvores e objetos sem colisor não contam.");
            sb.AppendLine("- Chão íngreme (normal abaixo de 0,75, cerca de 41°) é ignorado.");
            sb.AppendLine("- Copa de árvore com colisor e normal para cima pode contar como chão caminhável.");
            sb.AppendLine("- Grade de 1,5 m; células de 15 m. Visibilidade testada por um raio por ponto, não por silhueta.");
            sb.AppendLine("- InteractionSlot e NpcLocationPoint são classes serializadas dentro de SmartObject.slots e NpcLocationRegistry.points; são lidos por SerializedObject.");

            string groundText = ground == null
                ? "sem TerrainCollider"
                : $"chão encoberto {(ground.Walkable == 0 ? 0 : 100.0 * ground.Covered / ground.Walkable).ToString("0", Pt)}%";
            summary = $"{buildings.Count} construções. Portas visíveis (face ≤ 60° e visão ≥ 2/3): {visibleCount}/{doorCount}. Portas ligadas por caminho: {linkedCount}/{doorCount}. {groundText}. Pontos encobertos {coveredPoints.Count}/{points.Count}.";
            sb.Insert(summaryAt, $"Resumo: {summary}{System.Environment.NewLine}{System.Environment.NewLine}");
            return sb.ToString();
        }

        private static string DoorClass(float angle)
        {
            if (angle <= 60f) return "visível";
            if (angle <= 120f) return "de lado";
            return "de costas";
        }

        private static void MeasureDoors(BuildingReveal b, out int count, out float bestAngle)
        {
            count = 0;
            Vector3 center = b.transform.TransformPoint(b.Interior.center);
            var accepted = new List<Vector3>();

            foreach (Transform t in b.GetComponentsInChildren<Transform>(true))
            {
                if (!IsDoorCandidate(t.name)) continue;

                Vector3 p = DoorAnchor(t);
                Vector3 v = p - center;
                v.y = 0f;
                if (v.magnitude < 0.3f) continue;
                if (accepted.Any(q => Vector3.Distance(q, p) < 1.2f)) continue;

                accepted.Add(p);
                count++;
            }

            // A face do relatório é a da porta principal (marcador ou menor ângulo).
            bestAngle = TryGetMainDoor(b, out _, out Vector3 outward) ? Vector3.Angle(outward, ToCameraFlat) : float.MaxValue;
        }

        private static bool IsDoorCandidate(string name)
        {
            string n = name.ToLowerInvariant();
            return (n.Contains("porta") || n.Contains("door") || n.Contains("entrada"))
                && !n.Contains("portada") && !n.Contains("rampa");
        }

        private static Vector3 DoorAnchor(Transform t)
        {
            Renderer r = t.GetComponentInChildren<Renderer>(true);
            return r != null ? r.bounds.center : t.position;
        }

        // Porta principal: o marcador "Entrada" (ou "Rampa da entrada") vence; sem marcador, a candidata de menor ângulo com a câmera.
        // outwardDir vai do centro do interior até a porta, no plano horizontal.
        internal static bool TryGetMainDoor(BuildingReveal b, out Vector3 doorPos, out Vector3 outwardDir)
        {
            doorPos = default;
            outwardDir = default;
            Vector3 center = b.transform.TransformPoint(b.Interior.center);
            Transform[] all = b.GetComponentsInChildren<Transform>(true);

            Transform marker = all.FirstOrDefault(t => t.name == "Entrada")
                ?? all.FirstOrDefault(t => t.name.StartsWith("Rampa da entrada", StringComparison.Ordinal));
            if (marker != null)
            {
                Vector3 p = DoorAnchor(marker);
                Vector3 v = p - center;
                v.y = 0f;
                if (v.magnitude >= 0.3f)
                {
                    doorPos = p;
                    outwardDir = v.normalized;
                    return true;
                }
            }

            float bestAngle = float.MaxValue;
            bool found = false;
            foreach (Transform t in all)
            {
                if (!IsDoorCandidate(t.name)) continue;
                Vector3 p = DoorAnchor(t);
                Vector3 v = p - center;
                v.y = 0f;
                if (v.magnitude < 0.3f) continue;
                float angle = Vector3.Angle(v.normalized, ToCameraFlat);
                if (angle >= bestAngle) continue;
                bestAngle = angle;
                doorPos = p;
                outwardDir = v.normalized;
                found = true;
            }
            return found;
        }

        private sealed class DoorRow
        {
            public BuildingReveal Building;
            public int Count;
            public float Best;
            public string Face;
            public bool HasMain;
            public Vector3 DoorPos;
            public Vector3 Outward;
            public int View;
            public List<string> Blockers = new List<string>();
            public bool Linked;
        }

        // Três raios saindo da porta (0,4 m à frente), nas alturas piso + 0,4 / 1,1 / 1,8 m. Conta os que chegam à câmera.
        private static int DoorView(BuildingReveal b, Vector3 doorPos, Vector3 outward, out List<string> blockers)
        {
            blockers = new List<string>();
            int seen = 0;
            float floor = b.transform.position.y;
            Vector3 flat = doorPos + outward * 0.4f;
            foreach (float h in ViewHeights)
            {
                var origin = new Vector3(flat.x, floor + h, flat.z);
                RaycastHit[] hits = Physics.RaycastAll(origin, ToCamera, ViewLength, ~0, QueryTriggerInteraction.Ignore);
                bool blocked = false;
                RaycastHit nearest = default;
                foreach (RaycastHit hit in hits)
                {
                    if (IsIgnoredBlocker(hit.collider.transform, b.transform)) continue;
                    if (blocked && hit.distance >= nearest.distance) continue;
                    nearest = hit;
                    blocked = true;
                }
                if (!blocked)
                {
                    seen++;
                    continue;
                }
                string who = BlockerKey(nearest.collider.transform);
                if (!blockers.Contains(who)) blockers.Add(who);
            }
            return seen;
        }

        private static readonly float[] ViewHeights = { 0.4f, 1.1f, 1.8f };
        private const float ViewLength = 80f;

        // Colisores da própria construção e de NPCs ("Moradores") não contam como encobrimento.
        private static bool IsIgnoredBlocker(Transform t, Transform building)
        {
            if (t.IsChildOf(building)) return true;
            for (Transform cur = t; cur != null; cur = cur.parent)
                if (cur.name == "Moradores") return true;
            return false;
        }

        // Objeto de 2º nível da hierarquia (filho da raiz), usado quando o encobridor não é uma construção.
        private static string SecondLevelName(Transform t)
        {
            Transform cur = t;
            while (cur.parent != null && cur.parent.parent != null) cur = cur.parent;
            return cur.name;
        }

        // Grade de caminho do alphamap: Comp[x, z] é o id do componente conexo (4 vizinhos), -1 quando não é terra nem calçado.
        internal sealed class PathNetwork
        {
            public Terrain Terrain;
            public int W;
            public int H;
            public int[,] Comp;
            public int[] CompSize;
            public int NetworkCount;

            public bool TryCell(Vector3 p, out int x, out int z)
            {
                Vector3 o = Terrain.transform.position;
                Vector3 s = Terrain.terrainData.size;
                x = Mathf.RoundToInt((p.x - o.x) / s.x * (W - 1));
                z = Mathf.RoundToInt((p.z - o.z) / s.z * (H - 1));
                return x >= 0 && x < W && z >= 0 && z < H;
            }

            // Rede de ruas: componente com pelo menos NetworkMinCells células.
            public bool InNetwork(int x, int z)
            {
                int id = Comp[x, z];
                return id >= 0 && CompSize[id] >= NetworkMinCells;
            }
        }

        private const int NetworkMinCells = 400;
        private static readonly float[] LinkProbeDistances = { 0.8f, 1.2f, 1.6f, 2.0f };

        internal static PathNetwork BuildPathNetwork(Terrain terrain)
        {
            TerrainData td = terrain.terrainData;
            return BuildPathNetwork(terrain, td.GetAlphamaps(0, 0, td.alphamapWidth, td.alphamapHeight));
        }

        // alpha[z, x, camada]: a versão com array recebe o alphamap já editado (simulação da spec 224).
        internal static PathNetwork BuildPathNetwork(Terrain terrain, float[,,] alpha)
        {
            int w = alpha.GetLength(1);
            int h = alpha.GetLength(0);
            var net = new PathNetwork { Terrain = terrain, W = w, H = h, Comp = new int[w, h] };
            var walk = new bool[w, h];
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    // Camadas: 2 = Paving, 3 = Terra.
                    walk[x, z] = alpha[z, x, 2] + alpha[z, x, 3] > 0.5f;
                    net.Comp[x, z] = -1;
                }

            var sizes = new List<int>();
            var queue = new Queue<(int X, int Z)>();
            int[] dx = { 1, -1, 0, 0 };
            int[] dz = { 0, 0, 1, -1 };
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    if (!walk[x, z] || net.Comp[x, z] >= 0) continue;
                    int id = sizes.Count;
                    int count = 0;
                    net.Comp[x, z] = id;
                    queue.Enqueue((x, z));
                    while (queue.Count > 0)
                    {
                        var cell = queue.Dequeue();
                        count++;
                        for (int k = 0; k < 4; k++)
                        {
                            int nx = cell.X + dx[k];
                            int nz = cell.Z + dz[k];
                            if (nx < 0 || nz < 0 || nx >= w || nz >= h) continue;
                            if (!walk[nx, nz] || net.Comp[nx, nz] >= 0) continue;
                            net.Comp[nx, nz] = id;
                            queue.Enqueue((nx, nz));
                        }
                    }
                    sizes.Add(count);
                }

            net.CompSize = sizes.ToArray();
            net.NetworkCount = sizes.Count(c => c >= NetworkMinCells);
            return net;
        }

        // A porta está ligada se alguma amostra a 0,8–2,0 m à frente dela cai na rede de ruas.
        internal static bool IsDoorLinked(PathNetwork net, Vector3 doorPos, Vector3 outward)
        {
            foreach (float d in LinkProbeDistances)
            {
                if (net.TryCell(doorPos + outward * d, out int x, out int z) && net.InNetwork(x, z))
                    return true;
            }
            return false;
        }

        private static Terrain FindLargestTerrain() => UnityEngine.Object.FindObjectsByType<Terrain>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Where(t => t.enabled && t.terrainData != null)
            .OrderByDescending(t => t.terrainData.size.x * t.terrainData.size.z)
            .FirstOrDefault();

        private sealed class GroundStats
        {
            public Bounds Area;
            public int Nx;
            public int Nz;
            public int[,] Walk;
            public int[,] Cov;
            public int Total;
            public int Walkable;
            public int Covered;
            public readonly Dictionary<string, int> Blockers = new Dictionary<string, int>();
        }

        private static GroundStats SampleGround(TerrainCollider terrain, List<BuildingReveal> buildings)
        {
            Bounds tb = terrain.bounds;
            var s = new GroundStats
            {
                Area = tb,
                Nx = Mathf.Max(1, Mathf.CeilToInt(tb.size.x / CellSize)),
                Nz = Mathf.Max(1, Mathf.CeilToInt(tb.size.z / CellSize))
            };
            s.Walk = new int[s.Nx, s.Nz];
            s.Cov = new int[s.Nx, s.Nz];
            float rayLength = tb.size.y + 100f;

            for (float x = tb.min.x + GridStep * 0.5f; x < tb.max.x; x += GridStep)
            {
                for (float z = tb.min.z + GridStep * 0.5f; z < tb.max.z; z += GridStep)
                {
                    s.Total++;
                    Vector3 origin = new Vector3(x, tb.max.y + 50f, z);
                    if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, rayLength, ~0, QueryTriggerInteraction.Ignore))
                        continue;
                    if (hit.point.y < 0.6f || hit.normal.y < 0.75f) continue;

                    string colName = hit.collider.name.ToLowerInvariant();
                    if (colName.Contains("telh") || colName.Contains("roof")) continue;
                    if (InsideInterior(hit.point, buildings)) continue;

                    int ix = Mathf.Clamp((int)Mathf.Floor((x - tb.min.x) / CellSize), 0, s.Nx - 1);
                    int iz = Mathf.Clamp((int)Mathf.Floor((z - tb.min.z) / CellSize), 0, s.Nz - 1);
                    s.Walk[ix, iz]++;
                    s.Walkable++;

                    if (!IsCovered(hit.point, out Collider blocker)) continue;
                    s.Cov[ix, iz]++;
                    s.Covered++;
                    string key = BlockerKey(blocker.transform);
                    s.Blockers.TryGetValue(key, out int prev);
                    s.Blockers[key] = prev + 1;
                }
            }
            return s;
        }

        private static void AppendMap(StringBuilder sb, GroundStats s)
        {
            sb.AppendLine("```");
            for (int iz = s.Nz - 1; iz >= 0; iz--)
            {
                var line = new StringBuilder();
                for (int ix = 0; ix < s.Nx; ix++)
                {
                    int w = s.Walk[ix, iz];
                    line.Append(w < MinSamplesPerCell
                        ? " . "
                        : Math.Round(100.0 * s.Cov[ix, iz] / w).ToString("0", Pt).PadLeft(3));
                }
                float zMin = s.Area.min.z + iz * CellSize;
                sb.AppendLine($"z {zMin.ToString("0", Pt),5} | {line}");
            }
            sb.AppendLine("```");
        }

        private static List<(string Label, Transform T)> CollectPoints(out int semPosicao)
        {
            var items = new List<(string Label, Transform T)>();
            semPosicao = 0;

            foreach (SmartObject so in UnityEngine.Object.FindObjectsByType<SmartObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                SerializedProperty slots = new SerializedObject(so).FindProperty("slots");
                if (slots == null) continue;
                for (int i = 0; i < slots.arraySize; i++)
                {
                    SerializedProperty el = slots.GetArrayElementAtIndex(i);
                    Transform t = el.FindPropertyRelative("pose").objectReferenceValue as Transform;
                    if (t == null) t = el.FindPropertyRelative("approach").objectReferenceValue as Transform;
                    if (t == null)
                    {
                        semPosicao++;
                        continue;
                    }
                    string slotId = el.FindPropertyRelative("slotId").stringValue;
                    items.Add((so.name + " / " + slotId, t));
                }
            }

            foreach (NpcLocationRegistry reg in UnityEngine.Object.FindObjectsByType<NpcLocationRegistry>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                SerializedProperty pts = new SerializedObject(reg).FindProperty("points");
                if (pts == null) continue;
                for (int i = 0; i < pts.arraySize; i++)
                {
                    SerializedProperty el = pts.GetArrayElementAtIndex(i);
                    Transform t = el.FindPropertyRelative("point").objectReferenceValue as Transform;
                    if (t == null)
                    {
                        semPosicao++;
                        continue;
                    }
                    string pointId = el.FindPropertyRelative("pointId").stringValue;
                    items.Add((reg.name + " / " + pointId, t));
                }
            }
            return items;
        }

        private static bool IsCovered(Vector3 p, out Collider blocker)
        {
            blocker = null;
            if (!Physics.Raycast(p + Vector3.up, ToCamera, out RaycastHit hit, RayLength, ~0, QueryTriggerInteraction.Ignore))
                return false;
            blocker = hit.collider;
            return true;
        }

        private static bool InsideInterior(Vector3 p, List<BuildingReveal> buildings)
        {
            foreach (BuildingReveal b in buildings)
            {
                Vector3 local = b.transform.InverseTransformPoint(p);
                Bounds bb = b.Interior;
                bb.Expand(new Vector3(0.6f, 4f, 0.6f));
                if (bb.Contains(local)) return true;
            }
            return false;
        }

        // Sobe pelos pais até achar "Construção — X"; senão usa o pai de topo entre colchetes.
        private static string BlockerKey(Transform t)
        {
            for (Transform cur = t; cur != null; cur = cur.parent)
            {
                if (!cur.name.StartsWith("Construção", StringComparison.Ordinal)) continue;
                string key = cur.name;
                if (key.StartsWith(ConstructionPrefix, StringComparison.Ordinal))
                    key = key.Substring(ConstructionPrefix.Length);
                return key;
            }
            return "[" + SecondLevelName(t) + "]";
        }
    }
}
