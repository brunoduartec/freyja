using System;
using System.Collections.Generic;
using Freyja.Audio;
using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
using UnityEngine;
using UnityEngine.AI;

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
        private readonly Quaternion turn;
        private readonly Transform[] objects;
        private readonly MooredBoat[] boats;
        private readonly Dictionary<string, CinematicActor> actors = new Dictionary<string, CinematicActor>();
        private readonly List<Renderer> hidden = new List<Renderer>();
        private readonly List<Transform> hiddenRoots = new List<Transform>();
        private readonly List<Renderer> scan = new List<Renderer>();
        private readonly List<GameObject> props = new List<GameObject>();
        private readonly List<string> absent = new List<string>();
        private readonly NpcActivityController[] passers;
        private readonly List<Collider> intangible = new List<Collider>();
        private const float BodyRadius = .25f, BodyHeight = 1.6f;
        private int nextBeat, nextSound, shot = -1;

        public CinematicTake(CinematicScript script, Vector3 anchor, IReadOnlyDictionary<string, Animator> cast,
            IEnumerable<Transform> alsoHide = null, float yaw = 0f, string target = null, string ashore = null, string missing = null,
            string possessed = null)
        {
            turn = Quaternion.Euler(0f, yaw, 0f);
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
                actors[role.Role] = Clone(source, role.Aboard > 0 ? At(role.Position) : Ground(At(role.Position)), yaw + role.Yaw, role.Role,
                    Array.Exists(script.Actors, other => other.Role == "Lagarto"));
                Hide(source.transform);
            }
            if (alsoHide != null)
                foreach (Transform root in alsoHide) Hide(root);
            passers = script.ClearRadius > 0f
                ? UnityEngine.Object.FindObjectsByType<NpcActivityController>(FindObjectsSortMode.None) : Array.Empty<NpcActivityController>();
            objects = Array.ConvertAll(script.Props, Place);
            boats = Array.ConvertAll(objects, item => item != null ? item.GetComponentInChildren<MooredBoat>() : null);
            foreach (CinematicScript.Actor role in script.Actors)
            {
                if (role.Aboard <= 0 || role.Aboard > objects.Length || objects[role.Aboard - 1] == null || Actor(role.Role) == null) continue;
                Transform rider = Actor(role.Role).transform;
                rider.SetParent(objects[role.Aboard - 1], false);
                rider.SetLocalPositionAndRotation(role.Position, Quaternion.Euler(0f, role.Yaw, 0f));
                Actor(role.Role).Board(boats[role.Aboard - 1] != null);
            }
            foreach (CinematicScript.Beat beat in script.Beats)
                if (beat.Kind == CinematicScript.Move.Walk) Actor(beat.Role)?.NaturalSpeed(beat.Clip);
            MoveObjects();
            // A legenda usa o primeiro nome; o papel, o nome inteiro.
            Lines = absent.Count == 0 ? script.Lines : Array.FindAll(script.Lines,
                line => string.IsNullOrEmpty(line.Speaker) || !absent.Exists(role => role == line.Speaker || role.StartsWith(line.Speaker + " ")));
            if (!string.IsNullOrEmpty(ashore))
                Lines = Array.ConvertAll(Lines, line =>
                {
                    line.Text = line.Text.Replace("{perda}", missing).Replace("{terra}", ashore);
                    return line;
                });
            if (!string.IsNullOrEmpty(target))
                Lines = Array.ConvertAll(Lines, line =>
                {
                    line.Text = line.Text.Replace("{alvo}", target).Replace("{possuido}", possessed?.Split(' ')[0]);
                    line.Speaker = line.Speaker == "Alvo" ? target.Split(' ')[0] : line.Speaker;
                    return line;
                });
        }

        public CinematicScript Script => script;
        public float Elapsed { get; private set; }
        public bool Finished => Elapsed >= script.Duration;
        public float Shade => script.Shade(Elapsed);
        public CinematicScript.Line[] Lines { get; private set; }

        internal void PrepareDialogue(DialogueMemory memory) => Lines = memory.ForScene(script.Id, Lines);

        /// <summary>Ponto do mundo de uma posição do roteiro.</summary>
        private Vector3 At(Vector3 local) => anchor + turn * local;

        // Quem ainda não partiu espera no começo do trajeto; quem chegou fica no fim.
        private void MoveObjects()
        {
            for (int i = 0; i < script.Glides.Length; i++)
            {
                CinematicScript.Glide path = script.Glides[i];
                bool first = Array.FindIndex(script.Glides, other => other.Prop == path.Prop) == i;
                if (path.Prop > objects.Length || objects[path.Prop - 1] == null || Elapsed < path.Start && !first) continue;
                float progress = Mathf.Clamp01((Elapsed - path.Start) / Mathf.Max(.01f, path.Seconds));
                Transform item = objects[path.Prop - 1];
                Vector3 place = At(Vector3.Lerp(path.From, path.To, progress));
                Quaternion heading = turn * Quaternion.Euler(0f, Mathf.LerpAngle(path.YawFrom, path.YawTo, Mathf.SmoothStep(0f, 1f, progress)), 0f);
                // Barco sobe, desce e inclina com a mesma onda dos que estão atracados.
                if (boats[path.Prop - 1] is { } boat) SeaSwell.Float(item, place, heading, boat.Amplitude, Time.timeSinceLevelLoad);
                else item.SetPositionAndRotation(place, heading);
            }
        }

        /// <summary>Avança o tempo, dispara as batidas vencidas e posiciona a câmera.</summary>
        public void Advance(float deltaTime, CaisCameraRig rig)
        {
            Elapsed = Mathf.Min(Elapsed + deltaTime, script.Duration);
            MoveObjects();
            // Quem chega perto depois do começo também some.
            foreach (NpcActivityController passer in passers)
                if (passer != null && (passer.transform.position - anchor).sqrMagnitude <= script.ClearRadius * script.ClearRadius)
                    Hide(passer.transform);
            // A rotina dos originais segue durante a cena: vara ou balde equipado agora também some.
            foreach (Transform root in hiddenRoots) HideParts(root);
            CinematicScript.Beat[] beats = script.Beats;
            while (nextBeat < beats.Length && beats[nextBeat].Start <= Elapsed) Run(beats[nextBeat++]);
            CinematicScript.Sound[] sounds = script.Sounds;
            for (; nextSound < sounds.Length && sounds[nextSound].Start <= Elapsed; nextSound++)
                FreyjaAudio.Play(sounds[nextSound].Key, AudioBus.Effects, sounds[nextSound].Volume);
            if (rig == null || script.Shots.Length == 0) return;
            script.Frame(Elapsed, out Vector3 eye, out Vector3 focus, out float fov);
            Vector3 look = turn * (focus - eye);
            if (look.sqrMagnitude < 1e-4f) look = Vector3.forward;
            float quake = Quake;
            Quaternion aim = Quaternion.LookRotation(look);
            if (quake > 0f)
            {
                float beat = Elapsed * 11f;
                aim *= Quaternion.Euler((Mathf.PerlinNoise(beat, 0f) - .5f) * 5f * quake, (Mathf.PerlinNoise(0f, beat) - .5f) * 5f * quake,
                    (Mathf.PerlinNoise(beat, 7f) - .5f) * 6f * quake);
            }
            rig.ShowConversation(At(eye), aim, fov);
            int current = script.ShotAt(Elapsed);
            // A câmera suaviza o movimento e engoliria o tranco do grito.
            if (current != shot || quake > 0f) rig.Tick(1f);
            shot = current;
        }

        private float screamAt = -1f, screamSeconds;

        // Forte no começo do grito, some com ele.
        private float Quake => screamAt < 0f ? 0f : Mathf.Pow(Mathf.Clamp01(1f - (Elapsed - screamAt) / screamSeconds), 1.5f);

        /// <summary>Quanto a tela avermelha: sobe no grito e fica até o fim da cena.</summary>
        internal float Dread => screamAt < 0f ? 0f : Mathf.Clamp01((Elapsed - screamAt) / .25f);

        /// <summary>Cena pulada: cada ator já está onde terminaria, e não no meio do caminho.</summary>
        internal void Finish()
        {
            foreach (CinematicScript.Beat beat in script.Beats)
            {
                CinematicActor actor = Actor(beat.Role);
                if (actor == null) continue;
                if (beat.Kind == CinematicScript.Move.Walk) actor.Arrive(Ground(At(beat.Target)));
                else if (beat.Kind == CinematicScript.Move.Turn) actor.transform.rotation = Quaternion.Euler(0f, turn.eulerAngles.y + beat.Yaw, 0f);
            }
        }

        /// <summary>Mais um objeto de cena, posto por quem chama: sai junto com os outros.</summary>
        internal void Furnish(GameObject thing) => props.Add(thing);

        public CinematicActor Actor(string role) => actors.TryGetValue(role, out CinematicActor actor) ? actor : null;

        /// <summary>O papel entra sem o que carregaria.</summary>
        internal void HideProp(string role)
        {
            for (int i = 0; i < objects.Length; i++)
                if (script.Props[i].Role == role && objects[i] != null) objects[i].gameObject.SetActive(false);
        }

        private Transform Place(CinematicScript.Prop prop)
        {
            CinematicActor holder = string.IsNullOrEmpty(prop.Role) ? null : Actor(prop.Role);
            if (prop.Prefab == null || holder == null && !string.IsNullOrEmpty(prop.Role)) return null;
            Quaternion rotation = Quaternion.Euler(prop.Pitch, prop.Yaw, 0f);
            GameObject item;
            if (holder == null && prop.KeepRotation) item = OnCourse(prop.Prefab, At(prop.Position), turn * rotation);
            else
            {
                if (prop.KeepRotation) rotation *= prop.Prefab.transform.rotation;
                item = UnityEngine.Object.Instantiate(prop.Prefab, At(prop.Position), holder == null ? turn * rotation : rotation);
            }
            item.name = "Cinemática · " + prop.Prefab.name;
            props.Add(item);
            // O objeto de cena é só visual, mesmo quando o modelo é uma pista do mundo.
            foreach (Collider body in item.GetComponentsInChildren<Collider>()) body.enabled = false;
            foreach (MonoBehaviour behaviour in item.GetComponentsInChildren<MonoBehaviour>()) behaviour.enabled = false;
            if (holder == null) return item.transform;
            if (prop.Hand == CinematicScript.Hand.Oar) holder.HoldOar(item.transform);
            else if (prop.Hand == CinematicScript.Hand.Side) holder.Hold(item.transform, prop.Position, rotation, 0f, true);
            else if (prop.Hand == CinematicScript.Hand.Show)
            {
                bool fish = script.Id == "M08_Mesa" && prop.Role == "Caio Marçal" && prop.Prefab.name == "Peixe";
                bool coat = script.Id == "M07_CasacoDoBebe" && prop.Role == "Helena Batista" && prop.Prefab.name == "Casaco_Bebe";
                holder.Show(item.transform, fish ? Vector3.zero : prop.Position, rotation, fish, coat);
            }
            else if (prop.Hand == CinematicScript.Hand.Both) holder.Hold(item.transform, prop.Position, rotation, prop.FoldUntil);
            else holder.HoldOneHanded(item.transform, prop.Position, rotation, prop.Hand == CinematicScript.Hand.Right);
            return item.transform;
        }

        /// <summary>
        /// Monta o objeto num eixo com a frente (+Z) no rumo do roteiro, e o modelo guarda dentro dele o giro do prefab.
        /// Sem isso o barco navega de lado: a proa da malha é +X, e só o giro do prefab a põe à frente.
        /// </summary>
        internal static GameObject OnCourse(GameObject prefab, Vector3 place, Quaternion heading)
        {
            var axis = new GameObject(prefab.name);
            axis.transform.SetPositionAndRotation(place, heading);
            GameObject model = UnityEngine.Object.Instantiate(prefab, axis.transform);
            model.transform.SetLocalPositionAndRotation(Vector3.zero, prefab.transform.rotation);
            return axis;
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
                    actor.Turn(turn.eulerAngles.y + beat.Yaw, beat.Seconds);
                    break;
                case CinematicScript.Move.Look:
                    CinematicActor other = string.IsNullOrEmpty(beat.TargetRole) ? null : Actor(beat.TargetRole);
                    actor.Look(other != null ? other.transform : null,
                        beat.Target == Vector3.zero ? Vector3.zero : At(beat.Target));
                    break;
                case CinematicScript.Move.Exit:
                    actor.gameObject.SetActive(false);
                    break;
                case CinematicScript.Move.Walk:
                    actor.Gesture(beat.Clip, true, beat.Seconds, beat.Speed);
                    actor.Walk(Ground(At(beat.Target)), beat.Seconds);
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
                    actor.Drop(Ground(At(beat.Target)), turn.eulerAngles.y + beat.Yaw, beat.Seconds);
                    break;
                case CinematicScript.Move.Offer:
                    actor.Offer(At(beat.Target), beat.Seconds);
                    break;
                case CinematicScript.Move.Climb:
                    actor.Gesture(beat.Clip, true, beat.Seconds, beat.Speed);
                    Actor(beat.TargetRole)?.Lift(actor.transform, beat.Seconds);
                    break;
                case CinematicScript.Move.Leap:
                    actor.Gesture(beat.Clip, true, beat.Seconds, beat.Speed);
                    actor.Leap(Actor(beat.TargetRole), Ground(At(beat.Target)), beat.Seconds);
                    break;
                case CinematicScript.Move.Rustle:
                    RustlingPlant.Stir(actor.transform.position, RustleRadius, beat.Seconds);
                    break;
                case CinematicScript.Move.Glow:
                    actor.Glow(beat.Seconds);
                    break;
                case CinematicScript.Move.Row:
                    actor.Row(beat.Seconds);
                    break;
                case CinematicScript.Move.Hug:
                    actor.Hug(Actor(beat.TargetRole), beat.Seconds);
                    break;
                case CinematicScript.Move.Put:
                    actor.Put(At(beat.Target), turn * Quaternion.Euler(0f, beat.Yaw, 0f), beat.Seconds);
                    break;
                case CinematicScript.Move.Tremble:
                    actor.Tremble(beat.Seconds);
                    break;
                case CinematicScript.Move.Scream:
                    actor.Scream(beat.Seconds);
                    screamAt = beat.Start;
                    screamSeconds = Mathf.Max(beat.Seconds, .01f);
                    break;
                case CinematicScript.Move.Shroud:
                    actor.Shroud();
                    break;
                case CinematicScript.Move.Stab:
                    actor.Stab(beat.Seconds);
                    break;
                case CinematicScript.Move.Sleeve:
                    actor.Sleeve(beat.Seconds);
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
            bool onTerrain = false;
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.GetComponentInParent<Animator>() != null) continue;
                float distance = Mathf.Abs(hit.point.y - position.y);
                if (distance >= best) continue;
                best = distance;
                result = hit.point;
                onTerrain = hit.collider is TerrainCollider;
            }
            // Sob a pedra das escadas o terreno é rebaixado: ali o chão é a rampa, mesmo com o terreno mais perto.
            if (onTerrain)
                foreach (RaycastHit hit in hits)
                    if (hit.point.y > result.y && IsStairRamp(hit.collider)) result = hit.point;
            return result;
        }

        private static CaisPlayerController walker;

        private static bool IsStairRamp(Collider surface)
        {
            if (walker == null) walker = UnityEngine.Object.FindFirstObjectByType<CaisPlayerController>(FindObjectsInactive.Include);
            return walker != null && walker.IsStairRamp(surface);
        }

        internal static Animator CloneVisual(Animator source, Vector3 position, float yaw, string role, bool alone)
        {
            Animator copy = UnityEngine.Object.Instantiate(source, position, Quaternion.Euler(0f, yaw, 0f));
            copy.name = "Cinemática · " + role;
            // Só o visual entra no plano: rotina, navegação e objetos carregados ficam no original.
            foreach (MonoBehaviour behaviour in copy.GetComponentsInChildren<MonoBehaviour>(true))
                behaviour.enabled = false;
            // O lagarto no ombro só entra na cópia quando não tem papel próprio.
            if (alone)
                foreach (LizardPatrol rider in copy.GetComponentsInChildren<LizardPatrol>(true))
                    if (rider.transform != copy.transform) UnityEngine.Object.DestroyImmediate(rider.gameObject);
            foreach (MeshRenderer prop in copy.GetComponentsInChildren<MeshRenderer>(true)) prop.enabled = false;
            foreach (Renderer part in copy.GetComponentsInChildren<Renderer>(true)) part.forceRenderingOff = false;
            copy.gameObject.SetActive(true);
            copy.applyRootMotion = false;
            copy.Rebind();
            copy.Update(0f);
            return copy;
        }

        internal static CinematicActor Clone(Animator source, Vector3 position, float yaw, string role, bool alone)
        {
            Animator copy = CloneVisual(source, position, yaw, role, alone);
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

        /// <summary>Cena ao vivo: os atores ocupam lugar no mundo, contornam quem está no caminho e a rotina os contorna.</summary>
        internal void Mingle(IEnumerable<Transform> others)
        {
            var crowd = new List<Transform>();
            foreach (Transform other in others)
                if (other != null && !hiddenRoots.Exists(root => root.IsChildOf(other))) crowd.Add(other);
            // O original invisível não pode barrar a passagem.
            foreach (Transform root in hiddenRoots)
                if (root.GetComponentInParent<CapsuleCollider>() is { enabled: true } body)
                {
                    body.enabled = false;
                    intangible.Add(body);
                }
            foreach (CinematicActor actor in actors.Values)
            {
                float size = Mathf.Max(.01f, actor.transform.lossyScale.x);
                var body = actor.gameObject.AddComponent<CapsuleCollider>();
                body.radius = BodyRadius / size;
                body.height = BodyHeight / size;
                body.center = Vector3.up * (BodyHeight * .5f / size);
                var obstacle = actor.gameObject.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Capsule;
                obstacle.radius = body.radius;
                obstacle.height = body.height;
                obstacle.center = body.center;
                obstacle.carving = false;
                actor.Mingle(crowd);
            }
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
            foreach (Collider body in intangible)
                if (body != null) body.enabled = true;
            intangible.Clear();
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
