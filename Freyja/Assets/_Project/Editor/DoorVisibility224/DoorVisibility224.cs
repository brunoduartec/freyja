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
using UnityEngine.SceneManagement;

namespace Freyja.EditorTools
{
    // Spec 224: gira e muda de lugar as construções sem porta visível, aplaina o entorno e pinta caminhos até as portas.
    // "Simular" faz tudo em memória e desfaz os transforms. "Aplicar" grava transforms, terreno (com backup) e NavMesh; não salva a cena.
    public static class DoorVisibility224
    {
        private const string ScenePath = "Assets/_Project/Scenes/Ilha_Principal.unity";
        private const string BuildingPrefix = "Construção — ";
        private const string TerrainPath = "Ilha v3 — teste/Terreno v3 (heightmap)";
        private const string SpecFolder = "specs/224-portas-visiveis";
        private const string BackupFolder = "output/224-backup";
        private const string AppliedFileName = "aplicado.json";

        private const float PlanMargin = 3f;
        private const float FlattenMargin = 0.5f;
        private const float FlattenTransition = 1.5f;
        private const float FloorOffset = 0.05f;
        private const float PathRadius = 0.75f;
        private const float PathSearchRadius = 30f;
        private const float StartOffset = 1.2f;
        private const float MaxSlope = 0.45f;
        private const float SlopePenalty = 4f;
        private const float BorderWeight = 0.6f;
        private const float StepLength = 0.25f;

        private static readonly CultureInfo Pt = new CultureInfo("pt-BR");
        private static readonly Vector3 BlockerHalfExtents = new Vector3(0.35f, 0.8f, 0.35f);

        private enum FlattenKind { None, Plan, RampFront }

        private sealed class Change
        {
            public string Name;
            public float Yaw;
            public float Dx;
            public float Dz;
            public bool HasCenter;
            public float CenterX;
            public float CenterZ;
            public float Floor;
            public FlattenKind Flatten;
        }

        // Tabela da simulação de 18/12, revista com a entrada pelo marcador `Entrada` (giro em Y, deslocamento ou novo centro/piso, e aplainamento).
        private static readonly Change[][] Stages =
        {
            new[]
            {
                new Change { Name = "Venda_177", Yaw = 90f, Dx = 1f },
                new Change { Name = "Casa_Faria_185", Yaw = 180f, HasCenter = true, CenterX = 374f, CenterZ = 5f, Floor = 9.9f, Flatten = FlattenKind.Plan },
                new Change { Name = "Casa_Moura_186", Yaw = 180f },
                new Change { Name = "Padaria_181", Yaw = 90f, Dz = 1f },
                new Change { Name = "Casa_Nogueira_192", Yaw = 180f, Dx = -1f, Dz = 2f },
            },
            new[]
            {
                new Change { Name = "Igreja_180", Yaw = 180f, Flatten = FlattenKind.RampFront },
                new Change { Name = "Oficina_Nina_220", Yaw = -90f, Dx = 1f },
                new Change { Name = "Casa_Batista_189", Yaw = 180f, Dz = -1f },
                new Change { Name = "Casa_Neves_187", Yaw = 180f, Dx = -1f, Dz = 2f },
            },
            new[]
            {
                new Change { Name = "Casa_Gomes_176", Yaw = 90f },
                new Change { Name = "B2_Modular_158", Yaw = -90f, Dx = 1f },
                new Change { Name = "Casa_Marcal_Raul_194", Yaw = 180f, Dx = -2f },
            },
        };

        [MenuItem("Freyja/Portas visíveis/Simular etapa 1")]
        private static void SimularEtapa1() => RunStage(1, false);

        [MenuItem("Freyja/Portas visíveis/Simular etapa 2")]
        private static void SimularEtapa2() => RunStage(2, false);

        [MenuItem("Freyja/Portas visíveis/Simular etapa 3")]
        private static void SimularEtapa3() => RunStage(3, false);

        [MenuItem("Freyja/Portas visíveis/Aplicar etapa 1")]
        private static void AplicarEtapa1() => RunStage(1, true);

        [MenuItem("Freyja/Portas visíveis/Aplicar etapa 2")]
        private static void AplicarEtapa2() => RunStage(2, true);

        [MenuItem("Freyja/Portas visíveis/Aplicar etapa 3")]
        private static void AplicarEtapa3() => RunStage(3, true);

        [MenuItem("Freyja/Portas visíveis/Simular caminhos que faltam")]
        private static void SimularCaminhos() => Execute("simular-caminhos", Array.Empty<Change>(), false, true);

        [MenuItem("Freyja/Portas visíveis/Pintar caminhos que faltam (todas as portas)")]
        private static void PintarCaminhos() => Execute("pintar-caminhos", Array.Empty<Change>(), true, true);

        [MenuItem("Freyja/Portas visíveis/Simular escadas soltas")]
        private static void SimularEscadas() => LinkStairs(false);

        [MenuItem("Freyja/Portas visíveis/Ligar escadas aos caminhos")]
        private static void LigarEscadas() => LinkStairs(true);

