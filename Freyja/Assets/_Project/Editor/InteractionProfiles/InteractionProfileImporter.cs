using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Freyja.SmartObjects;
using UnityEditor;
using UnityEngine;

namespace Freyja.InteractionProfiles.Editor
{
    public sealed class InteractionProfileError
    {
        public string Path, Code, Message;
    }

    public sealed class InteractionFieldDiff
    {
        public string Field, Status, Detail;
    }

    public sealed class InteractionSlotDiff
    {
        public string SlotId, Status;
        public readonly List<InteractionFieldDiff> Fields = new List<InteractionFieldDiff>();
    }

    // Resultado do dry-run e da aplicação. Status: rejected, noop, update (dry-run) ou applied, rolled_back,
    // blocked_manual_edit (apply). Nada é gravado em rejected, noop e blocked_manual_edit.
    public sealed class InteractionProfilePlan
    {
        public string Status, Reason, Diff, ProfileJson, TargetPath, DestinationHash;
        public readonly List<InteractionProfileError> Errors = new List<InteractionProfileError>();
        public readonly List<InteractionSlotDiff> Slots = new List<InteractionSlotDiff>();
        public readonly List<string> LegacySlotIds = new List<string>();
        public bool Writes => Status == "update";
    }

    // Importador de perfil de interação (spec 132, FR-007). Projeta cada slot do perfil no SmartObject do prefab
    // (ou variante), criando/atualizando os Transforms Approach_/Pose_ filhos do root, com a origem gravada no slot.
    // Padrão do StudioActionPublisher: dry-run com diff, recheck do destino no apply, escrita com rollback.
    public static class InteractionProfileImporter
    {
        private const float PositionEpsilon = 1e-5f;
        private const float AngleEpsilonDegrees = 1e-3f;
        private const float ScaleEpsilon = 1e-6f;

        // Teste de falha: chamado com "before_save" (antes de gravar o prefab) e "after_save" (depois da gravação).
        internal static Action<string> StepHookForTests;

        private static AppliedSnapshot lastApplied;

        public static InteractionProfilePlan Plan(string profileJson, string targetPath)
        {
            var plan = new InteractionProfilePlan { ProfileJson = profileJson, TargetPath = targetPath };
            InteractionProfileDocument document = InteractionProfileDocument.Parse(profileJson, plan.Errors);

            if (!IsPrefabPath(targetPath) || AssetDatabase.LoadAssetAtPath<GameObject>(targetPath) == null)
            {
                plan.Errors.Add(Err("target", "target_invalid", "Destino precisa ser um prefab existente em Assets/ (.prefab)."));
                return Reject(plan, "target_invalid");
            }
            plan.DestinationHash = DestinationHash(targetPath);
            if (document == null) return Reject(plan, "profile_invalid");
            if (AssetDatabase.AssetPathToGUID(targetPath) != document.PrefabGuid)
            {
                plan.Errors.Add(Err("object.prefabGuid", "reference_mismatch", "O GUID do perfil não é o do prefab de destino."));
                return Reject(plan, "reference_mismatch");
            }

            GameObject root = PrefabUtility.LoadPrefabContents(targetPath);
            try
            {
                string structural = CheckStructure(root, document, plan);
                if (structural != null) return Reject(plan, structural);
                Compare(root, document, plan);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            plan.Status = plan.Slots.Any(s => s.Status != "unchanged") ? "update" : "noop";
            plan.Reason = plan.Status == "noop" ? "same_revision" : "projection_changed";
            plan.Diff = Describe(plan, document);
            return plan;
        }

        // Aplica o plano somente se o destino ainda tem o hash do dry-run. Edição externa: recusa com diff atualizado.
        public static InteractionProfilePlan Apply(InteractionProfilePlan plan, string expectedDestinationHash)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (plan.Status == "rejected") return plan;

            if (expectedDestinationHash != plan.DestinationHash || DestinationHash(plan.TargetPath) != expectedDestinationHash)
            {
                InteractionProfilePlan fresh = Plan(plan.ProfileJson, plan.TargetPath);
                fresh.Status = "blocked_manual_edit";
                fresh.Reason = "destination_changed";
                fresh.Diff = "Destino editado depois do dry-run; nada foi gravado. Diff atualizado:\n" + fresh.Diff;
                return fresh;
            }
            if (!plan.Writes) return plan;

            string absolute = Absolute(plan.TargetPath);
            byte[] snapshot = File.ReadAllBytes(absolute);
            InteractionProfileDocument document = InteractionProfileDocument.Parse(plan.ProfileJson, new List<InteractionProfileError>());
            try
            {
                WriteProjection(plan.TargetPath, document);
                StepHook("after_save");
                AssetDatabase.ImportAsset(plan.TargetPath, ImportAssetOptions.ForceSynchronousImport);
                InteractionProfilePlan verify = Plan(plan.ProfileJson, plan.TargetPath);
                if (verify.Status != "noop") throw new InvalidOperationException("verificação pós-apply divergiu: " + verify.Reason);
            }
            catch (Exception e)
            {
                plan.Status = "rolled_back";
                plan.Reason = e.Message;
                try
                {
                    Restore(plan.TargetPath, snapshot);
                }
                catch (Exception restoreError)
                {
                    plan.Reason = "rollback_failed: " + restoreError.Message + " (original: " + e.Message + ")";
                }
                return plan;
            }

            lastApplied = new AppliedSnapshot { Path = plan.TargetPath, Bytes = snapshot, AppliedHash = DestinationHash(plan.TargetPath) };
            plan.Status = "applied";
            plan.Reason = "applied";
            return plan;
        }

