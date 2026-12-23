using System;
using System.Collections.Generic;
using Freyja.Audio;
using UnityEngine;

namespace Freyja.Prototype.Cinematics
{
    /// <summary>
    /// Uma execução de <see cref="CinematicScript"/>: clona o visual dos atores, esconde os originais, move a câmera
    /// e dispara as batidas na ordem. <see cref="Dispose"/> desfaz tudo.
    /// </summary>
    public sealed class CinematicTake : IDisposable
    {
        private const float RustleRadius = .7f;

        private readonly CinematicScript script;
        private readonly Vector3 anchor;
        private readonly Dictionary<string, CinematicActor> actors = new Dictionary<string, CinematicActor>();
        private readonly List<Renderer> hidden = new List<Renderer>();
        private readonly List<Transform> hiddenRoots = new List<Transform>();
        private readonly List<Renderer> scan = new List<Renderer>();
        private readonly List<GameObject> props = new List<GameObject>();
        private readonly List<string> absent = new List<string>();
        private int nextBeat, nextSound, shot = -1;

        public CinematicTake(CinematicScript script, Vector3 anchor, IReadOnlyDictionary<string, Animator> cast,
            IEnumerable<Transform> alsoHide = null)
        {
            this.script = script ? script : throw new ArgumentNullException(nameof(script));
            this.anchor = anchor;
            foreach (CinematicScript.Actor role in script.Actors)
            {
                if (cast == null || !cast.TryGetValue(role.Role, out Animator source) || source == null)
                {
                    absent.Add(role.Role);
                    if (!role.Optional) Debug.LogWarning($"Cinemática {script.Id}: papel {role.Role} sem ator na cena.");
                    continue;
                }
                actors[role.Role] = Clone(source, Ground(anchor + role.Position), role.Yaw, role.Role);
                Hide(source.transform);
            }
            if (alsoHide != null)
                foreach (Transform root in alsoHide) Hide(root);
            foreach (CinematicScript.Prop prop in script.Props) Place(prop);
            // A legenda usa o primeiro nome; o papel, o nome inteiro.
            Lines = absent.Count == 0 ? script.Lines : Array.FindAll(script.Lines,
                line => !absent.Exists(role => role == line.Speaker || role.StartsWith(line.Speaker + " ")));
        }

        public CinematicScript Script => script;
        public float Elapsed { get; private set; }
        public bool Finished => Elapsed >= script.Duration;
        public float Shade => script.Shade(Elapsed);
        public CinematicScript.Line[] Lines { get; }

        /// <summary>Avança o tempo, dispara as batidas vencidas e posiciona a câmera.</summary>
        public void Advance(float deltaTime, CaisCameraRig rig)
        {
            Elapsed = Mathf.Min(Elapsed + deltaTime, script.Duration);
            // A rotina dos originais segue durante a cena: vara ou balde equipado agora também some.
            foreach (Transform root in hiddenRoots) HideParts(root);
            CinematicScript.Beat[] beats = script.Beats;
            while (nextBeat < beats.Length && beats[nextBeat].Start <= Elapsed) Run(beats[nextBeat++]);
            CinematicScript.Sound[] sounds = script.Sounds;
            for (; nextSound < sounds.Length && sounds[nextSound].Start <= Elapsed; nextSound++)
                FreyjaAudio.Play(sounds[nextSound].Key, AudioBus.Effects, sounds[nextSound].Volume);
            if (rig == null || script.Shots.Length == 0) return;
            script.Frame(Elapsed, out Vector3 eye, out Vector3 focus, out float fov);
            Vector3 look = focus - eye;
            if (look.sqrMagnitude < 1e-4f) look = Vector3.forward;
            rig.ShowConversation(anchor + eye, Quaternion.LookRotation(look), fov);
            int current = script.ShotAt(Elapsed);
            if (current != shot) rig.Tick(1f);
            shot = current;
        }

        public CinematicActor Actor(string role) => actors.TryGetValue(role, out CinematicActor actor) ? actor : null;

        private void Place(CinematicScript.Prop prop)
        {
            CinematicActor holder = string.IsNullOrEmpty(prop.Role) ? null : Actor(prop.Role);
            if (prop.Prefab == null || holder == null && !string.IsNullOrEmpty(prop.Role)) return;
            Quaternion rotation = Quaternion.Euler(prop.Pitch, prop.Yaw, 0f);
            GameObject item = UnityEngine.Object.Instantiate(prop.Prefab, anchor + prop.Position, rotation);
            item.name = "Cinemática · " + prop.Prefab.name;
            props.Add(item);
            // O objeto de cena é só visual, mesmo quando o modelo é uma pista do mundo.
            foreach (Collider body in item.GetComponentsInChildren<Collider>()) body.enabled = false;
            if (item.TryGetComponent(out ReadableClue clue)) clue.enabled = false;
            if (holder == null) return;
            if (prop.Hand == CinematicScript.Hand.Both) holder.Hold(item.transform, prop.Position, rotation, prop.FoldUntil);
            else holder.HoldOneHanded(item.transform, prop.Position, rotation, prop.Hand == CinematicScript.Hand.Right);
        }

