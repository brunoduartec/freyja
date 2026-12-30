using Freyja.Environment;
using UnityEngine;

namespace Freyja.Prototype
{
    internal static class PoliceDock
    {
        public static readonly Vector3 Cover = new(361.79f, 2.54f, -35.13f);
        internal static readonly Vector3 Lara = new(.66f, .025f, .13f);
        internal static readonly Vector3 Breno = new(-.69f, -.035f, .14f);
        public static readonly Vector3 Lead = new(367.3f, 1.52f, -48.9f);
        public static readonly Vector3 Second = new(366.3f, 1.52f, -49.45f);
        /// <summary>O ponto do píer que as cenas da dupla usam como origem.</summary>
        internal static readonly Vector3 Pier = new(362.7f, 1.5f, -57.16f);
        /// <summary>Onde a lancha fica, a partir da vaga do bote.</summary>
        internal static readonly Vector3 Beside = new(.4f, -.22f, 6.38f);
        internal static readonly Vector3 Cleat = new(-.49f, .61f, -.46f), Post = new(.03f, .24f, 4.32f);

        internal static void StackCrates(Transform parent)
        {
            // Duas pilhas em terra, entre a varanda e a rua da patrulha.
            var box = GameObject.Find("pier_caixa_de_pesca_reaproveitada_06");
            if (!box) return;
            for (int row = 0; row < 2; row++)
            for (int i = 0; i < 4; i++)
            {
                var basePoint = new Vector3(363.1f, 2.51f + row * .04f + i * .448f, -35.62f + row * .62f);
                var copy = Object.Instantiate(box, basePoint, Quaternion.Euler(0, (i % 2 == 0 ? -4 : 3), 0), parent);
                copy.name = "Caixa de pesca " + (row * 4 + i + 1);
            }
        }

        /// <summary>O casco inteiro do bote, com o motor de popa do hotel.</summary>
        internal static Transform Launch(Transform parent, OpeningSequence opening)
        {
            var vessel = Object.Instantiate(opening.Vessel, parent);
            vessel.name = "Lancha do continente";
            vessel.GetComponentInChildren<CabinBoat>(true).gameObject.SetActive(false);
            vessel.Find("Casco").GetComponent<Renderer>().enabled = true;
            foreach (var passenger in vessel.GetComponentsInChildren<BoatPassenger>(true)) passenger.gameObject.SetActive(false);
            vessel.Find("Casco").GetComponent<MeshFilter>().sharedMesh = opening.Intact;
            Motor(vessel);
            vessel.gameObject.SetActive(true);
            return vessel;
        }

        internal static Transform Motor(Transform hull)
        {
            var motor = Object.Instantiate(Resources.Load<GameObject>("Hotel248/Detalhes").transform.Find("Motor"), hull);
            motor.localPosition = new Vector3(0, .68f, -1.42f);
            return motor;
        }

        internal static LineRenderer Cord(GameObject owner, out Material twine)
        {
            var cord = owner.AddComponent<LineRenderer>();
            twine = new Material(Resources.Load<Shader>("PierCord"));
            cord.sharedMaterial = twine;
            cord.textureMode = LineTextureMode.Tile;
            cord.positionCount = 16;
            cord.widthMultiplier = .037f;
            cord.useWorldSpace = true;
            return cord;
        }

        internal static void Hang(LineRenderer cord, Vector3 a, Vector3 b)
        {
            for (int i = 0; i < cord.positionCount; i++)
            {
                float u = i / (cord.positionCount - 1f);
                cord.SetPosition(i, Vector3.Lerp(a, b, u) + Vector3.down * (.45f * u * (1 - u)));
            }
        }
    }

    /// <summary>A lancha amarrada ao lado do bote enquanto a dupla está em terra: é nela que os dois dormem.</summary>
    internal sealed class MooredLaunch : MonoBehaviour
    {
        private Transform boat;
        private LineRenderer cord;
        private Material twine;
        private Vector3 berth;
        private float swell;

        internal static void Tie(Transform parent, OpeningSequence opening)
        {
            if (opening == null || opening.Berth == null) return;
            var launch = new GameObject("Amarra da lancha").AddComponent<MooredLaunch>();
            launch.transform.SetParent(parent, false);
            launch.boat = PoliceDock.Launch(launch.transform, opening);
            // Só cenário: Nilo não sobe nela e nenhuma rota passa por ali.
            foreach (Collider body in launch.boat.GetComponentsInChildren<Collider>(true)) body.enabled = false;
            launch.berth = opening.Berth.Berth + PoliceDock.Beside;
            launch.swell = opening.Berth.Amplitude;
            launch.cord = PoliceDock.Cord(launch.gameObject, out launch.twine);
            launch.LateUpdate();
        }

        private void LateUpdate()
        {
            SeaSwell.Float(boat, berth, Quaternion.Euler(0, 180, 0), swell, Time.timeSinceLevelLoad);
            PoliceDock.Hang(cord, boat.TransformPoint(PoliceDock.Cleat), PoliceDock.Pier + PoliceDock.Post);
        }

        private void OnDestroy()
        {
            if (twine != null) Destroy(twine);
        }
    }
}