        // Desfaz explicitamente a última aplicação deste editor (o Ctrl+Z do Unity não cobre escrita de prefab em disco).
        // Recusa se o prefab mudou depois da aplicação, para não apagar edição manual.
        public static bool RevertLastApply(out string reason)
        {
            if (lastApplied == null)
            {
                reason = "nothing_to_revert";
                return false;
            }
            if (DestinationHash(lastApplied.Path) != lastApplied.AppliedHash)
            {
                reason = "destination_changed";
                return false;
            }
            Restore(lastApplied.Path, lastApplied.Bytes);
            lastApplied = null;
            reason = "reverted";
            return true;
        }

        public static string DestinationHash(string targetPath) =>
            InteractionProfileDocument.Sha256Hex(File.ReadAllBytes(Absolute(targetPath)));

        // ---- planejamento ----

        // Exige um único SmartObject no root, escala uniforme positiva e, se declarada, igual à do perfil.
        private static string CheckStructure(GameObject root, InteractionProfileDocument document, InteractionProfilePlan plan)
        {
            SmartObject[] objects = root.GetComponentsInChildren<SmartObject>(true);
            if (objects.Length != 1)
            {
                plan.Errors.Add(Err("object", "hierarchy_unsupported",
                    "O prefab precisa de exatamente um SmartObject no root; encontrados " + objects.Length + "."));
                return "hierarchy_unsupported";
            }
            if (objects[0].transform != root.transform)
            {
                plan.Errors.Add(Err("object", "hierarchy_unsupported", "SmartObject aninhado: precisa estar no root do prefab."));
                return "hierarchy_unsupported";
            }
            Vector3 scale = root.transform.localScale;
            float max = Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));
            float min = Mathf.Min(scale.x, Mathf.Min(scale.y, scale.z));
            if (min <= 0f || max - min > ScaleEpsilon * max)
            {
                plan.Errors.Add(Err("object.scale", "scale_unsupported", "Escala do root precisa ser uniforme e positiva."));
                return "scale_unsupported";
            }
            if (document.Scale.HasValue && (document.Scale.Value - scale).magnitude > 1e-4f)
            {
                plan.Errors.Add(Err("object.scale", "scale_mismatch", "Escala do perfil difere da do prefab de destino."));
                return "scale_mismatch";
            }
            if (objects[0].HasDuplicateSlotIds(out string duplicate))
            {
                plan.Errors.Add(Err("slots", "slot_duplicate_destination", "slotId \"" + duplicate + "\" repetido no destino."));
                return "slot_duplicate_destination";
            }
            return null;
        }

        private static void Compare(GameObject root, InteractionProfileDocument document, InteractionProfilePlan plan)
        {
            var smartObject = root.GetComponent<SmartObject>();
            foreach (DocumentSlot desired in document.Slots)
            {
                var diff = new InteractionSlotDiff { SlotId = desired.SlotId };
                if (!smartObject.TryGetSlot(desired.SlotId, out InteractionSlot current))
                {
                    diff.Status = "create";
                    foreach (string field in new[] { "activityIds", "approach", "pose", "source" })
                        diff.Fields.Add(new InteractionFieldDiff { Field = field, Status = "create", Detail = "slot novo" });
                }
                else
                {
                    bool sameActivities = current.ActivityIds.SequenceEqual(desired.ActivityIds);
                    diff.Fields.Add(Field("activityIds", sameActivities, "atividades " + string.Join(", ", desired.ActivityIds)));
                    diff.Fields.Add(PoseField("approach", current.Approach, root.transform, InteractionProfileDocument.ApproachPrefix + desired.SlotId,
                        desired.ApproachPosition, desired.ApproachRotation));
                    diff.Fields.Add(PoseField("pose", current.Pose, root.transform, InteractionProfileDocument.PosePrefix + desired.SlotId,
                        desired.PosePosition, desired.PoseRotation));
                    bool sameSource = current.SourceProfileId == document.Id && current.SourceRevision == document.Revision && current.SourceHash == desired.Hash;
                    diff.Fields.Add(Field("source", sameSource, "perfil " + document.Id + " rev " + document.Revision));
                    diff.Status = diff.Fields.Any(f => f.Status != "unchanged") ? "update" : "unchanged";
                }
                plan.Slots.Add(diff);
            }
            foreach (InteractionSlot slot in smartObject.Slots)
                if (slot != null && !document.Slots.Any(d => d.SlotId == slot.SlotId))
                    plan.LegacySlotIds.Add(slot.SlotId);
        }

        private static InteractionFieldDiff Field(string name, bool same, string detail) =>
            new InteractionFieldDiff { Field = name, Status = same ? "unchanged" : "update", Detail = detail };

        private static InteractionFieldDiff PoseField(string name, Transform current, Transform root, string childName, Vector3 position, Quaternion rotation)
        {
            if (current == null) return new InteractionFieldDiff { Field = name, Status = "update", Detail = "ponto ausente; criar " + childName };
            if (current.parent != root) return new InteractionFieldDiff { Field = name, Status = "update", Detail = "ponto fora do filho direto do SmartObject" };
            bool same = Vector3.Distance(current.localPosition, position) <= PositionEpsilon &&
                Quaternion.Angle(current.localRotation, rotation) <= AngleEpsilonDegrees;
            return Field(name, same, same ? "inalterado" : "posição ou rotação local diferem");
        }

        private static string Describe(InteractionProfilePlan plan, InteractionProfileDocument document)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Perfil " + document.Id + " rev " + document.Revision + " -> " + plan.TargetPath);
            foreach (InteractionSlotDiff slot in plan.Slots)
            {
                var changed = slot.Fields.Where(f => f.Status != "unchanged").Select(f => f.Field);
                sb.AppendLine("Slot " + slot.SlotId + ": " + slot.Status +
                    (slot.Status == "unchanged" ? string.Empty : " (" + string.Join(", ", changed) + ")"));
            }
            if (plan.LegacySlotIds.Count > 0)
                sb.AppendLine("Slots legados preservados: " + string.Join(", ", plan.LegacySlotIds));
            return sb.ToString().TrimEnd();
        }

        // ---- escrita ----

        private static void WriteProjection(string targetPath, InteractionProfileDocument document)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(targetPath);
            try
            {
                var smartObject = root.GetComponent<SmartObject>();
                var serialized = new SerializedObject(smartObject);
                serialized.Update();
                SerializedProperty slots = serialized.FindProperty("slots");
                foreach (DocumentSlot desired in document.Slots)
                {
                    int index = IndexOfSlot(slots, desired.SlotId);
                    bool isNew = index < 0;
                    if (isNew)
                    {
                        index = slots.arraySize;
                        slots.InsertArrayElementAtIndex(index);
                    }
                    SerializedProperty entry = slots.GetArrayElementAtIndex(index);
                    // Um slot novo herda referências do vizinho ao ser inserido: só reaproveita ponto de slot existente.
                    Transform currentApproach = isNew ? null : entry.FindPropertyRelative("approach").objectReferenceValue as Transform;
                    Transform currentPose = isNew ? null : entry.FindPropertyRelative("pose").objectReferenceValue as Transform;

                    entry.FindPropertyRelative("slotId").stringValue = desired.SlotId;
                    entry.FindPropertyRelative("enabled").boolValue = true;
                    SerializedProperty activities = entry.FindPropertyRelative("activityIds");
                    activities.arraySize = desired.ActivityIds.Length;
                    for (int i = 0; i < desired.ActivityIds.Length; i++)
                        activities.GetArrayElementAtIndex(i).stringValue = desired.ActivityIds[i];
                    entry.FindPropertyRelative("approach").objectReferenceValue = PoseTransform(currentApproach, root.transform,
                        InteractionProfileDocument.ApproachPrefix + desired.SlotId, desired.ApproachPosition, desired.ApproachRotation);
                    entry.FindPropertyRelative("pose").objectReferenceValue = PoseTransform(currentPose, root.transform,
                        InteractionProfileDocument.PosePrefix + desired.SlotId, desired.PosePosition, desired.PoseRotation);
                    entry.FindPropertyRelative("sourceProfileId").stringValue = document.Id;
                    entry.FindPropertyRelative("sourceRevision").intValue = document.Revision;
                    entry.FindPropertyRelative("sourceHash").stringValue = desired.Hash;
                }
                serialized.ApplyModifiedProperties();

                StepHook("before_save");
                PrefabUtility.SaveAsPrefabAsset(root, targetPath, out bool saved);
                if (!saved) throw new InvalidOperationException("Unity não salvou o prefab de destino.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Reaproveita o filho direto que o slot já usa; senão reaproveita ou cria o filho com o nome do slot.
        private static Transform PoseTransform(Transform existing, Transform root, string childName, Vector3 position, Quaternion rotation)
        {
            Transform point = existing != null && existing.parent == root ? existing : FindOrCreateChild(root, childName);
            point.localPosition = position;
            point.localRotation = rotation;
            point.localScale = Vector3.one;
            return point;
        }

        private static Transform FindOrCreateChild(Transform root, string name)
        {
            foreach (Transform child in root)
                if (child.name == name) return child;
            var created = new GameObject(name);
            created.transform.SetParent(root, false);
            return created.transform;
        }

        private static int IndexOfSlot(SerializedProperty slots, string slotId)
        {
            for (int i = 0; i < slots.arraySize; i++)
                if (slots.GetArrayElementAtIndex(i).FindPropertyRelative("slotId").stringValue == slotId) return i;
            return -1;
        }

        private static void Restore(string targetPath, byte[] bytes)
        {
            File.WriteAllBytes(Absolute(targetPath), bytes);
            AssetDatabase.ImportAsset(targetPath, ImportAssetOptions.ForceSynchronousImport);
        }

        private static void StepHook(string step) => StepHookForTests?.Invoke(step);

        private static string Absolute(string assetPath) => Path.Combine(Path.GetDirectoryName(Application.dataPath), assetPath);

        private static bool IsPrefabPath(string path) =>
            !string.IsNullOrEmpty(path) && path.StartsWith("Assets/", StringComparison.Ordinal) &&
            path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase);

        private static InteractionProfilePlan Reject(InteractionProfilePlan plan, string reason)
        {
            plan.Status = "rejected";
            plan.Reason = reason;
            return plan;
        }

        private static InteractionProfileError Err(string path, string code, string message) =>
            new InteractionProfileError { Path = path, Code = code, Message = message };

        private sealed class AppliedSnapshot
        {
            public string Path, AppliedHash;
            public byte[] Bytes;
        }
    }
}