        // Cada ponta de escadaria (degrau mais baixo e mais alto) precisa chegar a um caminho.
        private static void LinkStairs(bool apply)
        {
            string refusal = Refusal();
            if (refusal != null) { Debug.LogWarning("[Portas 224] " + refusal); return; }
            string action = apply ? "ligar-escadas" : "simular-escadas";
            var log = new List<string>();
            var errors = new List<string>();
            GameObject root = GameObject.Find("Ilha v3 — teste/Escadarias");
            Terrain terrain = FindTerrain();
            if (root == null || terrain == null) { Debug.LogWarning("[Portas 224] Escadarias ou terreno ausentes."); return; }

            var spots = new List<DoorSpot>();
            foreach (Transform stair in root.transform)
            {
                if (!stair.gameObject.activeInHierarchy) continue;
                Renderer[] rs = stair.GetComponentsInChildren<Renderer>();
                // As escadas de pedra (238) têm malhas inteiras e marcam as pontas com os filhos Pé e Topo.
                Transform foot = stair.Find("Pé"), head = stair.Find("Topo");
                bool marked = foot != null && head != null;
                if (!marked && rs.Length < 2) continue;
                Vector3 low = marked ? foot.position : rs.OrderBy(r => r.bounds.center.y).First().bounds.center;
                Vector3 high = marked ? head.position : rs.OrderByDescending(r => r.bounds.center.y).First().bounds.center;
                Vector3 run = high - low;
                run.y = 0f;
                if (run.sqrMagnitude < 0.01f) continue;
                run.Normalize();
                spots.Add(new DoorSpot { Name = stair.name + " (embaixo)", Pos = low - run * 0.6f, Out = -run });
                spots.Add(new DoorSpot { Name = stair.name + " (em cima)", Pos = high + run * 0.6f, Out = run });
            }

            TerrainWork tw = TerrainWork.Load(terrain);
            PaintMissingPaths(tw, spots, log, out int painted, out int linked, out int noRoute);
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            if (apply)
            {
                Commit(tw, action, stamp, errors);
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            }
            var sb = new StringBuilder();
            sb.AppendLine($"# Ferramenta 224 — {action}");
            sb.AppendLine();
            sb.AppendLine(apply ? "Modo: aplicar (terreno com backup; cena não salva)." : "Modo: simular. Nada é gravado.");
            sb.AppendLine();
            foreach (string line in log) sb.AppendLine(line);
            foreach (string e in errors) sb.AppendLine("- ERRO: " + e);
            WriteSpecReport(action, sb.ToString());
            Debug.Log($"[Portas 224] {action}: {spots.Count} pontas, {linked} já ligadas, {painted} pintadas, {noRoute} sem rota.");
        }

        private static void RunStage(int stage, bool apply)
        {
            string action = (apply ? "aplicar" : "simular") + "-etapa-" + stage;
            Execute(action, Stages[stage - 1], apply, false);
        }

