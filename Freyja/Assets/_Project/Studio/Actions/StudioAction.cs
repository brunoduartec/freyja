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
        // v4 (spec 114): "enter", "execute" ou "exit". Vazio em v1–v3, tratado como execução.
        [SerializeField] private string phase;
        // v5 (spec 118): velocidade e trecho do clip. v1–v4 deixam 1, 0 e 0 (clipOut 0 = clip inteiro).
        [SerializeField] private float speed = 1f, clipIn, clipOut;
        // v6 (spec 128): deslocamento "Ir até". kind "goto" não tem clip; destino por papel OU local; prévia só na timeline.
        [SerializeField] private string kind, destinationRole, destinationLocation;
        [SerializeField] private float previewSeconds;

        public bool IsGoto => kind == "goto";
        public string Kind => IsGoto ? "goto" : "clip";
        public string DestinationRole => destinationRole;
        public string DestinationLocation => destinationLocation;
        public float PreviewSeconds => previewSeconds;
        public string Id => segmentId;
        public string ClipGuid => clipGuid;
        public string ClipLocalFileId => clipLocalFileId;
        public float DurationSeconds => durationSeconds;
        public AnimationClip Clip => clip;
        public string Phase => string.IsNullOrEmpty(phase) ? "execute" : phase;
        public float Speed => speed > 0f ? speed : 1f;
        public float ClipIn => clipIn;
        public float ClipOut => clipOut > 0f ? clipOut : clip ? clip.length : durationSeconds;
        // Tempo efetivo dentro do segmento -> tempo do clip (FR-006: trecho e velocidade por execução).
        public float ClipTimeAt(float effectiveLocal) => clipIn + effectiveLocal * Speed;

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

    // Instância de prop (spec 119, v7): encaixe snapshot na ação. Mesma conta de encaixe da v3 (spec 109/129).
    [Serializable]
    public sealed class StudioActionProp
    {
        [SerializeField] private string instanceId, anchorSemanticId, anchorNodePath;
        [SerializeField] private GameObject prefab;
        [SerializeField] private Vector3 localPosition, localPivot;
        [SerializeField] private Vector3 localScale = Vector3.one;
        [SerializeField] private Quaternion localRotation = Quaternion.identity;

        public string InstanceId => instanceId;
        public string AnchorSemanticId => anchorSemanticId;
        public string AnchorNodePath => anchorNodePath;
        public GameObject Prefab => prefab;
        public Vector3 LocalPosition => localPosition;
        public Quaternion LocalRotation => localRotation;
        public Vector3 LocalScale => localScale;
        public Vector3 LocalPivot => localPivot;

        public StudioActionProp() { }

        internal StudioActionProp(string id, string semanticId, string nodePath, GameObject source,
            Vector3 position, Quaternion rotation, Vector3 scale, Vector3 pivot)
        {
            instanceId = id; anchorSemanticId = semanticId; anchorNodePath = nodePath; prefab = source;
            localPosition = position; localRotation = rotation; localScale = scale; localPivot = pivot;
        }
    }

    // Evento attach/detach/transfer. v3: tempo global já calculado na importação. v4: tempo local ao segmento (repetível por iteração).
    // v7 (spec 119): cada evento referencia uma instância; transfer leva a instância a outro encaixe (toAnchor/toFit).
    [Serializable]
    public sealed class StudioActionEvent
    {
        [SerializeField] private string eventId, propInstanceId, eventType, segmentId;
        [SerializeField] private float globalTimeSeconds;
        [SerializeField] private float localTimeSeconds;
        [SerializeField] private string toAnchorSemanticId, toAnchorNodePath;
        [SerializeField] private Vector3 toLocalPosition, toLocalPivot;
        [SerializeField] private Vector3 toLocalScale = Vector3.one;
        [SerializeField] private Quaternion toLocalRotation = Quaternion.identity;

        public string Id => eventId;
        public string PropInstanceId => propInstanceId;
        public string Type => eventType;
        public string SegmentId => segmentId;
        public float GlobalTimeSeconds => globalTimeSeconds;
        public float LocalTimeSeconds => localTimeSeconds;
        public string ToAnchorSemanticId => toAnchorSemanticId;
        public string ToAnchorNodePath => toAnchorNodePath;
        public Vector3 ToLocalPosition => toLocalPosition;
        public Quaternion ToLocalRotation => toLocalRotation;
        public Vector3 ToLocalScale => toLocalScale;
        public Vector3 ToLocalPivot => toLocalPivot;

        public StudioActionEvent() { }

        // Evento sintético (corte de iteração que desanexa o prop); não existe no asset.
        public StudioActionEvent(string id, string propInstance, string type, string segment, float localTime)
        {
            eventId = id;
            propInstanceId = propInstance;
            eventType = type;
            segmentId = segment;
            localTimeSeconds = localTime;
        }
    }

    // Passo da rota compilada (spec 128): "goto" leva a um destino (papel ou local); "play" toca o trecho `Piece`.
    public sealed class StudioActionRouteStep
    {
        public string Kind, Role, LocationId;
        public int Piece = -1;

        public StudioActionRouteStep(string kind, string role, string locationId, int piece)
        {
            Kind = kind; Role = role; LocationId = locationId; Piece = piece;
        }
    }

    // Definition only: execution state belongs to the actor, never to this asset.
    public sealed class StudioAction : ScriptableObject
    {
        [SerializeField] private string actionId, actionName, revision, catalogGenerationId;
        [SerializeField] private string rigGuid, rigLocalFileId, rigSignature;
        [SerializeField] private Vector2 sourceHandScales;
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
        // v4 (spec 114): versão do documento importado e política de repetição. v1–v3 ficam com 0 ou 3.
        [SerializeField] private int schemaVersion;
        [SerializeField] private string repeatMode;
        [SerializeField] private int repeatCount;
        [SerializeField] private float stopMaxWaitSeconds;

        // v7 (spec 119): instâncias de prop (2 a 3). Vazio em v1–v6, que usam o campo único acima.
        [SerializeField] private StudioActionProp[] props = Array.Empty<StudioActionProp>();

        // Instâncias da ação: `props` na v7; na v1–v6, o prop único vira uma instância de mesmo id.
        public IReadOnlyList<StudioActionProp> Props
        {
            get
            {
                if (props != null && props.Length > 0) return props;
                if (string.IsNullOrEmpty(propInstanceId)) return Array.Empty<StudioActionProp>();
                return new[] { new StudioActionProp(propInstanceId, propAnchorSemanticId, propAnchorNodePath, propPrefab,
                    propLocalPosition, propLocalRotation, propLocalScale, propLocalPivot) };
            }
        }
        public StudioActionProp FindProp(string instanceId)
        {
            foreach (var prop in Props) if (prop.InstanceId == instanceId) return prop;
            return null;
        }
        public bool HasProp
        {
            get
            {
                var all = Props;
                if (all.Count == 0) return false;
                foreach (var prop in all) if (prop.Prefab == null) return false;
                return true;
            }
        }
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
        public Vector2 SourceHandScales => sourceHandScales;

        // Os encaixes da ação são locais ao osso, inclusive quando a mão muda.
        public float HandFitFactor(HumanBodyBones hand, Transform bone, Transform character)
        {
            float source = hand == HumanBodyBones.LeftHand ? sourceHandScales.x : sourceHandScales.y;
            float target = Mathf.Abs(bone.lossyScale.x);
            float root = Mathf.Abs(character.lossyScale.x);
            return source > 0f && target > 1e-6f && root > 1e-6f ? source * root / target : 1f;
        }
        public int SchemaVersion => schemaVersion;
        // Ação com fases e repetição (v4): o binding usa o ciclo em vez da sequência linear.
        public bool IsLifecycle => schemaVersion >= 4;
        public string RepeatMode => string.IsNullOrEmpty(repeatMode) ? "once" : repeatMode;
        public int RepeatCount => repeatCount;
        public float StopMaxWaitSeconds => stopMaxWaitSeconds;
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

        // v6 (spec 128): há deslocamentos. Ação com deslocamento só toca por trecho (`studio:<id>#k`).
        public bool HasGoto
        {
            get
            {
                if (segments == null) return false;
                foreach (var segment in segments) if (segment != null && segment.IsGoto) return true;
                return false;
            }
        }

        // Trechos derivados: índices de segmento de clip contíguos entre deslocamentos, em ordem (k começa em 0).
        public int PieceCount => Pieces().Count;
        public int[] PieceSegmentIndices(int piece) => piece >= 0 && piece < PieceCount ? Pieces()[piece] : Array.Empty<int>();
        public bool IsLastPiece(int piece) => piece == PieceCount - 1;

        // Rota compilada pelo publicador: deslocamentos e, no início de cada trecho, o passo de tocar o trecho.
        public IReadOnlyList<StudioActionRouteStep> Route()
        {
            var route = new List<StudioActionRouteStep>();
            if (segments == null) return route;
            var piece = -1; var inPiece = false;
            foreach (var segment in segments)
            {
                if (segment == null) continue;
                if (segment.IsGoto)
                {
                    route.Add(new StudioActionRouteStep("goto", segment.DestinationRole, segment.DestinationLocation, -1));
                    inPiece = false;
                    continue;
                }
                if (!inPiece) { piece++; route.Add(new StudioActionRouteStep("play", null, null, piece)); inPiece = true; }
            }
            return route;
        }

        private List<int[]> Pieces()
        {
            var pieces = new List<int[]>();
            if (segments == null) return pieces;
            var current = new List<int>();
            for (var i = 0; i < segments.Length; i++)
            {
                var segment = segments[i];
                if (segment == null) continue;
                if (segment.IsGoto) { if (current.Count > 0) { pieces.Add(current.ToArray()); current.Clear(); } continue; }
                current.Add(i);
            }
            if (current.Count > 0) pieces.Add(current.ToArray());
            return pieces;
        }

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
