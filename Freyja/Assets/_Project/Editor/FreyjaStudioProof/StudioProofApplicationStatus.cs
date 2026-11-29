using System;

namespace Freyja.StudioProof.Editor
{
    [Serializable]
    internal sealed class StudioProofApplicationStatus
    {
        public int schemaVersion = 1;
        public string sessionId;
        public string sampleId;
        public string observedAtUtc;
        public string status;
        public string reasonCode;
        public string diagnostic;
        public StudioProofApplicationDestination destination;
        public StudioProofApplicationDocument document;
        public bool sceneDirty;
        public string appliedRevision;
        public string currentStateHash;
        public string appliedStateHash;
        public StudioProofApplicationStatus[] applications;
        public StudioProofDestinationState destinationState;
    }

    [Serializable]
    internal sealed class StudioProofDestinationState
    {
        public string status, reasonCode, diagnostic;
        public StudioProofApplicationDestination destination;
        public bool sceneDirty, overrideEnabled;
        public string appliedRevision, currentStateHash, appliedStateHash;
    }

    [Serializable]
    internal sealed class StudioProofApplicationDestination
    {
        public string globalObjectId;
        public string scenePath;
        public string sceneName;
        public string npcId;
        public string activityId;
    }

    [Serializable]
    internal sealed class StudioProofApplicationDocument
    {
        public string id;
        public string revision;
        public string generationId;
    }
}