        private static void Execute(string action, Change[] changes, bool apply, bool allDoors)
        {
            string refusal = Refusal();
            if (refusal != null)
            {
                Debug.LogWarning("[Portas 224] " + refusal);
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine($"# Ferramenta 224 — {action}");
            sb.AppendLine();
            sb.AppendLine(apply
                ? "Modo: aplicar. Grava transforms, terreno (com backup) e NavMesh na cena aberta; a cena não é salva."
                : "Modo: simular. Nada é gravado; transforms voltam ao estado original no fim.");
            sb.AppendLine();

            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            var restore = new List<Rec>();
            var moved = new HashSet<Transform>();
            var pointMoves = new List<PointMove>();
            var giros = new List<string>();
            var flatLog = new List<string>();
            var pathLog = new List<string>();
            var skipped = new HashSet<string>(StringComparer.Ordinal);
            var entries = new List<AppliedEntry>();
            var errors = new List<string>();
            int painted = 0, linked = 0, noRoute = 0;
            var applied = new AppliedFile();

            try
            {
                Terrain terrain = FindTerrain();
                if (terrain == null) throw new InvalidOperationException("Terrain da ilha não encontrado.");

                Dictionary<string, BuildingReveal> lookup = FindBuildings();
                foreach (Change c in changes)
                    if (!lookup.ContainsKey(c.Name))
                        throw new InvalidOperationException($"Construção {BuildingPrefix}{c.Name} ausente na cena.");

                if (apply) applied = ReadApplied();
                TerrainWork tw = TerrainWork.Load(terrain);
                // Cada ponto pertence a uma só construção: acessos pelo nome do lote, os demais pela planta mais próxima (até 3 m).
                Dictionary<Transform, string> owners = AssignPointOwners(CollectPointTransforms(), lookup);

                // 1) Giros e deslocamentos, com os pontos de NPC e de interação que estiverem na planta.
                foreach (Change c in changes)
                {
                    if (apply && applied.entradas.Any(e => e.nome == c.Name))
                    {
                        skipped.Add(c.Name);
                        giros.Add($"- {c.Name}: já aplicada em outra execução; pulada.");
                        continue;
                    }
                    Transform b = lookup[c.Name].transform;
                    var entry = new AppliedEntry { nome = c.Name, posAntes = b.position, rotAntes = b.eulerAngles };
                    MoveBuilding(c, b, apply, restore, moved,
                        owners.Where(kv => kv.Value == c.Name).Select(kv => kv.Key).ToList(), pointMoves, giros);
                    entry.posDepois = b.position;
                    entry.rotDepois = b.eulerAngles;
                    entries.Add(entry);
                }
                Physics.SyncTransforms();

                // 2) Pontos movidos: ajuste de Y pelo chão, ignorando NPCs.
                foreach (PointMove pm in pointMoves)
                {
                    if (apply) Undo.RecordObject(pm.T, "Portas visíveis 224");
                    Vector3 p = pm.T.position;
                    p.y = GroundY(p, terrain);
                    pm.T.position = p;
                    pm.To = p;
                }
                Physics.SyncTransforms();

                // 3) Aplainamento do entorno (depois das transformações).
                foreach (Change c in changes)
                {
                    if (c.Flatten == FlattenKind.None || skipped.Contains(c.Name)) continue;
                    Transform b = lookup[c.Name].transform;
                    if (c.Flatten == FlattenKind.Plan)
                    {
                        FlatRect rect = PlanRect(b, FlattenMargin);
                        if (rect == null) { flatLog.Add($"- {c.Name}: sem renderers; não aplainada."); continue; }
                        ApplyFlatten(tw, rect, c.Floor - FloorOffset, c.Name, flatLog);
                    }
                    else
                    {
                        if (!FixedCameraAudit.TryGetMainDoor(lookup[c.Name], out Vector3 doorPos, out Vector3 outward))
                        {
                            flatLog.Add($"- {c.Name}: porta principal não encontrada; sem aplainamento.");
                            continue;
                        }
                        FlatRect rect = RampRect(b, outward, out float baseY);
                        if (rect == null) { flatLog.Add($"- {c.Name}: rampa da entrada não encontrada; sem aplainamento."); continue; }
                        ApplyFlatten(tw, rect, baseY, c.Name, flatLog);
                    }
                }

                // 4) Caminhos até as portas, com a rede de ruas já no lugar.
                var doorBuildings = allDoors
                    ? lookup.Values.Where(b => b.gameObject.activeInHierarchy).OrderBy(b => b.name, StringComparer.Ordinal).ToList()
                    : changes.Where(c => !skipped.Contains(c.Name)).Select(c => lookup[c.Name]).ToList();
                var spots = new List<DoorSpot>();
                foreach (BuildingReveal b in doorBuildings)
                {
                    if (FixedCameraAudit.TryGetMainDoor(b, out Vector3 pos, out Vector3 outward))
                        spots.Add(new DoorSpot { Name = b.name, Pos = pos, Out = outward });
                    else
                        pathLog.Add($"- {b.name}: sem porta principal.");
                }
                PaintMissingPaths(tw, spots, pathLog, out painted, out linked, out noRoute);

                if (apply)
                {
                    Commit(tw, action, stamp, errors);
                    if (entries.Count > 0)
                    {
                        // Os moradores já foram movidos; a malha usa a geometria nova.
                        applied.entradas.AddRange(entries);
                        WriteApplied(applied);
                        IslandWaypointSetup.BakeNavMesh();
                    }
                    AssetDatabase.SaveAssets();
                    EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
                }
            }
            catch (Exception ex)
            {
                errors.Add(ex.Message);
                Debug.LogError("[Portas 224] " + ex.Message);
            }
            finally
            {
                if (!apply) RestoreAll(restore);
                Physics.SyncTransforms();
            }

            sb.AppendLine("## Giros e deslocamentos");
            sb.AppendLine();
            foreach (string line in giros) sb.AppendLine(line);
            if (giros.Count == 0) sb.AppendLine("Nenhuma construção para girar.");
            sb.AppendLine();

            sb.AppendLine("## Pontos dos moradores e de interação");
            sb.AppendLine();
            foreach (PointMove pm in pointMoves)
                sb.AppendLine($"- {pm.Label}: de {V(pm.From)} para {V(pm.To)}.");
            sb.AppendLine($"Total: {pointMoves.Count} pontos.");
            sb.AppendLine();

            sb.AppendLine("## Aplainamento");
            sb.AppendLine();
            foreach (string line in flatLog) sb.AppendLine(line);
            if (flatLog.Count == 0) sb.AppendLine("Nada a aplainar.");
            sb.AppendLine();

            sb.AppendLine("## Caminhos até a porta");
            sb.AppendLine();
            foreach (string line in pathLog) sb.AppendLine(line);
            if (pathLog.Count == 0) sb.AppendLine("Nenhuma porta.");
            sb.AppendLine();

            sb.AppendLine("## Navegação");
            sb.AppendLine();
            sb.AppendLine(apply && entries.Count > 0
                ? "Malha NavegacaoV3 refeita por IslandWaypointSetup.BakeNavMesh (waypoints não foram gerados)."
                : "Malha não refeita (simulação ou nenhuma construção movida).");
            sb.AppendLine();

            if (errors.Count > 0)
            {
                sb.AppendLine("## Erros");
                sb.AppendLine();
                foreach (string e in errors) sb.AppendLine("- " + e);
                sb.AppendLine();
            }

            string summary = $"{action}: {entries.Count} construções, {pointMoves.Count} pontos movidos, " +
                             $"{painted} caminhos pintados, {linked} já ligados, {noRoute} sem rota" +
                             (errors.Count > 0 ? $", {errors.Count} erro(s)" : string.Empty) + ".";
            string path = WriteSpecReport(action, sb.ToString());
            Debug.Log($"[Portas 224] {summary} Relatório: {path}");
        }

        // ---------- Transformações ----------

        private sealed class PointMove
        {
            public Transform T;
            public Vector3 From;
            public Vector3 To;
            public string Label;
        }

        private struct Rec
        {
            public Transform T;
            public Vector3 Pos;
            public Quaternion Rot;
        }

        private static void MoveBuilding(Change c, Transform b, bool apply, List<Rec> restore, HashSet<Transform> moved,
            List<Transform> allPoints, List<PointMove> pointMoves, List<string> giros)
        {
            Vector3 posBefore = b.position;
            Quaternion rotBefore = b.rotation;
            // Objetos fora da construção que levam o nome dela (luzes da noite, por exemplo).
            var companions = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(x => x != b && x.name.Contains(c.Name) && !x.IsChildOf(b) &&
                            (x.parent == null || !x.parent.name.Contains(c.Name)))
                .ToList();
            Bounds plan = PlanBounds(b);
            var pivot = new Vector3(plan.center.x, b.position.y, plan.center.z);
            Rect area = Rect.MinMaxRect(plan.min.x - PlanMargin, plan.min.z - PlanMargin,
                plan.max.x + PlanMargin, plan.max.z + PlanMargin);

            var nearby = allPoints
                .Where(p => p != null && !moved.Contains(p) && !p.IsChildOf(b)
                            && area.Contains(new Vector2(p.position.x, p.position.z)))
                .ToList();
            var from = nearby.Select(p => p.position).ToList();

            Touch(b, apply, restore);
            foreach (Transform p in nearby) Touch(p, apply, restore);

            Quaternion q = Quaternion.Euler(0f, c.Yaw, 0f);
            b.RotateAround(pivot, Vector3.up, c.Yaw);

            Bounds after = PlanBounds(b);
            Vector3 t = c.HasCenter
                ? new Vector3(c.CenterX - after.center.x, c.Floor - b.position.y, c.CenterZ - after.center.z)
                : new Vector3(c.Dx, 0f, c.Dz);
            b.position += t;

            Matrix4x4 rigid = Matrix4x4.TRS(b.position, b.rotation, Vector3.one) *
                              Matrix4x4.TRS(posBefore, rotBefore, Vector3.one).inverse;
            Quaternion dq = b.rotation * Quaternion.Inverse(rotBefore);
            foreach (Transform comp in companions)
            {
                Touch(comp, apply, restore);
                comp.SetPositionAndRotation(rigid.MultiplyPoint3x4(comp.position), dq * comp.rotation);
            }

            for (int i = 0; i < nearby.Count; i++)
            {
                Transform p = nearby[i];
                Vector3 rotated = pivot + q * (from[i] - pivot);
                p.SetPositionAndRotation(rotated + t, q * p.rotation);
                moved.Add(p);
                pointMoves.Add(new PointMove { T = p, From = from[i], Label = PointLabel(p) });
            }

            // Acessos e pontos "front_" vão para a frente da porta nova, em vez de girar com a casa.
            BuildingReveal reveal = b.GetComponent<BuildingReveal>();
            if (reveal != null && FixedCameraAudit.TryGetMainDoor(reveal, out Vector3 door, out Vector3 outDir))
            {
                Vector3 right = new Vector3(-outDir.z, 0f, outDir.x);
                var fronts = nearby.Where(p => p.parent != null && p.parent.name == "Acessos" || p.name.StartsWith("front_", StringComparison.Ordinal)).ToList();
                foreach (var group in fronts.GroupBy(p => p.name.Contains("_posto_") ? p.name.Substring(0, p.name.IndexOf("_posto_", StringComparison.Ordinal)) : "\u0000" + p.name))
                {
                    var ordered = group.OrderBy(p => p.name, StringComparer.Ordinal).ToList();
                    for (int i = 0; i < ordered.Count; i++)
                    {
                        Transform p = ordered[i];
                        Vector3 target;
                        if (p.parent != null && p.parent.name == "Acessos") target = door + outDir * 1.3f;
                        else if (!p.name.Contains("_posto_")) target = door + outDir * 1.8f;
                        else target = door + outDir * 2.6f + right * ((i - (ordered.Count - 1) * 0.5f) * 1.1f);
                        p.SetPositionAndRotation(new Vector3(target.x, b.position.y, target.z), Quaternion.LookRotation(-outDir, Vector3.up));
                    }
                }
            }

            string destino = c.HasCenter
                ? $"novo centro ({F(c.CenterX)}, {F(c.CenterZ)}), piso {F(c.Floor)}"
                : $"deslocamento ({F(c.Dx)}, {F(c.Dz)})";
            giros.Add($"- {c.Name}: giro {F(c.Yaw)}°, {destino}. Antes {V(posBefore)}, depois {V(b.position)}; {nearby.Count} pontos e {companions.Count} objetos com o nome dela acompanham.");
        }

        private static void Touch(Transform t, bool apply, List<Rec> restore)
        {
            if (apply) Undo.RecordObject(t, "Portas visíveis 224");
            else restore.Add(new Rec { T = t, Pos = t.position, Rot = t.rotation });
        }

        private static void RestoreAll(List<Rec> restore)
        {
            for (int i = restore.Count - 1; i >= 0; i--)
                if (restore[i].T != null) restore[i].T.SetPositionAndRotation(restore[i].Pos, restore[i].Rot);
        }

        private static Bounds PlanBounds(Transform b)
        {
            Renderer[] rs = b.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(b.position, Vector3.zero);
            Bounds bb = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) bb.Encapsulate(rs[i].bounds);
            return bb;
        }

