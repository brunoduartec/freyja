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
        private static bool Blocked(Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            foreach (RaycastHit hit in Physics.SphereCastAll(from, .15f, way.normalized, way.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<Animator>() == null && hit.collider.GetComponentInParent<CharacterController>() == null &&
                    hit.collider.GetComponentInParent<NavMeshAgent>() == null) return true;
            return false;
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
                Transform door = System.Array.Find(house.GetComponentsInChildren<Transform>(true), part => part.name == "parede_porta");
                if (door == null) continue;
                Bounds walls = default;
                foreach (Renderer part in house.GetComponentsInChildren<Renderer>(true))
                    if (walls.size == Vector3.zero) walls = part.bounds;
                    else walls.Encapsulate(part.bounds);
                Bounds leaf = door.GetComponentInChildren<Renderer>(true) is { } wall ? wall.bounds : new Bounds(door.position, Vector3.one);
                // A parede da porta é fina no sentido em que a casa se abre.
                Vector3 inward = leaf.size.x < leaf.size.z ? Vector3.right * Mathf.Sign(walls.center.x - leaf.center.x)
                    : Vector3.forward * Mathf.Sign(walls.center.z - leaf.center.z);
                var step = new Vector3(leaf.center.x, leaf.min.y, leaf.center.z);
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
