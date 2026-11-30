using UnityEngine;

namespace Freyja.Studio.Actions
{
    // Definition only: execution state belongs to the actor, never to this asset.
    public sealed class StudioAction : ScriptableObject
    {
        [SerializeField] private string actionId, actionName, revision, catalogGenerationId;
        [SerializeField] private string rigGuid, rigLocalFileId, rigSignature;
        [SerializeField] private string segmentId, clipGuid, clipLocalFileId;
        [SerializeField] private float durationSeconds;
        [SerializeField] private AnimationClip clip;
        [SerializeField] private string appliedStateHash;

        public string ActionId => actionId;
        public string Revision => revision;
        public string RigSignature => rigSignature;
        public float DurationSeconds => durationSeconds;
        public AnimationClip Clip => clip;
    }
}
