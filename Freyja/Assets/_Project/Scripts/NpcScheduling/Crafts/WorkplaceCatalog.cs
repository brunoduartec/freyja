using System;
using System.Collections.Generic;
using Freyja.SmartObjects;
using UnityEngine;
using UnityEngine.AI;

namespace Freyja.NpcScheduling.Unity
{
    /// <summary>
    /// Os postos de ofício (spec 245), lidos de Resources/Oficios/postos.json. Acerta os que já existem, cria os que
    /// faltam e põe a mobília deles no lugar. Feito em Tools/Oficios245/postos.py.
    /// </summary>
    internal static class WorkplaceCatalog
    {
        private const string Path = "Oficios/postos";
        private const float NavMeshReach = .15f, GroundAbove = 2.2f, GroundBelow = 4.7f;
        // O arquivo já está quase certo: um acerto maior que estes quer dizer que o raio pegou outra coisa.
        private const float MaxShift = .5f, MaxRise = .12f;
        // Louça e papéis: o que passa disso é móvel e fica.
        private const float SmallItem = .75f;

        // De onde se chega ao posto, a partir da pose (x para o lado, y para a frente). Quem senta não atravessa o banco.
        private static readonly Vector2[] Standing = { new(0f, -.55f), new(0f, -.35f), new(0f, -.8f), new(.55f, -.1f), new(-.55f, -.1f), new(0f, 0f) };
        private static readonly Vector2[] Sitting = { new(.55f, 0f), new(-.55f, 0f), new(.4f, .4f), new(-.4f, .4f), new(0f, .5f), new(0f, 0f) };

        [Serializable]
        internal sealed class Document
        {
            public Workplace[] posts;
            public WorkplacePiece[] pieces;
        }

        private static readonly Dictionary<string, List<Renderer>> clutter = new Dictionary<string, List<Renderer>>(StringComparer.Ordinal);
        private static readonly Dictionary<string, float> rises = new Dictionary<string, float>(StringComparer.Ordinal);
        // Mesas e caixas de rua. As cinematics tiram do quadro as que estão no caminho.
        private static readonly List<Transform> outdoors = new List<Transform>();
        internal static IReadOnlyList<Transform> Outdoors => outdoors;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget()
        {
            clutter.Clear();
            rises.Clear();
            outdoors.Clear();
        }

        internal static Document Read()
        {
            var text = Resources.Load<TextAsset>(Path);
            return text ? JsonUtility.FromJson<Document>(text.text) : null;
        }

        /// <summary>Chamar depois que a cena ligou os colisores e antes da primeira agenda.</summary>
        internal static void Build(Transform points)
        {
            Forget();
            Document document = Read();
            if (document == null)
            {
                Debug.LogError("Postos de ofício ausentes: Resources/" + Path + ".json.");
                return;
            }
            Physics.SyncTransforms();
            Renderer[] scenery = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            foreach (Workplace place in document.posts)
            {
                Transform pose = Settle(points, place);
                if (!pose) continue;
                foreach (WorkplacePiece piece in document.pieces)
                    if (piece.post == place.id) Furnish(pose, piece, scenery);
                if (place.clear > 0f) clutter[place.id] = FindClutter(pose, place, scenery);
            }
        }

        /// <summary>Quanto o tampo de verdade está acima do que o gesto espera.</summary>
        internal static float RiseOf(string post) => post != null && rises.TryGetValue(post, out float rise) ? rise : 0f;

        /// <summary>Some com a louça que ocupa a bancada enquanto o ofício usa o lugar dela.</summary>
        internal static void Clear(string post, bool working)
        {
            if (post == null || !clutter.TryGetValue(post, out List<Renderer> items)) return;
            foreach (Renderer item in items)
                if (item) item.forceRenderingOff = working;
        }

        private static Transform Settle(Transform points, Workplace place)
        {
            Transform origin = null;
            if (!string.IsNullOrEmpty(place.from) && !(origin = PoseOf(points, place.from)))
            {
                Debug.LogError("Posto de ofício '" + place.id + "' parte de '" + place.from + "', que não existe.");
                return null;
            }
            Vector3 position = place.Position;
            Quaternion facing = Quaternion.Euler(0f, place.yaw, 0f);
            if (origin)
            {
                position = origin.position + origin.rotation * position;
                facing = origin.rotation * facing;
            }
            position = MeetEdge(position, facing, place);
            if (place.ground && TryHit(position + Vector3.up * GroundAbove, Vector3.down, GroundBelow, out RaycastHit floor)) position.y = floor.point.y;
            if (place.top) rises[place.id] = MeasureTop(position, facing, place.id);

            Transform known = points.Find(place.id);
            if (known && known.TryGetComponent(out SmartObject existing) && existing.Slots.Count > 0)
            {
                InteractionSlot slot = existing.Slots[0];
                foreach (string activity in place.activities) slot.Allow(activity);
                // Quem procura vaga pega a mais perto: as outras ainda apontam para o lugar antigo.
                for (int i = 1; i < existing.Slots.Count; i++) existing.SetSlotEnabled(existing.Slots[i].SlotId, false);
                slot.Pose.SetPositionAndRotation(position, facing);
                slot.Approach.SetPositionAndRotation(FindApproach(position, facing, place), facing);
                return slot.Pose;
            }

            var post = new GameObject(place.id);
            post.SetActive(false);
            post.transform.SetParent(points, false);
            Transform pose = Child(post.transform, "Pose", position, facing);
            Transform approach = Child(post.transform, "Chegada", FindApproach(position, facing, place), facing);
            post.AddComponent<SmartObject>().Configure(place.id, place.region, new InteractionSlot(place.id + "_1", approach, pose, place.activities));
            post.SetActive(true);
            return pose;
        }