        // Pontos referenciados por NpcLocationRegistry.points[].point e SmartObject.slots[].approach/pose.
        private static List<Transform> CollectPointTransforms()
        {
            var set = new HashSet<Transform>();
            foreach (NpcLocationRegistry reg in UnityEngine.Object.FindObjectsByType<NpcLocationRegistry>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                SerializedProperty pts = new SerializedObject(reg).FindProperty("points");
                if (pts == null) continue;
                for (int i = 0; i < pts.arraySize; i++)
                {
                    Transform t = pts.GetArrayElementAtIndex(i).FindPropertyRelative("point").objectReferenceValue as Transform;
                    if (t != null) set.Add(t);
                }
            }
            // Vagas de SmartObject não entram: as que pertencem a uma construção já são filhas dela,
            // e as soltas (bancos, postos do largo) ficam onde estão.
            return set.ToList();
        }

        private static Dictionary<Transform, string> AssignPointOwners(List<Transform> points, Dictionary<string, BuildingReveal> lookup)
        {
            var plans = lookup.ToDictionary(kv => kv.Key, kv => PlanBounds(kv.Value.transform));
            var result = new Dictionary<Transform, string>();
            foreach (Transform p in points)
            {
                if (p == null) continue;
                if (p.parent != null && p.parent.name == "Acessos")
                {
                    var lot = lookup.FirstOrDefault(kv => kv.Value.transform.parent != null && kv.Value.transform.parent.name == p.name);
                    if (lot.Value != null) result[p] = lot.Key;
                    continue;
                }
                string best = null;
                float bestD = PlanMargin;
                foreach (var kv in plans)
                {
                    Bounds bb = kv.Value;
                    float dx = Mathf.Max(bb.min.x - p.position.x, 0f, p.position.x - bb.max.x);
                    float dz = Mathf.Max(bb.min.z - p.position.z, 0f, p.position.z - bb.max.z);
                    float d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d <= bestD) { bestD = d; best = kv.Key; }
                }
                if (best != null) result[p] = best;
            }
            // Postos de um mesmo grupo (ex.: front_B3_posto_1..3) seguem o dono da maioria.
            foreach (var group in result.Keys.ToList()
                         .Where(t => t.name.Contains("_posto_"))
                         .GroupBy(t => t.name.Substring(0, t.name.IndexOf("_posto_", StringComparison.Ordinal))))
            {
                string owner = group.GroupBy(t => result[t]).OrderByDescending(g => g.Count()).First().Key;
                foreach (Transform t in group) result[t] = owner;
            }
            return result;
        }

        private static string PointLabel(Transform p) => p.name + " (" + (p.parent != null ? p.parent.name : "raiz") + ")";

        // Chão sob o ponto: raio de y+5 para baixo, 10 m, ignorando NPCs. Sem colisão, usa o terreno.
        private static float GroundY(Vector3 p, Terrain terrain)
        {
            RaycastHit best = default;
            bool found = false;
            foreach (RaycastHit h in Physics.RaycastAll(new Vector3(p.x, p.y + 5f, p.z), Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore))
            {
                // Ignora o que está mais de 1 m acima da altura de partida (beirais e telhados).
                if (IsMoradores(h.collider.transform) || h.normal.y < 0.5f || h.point.y > p.y + 1f) continue;
                if (found && h.distance >= best.distance) continue;
                best = h;
                found = true;
            }
            return found ? best.point.y : terrain.SampleHeight(p) + terrain.transform.position.y;
        }

