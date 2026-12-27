using Freyja.Environment;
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
        private float age, speed, side = 2, distance = RoomZ, guide = RoomZ + 5, bob;
        private bool arrived;
        private CaisSessionController session;
        private HotelActor hero, lara, breno, woman, officer, partner;
        private Transform door, luggage, boat, gun, cape;
        private OutboardMotor engine;
        private Cap cap, secondCap;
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
            var men = Resources.Load<RuntimeAnimatorController>("Hotel248/Elenco");
            var women = Resources.Load<RuntimeAnimatorController>("Hotel248/ElencoF");
            // Velocidades naturais dos clipes no corpo de cada um, medidas pela ponta do pé apoiado.
            HotelActor Actor(Animator from, string role, bool female, float walk, float jog, float sprint)
            {
                var copy = CinematicTake.CloneVisual(from, origin, 0, role, true);
                copy.transform.SetParent(transform, true);
                copy.runtimeAnimatorController = female ? women : men;
                copy.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                copy.Rebind();
                copy.Update(0);
                return new HotelActor(copy, walk, jog, sprint);
            }
            hero = Actor(player, "Nilo", false, 1.77f, 3.6f, 5);
            lara = Actor(friend, "Lara", true, 1.97f, 3.85f, 6);
            breno = Actor(companion, "Breno", false, 2.05f, 4.1f, 6.1f);
            woman = Actor(guideModel, "Mulher do corredor", true, 1.97f, 3.85f, 6);
            // Ajuste ao xale autoral, em metros. O broche deve ficar abaixo do pescoço.
            float neck = Bone(woman, HumanBodyBones.Neck).position.y - woman.transform.position.y;
            if (neck > .1f) woman.transform.localScale *= 1.48f / neck;
            officer = Actor(guard, "Polícia", false, 1.86f, 3.7f, 5.45f);
            partner = Actor(other, "Patrulha", false, 1.86f, 3.7f, 5.45f);
            Transform Prop(string id) => Instantiate(props.transform.Find(id), transform);
            // Medidas de cada cabeça. O parceiro tem um gorro na malha, que precisa caber inteiro no aro.
            cap = new Cap(officer, Prop("Quepe"), .118f, .135f, new Vector3(.003f, .062f, .012f), 8);
            secondCap = new Cap(partner, Prop("Quepe"), .137f, .149f, new Vector3(.002f, .049f, .002f), 13.5f);
            Enlist(officer, cap, .001f, false);
            Enlist(partner, secondCap, -.012f, true);
            gun = Prop("Arma");
            cape = Prop("Xale");
            boat = Instantiate(vessel, transform);
            boat.gameObject.SetActive(true);
            foreach (var passenger in boat.GetComponentsInChildren<BoatPassenger>(true))
                passenger.gameObject.SetActive(false);
            var shell = boat.Find("Casco");
            if (shell && shell.TryGetComponent(out MeshFilter skin)) skin.sharedMesh = hull;
            // O motor já vem na popa: é o mesmo da tempestade e da ilha.
            engine = boat.GetComponentInChildren<OutboardMotor>();
            engine.Broken = engine.Folded = false;
            FloatBoat(Vector3.zero, 0);
            DressSet(set, rain);
            Group(woman, false);
            Police(false);
            Room(0);
            return true;
        }

        private static void Group(HotelActor actor, bool visible) => actor.gameObject.SetActive(visible);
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
            Weather(dt);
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
                if (age < 9.4f) Room(dt);
                else
                {
                    float reveal = age - 9.4f;
                    bob = Mathf.Sin(reveal * 1.9f);
                    Vector3 hover = Upstairs(1.86f + .05f * Noise(3, reveal * .5f), .16f + .06f * bob, 4.68f + .16f * Ease(reveal / 2.2f));
                    if (!woman.gameObject.activeSelf)
                    {
                        Group(woman, true);
                        cape.gameObject.SetActive(true);
                        woman.Place(hover, 172);
                        woman.Play("Rest", 0);
                    }
                    woman.Move(hover, 150, dt, .5f);
                    woman.Focus = Upstairs(3.02f, 1.6f, 3f);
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
                    Board(0);
                }
            }
            else
            {
                if (Crossed(Launch + .19f)) Sound(motor);
                if (Crossed(Launch + .19f)) engine.Running = true;
                if (Crossed(Hit)) engine.Hit();
                if (Crossed(Shot)) Sound(gunshot);
                if (Crossed(Hit)) Sound(impact);
                Board(dt);
                if (age > Hit + 1.36f) return true;
            }
            return false;
        }

        private static float Noise(float seed, float t) => Mathf.PerlinNoise(seed * 7.13f + .37f, t) * 2 - 1;

        // Câmera na mão: respira pouco e sente o tiro e o impacto.
        private void Frame(Vector3 eye, Vector3 look, float fov)
        {
            var rig = session.CameraRig;
            float t = Time.time, hit = Shake(Shot) + .7f * Shake(Hit);
            var sway = Quaternion.Euler(.32f * Noise(1, t * .7f) + hit * 1.7f * Noise(4, t * 19), .36f * Noise(2, t * .6f) + hit * 1.3f * Noise(5, t * 21), .2f * Noise(3, t * .5f));
            rig.ShowConversation(eye + new Vector3(Noise(6, t * .5f), Noise(7, t * .6f), 0) * .014f, Quaternion.LookRotation(look - eye) * sway, fov);
            rig.Tick(1);
        }

        private float Shake(float moment) => beat == Beat.Board && age > moment ? Mathf.Exp((moment - age) * 6.5f) : 0;

        private static float Ease(float t) => Mathf.SmoothStep(0, 1, t);
        // Sobe em 'fade', fica e desce em 'fade'.
        private static float Hold(float t, float from, float to, float fade) => Ease((t - from) / fade) * Ease((to - t) / fade);
        // Um puxão: vai rápido, volta devagar.
        private static float Tug(float t) => t < 0 ? 0 : t < .16f ? Ease(t / .16f) : Mathf.Exp(-(t - .16f) * 4.2f);

        private bool upright, warned;
        private void Room(float dt)
        {
            bool bed = age < 2.65f;
            luggage.gameObject.SetActive(bed);
            float swing = age - 3.24f;
            door.localRotation = Quaternion.AngleAxis(98 * Ease((age - 2.68f) / .56f) +
                (swing > 0 ? 5 * Mathf.Exp(-swing * 5) * Mathf.Sin(swing * 13) : 0), Vector3.up) * closed;
            float pull = Tug(age - 3.78f) + .8f * Tug(age - 4.72f);
            if (dt <= 0)
            {
                // Leito transversal, cabeça junto ao travesseiro. Usar a altura real do avatar.
                var body = hero.transform;
                body.SetPositionAndRotation(origin, Quaternion.Euler(0, 0, 90) * Quaternion.Euler(0, 90, 0));
                body.position += Upstairs(-3.79f, .78f, 0) - Bone(hero, HumanBodyBones.Head).position;
                lara.Place(Upstairs(1.04f, 0, .36f), -90);
                breno.Place(Upstairs(1.34f, 0, .52f), -46);
                breno.Play("Rest", 0);
                lara.Play("Locomotion", 0, .8f);
            }
            // Lara espera a folha da porta passar por ela, avança, segura a manga e puxa duas vezes.
            float rush = Ease((age - 2.98f) / .56f);
            lara.Move(Upstairs(Mathf.Lerp(1.04f, .37f, rush) + .07f * pull, 0, Mathf.Lerp(.36f, .07f, rush)), -90, dt);
            lara.Lean = -5 * pull;
            // “Ela disse…”: olha para o corredor, onde a mulher espera, e volta para Nilo.
            bool warning = age > 5.78f && age < 6.95f || age > 8.55f;
            if (age > 3.1f) lara.Play("Talk", .3f);
            // Breno vigia o corredor atrás dela e se volta quando ouve o aviso. No plano dela ele fica ao lado, não atrás do cabelo.
            Vector3 post = age < 5.78f ? Upstairs(1.34f, 0, .52f) : Upstairs(1.98f, 0, -.34f);
            if (!warned && age >= 5.78f)
            {
                warned = true;
                breno.Place(post, -4);
            }
            breno.Move(post, age < 5.78f ? -46 : -4 - 58 * Ease((age - 6.9f) / .6f), dt, .24f);
            Vector3 corridor = Upstairs(2.6f, 1.4f, 7);
            Vector3 face = Bone(hero, HumanBodyBones.Head).position;
            breno.Focus = age < 6.9f || age > 8.4f ? corridor : Bone(lara, HumanBodyBones.Head).position;
            lara.Focus = warning ? corridor : face;
            if (bed)
            {
                Frame(Upstairs(-4.14f + age * .07f, 1.19f, -1.79f), Upstairs(-2.6f, .878f + .1f * Ease((age - 1.4f) / 1.1f), -.55f), 56);
                return;
            }
            Vector3 stand = Upstairs(-.24f + .06f * pull, 0, .04f);
            if (!upright)
            {
                upright = true;
                hero.Place(stand, 78);
                hero.Play("Rest", 0, .6f);
            }
            hero.Lean = 4 * pull;
            hero.Move(stand, 90, dt);
            hero.Focus = age > 8.7f ? corridor : Bone(lara, HumanBodyBones.Head).position;
            if (age < 5.78f) Frame(Upstairs(-1.36f + .05f * (age - 2.65f), 1.62f, .52f), Upstairs(.39f, 1.37f, .07f), 43);
            else Frame(Upstairs(-.62f + .03f * (age - 5.78f), 1.6f, -.36f), Upstairs(.44f, 1.42f, .16f), 38);
        }

        private float laraZ, brenoZ, laraRate, brenoRate, heading, guideRate, trackZ, trackRate, trackX, trackXRate, still;

        private void Run(float dt)
        {
            FloatBoat(Vector3.zero, dt);
            var input = Vector2.ClampMagnitude(session.OpeningMove, 1);
            float last = distance, x = side;
            float stairs = Ease((distance - Top + 1.2f) / 1.2f) * Ease((Bottom + 1.2f - distance) / 1.2f);
            float pace = Mathf.Lerp(4.6f, 2.95f, stairs);
            speed = Mathf.MoveTowards(speed, input.y * pace, dt * (Mathf.Abs(input.y) > .1f ? 9.5f : 13));
            // Freia antes da parede e da ponta do píer.
            float Brake(float room) => Mathf.Sqrt(18 * Mathf.Max(0, room)) + .04f;
            speed = Mathf.Clamp(speed, -Brake(distance - RoomZ), Brake(27.4f - distance));
            distance = Mathf.Clamp(distance + speed * dt, RoomZ, 27.4f);
            float width = .85f - .47f * Ease((distance - 21) / 3);
            side = Mathf.Clamp(side + input.x * 2.7f * dt, 2 - width, 2 + width);
            Vector3 delta = new Vector3(side - x, 0, distance - last);
            float moved = delta.magnitude;
            if (moved > .003f) heading = Quaternion.LookRotation(delta).eulerAngles.y;
            still = Mathf.Abs(speed) > .3f ? 0 : still + dt;

            // Cada amigo tem fôlego, atraso e raia próprios. Os dois chegam primeiro ao bote.
            float lead = Mathf.Lerp(1.45f, 2.25f, Ease((distance - 21) / 4));
            float laraGoal = Mathf.Min(27.6f, distance + lead + .22f * Noise(11, age * .45f));
            float brenoGoal = Mathf.Min(26.2f, distance + lead + .95f + .3f * Noise(12, age * .38f));
            float laraX = .99f + .1f * Noise(13, age * .6f), brenoX = 3.01f + .1f * Noise(14, age * .5f);
            if (dt <= 0)
            {
                laraZ = laraGoal;
                brenoZ = brenoGoal;
                trackZ = distance;
                trackX = side;
                hero.Lean = lara.Lean = breno.Lean = 0;
                hero.Place(At(side, Floor(distance), distance), 0);
                lara.Place(At(laraX, Floor(laraZ), laraZ), -24);
                breno.Place(At(brenoX, Floor(brenoZ), brenoZ), 14);
                woman.Place(At(2, Floor(guide) + .21f, guide), 172);
                foreach (var actor in new[] { hero, lara, breno }) actor.Play("Locomotion", .12f, actor == lara ? .9f : actor == breno ? 1.7f : 0);
            }
            else
            {
                float ahead = speed * .85f;
                laraZ = Mathf.SmoothDamp(laraZ, Mathf.Min(27.6f, laraGoal + ahead * .2f), ref laraRate, .2f, 6.2f, dt);
                brenoZ = Mathf.SmoothDamp(brenoZ, Mathf.Min(26.2f, brenoGoal + ahead * .3f), ref brenoRate, .3f, 6.2f, dt);
            }
            hero.Move(At(side, Floor(distance), distance), heading, dt, .09f);
            Vector3 face = Bone(hero, HumanBodyBones.Head).position;
            float Facing(float rate, float rest, float dock) => AtBoat && Mathf.Abs(rate) < .6f ? dock : rate < -.35f ? 180 : still > .35f ? rest : 0;
            lara.Move(At(laraX, Floor(laraZ), laraZ), Facing(laraRate, 118, 95), dt, .17f);
            breno.Move(At(brenoX, Floor(brenoZ), brenoZ), Facing(brenoRate, -128, 100), dt, .2f);
            // Correndo, olham de relance para trás. Parados, esperam por Nilo.
            bool glance = Mathf.Repeat(age, 5.3f) > 4.3f;
            Vector3 wake = Bone(woman, HumanBodyBones.Head).position;
            lara.Focus = still > .35f || glance ? face : wake;
            breno.Focus = still > .5f || Mathf.Repeat(age + 2.4f, 6.1f) > 5.2f ? face : AtBoat ? boat.position : wake;
            hero.Focus = AtBoat ? boat.position + Vector3.up * .5f : wake;

            if (dt > 0) guide = Mathf.SmoothDamp(guide, Mathf.Min(28.6f, distance + 5 + speed * .3f), ref guideRate, .42f, 6.4f, dt);
            bob = Mathf.Sin(age * 1.9f);
            // Vai à frente olhando por cima do ombro. Quando eles param, volta-se e chama.
            drift = Mathf.MoveTowards(drift, Mathf.Clamp01((Mathf.Abs(guideRate) - .8f) / 2), dt * 2.2f);
            float xGuide = 2 + .72f * stairs + 1.62f * Ease((distance - 21) / 4) + .1f * Noise(15, age * .4f);
            woman.Lean = 13 * Ease(drift);
            woman.Move(At(xGuide, Floor(guide) + .21f + .08f * bob, guide), Mathf.Lerp(171 - 73 * Ease((distance - 21) / 4), 32, Ease(drift)), dt, .32f);
            woman.Focus = face;
            Follow(dt);
        }

        private float drift;
        private readonly bool[] planted = { true, true };

        // O som sai quando a ponta do pé de Nilo chega ao chão.
        private void Footfall()
        {
            for (int i = 0; i < 2; i++)
            {
                float height = Bone(hero, i == 0 ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes).position.y - hero.transform.position.y;
                if (!planted[i] && height < .075f && hero.Pace > .8f) Sound(foot);
                planted[i] = height < (planted[i] ? .12f : .075f);
            }
        }

        private void Follow(float dt)
        {
            // A câmera corre atrás deles: atrasa no arranque e alcança na parada.
            if (dt > 0)
            {
                trackZ = Mathf.SmoothDamp(trackZ, distance, ref trackRate, .13f, float.PositiveInfinity, dt);
                trackX = Mathf.SmoothDamp(trackX, side, ref trackXRate, .3f, float.PositiveInfinity, dt);
            }
            float outside = Ease((trackZ - 7) / 6);
            float stairs = Ease((trackZ - Top + 3) / 3) * Ease((Bottom + 3 - trackZ) / 3);
            float desk = Ease((trackZ - Bottom + 2) / 3) * Ease((-trackZ - 1) / 3);
            float behind = trackZ - 3.22f - outside;
            float ahead = trackZ + 2.8f;
            // O olho ainda está no patamar quando o alvo já está descendo.
            float eyeY = Floor(behind) + 2.23f + .27f * stairs + 1.4f * outside;
            float focusX = Mathf.Lerp(2, 3.46f, Ease((trackZ - 20) / 6)) - desk * .84f;
            Frame(At(2 + (trackX - 2) * .54f, eyeY, behind),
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
                CinematicSubtitles.Draw("Lara", "Ela disse que vão pegar a gente.", age - 5.81f, 3.4f);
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