        private void Run(CinematicScript.Beat beat)
        {
            CinematicActor actor = Actor(beat.Role);
            if (actor == null) return;
            switch (beat.Kind)
            {
                case CinematicScript.Move.Clip:
                    actor.Gesture(beat.Clip, beat.Loop, beat.Seconds, beat.Speed, beat.LoopFrom, beat.LoopTo);
                    break;
                case CinematicScript.Move.Turn:
                    actor.Turn(beat.Yaw, beat.Seconds);
                    break;
                case CinematicScript.Move.Look:
                    CinematicActor other = string.IsNullOrEmpty(beat.TargetRole) ? null : Actor(beat.TargetRole);
                    actor.Look(other != null ? other.transform : null,
                        beat.Target == Vector3.zero ? Vector3.zero : anchor + beat.Target);
                    break;
                case CinematicScript.Move.Exit:
                    actor.gameObject.SetActive(false);
                    break;
                case CinematicScript.Move.Walk:
                    actor.Gesture(beat.Clip, true, beat.Seconds, beat.Speed);
                    actor.Walk(Ground(anchor + beat.Target), beat.Seconds);
                    break;
                case CinematicScript.Move.Bow:
                    actor.Bow();
                    break;
                case CinematicScript.Move.Write:
                    actor.Write(beat.Seconds);
                    break;
                case CinematicScript.Move.Tear:
                    actor.Tear();
                    break;
                case CinematicScript.Move.Drop:
                    actor.Drop(Ground(anchor + beat.Target), beat.Yaw, beat.Seconds);
                    break;
                case CinematicScript.Move.Offer:
                    actor.Offer(anchor + beat.Target, beat.Seconds);
                    break;
                case CinematicScript.Move.Climb:
                    actor.Gesture(beat.Clip, true, beat.Seconds, beat.Speed);
                    Actor(beat.TargetRole)?.Lift(actor.transform, beat.Seconds);
                    break;
                case CinematicScript.Move.Rustle:
                    RustlingPlant.Stir(actor.transform.position, RustleRadius, beat.Seconds);
                    break;
            }
        }

        // O roteiro dá a posição aproximada; o ator pisa no chão que houver logo acima ou abaixo dela.
        internal static Vector3 Ground(Vector3 position)
        {
            const float Reach = 1.2f;
            RaycastHit[] hits = Physics.RaycastAll(position + Vector3.up * Reach, Vector3.down, Reach * 2f, ~0,
                QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            Vector3 result = position;
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.GetComponentInParent<Animator>() != null) continue;
                float distance = Mathf.Abs(hit.point.y - position.y);
                if (distance >= best) continue;
                best = distance;
                result = hit.point;
            }
            return result;
        }

        private static CinematicActor Clone(Animator source, Vector3 position, float yaw, string role)
        {
            Animator copy = UnityEngine.Object.Instantiate(source, position, Quaternion.Euler(0f, yaw, 0f));
            copy.name = "Cinemática · " + role;
            // Só o visual entra no plano: rotina, navegação e objetos carregados ficam no original.
            foreach (MonoBehaviour behaviour in copy.GetComponentsInChildren<MonoBehaviour>(true))
                behaviour.enabled = false;
            foreach (MeshRenderer prop in copy.GetComponentsInChildren<MeshRenderer>(true)) prop.enabled = false;
            foreach (Renderer part in copy.GetComponentsInChildren<Renderer>(true)) part.forceRenderingOff = false;
            copy.gameObject.SetActive(true);
            copy.applyRootMotion = false;
            copy.Rebind();
            copy.Update(0f);
            GameObject root = copy.gameObject;
            if (!copy.isHuman)
            {
                // O modelo do animal fica deslocado dentro do objeto que anda; o ator é esse objeto.
                root = new GameObject(copy.name);
                root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
                copy.transform.SetParent(root.transform, false);
                copy.transform.SetLocalPositionAndRotation(source.transform.localPosition, source.transform.localRotation);
            }
            var actor = root.AddComponent<CinematicActor>();
            actor.Init(copy);
            return actor;
        }

        /// <summary>Some com alguém até o fim da cena.</summary>
        public void Hide(Transform root)
        {
            if (root == null || hiddenRoots.Contains(root)) return;
            hiddenRoots.Add(root);
            HideParts(root);
        }

        private void HideParts(Transform root)
        {
            if (root == null) return;
            root.GetComponentsInChildren(true, scan);
            foreach (Renderer part in scan)
            {
                if (part.forceRenderingOff) continue;
                part.forceRenderingOff = true;
                hidden.Add(part);
            }
        }

        public void Dispose()
        {
            foreach (CinematicActor actor in actors.Values)
            {
                if (actor == null) continue;
                actor.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(actor.gameObject);
            }
            actors.Clear();
            foreach (GameObject item in props)
            {
                if (item == null) continue;
                item.SetActive(false);
                UnityEngine.Object.Destroy(item);
            }
            props.Clear();
            foreach (Renderer part in hidden)
                if (part != null) part.forceRenderingOff = false;
            hidden.Clear();
            hiddenRoots.Clear();
        }
    }
}