        private static bool IsMoradores(Transform t)
        {
            for (Transform cur = t; cur != null; cur = cur.parent)
                if (cur.name == "Moradores") return true;
            return false;
        }

        // ---------- Aplainamento ----------

        private sealed class FlatRect
        {
            public Vector3 Center;
            public Vector3 Right;
            public Vector3 Fwd;
            public float HalfU;
            public float HalfV;
        }

        private static FlatRect PlanRect(Transform b, float margin)
        {
            Renderer[] rs = b.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return null;
            Bounds plan = PlanBounds(b);
            var center = new Vector3(plan.center.x, 0f, plan.center.z);
            Quaternion q = Quaternion.Euler(0f, b.eulerAngles.y, 0f);
            return Frame(rs, center, q * Vector3.right, q * Vector3.forward, margin);
        }

        // Retângulo de 4 × 6 m logo à frente da rampa da entrada, no sentido da porta.
        private static FlatRect RampRect(Transform b, Vector3 outward, out float baseY)
        {
            baseY = 0f;
            Transform ramp = b.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name.StartsWith("Rampa da entrada", StringComparison.Ordinal));
            if (ramp == null) return null;
            // A rampa pode ter só colisor (Igreja): usa renderers e, sem eles, colisores.
            List<Bounds> parts = ramp.GetComponentsInChildren<Renderer>(true).Select(r => r.bounds).ToList();
            if (parts.Count == 0) parts = ramp.GetComponentsInChildren<Collider>(true).Select(c => c.bounds).ToList();
            if (parts.Count == 0) return null;

            Bounds rb = parts[0];
            for (int i = 1; i < parts.Count; i++) rb.Encapsulate(parts[i]);
            baseY = rb.min.y;

