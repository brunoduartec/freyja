using Freyja.Prototype.Cinematics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Freyja.Prototype
{
    // Espaço do continente, em metros. O relógio e o jogador da ilha continuam sob a abertura.
    [DefaultExecutionOrder(450)]
    internal sealed partial class HotelEscape : MonoBehaviour
    {
        private enum Beat { Room, Run, Board }
        private Beat beat;
        private float age, step, speed, side = 2, distance = RoomZ, guide = RoomZ + 5, bob;
        private bool arrived;
        private Gait heroGait, laraGait, brenoGait;
        private CaisSessionController session;
        private Animator hero, lara, breno, woman, officer, partner;
        private Transform door, luggage, boat, engine, gun, cape, cap, secondCap;
        private Quaternion closed;
        private Vector3 origin;
        private readonly Vector3[] takeOff = new Vector3[3];
        private const float Chase = 3.17f, HarbourView = 2.35f;
        private const float Launch = 3.43f + HarbourView, Shot = 5.05f + HarbourView, Hit = Shot + .38f;
        private Vector3 At(float x, float y, float z) => origin + new Vector3(x, y, z);
        // Mesmo referencial do hotel.py. O píer e o bote continuam nas coordenadas do cais.
        private const float RoomZ = -32, UpperFloor = 4, Top = -17, Tread = .32f;
        private const float Bottom = Top + 24 * Tread;
        private Vector3 Upstairs(float x, float y, float z) => At(x, y + UpperFloor, z + RoomZ);
        private static float Floor(float z) => UpperFloor * (1 - Mathf.InverseLerp(Top, Bottom, z));
        private bool AtBoat => distance >= 25.6f;

        internal bool Begin(CaisSessionController owner, IslandInterfacePanels panels, Vector3 place,
            Transform vessel, Mesh hull, ParticleSystem rain)
        {
            session = owner;
            transform.position = origin = place;
            var hotel = Resources.Load<GameObject>("Hotel248/Hotel");
            var props = Resources.Load<GameObject>("Hotel248/Detalhes");
            var player = panels.Player.GetComponentInChildren<Animator>();
            Animator Model(string id) => panels.Dialogue.ResidentModel(id);
            var friend = Model("Lara");
            var companion = Model("Breno");
            var guideModel = Model("RetratoClara");
            var guard = Model("RetratoRaul");
            var other = panels.Dialogue.HarbourMaster;
            if (!hotel || !props || !player || !friend || !companion || !guideModel || !guard || !other)
            {
                Debug.LogError($"Prólogo incompleto. Hotel {hotel}, objetos {props}, elenco {player}, {friend}, {companion}, {guideModel}, {guard}, {other}.");
                return false;
            }
            var set = Instantiate(hotel, transform).transform;
            door = set.Find("Porta");
            closed = door.localRotation;
            luggage = set.Find("Bagagem");
            Animator Actor(Animator from, string role)
            {
                var copy = CinematicTake.CloneVisual(from, origin, 0, role, true);
                copy.transform.SetParent(transform, true);
                copy.runtimeAnimatorController = player.runtimeAnimatorController;
                copy.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                copy.Rebind();
                copy.Update(0);
                return copy;
            }
            hero = Actor(player, "Nilo");
            lara = Actor(friend, "Lara");
            breno = Actor(companion, "Breno");
            woman = Actor(guideModel, "Mulher do corredor");
            // Ajuste ao xale autoral, em metros. O broche deve ficar abaixo do pescoço.
            float neck = Bone(woman, HumanBodyBones.Neck).position.y - woman.transform.position.y;
            if (neck > .1f) woman.transform.localScale *= 1.48f / neck;
            officer = Actor(guard, "Polícia");
            partner = Actor(other, "Patrulha");
            Transform Prop(string id) => Instantiate(props.transform.Find(id), transform);
            cap = Prop("Quepe");
            secondCap = Prop("Quepe");
            gun = Prop("Arma");
            cape = Prop("Xale");
            boat = Instantiate(vessel, transform);
            boat.gameObject.SetActive(true);
            foreach (var passenger in boat.GetComponentsInChildren<BoatPassenger>(true))
                passenger.gameObject.SetActive(false);
            var shell = boat.Find("Casco");
            if (shell && shell.TryGetComponent(out MeshFilter skin)) skin.sharedMesh = hull;
            engine = Prop("Motor");
            engine.SetParent(boat, false);
            engine.localPosition = new Vector3(0, .68f, -1.42f);
            FloatBoat(Vector3.zero);
            DressSet(set, rain);
            Group(woman, false);
            Police(false);
            Room();
            return true;
        }

        private static void Group(Animator actor, bool visible) => actor.gameObject.SetActive(visible);
        private void Police(bool visible)
        {
            Group(officer, visible);
            Group(partner, visible);
            cap.gameObject.SetActive(visible);
            secondCap.gameObject.SetActive(visible);
            gun.gameObject.SetActive(visible);
        }

        // Só o dono da abertura lê o pulo. Durante a corrida, A é exclusivamente embarcar.
        internal bool Advance()
        {
            float dt = Time.deltaTime;
            float previous = age;
            age += dt;
            bool skip = beat == Beat.Run ? IslandInput.Pause : OpeningSequence.SkipPressed();
            if (!IslandInput.Used && age > .45f && skip)
            {
                IslandInput.Use();
                return true;
            }
            bool Crossed(float t) => previous < t && age >= t;
            if (beat == Beat.Room)
            {
                if (Crossed(.35f) || Crossed(.62f) || Crossed(1.29f)) Sound(knock);
                if (age < 9.4f) Room();
                else
                {
                    Group(woman, true);
                    cape.gameObject.SetActive(true);
                    float reveal = age - 9.4f;
                    bob = Mathf.Sin(reveal * 2.7f);
                    Stand(woman, Upstairs(1.86f, .16f + .055f * bob, 4.68f), 150);
                    Frame(Upstairs(3.02f, 1.71f, 3.12f - reveal * .15f), Upstairs(1.93f, 1.61f, 4.68f), 38);
                }
                if (age >= 11.75f)
                {
                    beat = Beat.Run;
                    age = 0;
                    Run(0);
                }
            }
            else if (beat == Beat.Run)
            {
                Run(dt);
                if (AtBoat && !IslandInput.Used && (Keyboard.current?.eKey.wasPressedThisFrame == true || IslandInput.Confirm))
                {
                    IslandInput.Use();
                    takeOff[0] = hero.transform.position;
                    takeOff[1] = lara.transform.position;
                    takeOff[2] = breno.transform.position;
                    beat = Beat.Board;
                    age = 0;
                    speed = 0;
                    Board();
                }
            }
            else
            {
                if (Crossed(Launch + .19f)) Sound(motor);
                if (Crossed(Shot)) Sound(gunshot);
                if (Crossed(Hit)) Sound(impact);
                Board();
                if (age > Hit + 1.36f) return true;
            }
            return false;
        }

        private static void Stand(Animator actor, Vector3 p, float yaw) =>
            actor.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));

        private void Frame(Vector3 eye, Vector3 look, float fov)
        {
            var rig = session.CameraRig;
            rig.ShowConversation(eye, Quaternion.LookRotation(look - eye), fov);
            rig.Tick(1);
        }

        private static float Ease(float t) => Mathf.SmoothStep(0, 1, t);
        private void Room()
        {
            bool bed = age < 2.65f;
            luggage.gameObject.SetActive(bed);
            door.localRotation = Quaternion.AngleAxis(98 * Ease((age - 2.68f) / .55f), Vector3.up) * closed;
            Stand(lara, Upstairs(.36f, 0, .07f), -90);
            Stand(breno, Upstairs(1.18f, 0, .82f), -86 + 51 * Ease((age - 6) / .5f));
            if (bed)
            {
                // Leito transversal, cabeça junto ao travesseiro. Usar a altura real do avatar.
                var body = hero.transform;
                body.SetPositionAndRotation(origin, Quaternion.Euler(0, 0, 90) * Quaternion.Euler(0, 90, 0));
                body.position += Upstairs(-3.79f, .78f, 0) - Bone(hero, HumanBodyBones.Head).position;
                Frame(Upstairs(-4.14f + age * .07f, 1.19f, -1.79f), Upstairs(-2.6f, .878f, -.55f), 56);
            }
            else
            {
                Stand(hero, Upstairs(-.24f, 0, .04f), 90);
                if (age < 5.78f) Frame(Upstairs(-1.36f, 1.62f, .52f), Upstairs(.39f, 1.37f, .07f), 43);
                else Frame(Upstairs(.31f, 1.69f, 1.96f), Upstairs(1.18f, 1.49f, .82f), 42);
            }
        }

        private enum Gait { Idle, Run, Stairs }
        private static readonly int StairClip = Animator.StringToHash("Base Layer.StairAscent");

        private static void Travel(Animator actor, ref Gait gait, bool walking, float z, float offset)
        {
            // A pose acompanha a distância, inclusive ao parar ou voltar no meio da escada.
            if (z >= Top && z < Bottom)
            {
                // Correndo, cada passada cobre dois degraus. Um ciclo alterna os dois pés.
                float phase = (z - Top) / (4 * Tread);
                actor.speed = 0;
                bool descending = actor.transform.forward.z >= 0;
                actor.Play(StairClip, 0, Mathf.Repeat(descending ? -phase : phase, 1));
                gait = Gait.Stairs;
                return;
            }
            var next = walking ? Gait.Run : Gait.Idle;
            if (gait == next) return;
            actor.speed = 1;
            gait = next;
            actor.CrossFadeInFixedTime(walking ? "Base Layer.Run" : "Base Layer.Idle", .13f, 0, offset);
        }

        private void Run(float dt)
        {
            FloatBoat(Vector3.zero);
            var input = Vector2.ClampMagnitude(session.OpeningMove, 1);
            float last = distance, x = side;
            float stairs = Ease((distance - Top + 1.2f) / 1.2f) * Ease((Bottom + 1.2f - distance) / 1.2f);
            float pace = Mathf.Lerp(4.55f, 2.45f, stairs);
            speed = Mathf.MoveTowards(speed, input.y * pace, dt * 21);
            distance = Mathf.Clamp(distance + speed * dt, RoomZ, 27.4f);
            float width = .85f - .47f * Ease((distance - 21) / 3);
            side = Mathf.Clamp(side + input.x * 2.7f * dt, 2 - width, 2 + width);
            Vector3 delta = new Vector3(side - x, 0, distance - last);
            bool moving = delta.sqrMagnitude > .000001f;
            if (moving)
            {
                hero.transform.rotation = Quaternion.RotateTowards(hero.transform.rotation, Quaternion.LookRotation(delta), dt * 620);
                step += delta.magnitude;
                if (step > Mathf.Lerp(1.38f, 2 * Tread, stairs)) { step = 0; Sound(foot); }
            }
            else if (age == 0) hero.transform.rotation = Quaternion.identity;
            hero.transform.position = At(side, Floor(distance), distance);
            Travel(hero, ref heroGait, moving, distance, 0);
            // Corredores laterais livres de colunas e lampiões. Os amigos chegam primeiro ao bote.
            float lead = Mathf.Lerp(1.35f, 2.25f, Ease((distance - 21) / 4));
            float yaw = speed < -.2f ? 180 : 0;
            float lz = Mathf.Min(27.6f, distance + lead);
            float bz = Mathf.Min(26.2f, distance + lead + .83f);
            bool laraMoves = age > 0 && Mathf.Abs(lara.transform.localPosition.z - lz) > .0001f;
            bool brenoMoves = age > 0 && Mathf.Abs(breno.transform.localPosition.z - bz) > .0001f;
            Stand(lara, At(.99f, Floor(lz), lz), AtBoat ? 95 : yaw);
            Stand(breno, At(3.01f, Floor(bz), bz), AtBoat ? 100 : yaw);
            Travel(lara, ref laraGait, laraMoves, lz, .18f);
            Travel(breno, ref brenoGait, brenoMoves, bz, .33f);
            guide = Mathf.MoveTowards(guide, Mathf.Min(28.6f, distance + 5), 5.8f * dt);
            bob = Mathf.Sin(age * 2.7f);
            float xGuide = 2 + .72f * stairs + 1.62f * Ease((distance - 21) / 4);
            Stand(woman, At(xGuide, Floor(guide) + .21f + .08f * bob, guide), 161 - 73 * Ease((distance - 21) / 4));
            Follow();
        }

        private void Follow()
        {
            float outside = Ease((distance - 7) / 6);
            float stairs = Ease((distance - Top + 3) / 3) * Ease((Bottom + 3 - distance) / 3);
            float desk = Ease((distance - Bottom + 2) / 3) * Ease((-distance - 1) / 3);
            float behind = distance - 3.22f - outside;
            float ahead = distance + 2.8f;
            // O olho ainda está no patamar quando o alvo já está descendo.
            float eyeY = Floor(behind) + 2.23f + .27f * stairs + 1.4f * outside;
            float focusX = Mathf.Lerp(2, 3.46f, Ease((distance - 20) / 6)) - desk * .84f;
            Frame(At(2 + (side - 2) * .54f, eyeY, behind),
                At(focusX, Floor(ahead) + 1.03f, ahead), 53 + stairs * 6 + desk * 5);
        }

        internal void Draw()
        {
            IslandUiArt.BottomShade(new Rect(0, Screen.height * .64f, Screen.width, Screen.height * .36f));
            if (beat == Beat.Room)
            {
                CinematicSubtitles.Draw("", "Toc, toc…", age - .26f, 1.94f);
                CinematicSubtitles.Draw("", "Por aqui. Depressa!", age - 9.42f, 2.21f);
                CinematicSubtitles.Draw("Lara", "Corre! A gente viu um fantasma.", age - 2.99f, 2.81f);
                CinematicSubtitles.Draw("Breno", "Ela disse que vão pegar a gente se a gente ficar aqui.", age - 5.81f, 3.57f);
            }
            if (beat == Beat.Run)
            {
                string action = AtBoat ? $"[{IslandInput.Name(IslandInput.Button.Act)}]  Embarcar" :
                    (IslandInput.GamepadActive ? "Analógico esquerdo" : "W A S D") + "   ·   Siga a mulher até o barco";
                CinematicSubtitles.Draw("", action, 1, 3);
            }
            else CinematicSubtitles.DrawSkipHint(age);
            if (beat == Beat.Board)
            {
                CinematicSubtitles.Draw("Polícia", "Parem o barco!", age - Launch - .15f, 1.61f);
                CinematicSubtitles.Draw("Breno", "Acertaram o motor!", age - Hit, 1.29f);
                float flash = Ease((age - Hit - 1.14f) / .2f);
                if (flash > 0) IslandUiArt.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(1, .93f, .75f, flash));
            }
        }
    }
}