        private static Transform PoseOf(Transform points, string id)
        {
            Transform known = points.Find(id);
            return known && known.TryGetComponent(out SmartObject smart) && smart.Slots.Count > 0 ? smart.Slots[0].Pose : null;
        }

        /// <summary>Para à distância pedida da frente do móvel.</summary>
        private static Vector3 MeetEdge(Vector3 position, Quaternion facing, Workplace place)
        {
            if (place.edge <= 0f) return position;
            Vector3 forward = facing * Vector3.forward, side = facing * Vector3.right;
            float nearest = float.MaxValue;
            // Três raios logo abaixo do tampo: um só pode passar entre duas tábuas.
            for (int i = -1; i <= 1; i++)
                if (TryHit(position + Vector3.up * place.edgeHeight - forward * .3f + side * (.15f * i), forward, .3f + place.edge + MaxShift, out RaycastHit hit))
                    nearest = Mathf.Min(nearest, hit.distance - .3f);
            if (nearest < float.MaxValue && nearest - place.edge > -MaxShift) return position + forward * (nearest - place.edge);
            Debug.LogWarning("Posto de ofício '" + place.id + "' não achou o móvel à frente. Fica onde o arquivo diz.");
            return position;
        }

        private static float MeasureTop(Vector3 position, Quaternion facing, string id)
        {
            if (!CraftLibrary.TryFindWork(id, out Vector3 work)) return 0f;
            float lowest = float.MaxValue;
            // A louça também tem colisor. O tampo é o mais baixo do que está perto da altura esperada.
            foreach (RaycastHit hit in Physics.RaycastAll(position + facing * work + Vector3.up * .4f, Vector3.down, .8f, ~0, QueryTriggerInteraction.Ignore))
            {
                float rise = hit.point.y - position.y - work.y;
                if (Mathf.Abs(rise) <= MaxRise && !IsSomeone(hit.collider)) lowest = Mathf.Min(lowest, rise);
            }
            return lowest < float.MaxValue ? lowest : 0f;
        }

        private static bool TryHit(Vector3 from, Vector3 direction, float reach, out RaycastHit nearest)
        {
            nearest = default;
            bool found = false;
            foreach (RaycastHit hit in Physics.RaycastAll(from, direction, reach, ~0, QueryTriggerInteraction.Ignore))
            {
                if (IsSomeone(hit.collider) || found && hit.distance >= nearest.distance) continue;
                nearest = hit;
                found = true;
            }
            return found;
        }

        // Os moradores já estão na cena quando os postos são medidos.
        private static bool IsSomeone(Collider item) => item is CharacterController || item.GetComponentInParent<NpcUnityActivityPorts>();

        private static Vector3 FindApproach(Vector3 position, Quaternion facing, Workplace place)
        {
            foreach (Vector2 side in place.sits ? Sitting : Standing)
                if (NavMesh.SamplePosition(position + facing * new Vector3(side.x, 0f, side.y), out NavMeshHit near, NavMeshReach, NavMesh.AllAreas))
                    return near.position;
            if (NavMesh.SamplePosition(position, out NavMeshHit far, 1.2f, NavMesh.AllAreas)) return far.position;
            Debug.LogError("Posto de ofício '" + place.id + "' fora da malha de caminhada em " + position.ToString("F2") + ".");
            return position;
        }