            Vector3 fwd = new Vector3(outward.x, 0f, outward.z).normalized;
            Vector3 right = new Vector3(-fwd.z, 0f, fwd.x);
            Vector3 cc = new Vector3(rb.center.x, 0f, rb.center.z);
            float edge = float.MinValue;
            foreach (Bounds b2 in parts)
            {
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? b2.min.x : b2.max.x, 0f, (i & 2) == 0 ? b2.min.z : b2.max.z);
                    edge = Mathf.Max(edge, Vector3.Dot(corner - cc, fwd));
                }
            }
            // Patamar de 3 × 3 m logo em frente à rampa (um retângulo maior cortava até 3,7 m perto da escadaria).
            Vector3 center = cc + fwd * edge + fwd * 1.5f;
            return new FlatRect { Center = center, Right = right, Fwd = fwd, HalfU = 1.5f, HalfV = 1.5f };
        }

        private static FlatRect Frame(Renderer[] rs, Vector3 center, Vector3 right, Vector3 fwd, float margin)
        {
            float minU = float.MaxValue, maxU = float.MinValue, minV = float.MaxValue, maxV = float.MinValue;
            foreach (Renderer r in rs)
            {
                Bounds rb = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? rb.min.x : rb.max.x, 0f, (i & 2) == 0 ? rb.min.z : rb.max.z);
                    Vector3 d = corner - center;
                    float u = Vector3.Dot(d, right);
                    float v = Vector3.Dot(d, fwd);
                    minU = Mathf.Min(minU, u);
                    maxU = Mathf.Max(maxU, u);
                    minV = Mathf.Min(minV, v);
                    maxV = Mathf.Max(maxV, v);
                }
            }
            return new FlatRect
            {
                Center = center + right * ((minU + maxU) * 0.5f) + fwd * ((minV + maxV) * 0.5f),
                Right = right,
                Fwd = fwd,
                HalfU = (maxU - minU) * 0.5f + margin,
                HalfV = (maxV - minV) * 0.5f + margin,
            };
        }

        // Distância horizontal para fora do retângulo (zero dentro).
        private static float OutsideDistance(FlatRect r, Vector3 p)
        {
            Vector3 d = p - r.Center;
            d.y = 0f;
            float du = Mathf.Max(0f, Mathf.Abs(Vector3.Dot(d, r.Right)) - r.HalfU);
            float dv = Mathf.Max(0f, Mathf.Abs(Vector3.Dot(d, r.Fwd)) - r.HalfV);
            return Mathf.Sqrt(du * du + dv * dv);
        }

        private static void ApplyFlatten(TerrainWork tw, FlatRect r, float target, string label, List<string> log)
        {
            float reach = FlattenTransition + 1f;
            float ex = Mathf.Abs(r.Right.x) * r.HalfU + Mathf.Abs(r.Fwd.x) * r.HalfV + reach;
            float ez = Mathf.Abs(r.Right.z) * r.HalfU + Mathf.Abs(r.Fwd.z) * r.HalfV + reach;
            int x0 = IndexX(tw, r.Center.x - ex), x1 = IndexX(tw, r.Center.x + ex);
            int z0 = IndexZ(tw, r.Center.z - ez), z1 = IndexZ(tw, r.Center.z + ez);

            int minX = int.MaxValue, maxX = -1, minZ = int.MaxValue, maxZ = -1, n = 0;
            float maxDelta = 0f;
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    float d = OutsideDistance(r, tw.HeightPos(x, z));
                    if (d > FlattenTransition) continue;
                    float orig = tw.HeightY(x, z);
                    float next = d <= 0f ? target : Mathf.Lerp(target, orig, d / FlattenTransition);
                    if (Mathf.Abs(next - orig) < 0.0005f) continue;
                    tw.SetHeightY(x, z, next);
                    maxDelta = Mathf.Max(maxDelta, Mathf.Abs(next - orig));
                    n++;
                    minX = Mathf.Min(minX, x);
                    maxX = Mathf.Max(maxX, x);
                    minZ = Mathf.Min(minZ, z);
                    maxZ = Mathf.Max(maxZ, z);
                }

            if (n == 0)
            {
                log.Add($"- {label}: terreno já na altura alvo {F(target)} m; nada a mudar.");
                return;
            }
            tw.DirtyHeights.Add(new Win { X = minX, Z = minZ, W = maxX - minX + 1, H = maxZ - minZ + 1 });
            float cellArea = (tw.Size.x / (tw.Res - 1)) * (tw.Size.z / (tw.Res - 1));
            log.Add($"- {label}: alvo {F(target)} m; {n} amostras ({F(n * cellArea)} m²), variação máxima {F(maxDelta)} m.");
        }

        private static int IndexX(TerrainWork tw, float wx)
        {
            float v = (wx - tw.Origin.x) / tw.Size.x * (tw.Res - 1);
            return Mathf.Clamp(Mathf.RoundToInt(v), 0, tw.Res - 1);
        }

        private static int IndexZ(TerrainWork tw, float wz)
        {
            float v = (wz - tw.Origin.z) / tw.Size.z * (tw.Res - 1);
            return Mathf.Clamp(Mathf.RoundToInt(v), 0, tw.Res - 1);
        }

        // ---------- Caminhos ----------

        private sealed class DoorSpot
        {
            public string Name;
            public Vector3 Pos;
            public Vector3 Out;
        }

        private sealed class Route
        {
            public readonly List<Vector3> Points = new List<Vector3>();
            public int GoalX;
            public int GoalZ;
            public float Length;
        }

        private static void PaintMissingPaths(TerrainWork tw, List<DoorSpot> spots, List<string> log,
            out int painted, out int linked, out int noRoute)
        {
            painted = 0;
            linked = 0;
            noRoute = 0;
            foreach (DoorSpot s in spots)
            {
                FixedCameraAudit.PathNetwork net = FixedCameraAudit.BuildPathNetwork(tw.Terrain, tw.Alpha);
                if (FixedCameraAudit.IsDoorLinked(net, s.Pos, s.Out))
                {
                    linked++;
                    log.Add($"- {s.Name}: ligada, sem pintar.");
                    continue;
                }
                Route route = FindRoute(tw, net, s.Pos, s.Out);
                if (route == null)
                {
                    noRoute++;
                    log.Add($"- {s.Name}: sem rota (raio de {F(PathSearchRadius)} m).");
                    continue;
                }
                int layer = tw.Alpha[route.GoalZ, route.GoalX, 2] >= tw.Alpha[route.GoalZ, route.GoalX, 3] ? 2 : 3;
                int cells = PaintRoute(tw, route, layer);
                painted++;
                log.Add($"- {s.Name}: camada {(layer == 2 ? "Paving (tijolo/piso)" : "Terra")}, rota de {F(route.Length)} m, {cells} células.");
            }
        }

        // Dijkstra na grade do alphamap, a partir da célula 1,2 m à frente da porta até a primeira célula da rede de ruas.
        private static Route FindRoute(TerrainWork tw, FixedCameraAudit.PathNetwork net, Vector3 doorPos, Vector3 outward)
        {
            Vector3 startWorld = doorPos + outward * StartOffset;
            if (!net.TryCell(startWorld, out int sx, out int sz)) return null;

            float cellX = tw.Size.x / (tw.W - 1);
            float cellZ = tw.Size.z / (tw.H - 1);
            int rx = Mathf.CeilToInt(PathSearchRadius / cellX) + 1;
            int rz = Mathf.CeilToInt(PathSearchRadius / cellZ) + 1;
            int x0 = Mathf.Max(0, sx - rx), x1 = Mathf.Min(tw.W - 1, sx + rx);
            int z0 = Mathf.Max(0, sz - rz), z1 = Mathf.Min(tw.H - 1, sz + rz);
            int ww = x1 - x0 + 1;
            int wh = z1 - z0 + 1;

            var cost = new float[ww * wh];
            var prev = new int[ww * wh];
            var state = new sbyte[ww * wh]; // 0 = não testada, 1 = livre, 2 = bloqueada
            for (int i = 0; i < cost.Length; i++)
            {
                cost[i] = float.MaxValue;
                prev[i] = -1;
            }

            int startId = (sx - x0) + (sz - z0) * ww;
            cost[startId] = 0f;
            var open = new SortedSet<(float Cost, int Id)>();
            open.Add((0f, startId));
            int goal = -1;

            while (open.Count > 0)
            {
                var cur = open.Min;
                open.Remove(cur);
                if (cur.Cost > cost[cur.Id]) continue;

                int cx = x0 + cur.Id % ww;
                int cz = z0 + cur.Id / ww;
                if (net.InNetwork(cx, cz))
                {
                    goal = cur.Id;
                    break;
                }

                Vector3 pa = tw.CellPos(cx, cz);
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int nx = cx + dx;
                        int nz = cz + dz;
                        if (nx < x0 || nx > x1 || nz < z0 || nz > z1) continue;
                        int id = (nx - x0) + (nz - z0) * ww;

                        Vector3 pb = tw.CellPos(nx, nz);
                        if (Mathf.Sqrt(Sq(pb.x - doorPos.x) + Sq(pb.z - doorPos.z)) > PathSearchRadius) continue;
                        float step = Mathf.Sqrt(Sq(pb.x - pa.x) + Sq(pb.z - pa.z));
                        float dh = Mathf.Abs(tw.SampleY(pb) - tw.SampleY(pa));
                        if (dh > MaxSlope * step) continue;

                        if (state[id] == 0) state[id] = (sbyte)(IsCellBlocked(tw, nx, nz) ? 2 : 1);
                        if (state[id] == 2) continue;

                        float next = cost[cur.Id] + step + SlopePenalty * dh;
                        if (next >= cost[id]) continue;
                        cost[id] = next;
                        prev[id] = cur.Id;
                        open.Add((next, id));
                    }
            }
            if (goal < 0) return null;

            var cells = new List<int>();
            for (int id = goal; id != -1; id = prev[id]) cells.Add(id);
            cells.Reverse();

            var route = new Route
            {
                GoalX = x0 + goal % ww,
                GoalZ = z0 + goal / ww,
            };
            route.Points.Add(doorPos);
            foreach (int id in cells)
                route.Points.Add(tw.CellPos(x0 + id % ww, z0 + id / ww));
            for (int i = 1; i < route.Points.Count; i++)
                route.Length += Vector3.Distance(route.Points[i - 1], route.Points[i]);
            return route;
        }

        private static bool IsCellBlocked(TerrainWork tw, int x, int z)
        {
            Vector3 c = tw.CellPos(x, z);
            c.y = tw.SampleY(c) + 1f;
            foreach (Collider col in Physics.OverlapBox(c, BlockerHalfExtents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
            {
                if (col is TerrainCollider) continue;
                if (IsMoradores(col.transform)) continue;
                return true;
            }
            return false;
        }

        // Pinta a rota com faixa de 1,5 m: núcleo com peso 1 na camada escolhida e borda de 1 célula com peso 0,6.
        // Células que já são caminho não são alteradas.
        private static int PaintRoute(TerrainWork tw, Route route, int layer)
        {
            float cellX = tw.Size.x / (tw.W - 1);
            float cellZ = tw.Size.z / (tw.H - 1);
            float reach = PathRadius + Mathf.Max(cellX, cellZ);
            int kx = Mathf.CeilToInt(reach / cellX) + 1;
            int kz = Mathf.CeilToInt(reach / cellZ) + 1;

            var samples = new List<Vector3>();
            for (int i = 1; i < route.Points.Count; i++)
            {
                Vector3 a = route.Points[i - 1];
                Vector3 b = route.Points[i];
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / StepLength));
                for (int k = 0; k < steps; k++)
                    samples.Add(Vector3.Lerp(a, b, k / (float)steps));
            }
            if (route.Points.Count > 0) samples.Add(route.Points[route.Points.Count - 1]);

            var core = new HashSet<int>();
            var border = new HashSet<int>();
            foreach (Vector3 p in samples)
            {
                int cx = Mathf.RoundToInt((p.x - tw.Origin.x) / cellX);
                int cz = Mathf.RoundToInt((p.z - tw.Origin.z) / cellZ);
                for (int z = cz - kz; z <= cz + kz; z++)
                    for (int x = cx - kx; x <= cx + kx; x++)
                    {
                        if (x < 0 || z < 0 || x >= tw.W || z >= tw.H) continue;
                        if (IsPath(tw, x, z)) continue;
                        Vector3 c = tw.CellPos(x, z);
                        float d = Mathf.Sqrt(Sq(c.x - p.x) + Sq(c.z - p.z));
                        int key = z * tw.W + x;
                        if (d <= PathRadius) core.Add(key);
                        else if (d <= reach) border.Add(key);
                    }
            }

            int minX = int.MaxValue, maxX = -1, minZ = int.MaxValue, maxZ = -1, painted = 0;
            foreach (int key in core)
            {
                int x = key % tw.W, z = key / tw.W;
                for (int l = 0; l < tw.Layers; l++) tw.Alpha[z, x, l] = l == layer ? 1f : 0f;
                Track(x, z, ref minX, ref maxX, ref minZ, ref maxZ);
                painted++;
            }
            foreach (int key in border)
            {
                if (core.Contains(key)) continue;
                int x = key % tw.W, z = key / tw.W;
                float others = 0f;
                for (int l = 0; l < tw.Layers; l++)
                    if (l != layer) others += tw.Alpha[z, x, l];
                float w = Mathf.Max(tw.Alpha[z, x, layer], BorderWeight);
                if (others <= 1e-5f)
                {
                    for (int l = 0; l < tw.Layers; l++) tw.Alpha[z, x, l] = l == layer ? 1f : 0f;
                }
                else
                {
                    float scale = (1f - w) / others;
                    for (int l = 0; l < tw.Layers; l++)
                        if (l != layer) tw.Alpha[z, x, l] *= scale;
                    tw.Alpha[z, x, layer] = w;
                }
                Track(x, z, ref minX, ref maxX, ref minZ, ref maxZ);
                painted++;
            }

            if (painted > 0)
                tw.DirtyAlpha.Add(new Win { X = minX, Z = minZ, W = maxX - minX + 1, H = maxZ - minZ + 1 });
            return painted;
        }

        private static void Track(int x, int z, ref int minX, ref int maxX, ref int minZ, ref int maxZ)
        {
            minX = Mathf.Min(minX, x);
            maxX = Mathf.Max(maxX, x);
            minZ = Mathf.Min(minZ, z);
            maxZ = Mathf.Max(maxZ, z);
        }

        private static bool IsPath(TerrainWork tw, int x, int z) => tw.Alpha[z, x, 2] + tw.Alpha[z, x, 3] > 0.5f;

        // ---------- Terreno: estado em memória e gravação por janela ----------

        private struct Win
        {
            public int X;
            public int Z;
            public int W;
            public int H;
        }

        private sealed class TerrainWork
        {
            public Terrain Terrain;
            public TerrainData Data;
            public Vector3 Origin;
            public Vector3 Size;
            public int Res;
            public int W;
            public int H;
            public int Layers;
            public float[,] Heights;   // [z, x], normalizado
            public float[,,] Alpha;    // [z, x, camada]
            public readonly List<Win> DirtyHeights = new List<Win>();
            public readonly List<Win> DirtyAlpha = new List<Win>();

            public static TerrainWork Load(Terrain terrain)
            {
                TerrainData td = terrain.terrainData;
                var tw = new TerrainWork
                {
                    Terrain = terrain,
                    Data = td,
                    Origin = terrain.transform.position,
                    Size = td.size,
                    Res = td.heightmapResolution,
                    W = td.alphamapWidth,
                    H = td.alphamapHeight,
                    Layers = td.alphamapLayers,
                };
                if (tw.Layers < 4) throw new InvalidOperationException("O terreno precisa das camadas Paving (2) e Terra (3).");
                tw.Heights = td.GetHeights(0, 0, tw.Res, tw.Res);
                tw.Alpha = td.GetAlphamaps(0, 0, tw.W, tw.H);
                return tw;
            }

            public Vector3 HeightPos(int x, int z) => new Vector3(Origin.x + x * Size.x / (Res - 1), 0f, Origin.z + z * Size.z / (Res - 1));
            public float HeightY(int x, int z) => Heights[z, x] * Size.y + Origin.y;
            public void SetHeightY(int x, int z, float y) => Heights[z, x] = (y - Origin.y) / Size.y;
            public Vector3 CellPos(int x, int z) => new Vector3(Origin.x + x * Size.x / (W - 1), 0f, Origin.z + z * Size.z / (H - 1));

            public float SampleY(Vector3 p)
            {
                int x = Mathf.Clamp(Mathf.RoundToInt((p.x - Origin.x) / Size.x * (Res - 1)), 0, Res - 1);
                int z = Mathf.Clamp(Mathf.RoundToInt((p.z - Origin.z) / Size.z * (Res - 1)), 0, Res - 1);
                return HeightY(x, z);
            }
        }

        // Backup das janelas tocadas (antes de qualquer escrita) e depois SetHeights/SetAlphamaps só nessas janelas.
        private static void Commit(TerrainWork tw, string action, string stamp, List<string> errors)
        {
            if (tw.DirtyHeights.Count == 0 && tw.DirtyAlpha.Count == 0) return;

            string dir = Path.Combine(RepoRoot(), BackupFolder);
            Directory.CreateDirectory(dir);
            string backupPath = Path.Combine(dir, $"{action}-{stamp}.bin");
            using (var bw = new BinaryWriter(File.Create(backupPath)))
            {
                foreach (Win w in tw.DirtyHeights)
                {
                    float[,] old = tw.Data.GetHeights(w.X, w.Z, w.W, w.H);
                    bw.Write(0); bw.Write(w.X); bw.Write(w.Z); bw.Write(w.W); bw.Write(w.H); bw.Write(0);
                    foreach (float v in old) bw.Write(v);
                }
                foreach (Win w in tw.DirtyAlpha)
                {
                    float[,,] old = tw.Data.GetAlphamaps(w.X, w.Z, w.W, w.H);
                    bw.Write(1); bw.Write(w.X); bw.Write(w.Z); bw.Write(w.W); bw.Write(w.H); bw.Write(tw.Layers);
                    foreach (float v in old) bw.Write(v);
                }
            }

            Undo.RegisterCompleteObjectUndo(tw.Data, "Portas visíveis 224 — terreno");
            foreach (Win w in tw.DirtyHeights)
            {
                var sub = new float[w.H, w.W];
                for (int z = 0; z < w.H; z++)
                    for (int x = 0; x < w.W; x++)
                        sub[z, x] = tw.Heights[w.Z + z, w.X + x];
                tw.Data.SetHeights(w.X, w.Z, sub);
            }
            foreach (Win w in tw.DirtyAlpha)
            {
                var sub = new float[w.H, w.W, tw.Layers];
                for (int z = 0; z < w.H; z++)
                    for (int x = 0; x < w.W; x++)
                        for (int l = 0; l < tw.Layers; l++)
                            sub[z, x, l] = tw.Alpha[w.Z + z, w.X + x, l];
                tw.Data.SetAlphamaps(w.X, w.Z, sub);
            }
            EditorUtility.SetDirty(tw.Data);
        }

        // ---------- Cena, construções e arquivos ----------

        private static string Refusal()
        {
            if (EditorApplication.isPlaying) return "Saia do Play Mode antes de usar a ferramenta 224.";
            string path = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            if (path != ScenePath) return $"A cena ativa é {path}; abra {ScenePath}.";
            return null;
        }

        private static Dictionary<string, BuildingReveal> FindBuildings()
        {
            var map = new Dictionary<string, BuildingReveal>(StringComparer.Ordinal);
            foreach (BuildingReveal b in UnityEngine.Object.FindObjectsByType<BuildingReveal>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string key = b.name.StartsWith(BuildingPrefix, StringComparison.Ordinal) ? b.name.Substring(BuildingPrefix.Length) : b.name;
                if (!map.ContainsKey(key)) map.Add(key, b);
            }
            return map;
        }

        private static Terrain FindTerrain()
        {
            GameObject named = GameObject.Find(TerrainPath);
            Terrain t = named != null ? named.GetComponent<Terrain>() : null;
            if (t != null && t.terrainData != null) return t;
            return UnityEngine.Object.FindObjectsByType<Terrain>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(x => x.enabled && x.terrainData != null)
                .OrderByDescending(x => x.terrainData.size.x * x.terrainData.size.z)
                .FirstOrDefault();
        }

        [Serializable]
        private sealed class AppliedFile
        {
            public List<AppliedEntry> entradas = new List<AppliedEntry>();
        }

        [Serializable]
        private sealed class AppliedEntry
        {
            public string nome;
            public Vector3 posAntes;
            public Vector3 rotAntes;
            public Vector3 posDepois;
            public Vector3 rotDepois;
        }

        private static AppliedFile ReadApplied()
        {
            string path = Path.Combine(RepoRoot(), SpecFolder, AppliedFileName);
            if (!File.Exists(path)) return new AppliedFile();
            return JsonUtility.FromJson<AppliedFile>(File.ReadAllText(path)) ?? new AppliedFile();
        }

        private static void WriteApplied(AppliedFile file)
        {
            string dir = Path.Combine(RepoRoot(), SpecFolder);
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, AppliedFileName), JsonUtility.ToJson(file, true), new UTF8Encoding(false));
        }

        private static string WriteSpecReport(string action, string text)
        {
            string dir = Path.Combine(RepoRoot(), SpecFolder);
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "ferramenta-" + action + ".md");
            File.WriteAllText(path, text, new UTF8Encoding(false));
            return path;
        }

        private static string RepoRoot() => Directory.GetParent(Application.dataPath).Parent.FullName;

        // ---------- Utilidades ----------

        private static float Sq(float v) => v * v;
        private static string F(float v) => v.ToString("0.0", Pt);
        private static string V(Vector3 v) => $"({F(v.x)}, {F(v.y)}, {F(v.z)})";
    }
}
