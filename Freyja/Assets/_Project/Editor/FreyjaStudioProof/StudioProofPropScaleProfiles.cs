using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Freyja.StudioProof.Editor
{
    internal sealed class StudioProofPropScaleProfiles
    {
        private const int FormatVersion = 1;
        private const float DefaultFactor = 1f;
        private static readonly object WriteLock = new();
        private static readonly UTF8Encoding Utf8 = new(false, true);

        private readonly string path;
        private Dictionary<AssetIdentity, float> factors = new();

        internal StudioProofPropScaleProfiles(string path = null)
        {
            this.path = Path.GetFullPath(path ?? Path.Combine(
                Application.dataPath, "..", "ProjectSettings", "FreyjaStudioPropScales.json"));
        }

        internal readonly struct AssetIdentity : IEquatable<AssetIdentity>
        {
            internal AssetIdentity(string guid, string localFileId)
            {
                Guid = guid?.ToLowerInvariant();
                LocalFileId = localFileId;
            }

            internal string Guid { get; }
            internal string LocalFileId { get; }

            internal bool IsValid =>
                Guid?.Length == 32 && System.Guid.TryParseExact(Guid, "N", out var guid) && guid != System.Guid.Empty &&
                long.TryParse(LocalFileId, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var localId) &&
                localId.ToString(CultureInfo.InvariantCulture) == LocalFileId;

            public bool Equals(AssetIdentity other) => Guid == other.Guid && LocalFileId == other.LocalFileId;
            public override bool Equals(object other) => other is AssetIdentity identity && Equals(identity);
            public override int GetHashCode() => HashCode.Combine(Guid, LocalFileId);
            public override string ToString() => $"{Guid}:{LocalFileId}";
        }

        internal IEnumerable<AssetIdentity> Identities => factors.Keys;

        internal static bool TryIdentify(UnityEngine.Object asset, out AssetIdentity identity)
        {
            identity = default;
            if (asset is not GameObject || !asset || !AssetDatabase.Contains(asset) ||
                !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long localId))
                return false;

            identity = new AssetIdentity(guid, localId.ToString(CultureInfo.InvariantCulture));
            return identity.IsValid;
        }

        internal static GameObject ResolveAsset(AssetIdentity identity)
        {
            if (!identity.IsValid) return null;

            var assetPath = AssetDatabase.GUIDToAssetPath(identity.Guid);
            if (string.IsNullOrEmpty(assetPath)) return null;

            foreach (var candidate in AssetDatabase.LoadAllAssetsAtPath(assetPath))
                if (candidate is GameObject model && TryIdentify(model, out var found) && found.Equals(identity))
                    return model;

            return null;
        }

        internal bool TryGetFactor(AssetIdentity identity, out float factor)
        {
            if (factors.TryGetValue(identity, out factor)) return true;
            factor = DefaultFactor;
            return false;
        }

        internal bool TryLoad(out string error)
        {
            try
            {
                factors = ReadProfiles(out _);
                error = null;
                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
                                               JsonException or DecoderFallbackException)
            {
                error = $"Could not read prop scale profiles at '{path}'. {exception.Message}";
                return false;
            }
        }

        internal bool TrySave(AssetIdentity identity, float factor, out string error)
        {
            if (!identity.IsValid || !IsValidFactor(factor))
            {
                error = "A prop scale profile requires a valid asset GUID and local file ID and a finite factor greater than zero.";
                return false;
            }

            lock (WriteLock)
            {
                try
                {
                    var current = ReadProfiles(out var exists);
                    if (!current.TryGetValue(identity, out var saved) || saved != factor)
                    {
                        current[identity] = factor;
                        WriteProfiles(current, exists);
                    }

                    factors = current;
                    error = null;
                    return true;
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
                                                   JsonException or DecoderFallbackException)
                {
                    error = $"Could not save prop scale profiles at '{path}'. {exception.Message}";
                    return false;
                }
            }
        }

        private Dictionary<AssetIdentity, float> ReadProfiles(out bool exists)
        {
            var result = new Dictionary<AssetIdentity, float>();
            string json;
            try
            {
                json = File.ReadAllText(path, Utf8);
            }
            catch (IOException exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
            {
                exists = false;
                return result;
            }

            exists = true;
            var document = JObject.Parse(json, new JsonLoadSettings
            {
                DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
            });
            var version = document["version"];
            if (version?.Type != JTokenType.Integer || version.ToString(Formatting.None) != FormatVersion.ToString(CultureInfo.InvariantCulture))
                throw new JsonSerializationException("Unsupported or missing prop scale profile version.");

            if (document.Count != 2 || document["profiles"] is not JArray profiles)
                throw new JsonSerializationException("Invalid prop scale profile document.");

            for (var index = 0; index < profiles.Count; index++)
            {
                if (profiles[index] is not JObject profile || profile.Count != 3 ||
                    profile["guid"]?.Type != JTokenType.String || profile["localFileId"]?.Type != JTokenType.String)
                    throw new JsonSerializationException($"Invalid identity fields in prop scale profile {index + 1}.");

                var identity = new AssetIdentity((string)profile["guid"], (string)profile["localFileId"]);
                if (!identity.IsValid)
                    throw new JsonSerializationException($"Invalid asset GUID or local file ID in prop scale profile {index + 1}.");

                var value = profile["factor"];
                if (value?.Type is not (JTokenType.Integer or JTokenType.Float) ||
                    !float.TryParse(value.ToString(Formatting.None), NumberStyles.Float, CultureInfo.InvariantCulture, out var factor) ||
                    !IsValidFactor(factor))
                    throw new JsonSerializationException($"Invalid factor in prop scale profile {index + 1}.");

                if (!result.TryAdd(identity, factor))
                    throw new JsonSerializationException($"Duplicate prop scale profile for {identity}.");
            }

            return result;
        }

        private void WriteProfiles(Dictionary<AssetIdentity, float> current, bool exists)
        {
            var profiles = new JArray(current.OrderBy(entry => entry.Key.Guid, StringComparer.Ordinal)
                .ThenBy(entry => entry.Key.LocalFileId, StringComparer.Ordinal)
                .Select(entry => new JObject
                {
                    ["guid"] = entry.Key.Guid,
                    ["localFileId"] = entry.Key.LocalFileId,
                    ["factor"] = entry.Value
                }));
            var document = new JObject { ["version"] = FormatVersion, ["profiles"] = profiles };
            var temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            try
            {
                File.WriteAllText(temporaryPath, document.ToString(Formatting.Indented) + "\n", Utf8);
                if (exists) File.Replace(temporaryPath, path, null);
                else File.Move(temporaryPath, path);
            }
            finally
            {
                File.Delete(temporaryPath);
            }
        }

        private static bool IsValidFactor(float factor) => factor > 0f && !float.IsInfinity(factor);
    }
}
