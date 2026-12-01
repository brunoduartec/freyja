using System;
using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Studio.Actions
{
    [Serializable]
    public sealed class StudioActionSegment
    {
        [SerializeField] private string segmentId, clipGuid, clipLocalFileId;
        [SerializeField] private float durationSeconds;
        [SerializeField] private AnimationClip clip;

        public string Id => segmentId;
        public string ClipGuid => clipGuid;
        public string ClipLocalFileId => clipLocalFileId;
        public float DurationSeconds => durationSeconds;
        public AnimationClip Clip => clip;

        public StudioActionSegment() { }

        internal StudioActionSegment(string id, string guid, string localFileId, float duration, AnimationClip source)
        {
            segmentId = id;
            clipGuid = guid;
            clipLocalFileId = localFileId;
            durationSeconds = duration;
            clip = source;
        }
    }

    // Schema v3 (spec 109): evento attach/detach com tempo global já calculado na importação.
    [Serializable]
    public sealed class StudioActionEvent
    {
        [SerializeField] private string eventId, propInstanceId, eventType, segmentId;
        [SerializeField] private float globalTimeSeconds;

        public string Id => eventId;
        public string PropInstanceId => propInstanceId;
        public string Type => eventType;
        public string SegmentId => segmentId;
        public float GlobalTimeSeconds => globalTimeSeconds;

        public StudioActionEvent() { }
    }

    // Definition only: execution state belongs to the actor, never to this asset.
    public sealed class StudioAction : ScriptableObject
    {
        [SerializeField] private string actionId, actionName, revision, catalogGenerationId;
        [SerializeField] private string rigGuid, rigLocalFileId, rigSignature;
        [SerializeField] private string segmentId, clipGuid, clipLocalFileId;
        [SerializeField] private float durationSeconds;
        [SerializeField] private AnimationClip clip;
        [SerializeField] private StudioActionSegment[] segments = Array.Empty<StudioActionSegment>();
        [SerializeField] private string appliedStateHash;
        // v3: prop único com referência direta ao prefab original, âncora Humanoid e ajuste local.
        [SerializeField] private string propInstanceId, propAnchorSemanticId, propAnchorNodePath;
        [SerializeField] private GameObject propPrefab;
        [SerializeField] private Vector3 propLocalPosition, propLocalPivot;
        [SerializeField] private Vector3 propLocalScale = Vector3.one;
        [SerializeField] private Quaternion propLocalRotation = Quaternion.identity;
        [SerializeField] private StudioActionEvent[] events = Array.Empty<StudioActionEvent>();

        public bool HasProp => !string.IsNullOrEmpty(propInstanceId) && propPrefab != null;
        public GameObject PropPrefab => propPrefab;
        public string PropInstanceId => propInstanceId;
        public string PropAnchorSemanticId => propAnchorSemanticId;
        public string PropAnchorNodePath => propAnchorNodePath;
        public Vector3 PropLocalPosition => propLocalPosition;
        public Quaternion PropLocalRotation => propLocalRotation;
        public Vector3 PropLocalScale => propLocalScale;
        public Vector3 PropLocalPivot => propLocalPivot;
        public IReadOnlyList<StudioActionEvent> Events => events ?? Array.Empty<StudioActionEvent>();

        public string ActionId => actionId;
        public string Revision => revision;
        public string RigSignature => rigSignature;
        public int SegmentCount => segments != null && segments.Length > 0 ? segments.Length : clip ? 1 : 0;
        public float DurationSeconds
        {
            get
            {
                if (segments == null || segments.Length == 0) return durationSeconds;
                var total = 0f;
                foreach (var segment in segments) if (segment != null) total += segment.DurationSeconds;
                return total;
            }
        }
        public AnimationClip Clip => GetSegmentCount() > 0 ? GetSegment(0).Clip : clip;

        public StudioActionSegment GetSegment(int index)
        {
            if (segments != null && segments.Length > 0)
            {
                if (index < 0 || index >= segments.Length) throw new ArgumentOutOfRangeException(nameof(index));
                return segments[index];
            }
            if (index != 0 || !clip) throw new ArgumentOutOfRangeException(nameof(index));
            return new StudioActionSegment(segmentId, clipGuid, clipLocalFileId, durationSeconds, clip);
        }

        private int GetSegmentCount() => segments != null && segments.Length > 0 ? segments.Length : clip ? 1 : 0;
    }
}
