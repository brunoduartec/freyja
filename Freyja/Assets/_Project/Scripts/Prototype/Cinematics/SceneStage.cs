using Freyja.Environment;
using UnityEngine;
using UnityEngine.AI;

namespace Freyja.Prototype.Cinematics
{
    /// <summary>Lugar de uma cena que não tem âncora fixa: onde está quem a recebe (spec 237).</summary>
    public sealed class SceneStage
    {
        private const int Directions = 16;

        public Vector3 Anchor { get; private set; }
        public float Yaw { get; private set; }
        /// <summary>Nome de quem faz o papel "Alvo".</summary>
        public string Target { get; private set; }
        /// <summary>Folha aberta da porta, que a cena troca por uma fechada.</summary>
        public Transform OpenDoor { get; private set; }
        internal Transform BehindChair { get; private set; }

        /// <summary>Gira a cena em torno de <paramref name="place"/> até a câmera ter vista e os atores, chão.</summary>
        public static SceneStage Find(string scene, Vector3 place, string target)
        {
            var script = Resources.Load<CinematicScript>("Cinematics/" + scene);
            if (script == null) return null;
            for (int i = 0; i < Directions; i++)
            {
                // Alterna os lados, da vista da câmera de jogo para trás.
                float yaw = (i + 1) / 2 * (i % 2 == 0 ? 1f : -1f) * 360f / Directions;
                if (Fits(script, place, Quaternion.Euler(0f, yaw, 0f)))
                    return new SceneStage { Anchor = place, Yaw = yaw, Target = target };
            }
            return null;
        }

        private static bool Fits(CinematicScript script, Vector3 place, Quaternion turn)
        {
            foreach (CinematicScript.Shot shot in script.Shots)
                if (Blocked(place + turn * shot.Focus, place + turn * shot.Eye) ||
                    Blocked(place + turn * shot.FocusEnd, place + turn * shot.EyeEnd)) return false;
            if (!NavMesh.SamplePosition(place, out NavMeshHit origin, 1.5f, NavMesh.AllAreas)) return false;
            foreach (CinematicScript.Actor actor in script.Actors)
                if (Edge(origin.position, place + turn * actor.Position)) return false;
            foreach (CinematicScript.Beat beat in script.Beats)
                if (beat.Kind == CinematicScript.Move.Walk && Edge(origin.position, place + turn * beat.Target)) return false;
            return true;
        }

        private static bool Edge(Vector3 from, Vector3 to) => NavMesh.Raycast(from, to, out _, NavMesh.AllAreas);

