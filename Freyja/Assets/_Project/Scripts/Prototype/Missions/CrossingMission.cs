using System;
using System.Collections.Generic;
using System.Linq;
using Freyja.Environment;
using Freyja.Prototype.Cinematics;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// M09 · Além da cabeça de pedra: no quarto amanhecer, Nilo leva o barco dos três atrás de Vítor, entre pedras e
    /// corrente. Encostar só atrasa. Quem prefere não remar vê a travessia do cais.
    /// </summary>
    internal sealed class CrossingMission : CampaignMission
    {
        private const string Lead = "M09", Epilogue = "M09_AlemDaCabecaDePedra", Finished = "M09_Travessia";
        private const float Speed = 3.1f, Pull = 2.6f, Water = 1.05f, Hull = .85f, FarLine = -100.5f, Start = 3.2f;
        private static readonly Vector3 Berth = new Vector3(362.6f, 1.5f, -57.8f), Launch = new Vector3(360.4f, 0f, -64.5f);
        internal static readonly Vector3 Head = new Vector3(355.2f, -.3f, -94.3f);

        /// <summary>O caminho de Vítor, um respiro por entre as pedras.</summary>
        internal static readonly Vector2[] Course =
        {
            new Vector2(361.5f, -68.5f), new Vector2(366.2f, -74f), new Vector2(364.5f, -80f), new Vector2(357.2f, -84.5f),
            new Vector2(358.6f, -89f), new Vector2(362f, -93.5f), new Vector2(360.6f, -100f), new Vector2(359f, -109f)
        };

        /// <summary>Pedras do mar: x, z e raio.</summary>
        internal static readonly Vector3[] Rocks =
        {
            new Vector3(357.4f, -70.4f, 1.2f), new Vector3(361.8f, -74.6f, 1.5f), new Vector3(371f, -71.6f, 1.4f), new Vector3(370.6f, -78.2f, 1.6f),
            new Vector3(360.2f, -79.6f, 1.2f), new Vector3(364.4f, -85.6f, 1.7f), new Vector3(353.2f, -81.2f, 1.5f), new Vector3(353.4f, -87.4f, 1.2f),
            new Vector3(363.6f, -89.2f, 1.1f), new Vector3(367.4f, -93.6f, 1.6f), new Vector3(349.4f, -92f, 1.7f), new Vector3(356.2f, -95f, 2.6f)
        };

        private readonly List<GameObject> stage = new List<GameObject>();
        private readonly List<Renderer> hidden = new List<Renderer>();
        private readonly List<Transform> streaks = new List<Transform>();
        private readonly List<Renderer> foam = new List<Renderer>();
        private readonly HashSet<string> said = new HashSet<string>();
        private CaisPlayerController walker;
        private Transform boat, guide;
        private CinematicActor nilo, vitor;
        private Action epilogue;
        private Vector3 place, speed, guidePlace;
        private float heading, guideHeading, stroke, guideWay, nextCheck, ending = -1f;
        private bool rowing;
        private int bumps;

        internal override bool Running => rowing;
        internal Vector3 Place => place;
        internal int Bumps => bumps;
        internal bool Waiting => epilogue != null && !rowing;

        internal override MissionMeter? Meter => rowing
            ? new MissionMeter("Item_Remo", ending >= 0f ? "Mar aberto" : "Cabeça de pedra", share: Mathf.InverseLerp(Launch.z, FarLine, place.z)) : (MissionMeter?)null;

        protected override void Prepare()
        {
            walker = Player.GetComponent<CaisPlayerController>();
            MissionSpot board = Spot(Berth, 3.2f, () => Waiting ? "Embarcar atrás de Vítor" : null, Embark, reaching: true);
            Transform moored = Board.Locate("Bote dos visitantes");
            board.Thing = () => moored;
            // Vale até o fim da travessia: sem ela, apareceria a conversa com quem ficou perto de Nilo no píer.
            Spot(() => Player.position, 4f, () => !rowing ? null : ending < 0f ? "Deixar Vítor levar" : "Continuar", Finish, reaching: true);
            Talk("Vítor Gomes", "Você vai remar até onde?",
                "Até passar a cabeça de pedra. Nunca fui escolhido, então nunca passei. Hoje não perguntei a ninguém. Quer vir, vem atrás. Não quer, olha do cais.", null, () => Waiting);
            Talk("Vítor Gomes", "Vai você. Eu vejo do cais.", null, null, () => Waiting, null, Finish);
            Talk("Artur Marçal", "Quantos somos em terra hoje?",
                "Eu ia contar. A Rosa me chamou pro café e quando voltei tinha esquecido o número. Você acredita? … Tá fazendo um dia bonito. Tá ou não tá?", null, () => Waiting);
        }

        /// <summary>O último amanhecer começou: a travessia fica à espera e a cena final vem depois dela.</summary>
        internal void Open(Action after)
        {
            epilogue = after;
            Dialogue.OnlyLead = Lead;
            Dialogue.CloseMissionLeads();
            Follow();
        }

        // A bordo

        private void Embark()
        {
            var scene = Resources.Load<CinematicScript>("Cinematics/" + Epilogue);
            if (scene == null || scene.Props.Length < 7)
            {
                Finish();
                return;
            }
            rowing = true;
            bumps = 0;
            ending = -1f;
            guideWay = Start;
            said.Clear();
            walker.ControlEnabled = false;
            GameObject hull = scene.Props[0].Prefab, oar = scene.Props[1].Prefab;
            AnimationClip seat = scene.Beats.First(beat => beat.Clip != null).Clip;
            Build();
            Place_(scene.Props.First(prop => prop.Position.z < -30f).Prefab, Head, -60f);

            place = Launch;
            speed = Vector3.zero;
            heading = 180f;
            Vector2 first = Point(Start), then = Point(Start + .5f);
            guidePlace = new Vector3(first.x, 0f, first.y);
            guideHeading = Mathf.Atan2(then.x - first.x, then.y - first.y) * Mathf.Rad2Deg;
            boat = Place_(hull, place, heading).transform;
            CabinBoat.Mount(boat, Vector3.forward, boat.GetComponentInChildren<MeshRenderer>()).Condition(false, true);
            guide = Place_(hull, guidePlace, guideHeading).transform;
            // Quem rema fica no banco da proa, de costas para ela; os amigos, no da popa, de frente para Nilo.
            nilo = Seat(Dialogue.ResidentModel("Nilo") ?? Player.GetComponentInChildren<Animator>(), boat, new Vector3(0f, .18f, .22f), 180f, seat);
            Seat(Dialogue.ResidentModel("Lara"), boat, new Vector3(-.3f, .18f, -.73f), 0f, seat);
            Seat(Dialogue.ResidentModel("Breno"), boat, new Vector3(.3f, .18f, -.73f), 0f, seat);
            vitor = Seat(Dialogue.ResidentModel("Vítor Gomes"), guide, new Vector3(0f, .27f, .71f), 180f, seat);
            foreach (CinematicActor rower in new[] { nilo, vitor })
                for (int i = 0; i < 2 && rower != null; i++) rower.HoldOar(Place_(oar, Vector3.zero, 0f).transform);
            foreach (Animator original in new[] { Player.GetComponentInChildren<Animator>(), Dialogue.ResidentModel("Lara"), Dialogue.ResidentModel("Breno"), Dialogue.ResidentModel("Vítor Gomes") })
                if (original != null) Hide(original);
            foreach (string moored in new[] { "Bote dos visitantes", "Barco do pescador" }) Hide(Board.Locate(moored));

            Board.Session.CameraRig.Target = boat;
            MissionBoard.Sound("Remada");
            Say("Vítor", "Na minha popa, marinheiro. Onde eu passo, você passa.");
            Follow();
        }

        private CinematicActor Seat(Animator model, Transform vessel, Vector3 bench, float yaw, AnimationClip clip)
        {
            if (model == null) return null;
            CinematicActor actor = CinematicTake.Clone(model, vessel.position, 0f, model.name, true);
            stage.Add(actor.gameObject);
            actor.transform.SetParent(vessel, false);
            actor.transform.SetLocalPositionAndRotation(bench, Quaternion.Euler(0f, yaw, 0f));
            actor.Board(true);
            actor.Gesture(clip, true, 100000f, 1f, .05f, 1.6f);
            return actor;
        }

        private GameObject Place_(GameObject prefab, Vector3 at, float yaw)
        {
            GameObject made = CinematicTake.OnCourse(prefab, at, Quaternion.Euler(0f, yaw, 0f));
            foreach (Collider body in made.GetComponentsInChildren<Collider>()) body.enabled = false;
            foreach (MonoBehaviour behaviour in made.GetComponentsInChildren<MonoBehaviour>()) behaviour.enabled = false;
            stage.Add(made);
            return made;
        }

        private void Hide(Component root)
        {
            if (root == null) return;
            foreach (Renderer part in root.GetComponentsInChildren<Renderer>())
                if (!part.forceRenderingOff)
                {
                    part.forceRenderingOff = true;
                    hidden.Add(part);
                }
        }

        // Pedras e espuma

        private void Build()
        {
            for (int i = 0; i < Rocks.Length - 1; i++)
            {
                Vector3 rock = Rocks[i];
                GameObject made = Put("Rocha_Mar_" + "ABC"[i % 3], new Vector3(rock.x, -.25f, rock.y), i * 77f);
                Vector3 size = made.GetComponentInChildren<Renderer>().bounds.size;
                made.transform.localScale *= rock.z * 2f / Mathf.Max(size.x, size.z);
                stage.Add(made);
                Foam(new Vector3(rock.x, .05f, rock.y), rock.z);
            }
            Foam(new Vector3(Rocks[Rocks.Length - 1].x, .05f, Rocks[Rocks.Length - 1].y), 2.7f);
            for (int i = 0; i < 26; i++)
            {
                Transform streak = Bar(new Vector3(.9f, .02f, .07f));
                streak.position = new Vector3(UnityEngine.Random.Range(350f, 374f), .16f, UnityEngine.Random.Range(-104f, -66f));
                streaks.Add(streak);
            }
        }

        private void Foam(Vector3 at, float radius)
        {
            for (int i = 0; i < 9; i++)
            {
                float angle = i * 40f + radius * 50f;
                Transform bit = Bar(new Vector3(.55f, .02f, .10f));
                bit.SetPositionAndRotation(at + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * (radius + .18f) + Vector3.up * .1f, Quaternion.Euler(0f, angle, 0f));
            }
        }

        private Transform Bar(Vector3 size)
        {
            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(bar.GetComponent<Collider>());
            bar.name = "Espuma";
            Renderer look = bar.GetComponent<Renderer>();
            look.sharedMaterial = MissionBurst.Foam;
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bar.transform.localScale = size;
            stage.Add(bar);
            foam.Add(look);
            return bar.transform;
        }

        /// <summary>A corrente empurra para um lado e depois para o outro, antes de abrir para o mar.</summary>
        internal static Vector3 Current(float z) => new Vector3(1.15f * Mathf.Sin((z + 66f) * .24f), 0f, z < -96f ? -.5f : 0f);

        private void Row(float dt)
        {
            Vector3 wish = ending >= 0f ? Vector3.back * .8f : walker.Wish;
            bool pulling = wish.sqrMagnitude > .04f;
            speed += (wish * Pull - speed * (Pull / Speed)) * dt;
            if (!pulling) speed *= Mathf.Exp(-Water * .3f * dt);
            place += (speed + Current(place.z)) * dt;
            place.x = Mathf.Clamp(place.x, 346f, 376f);
            place.z = Mathf.Min(place.z, -62.5f);

            foreach (Vector3 rock in Rocks) Bump(new Vector3(rock.x, 0f, rock.y), rock.z + Hull);
            place = Astern(place, guidePlace, guideHeading);

            if (speed.sqrMagnitude > .12f) heading = Mathf.MoveTowardsAngle(heading, Mathf.Atan2(speed.x, speed.z) * Mathf.Rad2Deg, 95f * dt);
            if (pulling)
            {
                nilo?.Row(.4f);
                if ((stroke -= dt) <= 0f)
                {
                    stroke = 1.2f;
                    MissionBoard.Sound("Remada", .55f);
                    MissionBurst.Splash(place + Quaternion.Euler(0f, heading, 0f) * new Vector3(1.1f, .1f, 0f), 4);
                    MissionBurst.Splash(place + Quaternion.Euler(0f, heading, 0f) * new Vector3(-1.1f, .1f, 0f), 4);
                }
            }
        }

        /// <summary>Um barco não entra no outro: 5,8 m em fila, 3 m lado a lado.</summary>
        internal static Vector3 Astern(Vector3 place, Vector3 other, float heading)
        {
            Quaternion bow = Quaternion.Euler(0f, heading, 0f);
            Vector3 gap = Quaternion.Inverse(bow) * (place - other);
            float share = new Vector2(gap.x / 3f, gap.z / 5.8f).magnitude;
            return share >= 1f || share < .001f ? place : other + bow * (gap / share);
        }

        private void Bump(Vector3 rock, float reach)
        {
            Vector3 away = place - rock;
            away.y = 0f;
            if (away.magnitude >= reach) return;
            Vector3 side = away.sqrMagnitude > .001f ? away.normalized : Vector3.forward;
            place = rock + side * reach;
            float hit = -Vector3.Dot(speed, side);
            if (hit <= .25f) return;
            speed = speed * .45f + side * (hit * .9f + .5f);
            bumps++;
            MissionBoard.Sound("Barco_Bater", .8f);
            MissionBurst.Splash(place - side * Hull + Vector3.up * .2f, 14);
            if (bumps == 1) Say("Breno", "Foi só um beijo, Nilão. O barco nem percebeu. Eu percebi.");
            else if (bumps == 4) Say("Lara", "Olha a espuma! Ela mostra pra onde a corrente puxa.");
        }

        private void Guide(float dt)
        {
            // Vítor espera quando Nilo fica para trás.
            float lead = place.z - guidePlace.z, pace = lead > 11f ? 0f : lead > 7f ? 1.6f : 3.4f;
            Vector2 last = Point(guideWay);
            guideWay = Mathf.Min(guideWay + pace * dt, Length);
            Vector2 next = Point(guideWay);
            guidePlace = new Vector3(next.x, 0f, next.y);
            if ((next - last).sqrMagnitude > 1e-7f)
            {
                guideHeading = Mathf.MoveTowardsAngle(guideHeading, Mathf.Atan2(next.x - last.x, next.y - last.y) * Mathf.Rad2Deg, 70f * dt);
                vitor?.Row(.4f);
            }
        }

        internal static float Length => Enumerable.Range(1, Course.Length - 1).Sum(i => Vector2.Distance(Course[i - 1], Course[i]));

        internal static Vector2 Point(float way)
        {
            for (int i = 1; i < Course.Length; i++)
            {
                float part = Vector2.Distance(Course[i - 1], Course[i]);
                if (way <= part) return Vector2.Lerp(Course[i - 1], Course[i], way / part);
                way -= part;
            }
            return Course[Course.Length - 1];
        }

        private void Update()
        {
            if (rowing && !Board.Paused)
            {
                float dt = Mathf.Min(Time.deltaTime, .05f);
                walker.ControlEnabled = false;
                Row(dt);
                Guide(dt);
                foreach (Transform streak in streaks)
                {
                    Vector3 flow = Current(streak.position.z);
                    Vector3 at = streak.position + (flow + Vector3.back * .15f) * (1.3f * dt);
                    if (at.x > 375f) at.x = 350f;
                    if (at.x < 349f) at.x = 374f;
                    if (at.z < -106f) at.z = -66f;
                    streak.position = at;
                    streak.localScale = new Vector3(.25f + 1.1f * flow.magnitude, .02f, .07f);
                }
                if (place.z < -72f) Say("Vítor", "A corrente puxa de lado. Rema contra ela. A pedra não te fez nada.");
                if (place.z < -87f) Say("Vítor", "Foi aqui que o André deu de cara com o mesmo píer. … Continua remando.");
                if (place.z < FarLine && ending < 0f)
                {
                    ending = 0f;
                    Dialogue.Note(Finished, false, "Travessia com Vítor", "Além da cabeça de pedra", "Remamos para além da cabeça de pedra, e o píer ficou para trás. Vítor nunca foi escolhido e passou.");
                    Board.Win("Além da cabeça de pedra", "Desta vez, o píer ficou para trás", place + Vector3.up);
                    Say("Lara", "Olha pra trás. O píer. Ele ficou onde tava.");
                }
                if (ending >= 0f && (ending += dt) > 4.5f) Finish();
            }
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + .5f;
            Follow();
        }

        private void LateUpdate()
        {
            if (!rowing) return;
            float wave = .07f * GlobalWindController.WaveScale;
            SeaSwell.Float(boat, place, Quaternion.Euler(0f, heading, 0f), wave, Time.timeSinceLevelLoad);
            SeaSwell.Float(guide, guidePlace + Vector3.down * CinematicActor.Draft, Quaternion.Euler(0f, guideHeading, 0f), wave, Time.timeSinceLevelLoad);
            foreach (Renderer bit in foam) bit.enabled = !Under(boat, bit.transform.position - boat.forward * 1.18f) && !Under(guide, bit.transform.position);
        }

        /// <summary>A espuma flutua acima do fundo do barco: debaixo do casco, ela apareceria dentro dele.</summary>
        private static bool Under(Transform hull, Vector3 at)
        {
            Vector3 inside = hull.InverseTransformPoint(at);
            return Mathf.Abs(inside.x) < 1.2f && Mathf.Abs(inside.z) < 2.8f;
        }

        private void Say(string name, string text)
        {
            if (said.Add(text)) Scenes.Voice.Say(name, text);
        }

        // Do mar ou do cais, a cena final é a mesma.
        private void Finish()
        {
            bool sailed = rowing;
            rowing = false;
            foreach (GameObject thing in stage) if (thing != null) Destroy(thing);
            stage.Clear();
            streaks.Clear();
            foam.Clear();
            foreach (Renderer part in hidden) if (part != null) part.forceRenderingOff = false;
            hidden.Clear();
            if (sailed)
            {
                Board.Session.CameraRig.Target = Player;
                walker.ControlEnabled = true;
            }
            Dialogue.SetLead(Lead, null);
            Action next = epilogue;
            epilogue = null;
            next?.Invoke();
        }

        private void Follow() => Dialogue.SetLead(Lead, rowing ? "Seguir Vítor entre as pedras, até passar a cabeça de pedra."
            : epilogue == null ? null
            : Dialogue.HasEntry("M07_Adiado") ? "O barco amanheceu consertado, e a noite a bordo foi boa. Vítor espera no píer."
            : "O barco amanheceu consertado. Descer ao cais: Vítor espera no píer.");

        internal override CompanionHints.Hint HintFor(string lead) => lead != Lead ? null
            : CompanionHints.Make("M09", CompanionHints.Says("Breno", "O Vítor tá te esperando no píer. Dá pra ir atrás dele. Eu levo o lanche."),
                CompanionHints.Says("Lara", "Se preferir ficar no cais, avisa o Vítor. Remar sozinho ele já sabe."));

        internal override IEnumerable<(string Name, Action Go)> Rehearsals
        {
            get { yield return ("M09: quarto amanhecer", Campaign.RehearseEpilogue); }
        }
    }
}