        private static void Furnish(Transform pose, WorkplacePiece piece, Renderer[] scenery)
        {
            Vector3 position = pose.position + pose.rotation * piece.Position;
            Quaternion turn = pose.rotation * Quaternion.Euler(piece.pitch, piece.yaw, 0f);
            float scale = piece.scale > 0f ? piece.scale : 1f;
            GameObject item = CraftKit.Create(piece.name, pose);
            if (!item) return;
            CraftKit.Place(item.transform, position, turn, scale);
            Bounds body = BoundsOf(item);
            if (piece.replaces > 0f)
                foreach (Renderer old in scenery)
                    if (old && Replaces(body, old.bounds, piece.replaces)) old.forceRenderingOff = true;
            if (!piece.solid) return;
            // A caixa fica no suporte, de eixos limpos: a peça e o colisor giram juntos.
            Bounds local = LocalBoundsOf(item);
            var box = item.AddComponent<BoxCollider>();
            box.center = local.center;
            box.size = local.size;
            if (!piece.carve) return;
            outdoors.Add(item.transform);
            var obstacle = item.AddComponent<NavMeshObstacle>();
            obstacle.center = local.center;
            obstacle.size = local.size;
            obstacle.carving = true;
        }

        private static List<Renderer> FindClutter(Transform pose, Workplace place, Renderer[] scenery)
        {
            var found = new List<Renderer>();
            if (!CraftLibrary.TryFindWork(place.id, out Vector3 work)) return found;
            Quaternion inverse = Quaternion.Inverse(pose.rotation);
            foreach (Renderer item in scenery)
            {
                if (!item) continue;
                Bounds bounds = item.bounds;
                if ((bounds.center - pose.position).sqrMagnitude > 9f || Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z) > (place.small > 0f ? place.small : SmallItem)) continue;
                Vector3 local = inverse * (bounds.center - pose.position) - work;
                float reach = Mathf.Min(bounds.extents.x, bounds.extents.z) * .7f;
                float foot = bounds.min.y - pose.position.y - work.y - RiseOf(place.id);
                if (Mathf.Abs(local.x) < place.clear + reach && Mathf.Abs(local.z) < .28f + reach && foot > -.12f && foot < .25f) found.Add(item);
            }
            return found;
        }

        // O móvel antigo no mesmo lugar e do mesmo porte. Piso, parede e telhado são maiores e ficam.
        private static bool Replaces(Bounds piece, Bounds old, float margin) =>
            Mathf.Abs(old.center.x - piece.center.x) < piece.extents.x + margin && Mathf.Abs(old.center.z - piece.center.z) < piece.extents.z + margin &&
            old.center.y > piece.min.y + .03f && old.center.y < piece.max.y + .4f && old.size.y < piece.size.y + .5f &&
            Mathf.Max(old.size.x, old.size.z) < Mathf.Max(piece.size.x, piece.size.z) + .6f;

        private static Bounds BoundsOf(GameObject item)
        {
            Renderer[] parts = item.GetComponentsInChildren<Renderer>(true);
            Bounds all = parts[0].bounds;
            foreach (Renderer part in parts) all.Encapsulate(part.bounds);
            return all;
        }

        private static Bounds LocalBoundsOf(GameObject item)
        {
            var all = new Bounds();
            bool first = true;
            foreach (MeshFilter part in item.GetComponentsInChildren<MeshFilter>(true))
            {
                Matrix4x4 toItem = item.transform.worldToLocalMatrix * part.transform.localToWorldMatrix;
                Bounds mesh = part.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
                    Vector3 point = toItem.MultiplyPoint3x4(mesh.center + Vector3.Scale(mesh.extents, corner));
                    if (first) all = new Bounds(point, Vector3.zero);
                    else all.Encapsulate(point);
                    first = false;
                }
            }
            return all;
        }

        private static Transform Child(Transform parent, string name, Vector3 position, Quaternion rotation)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.SetPositionAndRotation(position, rotation);
            return child;
        }
    }

    /// <summary>Um posto: onde o morador fica e o que se faz ali.</summary>
    [Serializable]
    internal sealed class Workplace
    {
        public string id, region;
        // Posto de partida. Com ele, x, y, z e yaw contam a partir daquela pose; sem ele, do mundo.
        public string from;
        public float x, y, z, yaw;
        public string[] activities;
        // Distância da pose à frente do móvel, medida na altura edgeHeight. Zero: não procura.
        public float edge, edgeHeight;
        // ground: assenta no chão. sits: chega pelo lado do banco. top: mede a altura do tampo.
        public bool ground, sits, top;
        // Meia largura da bancada que o ofício ocupa, e o maior objeto que sai dela (75 cm se zero).
        public float clear, small;

        internal Vector3 Position => new Vector3(x, y, z);
    }

    /// <summary>Uma peça de mobília do posto, a partir da pose.</summary>
    [Serializable]
    internal sealed class WorkplacePiece
    {
        public string post, name;
        // replaces: esconde o móvel que estava ali, com esta folga em metros.
        public float x, y, z, yaw, pitch, scale, replaces;
        // solid: barra Nilo. carve: os moradores também dão a volta.
        public bool solid, carve;

        internal Vector3 Position => new Vector3(x, y, z);
    }
}
