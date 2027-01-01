using System.Collections.Generic;
using Freyja.Audio;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Som dos passos do Nilo, conforme o chão. Cada passo sai do próprio pé: quando a perna da frente
    /// termina de avançar, ela apoia. Assim vale para caminhada, corrida e escada sem eventos nos clipes.
    /// </summary>
    [DefaultExecutionOrder(95)]
    public sealed class PlayerFootsteps : MonoBehaviour
    {
        internal enum Ground { Madeira, Pedra, Areia, Terra, Grama }

        private const float MinimumStride = 0.08f;
        private const float MinimumInterval = 0.16f;
        private const float WalkVolume = 0.32f;
        private const float RunVolume = 0.46f;
        private const float ProbeHeight = 0.5f;
        private const float ProbeReach = 1.2f;

        // Tábuas do cais, das casas e dos barcos. O resto do que não é terreno é pedra.
        private static readonly string[] Wooden =
            { "piso", "pier_deque", "assoalho", "embasamento", "degrau", "rampa da escada", "barco", "bote", "madeira" };
        private static readonly string[] Stone = { "mirante", "gruta", "encosta", "escada de pedra" };

        private readonly Dictionary<Collider, Ground> known = new();
        private readonly RaycastHit[] hits = new RaycastHit[8];
        private CaisPlayerController player;
        private Transform leftFoot, rightFoot;
        private float lastSpread, lastStep;
        private bool spreading, leftLeads, airborne;

        /// <summary>Quantos passos já soaram e em que chão foi o último. Usado nas verificações.</summary>
        internal int StepCount { get; private set; }
        internal Ground LastGround { get; private set; }

        internal static void Attach(Transform target)
        {
            if (target.TryGetComponent(out CaisPlayerController controller) && !target.TryGetComponent(out PlayerFootsteps _))
                target.gameObject.AddComponent<PlayerFootsteps>().player = controller;
        }

        private void Start()
        {
            foreach (Animator animator in GetComponentsInChildren<Animator>())
            {
                if (!animator.isHuman) continue;
                leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                break;
            }
            enabled = player != null && leftFoot != null && rightFoot != null;
        }

        private void LateUpdate()
        {
            if (player.Body == null || !player.Body.enabled) return;
            if (player.IsJumping)
            {
                airborne = true;
                return;
            }
            if (airborne)
            {
                if (!player.Body.isGrounded) return;
                Step(RunVolume * 1.25f, 0f);
                Mark(leftFoot, true);
                Mark(rightFoot, false);
                airborne = false;
                return;
            }
            if (player.GroundSpeed <= 0.15f)
            {
                spreading = false;
                return;
            }

            // Distância entre os pés no rumo da caminhada: o passo acontece quando ela para de crescer.
            float spread = Vector3.Dot(leftFoot.position - rightFoot.position, transform.forward);
            bool left = spread > 0f;
            float width = Mathf.Abs(spread);
            bool growing = left == leftLeads && width > lastSpread;
            if (spreading && !growing && lastSpread > MinimumStride && Time.time - lastStep >= MinimumInterval)
            {
                Step(player.IsRunning ? RunVolume : WalkVolume, leftLeads ? -0.06f : 0.06f);
                Mark(leftLeads ? leftFoot : rightFoot, leftLeads);
            }
            spreading = growing || left != leftLeads;
            leftLeads = left;
            lastSpread = width;
        }

        private void Step(float volume, float pan)
        {
            lastStep = Time.time;
            LastGround = FindGround();
            StepCount++;
            FreyjaAudio.Play("Passo_" + LastGround, AudioBus.Effects, volume, 0.07f, pan);
        }

        // A pegada sai sob o pé que apoiou, no rumo do passo.
        private void Mark(Transform foot, bool left)
        {
            Vector3 heading = player.PlanarVelocity.sqrMagnitude > .04f ? player.PlanarVelocity : transform.forward;
            var at = new Vector3(foot.position.x, transform.position.y, foot.position.z);
            GroundMarks.Footprint(at + transform.forward * .05f, heading, left,
                airborne || player.IsRunning ? GroundMarks.RunDepth : GroundMarks.WalkDepth);
        }

        private Ground FindGround()
        {
            int count = Physics.RaycastNonAlloc(transform.position + Vector3.up * ProbeHeight, Vector3.down, hits,
                ProbeReach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            int nearest = -1;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].transform.IsChildOf(transform)) continue;
                if (nearest < 0 || hits[i].distance < hits[nearest].distance) nearest = i;
            }
            if (nearest < 0) return LastGround;

            Collider surface = hits[nearest].collider;
            if (surface is TerrainCollider && surface.TryGetComponent(out Terrain terrain))
                return FindGround(terrain, hits[nearest].point);
            if (!known.TryGetValue(surface, out Ground ground))
                known[surface] = ground = Classify(surface.transform);
            return ground;
        }

        internal static Ground Classify(Transform surface)
        {
            for (Transform part = surface; part != null; part = part.parent)
            {
                if (part.name.Contains("Ponte")) return Ground.Madeira;
                if (Contains(part.name, Stone)) return Ground.Pedra;
                if (Contains(part.name, Wooden)) return OnStone(part) ? Ground.Pedra : Ground.Madeira;
            }
            return Ground.Pedra;
        }

        // O piso do mirante e os degraus da gruta têm nome de piso, mas são de pedra.
        private static bool OnStone(Transform part)
        {
            for (Transform parent = part.parent; parent != null; parent = parent.parent)
                if (Contains(parent.name, Stone)) return true;
            return false;
        }

        internal static Ground FindGround(Terrain terrain, Vector3 point)
        {
            TerrainData data = terrain.terrainData;
            Vector3 local = point - terrain.transform.position;
            int x = Mathf.Clamp(Mathf.FloorToInt(local.x / data.size.x * data.alphamapWidth), 0, data.alphamapWidth - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt(local.z / data.size.z * data.alphamapHeight), 0, data.alphamapHeight - 1);
            float[,,] weights = data.GetAlphamaps(x, y, 1, 1);
            int strongest = 0;
            for (int i = 1; i < data.alphamapLayers; i++)
                if (weights[0, 0, i] > weights[0, 0, strongest]) strongest = i;

            string layer = data.terrainLayers[strongest] != null ? data.terrainLayers[strongest].name : string.Empty;
            return layer.Contains("Sand") ? Ground.Areia : layer.Contains("Paving") ? Ground.Pedra :
                layer.Contains("Terra") ? Ground.Terra : Ground.Grama;
        }

        private static bool Contains(string name, string[] words)
        {
            foreach (string word in words)
                if (name.IndexOf(word, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }
    }
}
