using System;
using System.Collections.Generic;
using Freyja.Audio;
using Freyja.Prototype.Cinematics;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Portas de entrada das casas particulares: ficam fechadas e abrem só enquanto alguém passa. Criado em jogo pelo
    /// <see cref="IslandDialogue"/>; a cena guarda as folhas abertas, e aqui só o transform delas é girado.
    /// </summary>
    internal sealed class HouseDoors : MonoBehaviour
    {
        private const float SwingSeconds = .35f, HoldSeconds = .6f;
        private const float Approach = 1.2f, HalfWidth = .6f, HalfDepth = .4f;
        private const float Walking = .3f, Teleport = 8f, SameFloor = 1.2f;
        private const float StageReach = 9f, Earshot = 6f;
        private const float NoticeSeconds = 4f;
        // Portas sem batente (casas de Amélia e de Joaquim): a folha aberta está a 96° e fecha sobre o vão, a leste da dobradiça.
        private const float FramelessClosing = 84f, FramelessReach = 1.6f;

        private sealed class Door
        {
            public string House;
            public Transform Leaf;
            public Quaternion Closed, Open;
            public Vector3 Center, Inward;
            public float Amount, HeldUntil;
        }

        private readonly List<Door> doors = new List<Door>();
        private Transform[] residents;
        private bool[] companions;
        private Vector3[] last;
        private CaisPlayerController player;
        private CinematicDirector scenes;
        private Func<string, bool> open;
        private Action<string> announce;
        private float nextNotice;

        /// <summary>A porta fechada para Nilo que está diante dele: a casa dela, ou nulo.</summary>
        internal string AtHand { get; private set; }

        internal void Init(CaisPlayerController nilo, CinematicDirector director, Transform[] people, bool[] followers,
            Func<string, bool> isOpen, Action<string> notice)
        {
            player = nilo;
            scenes = director;
            residents = people;
            companions = followers;
            open = isOpen;
            announce = notice;
            last = new Vector3[people.Length];
            for (int i = 0; i < people.Length; i++)
                if (people[i] != null) last[i] = people[i].position;
            foreach (BuildingReveal house in FindObjectsByType<BuildingReveal>(FindObjectsSortMode.None))
                if (HouseAccess.IsPrivate(house.DisplayName)) Collect(house);
        }

        private void Collect(BuildingReveal house)
        {
            var leaves = new HashSet<Renderer>();
            foreach (Transform part in house.GetComponentsInChildren<Transform>(true))
            {
                if (Under(part, house.transform, "Lavabo")) continue;
                bool framed = part.name.StartsWith("folha_porta") || part.name == "Porta" && part.parent == house.transform;
                bool frameless = part.name == "porta" && Under(part, house.transform, "Folha aberta");
                if (!framed && !frameless) continue;
                Door door = framed ? Framed(part) : Frameless(part, house);
                if (door == null)
                {
                    Debug.LogWarning($"Porta sem batente em {house.DisplayName}: {part.name}.", part);
                    continue;
                }
                door.House = house.DisplayName;
                doors.Add(door);
                part.localRotation = door.Closed;
                foreach (Renderer mesh in part.GetComponentsInChildren<Renderer>(true))
                {
                    leaves.Add(mesh);
                    if (mesh.isPartOfStaticBatch) Debug.LogWarning($"Folha com lote estático não gira: {house.DisplayName}.", mesh);
                }
            }
            // Fechada, a folha é fachada: não pode sumir junto com o interior que a câmera não mostra.
            house.Concealed = Array.FindAll(house.Concealed, mesh => !leaves.Contains(mesh));
            house.Distant = Array.FindAll(house.Distant, mesh => !leaves.Contains(mesh));
        }

        private static bool Under(Transform part, Transform root, string name)
        {
            for (; part != null && part != root; part = part.parent)
                if (part.name == name) return true;
            return false;
        }

        // O batente do mesmo grupo dá o vão: origem no meio, no piso, e +z para dentro.
        private static Door Framed(Transform leaf)
        {
            Transform frame = null;
            foreach (Transform sibling in leaf.parent)
                if (sibling.name.StartsWith("batente")) frame = sibling;
            if (frame == null) return null;
            Quaternion closed = frame.rotation, opened = leaf.rotation;
            string group = leaf.parent.name;
            // A varanda de Raul dobra do outro lado. Na horta e no quintal o pivô está solto do vão.
            if (group == "Porta da varanda") closed *= Quaternion.Euler(0f, 180f, 0f);
            else if (group == "Porta da horta" || group == "Porta do quintal")
            {
                leaf.position = frame.position + frame.rotation * new Vector3(-.48f, 0f, .08f);
                opened = frame.rotation * Quaternion.Euler(0f, 265f, 0f);
            }
            // A dos Pires estava aberta para fora, por cima de quem chega.
            else if (leaf.name == "Porta") opened = frame.rotation * Quaternion.Euler(0f, 265f, 0f);
            Quaternion local = Quaternion.Inverse(leaf.parent.rotation);
            return new Door
            {
                Leaf = leaf, Closed = local * closed, Open = local * opened,
                Center = frame.position, Inward = Vector3.ProjectOnPlane(frame.forward, Vector3.up).normalized
            };
        }

        private static Door Frameless(Transform leaf, BuildingReveal house)
        {
            Renderer mesh = leaf.GetComponentInChildren<Renderer>(true);
            if (mesh == null) return null;
            Quaternion authored = leaf.localRotation;
            leaf.rotation = Quaternion.Euler(0f, FramelessClosing, 0f) * leaf.rotation;
            Fill(leaf, mesh);
            Quaternion closed = leaf.localRotation;
            Bounds bounds = mesh.bounds;
            // Folha sem colisor na cena: fechada, também é porta.
            if (leaf.GetComponentInChildren<Collider>(true) == null) mesh.gameObject.AddComponent<BoxCollider>();
            Vector3 middle = house.transform.TransformPoint(house.EntryBounds.center) - bounds.center;
            return new Door
            {
                Leaf = leaf, Closed = closed, Open = authored,
                Center = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z),
                Inward = bounds.size.x < bounds.size.z ? Vector3.right * Mathf.Sign(middle.x) : Vector3.forward * Mathf.Sign(middle.z)
            };
        }

        // A folha da cena é mais estreita que o vão: encosta na ombreira e alarga até a outra.
        private static void Fill(Transform leaf, Renderer mesh)
        {
            Bounds narrow = mesh.bounds;
            var middle = new Vector3(leaf.position.x + FramelessReach * .4f, narrow.center.y, narrow.center.z);
            if (!Physics.Raycast(middle, Vector3.left, out RaycastHit near, FramelessReach, ~0, QueryTriggerInteraction.Ignore) ||
                !Physics.Raycast(middle, Vector3.right, out RaycastHit far, FramelessReach, ~0, QueryTriggerInteraction.Ignore)) return;
            float tall = Physics.Raycast(middle, Vector3.up, out RaycastHit top, FramelessReach, ~0, QueryTriggerInteraction.Ignore)
                ? (top.point.y - leaf.position.y) / (narrow.max.y - leaf.position.y) : 1f;
            leaf.localScale = Vector3.Scale(leaf.localScale, new Vector3((far.point.x - near.point.x) / narrow.size.x, tall, 1f));
            leaf.position += Vector3.right * (near.point.x - mesh.bounds.min.x);
        }

        /// <summary>No vão, ou andando para atravessá-lo. <paramref name="at"/> e a velocidade: x ao longo da parede, z através dela.</summary>
        internal static bool Passing(Vector3 at, Vector3 velocity)
        {
            if (Mathf.Abs(at.y) > SameFloor) return false;
            if (Mathf.Abs(at.x) < HalfWidth && Mathf.Abs(at.z) < HalfDepth) return true;
            at.y = velocity.y = 0f;
            if (at.magnitude > Approach || velocity.magnitude < Walking) return false;
            Vector3 heading = velocity.normalized;
            return Vector3.Dot(heading, -at.normalized) > .6f && Mathf.Abs(heading.z) > .5f;
        }

        /// <summary>Aviso curto, sem repetir a cada quadro e sem dizer quem mora ali.</summary>
        internal void Refuse()
        {
            if (Time.unscaledTime < nextNotice) return;
            nextNotice = Time.unscaledTime + NoticeSeconds;
            announce("Ainda não conheço quem mora aqui.");
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || player == null) return;
            bool staged = scenes != null && scenes.Staged;
            Vector3? stage = scenes != null ? scenes.StageAnchor : null;
            Vector3 nilo = player.transform.position, pace = player.PlanarVelocity;
            BuildingReveal inside = BuildingReveal.At(nilo);
            AtHand = null;
            float nearest = Approach;
            foreach (Door door in doors)
            {
                if (door.Leaf == null) continue;
                Quaternion into = Quaternion.Inverse(Quaternion.LookRotation(door.Inward));
                bool wanted = false, byNilo = false;
                // Nenhuma cena pode ter porta fechada na frente do ator ou da câmera; sem lugar fixo, abrem todas.
                bool scene = stage.HasValue ? (door.Center - stage.Value).sqrMagnitude < StageReach * StageReach : staged;
                bool allowed = open(door.House) || inside != null && HouseAccess.SameHouse(inside.DisplayName, door.House);
                Vector3 offset = nilo - door.Center;
                Vector3 at = into * offset;
                if (allowed) byNilo = Passing(at, into * pace);
                else if (Mathf.Abs(offset.y) < SameFloor && !staged)
                {
                    Vector3 toward = Vector3.ProjectOnPlane(-offset, Vector3.up);
                    float distance = toward.magnitude;
                    if (distance < nearest && at.z < 0f && Vector3.Dot(player.transform.forward, toward) > .3f * distance)
                    {
                        nearest = distance;
                        AtHand = door.House;
                        if (Vector3.Dot(pace, toward) > .5f * distance * pace.magnitude && pace.magnitude > Walking) Refuse();
                    }
                }

                for (int i = 0; !wanted && !byNilo && i < residents.Length; i++)
                {
                    Transform person = residents[i];
                    if (person == null || !person.gameObject.activeInHierarchy) continue;
                    Vector3 from = person.position - door.Center;
                    if (from.sqrMagnitude > 4f || companions[i] && !allowed) continue;
                    Vector3 velocity = (person.position - last[i]) / dt;
                    if (velocity.sqrMagnitude > Teleport * Teleport) velocity = Vector3.zero;
                    wanted = Passing(into * from, into * velocity);
                }

                // A folha não fecha em cima de Nilo.
                bool blocked = door.Amount > 0f && Mathf.Abs(offset.y) < SameFloor &&
                    Vector3.ProjectOnPlane(offset, Vector3.up).sqrMagnitude < .7f * .7f && (allowed || at.z > -HalfDepth);
                if (wanted || byNilo || blocked)
                {
                    if (wanted && door.Amount <= 0f && offset.sqrMagnitude < Earshot * Earshot)
                        FreyjaAudio.Play("Madeira_Ranger", AudioBus.Effects, .2f, .1f);
                    door.HeldUntil = Time.time + HoldSeconds;
                }

                float target = scene || Time.time < door.HeldUntil ? 1f : 0f;
                float amount = scene ? 1f : Mathf.MoveTowards(door.Amount, target, dt / SwingSeconds);
                if (amount == door.Amount) continue;
                door.Amount = amount;
                door.Leaf.localRotation = Quaternion.Slerp(door.Closed, door.Open, Mathf.SmoothStep(0f, 1f, amount));
            }
            for (int i = 0; i < residents.Length; i++)
                if (residents[i] != null) last[i] = residents[i].position;
        }
    }
}