        // Gente no caminho não conta: a cena a esconde.
        internal static bool Blocked(Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            foreach (RaycastHit hit in Physics.SphereCastAll(from, .15f, way.normalized, way.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<Animator>() == null && hit.collider.GetComponentInParent<CharacterController>() == null &&
                    hit.collider.GetComponentInParent<NavMeshAgent>() == null) return true;
            return false;
        }

        private const int Walkable = NavMesh.AllAreas & ~(1 << IslandWaypointNetwork.SeamArea);
        // Da parede ao lugar da vítima: cabem os dois e a câmera.
        private const float Hidden = 1.6f;

        /// <summary>
        /// Um canto atrás de uma casa, longe da porta, aonde os dois chegam a pé e onde a cena cabe (spec 258).
        /// Nulo se nenhum servir. Prefere um que também tenha vista para <paramref name="better"/>.
        /// </summary>
        internal static (Vector3 Spot, string House)? Behind(string scene, string better, Vector3 from, Vector3 also)
        {
            var homes = new System.Collections.Generic.List<BuildingReveal>();
            foreach (BuildingReveal house in Object.FindObjectsByType<BuildingReveal>(FindObjectsSortMode.None))
                if (house.DisplayName.StartsWith("Casa ")) homes.Add(house);
            Vector3 middle = (from + also) * .5f;
            homes.Sort((a, b) => (a.transform.position - middle).sqrMagnitude.CompareTo((b.transform.position - middle).sqrMagnitude));
            var path = new NavMeshPath();
            (Vector3, string)? fallback = null;
            foreach (BuildingReveal house in homes)
            {
                if (!Front(house, out _, out Vector3 step, out Vector3 inward, out Bounds walls)) continue;
                Vector3 side = Vector3.Cross(Vector3.up, inward);
                // Primeiro os fundos, depois os lados. A frente nunca: a rua a vê.
                foreach (Vector3 way in new[] { inward, side, -side })
                {
                    float reach = Mathf.Abs(Vector3.Dot(walls.extents, new Vector3(Mathf.Abs(way.x), 0f, Mathf.Abs(way.z)))) + Hidden;
                    Vector3 place = new Vector3(walls.center.x, step.y, walls.center.z) + way * reach;
                    if (!NavMesh.SamplePosition(place, out NavMeshHit ground, 1.5f, Walkable) || BuildingReveal.At(ground.position) != null) continue;
                    if (!Reaches(from, ground.position, path) || !Reaches(also, ground.position, path)) continue;
                    if (Find(scene, ground.position, null) == null) continue;
                    if (Find(better, ground.position, null) != null) return (ground.position, house.DisplayName);
                    fallback ??= (ground.position, house.DisplayName);
                }
            }
            return fallback;
        }

        private static bool Reaches(Vector3 from, Vector3 to, NavMeshPath path) =>
            NavMesh.SamplePosition(from, out NavMeshHit start, 2f, Walkable) &&
            NavMesh.CalculatePath(start.position, to, Walkable, path) && path.status == NavMeshPathStatus.PathComplete;

        // A porta, o degrau e o sentido em que a casa se abre para dentro.
        private static bool Front(BuildingReveal house, out Transform door, out Vector3 step, out Vector3 inward, out Bounds walls)
        {
            step = inward = default;
            walls = default;
            door = System.Array.Find(house.GetComponentsInChildren<Transform>(true), part => part.name == "parede_porta");
            if (door == null) return false;
            foreach (Renderer part in house.GetComponentsInChildren<Renderer>(true))
                if (walls.size == Vector3.zero) walls = part.bounds;
                else walls.Encapsulate(part.bounds);
            Bounds leaf = door.GetComponentInChildren<Renderer>(true) is { } wall ? wall.bounds : new Bounds(door.position, Vector3.one);
            // A parede da porta é fina no sentido em que a casa se abre.
            inward = leaf.size.x < leaf.size.z ? Vector3.right * Mathf.Sign(walls.center.x - leaf.center.x)
                : Vector3.forward * Mathf.Sign(walls.center.z - leaf.center.z);
            step = new Vector3(leaf.center.x, leaf.min.y, leaf.center.z);
            return true;
        }

        private static string HomeOf(string resident) => resident switch
        {
            "Raul Marçal" => "Casa de Raul Marçal",
            "Lídia Pires" => "Casa dos Pires",
            "Marina Costa" => "Casa dos Costa",
            "Teresa Faria" or "Clara Faria" => "Casa de Teresa Faria",
            "Joana Nogueira" => "Casa dos Nogueira",
            "Dalva Seixas" or "Osvaldo Seixas" => "Casa dos Seixas",
            "Mauro Neves" => "Casa dos Neves",
            _ => null
        };

        /// <summary>A porta da casa da vítima, vista de fora.</summary>
        public static SceneStage AtHome(string resident)
        {
            string home = HomeOf(resident);
            foreach (BuildingReveal house in Object.FindObjectsByType<BuildingReveal>(FindObjectsSortMode.None))
            {
                if (house.DisplayName != home) continue;
                if (!Front(house, out _, out Vector3 step, out Vector3 inward, out _)) continue;
                return new SceneStage { Anchor = step, Yaw = Quaternion.LookRotation(inward).eulerAngles.y, Target = resident,
                    // Só nos Costa o banco ocupa a silhueta da cadeira no segundo plano.
                    BehindChair = resident == "Marina Costa" ? System.Array.Find(house.GetComponentsInChildren<Transform>(true),
                        part => part.name == "Banco" && (part.position - step).sqrMagnitude < 9f) : null,
                    OpenDoor = System.Array.Find(house.GetComponentsInChildren<Transform>(true), part =>
                        (part.name == "porta" || part.name.StartsWith("folha_porta")) && (part.position - step).sqrMagnitude < 2.5f) };
            }
            Debug.LogWarning($"Porta da casa de {resident} não encontrada.");
            return null;
        }
    }
}
