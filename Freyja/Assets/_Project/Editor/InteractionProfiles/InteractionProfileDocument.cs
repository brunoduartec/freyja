using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Freyja.InteractionProfiles.Editor
{
    // Perfil de interação v1 lido pelo Unity (spec 132, FR-001/FR-002). Mesmas regras de forma e de quaternion de
    // Tools/FreyjaStudioProof/interaction-profile.js; referências ao catálogo (ação publicada, capability) ficam com a API.
    internal sealed class InteractionProfileDocument
    {
        public const int SchemaVersion = 1;
        public const string ApproachPrefix = "Approach_";
        public const string PosePrefix = "Pose_";

        private static readonly Regex ProfileIdPattern = new Regex("^[a-z0-9][a-z0-9_-]{1,63}$");
        private static readonly Regex SlotIdPattern = new Regex("^[A-Za-z][A-Za-z0-9_-]{2,63}$");
        private static readonly Regex GuidPattern = new Regex("^[a-f0-9]{32}$");
        private static readonly Regex FileIdPattern = new Regex("^-?\\d+$");
        private static readonly string[] TopFields = { "schemaVersion", "id", "name", "revision", "object", "slots" };
        private static readonly string[] ObjectFields = { "prefabGuid", "fileId", "displayPath", "scale" };
        // label: opcional (aditivo ao v1), só validado; o importador não o projeta no prefab.
        private const int LabelMaxLength = 60;
        private static readonly string[] SlotFields = { "slotId", "label", "activityIds", "action", "approach", "use" };

        public string Id, Name, PrefabGuid, FileId, DisplayPath;
        public int Revision;
        public Vector3? Scale;
        public readonly List<DocumentSlot> Slots = new List<DocumentSlot>();

        // Devolve null quando há erros; os erros vão para `errors` com caminho, código e mensagem por campo.
        public static InteractionProfileDocument Parse(string json, List<InteractionProfileError> errors)
        {
            JObject root;
            try
            {
                root = JObject.Parse(json ?? string.Empty);
            }
            catch (JsonException e)
            {
                errors.Add(Err("", "json_invalid", "JSON inválido: " + e.Message));
                return null;
            }

            int before = errors.Count;
            CheckUnknown(root, TopFields, "", errors);
            var document = new InteractionProfileDocument();
            if (!(root["schemaVersion"] is JValue schema) || schema.Type != JTokenType.Integer || (int)schema != SchemaVersion)
                errors.Add(Err("schemaVersion", "schema_version", "schemaVersion deve ser " + SchemaVersion + "."));
            document.Id = ReadString(root, "id");
            if (document.Id == null || !ProfileIdPattern.IsMatch(document.Id))
                errors.Add(Err("id", "invalid_id", "id: minúsculas, números, _ ou -, 2 a 64 caracteres."));
            document.Name = ReadString(root, "name");
            if (string.IsNullOrWhiteSpace(document.Name) || document.Name.Length > 80)
                errors.Add(Err("name", "invalid_name", "Nome obrigatório, de 1 a 80 caracteres."));
            if (!ReadInt(root, "revision", out document.Revision) || document.Revision < 1)
                errors.Add(Err("revision", "invalid_revision", "revision: inteiro a partir de 1."));

            ParseObject(root["object"], document, errors);
            ParseSlots(root["slots"], document, errors);
            return errors.Count == before ? document : null;
        }

        private static void ParseObject(JToken token, InteractionProfileDocument document, List<InteractionProfileError> errors)
        {
            if (!(token is JObject obj))
            {
                errors.Add(Err("object", "invalid_type", "Objeto interativo obrigatório (prefabGuid, fileId, displayPath)."));
                return;
            }
            CheckUnknown(obj, ObjectFields, "object", errors);
            document.PrefabGuid = ReadString(obj, "prefabGuid");
            if (document.PrefabGuid == null || !GuidPattern.IsMatch(document.PrefabGuid))
                errors.Add(Err("object.prefabGuid", "invalid_guid", "GUID do prefab: 32 caracteres hexadecimais minúsculos."));
            document.FileId = ReadString(obj, "fileId");
            if (document.FileId == null || !FileIdPattern.IsMatch(document.FileId))
                errors.Add(Err("object.fileId", "invalid_file_id", "fileID do Unity: texto com dígitos (ex.: 100100000)."));
            document.DisplayPath = ReadString(obj, "displayPath");
            if (document.DisplayPath == null || !document.DisplayPath.StartsWith("Assets/", StringComparison.Ordinal) || document.DisplayPath.Length > 200)
                errors.Add(Err("object.displayPath", "invalid_display_path", "Caminho de exibição dentro de Assets/."));

            if (obj["scale"] == null) return;
            if (!(obj["scale"] is JArray scaleArray) || !TryFloats(scaleArray, 3, out float[] scale))
            {
                errors.Add(Err("object.scale", "scale_unsupported", "Escala precisa de três números."));
                return;
            }
            float max = Mathf.Max(scale[0], Mathf.Max(scale[1], scale[2]));
            float min = Mathf.Min(scale[0], Mathf.Min(scale[1], scale[2]));
            if (min <= 0f)
                errors.Add(Err("object.scale", "scale_unsupported", "Escala precisa ser positiva; espelhamento e zero não são suportados."));
            else if (max - min > 1e-6f * max)
                errors.Add(Err("object.scale", "scale_unsupported", "Só escala uniforme é suportada (x, y e z iguais)."));
            else document.Scale = new Vector3(scale[0], scale[1], scale[2]);
        }

        private static void ParseSlots(JToken token, InteractionProfileDocument document, List<InteractionProfileError> errors)
        {
            if (!(token is JArray slots) || slots.Count == 0)
            {
                errors.Add(Err("slots", "slots_required", "Informe ao menos um slot."));
                return;
            }
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < slots.Count; index++)
            {
                string basePath = "slots[" + index + "]";
                if (!(slots[index] is JObject slot))
                {
                    errors.Add(Err(basePath, "slot_incomplete", "Slot precisa ser um objeto."));
                    continue;
                }
                CheckUnknown(slot, SlotFields, basePath, errors);
                var item = new DocumentSlot();
                item.SlotId = ReadString(slot, "slotId");
                if (item.SlotId == null || !SlotIdPattern.IsMatch(item.SlotId))
                    errors.Add(Err(basePath + ".slotId", "slot_incomplete", "slotId obrigatório: letras, números, _ ou -, 3 a 64 caracteres."));
                else if (!seen.Add(item.SlotId))
                    errors.Add(Err(basePath + ".slotId", "slot_duplicate", "slotId \"" + item.SlotId + "\" já usado neste perfil."));

                if (slot["label"] != null)
                {
                    string label = ReadString(slot, "label");
                    if (label == null || label.Trim().Length < 1 || label.Trim().Length > LabelMaxLength)
                        errors.Add(Err(basePath + ".label", "label_invalid", "label: texto de 1 a " + LabelMaxLength + " caracteres (após trim)."));
                }

                item.ActivityIds = ReadStrings(slot["activityIds"]);
                if (item.ActivityIds == null)
                    errors.Add(Err(basePath + ".activityIds", "slot_incomplete", "Informe ao menos uma atividade (texto)."));

                // Revisão da ação = token texto publicado (hash), não inteiro: o mesmo valor que o catálogo expõe.
                if (!(slot["action"] is JObject action) || ReadString(action, "id") == null || string.IsNullOrWhiteSpace(ReadString(action, "revision")))
                    errors.Add(Err(basePath + ".action", "slot_incomplete", "Ação publicada: id e revision (token texto não vazio)."));
                else
                    item.ActionId = ReadString(action, "id");

                ParsePose(slot["approach"], basePath + ".approach", out item.ApproachPosition, out item.ApproachRotation, errors);
                ParsePose(slot["use"], basePath + ".use", out item.PosePosition, out item.PoseRotation, errors);
                item.Hash = ProjectionHash(item);
                document.Slots.Add(item);
            }
        }

        private static void ParsePose(JToken token, string basePath, out Vector3 position, out Quaternion rotation, List<InteractionProfileError> errors)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;
            if (!(token is JObject pose))
            {
                errors.Add(Err(basePath, "slot_incomplete", "Informe position [x, y, z] e rotation [x, y, z, w]."));
                return;
            }
            CheckUnknown(pose, new[] { "position", "rotation" }, basePath, errors);
            bool positionOk = TryFloats(pose["position"] as JArray, 3, out float[] p);
            bool rotationOk = TryFloats(pose["rotation"] as JArray, 4, out float[] r);
            if (!positionOk) errors.Add(Err(basePath + ".position", "slot_incomplete", "Posição local precisa de três números finitos."));
            else position = new Vector3(p[0], p[1], p[2]);
            if (!rotationOk)
            {
                errors.Add(Err(basePath + ".rotation", "slot_incomplete", "Rotação local precisa de quatro números finitos (quaternion)."));
                return;
            }
            float length = Mathf.Sqrt(r[0] * r[0] + r[1] * r[1] + r[2] * r[2] + r[3] * r[3]);
            if (Mathf.Abs(length - 1f) > 1e-3f)
                errors.Add(Err(basePath + ".rotation", "quaternion_not_normalized", "Quaternion com norma " + length.ToString("0.0000", CultureInfo.InvariantCulture) + "; normalize para 1."));
            rotation = new Quaternion(r[0], r[1], r[2], r[3]).normalized;
        }

        // Hash da projeção de um slot (sem revisão): identifica o conteúdo gravado em sourceHash.
        private static string ProjectionHash(DocumentSlot slot)
        {
            string text = slot.SlotId + "|" + string.Join(",", slot.ActivityIds ?? new string[0]) + "|" +
                Vec(slot.ApproachPosition) + "|" + Quat(slot.ApproachRotation) + "|" +
                Vec(slot.PosePosition) + "|" + Quat(slot.PoseRotation);
            return Sha256Hex(Encoding.UTF8.GetBytes(text));
        }

        public static string Sha256Hex(byte[] bytes)
        {
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        private static string Num(float value) => ((double)value).ToString("R", CultureInfo.InvariantCulture);
        private static string Vec(Vector3 v) => Num(v.x) + "," + Num(v.y) + "," + Num(v.z);
        private static string Quat(Quaternion q) => Num(q.x) + "," + Num(q.y) + "," + Num(q.z) + "," + Num(q.w);

        private static void CheckUnknown(JObject obj, IEnumerable<string> allowed, string basePath, List<InteractionProfileError> errors)
        {
            var set = new HashSet<string>(allowed);
            foreach (JProperty property in obj.Properties())
                if (!set.Contains(property.Name))
                    errors.Add(Err(string.IsNullOrEmpty(basePath) ? property.Name : basePath + "." + property.Name, "unknown_field",
                        "Campo \"" + property.Name + "\" não existe no perfil v1."));
        }

        private static string ReadString(JObject obj, string name) =>
            obj[name] is JValue value && value.Type == JTokenType.String ? (string)value : null;

        private static bool ReadInt(JObject obj, string name, out int value)
        {
            value = 0;
            if (!(obj[name] is JValue token) || token.Type != JTokenType.Integer) return false;
            value = (int)token;
            return true;
        }

        private static string[] ReadStrings(JToken token)
        {
            if (!(token is JArray array) || array.Count == 0) return null;
            var values = new string[array.Count];
            for (int i = 0; i < array.Count; i++)
            {
                if (!(array[i] is JValue item) || item.Type != JTokenType.String || string.IsNullOrEmpty((string)item)) return null;
                values[i] = (string)item;
            }
            return values;
        }

        private static bool TryFloats(JArray array, int count, out float[] values)
        {
            values = null;
            if (array == null || array.Count != count) return false;
            values = new float[count];
            for (int i = 0; i < count; i++)
            {
                if (!(array[i] is JValue item) || (item.Type != JTokenType.Integer && item.Type != JTokenType.Float)) return false;
                double number = (double)item;
                if (double.IsNaN(number) || double.IsInfinity(number)) return false;
                values[i] = (float)number;
            }
            return true;
        }

        private static InteractionProfileError Err(string path, string code, string message) =>
            new InteractionProfileError { Path = path, Code = code, Message = message };
    }

    internal sealed class DocumentSlot
    {
        public string SlotId, ActionId, Hash;
        public string[] ActivityIds;
        public Vector3 ApproachPosition, PosePosition;
        public Quaternion ApproachRotation, PoseRotation;
    }
}
