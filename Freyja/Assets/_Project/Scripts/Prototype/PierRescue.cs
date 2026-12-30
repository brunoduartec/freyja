using System.Collections.Generic;
using Freyja.Audio;
using Freyja.Environment;
using Freyja.Prototype.Cinematics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Freyja.Prototype
{
    // O palco da 222 continua montado. Os atores e a corda só existem neste plano.
    [DefaultExecutionOrder(250)]
    internal sealed class PierRescue : MonoBehaviour
    {
        private const float Catch = 3.35f, Counts = 1.6f, Return = 1.95f, End = 14.7f;
        private readonly RescueWave wave = new RescueWave();
        private CaisCameraRig rig;
        private MooredBoat berth;
        private Transform boat;
        private Vector3 edge;
        private CinematicActor nilo, lara, breno, artur;
        private Animator n, l, b;
        private GameObject book;
        private Renderer barrier;
        private LineRenderer rope;
        private float elapsed, drift, pull, home, sag, lift = -.06f;
        private bool help, blocked, closed, began, casting;
        private GUIStyle cue;
        internal bool Finished { get; private set; }

        // O som da chuva recua para abrir espaço ao passo de Breno.
        internal float RainSound => 1 - .88f * Mathf.SmoothStep(0, 1, home / Return)
            * (1 - Mathf.SmoothStep(0, 1, (home - 3.4f) / 1.3f));

        internal bool Begin(CaisCameraRig cameraRig, Dictionary<string, Animator> cast, MooredBoat mooring,
            Transform hull, float floor, bool skip)
        {
            if (!cast.ContainsKey("Nilo") || !cast.ContainsKey("Breno") ||
                !cast.ContainsKey("Lara") || !cast.ContainsKey("Artur")) return false;
            rig = cameraRig;
            berth = mooring;
            boat = hull;
            edge = new Vector3(berth.Berth.x + 1.6f, floor, berth.Berth.z + .2f);
            CinematicActor At(string role, float x, float z, float yaw) =>
                CinematicTake.Clone(cast[role], Point(x, 0, z), yaw, role, true);
            nilo = At("Nilo", .48f, -.29f, -85);
            lara = At("Lara", 1.23f, -.28f, -80);
            breno = At("Breno", .24f, .39f, -90);
            artur = At("Artur", .66f, 1.22f, -135);
            n = nilo.GetComponent<Animator>();
            l = lara.GetComponent<Animator>();
            b = breno.GetComponent<Animator>();
            breno.Board();
            nilo.Look(breno.transform, default);
            lara.Look(nilo.transform, default);
            artur.Look(breno.transform, default);
            breno.Look(nilo.transform, default);
            var page = Resources.Load<CinematicScript>("Cinematics/M02_FolhaRasgada");
            foreach (var prop in page.Props)
            {
                if (prop.Role != "Artur" || prop.Hand != CinematicScript.Hand.Left) continue;
                book = Instantiate(prop.Prefab);
                book.SetActive(false);
                artur.HoldOneHanded(book.transform, prop.Position, Quaternion.Euler(prop.Pitch, prop.Yaw, 0), false);
                break;
            }
            // A amarra abre um único vão entre os dois postes do bote.
            foreach (var c in Physics.OverlapSphere(edge + Vector3.up * .5f, .23f))
                if (c.name.StartsWith("pier_corda_de_guarda") && c.GetComponentInChildren<Renderer>() is Renderer fence && !fence.forceRenderingOff)
                {
                    barrier = fence;
                    barrier.forceRenderingOff = true;
                    break;
                }
            rope = new GameObject("Amarra do bote").AddComponent<LineRenderer>();
            rope.sharedMaterial = new Material(Resources.Load<Shader>("PierCord"));
            rope.textureMode = LineTextureMode.Tile;
            rope.widthMultiplier = .043f;
            rope.positionCount = 25;
            rope.numCornerVertices = 2;
            rope.enabled = false;
            if (skip) SkipIntro();
            blocked = PullHeld();
            Frame();
            return true;
        }

        private Vector3 Point(float x, float y, float z) => edge + new Vector3(x, y, z);
        private static bool PullHeld() => Keyboard.current?.eKey.isPressed == true ||
            Gamepad.current?.buttonSouth.isPressed == true;

        private void SkipIntro()
        {
            elapsed = Catch;
            drift = 1;
            blocked = true;
        }

        private void Update()
        {
            if (closed || Finished) return;
            float dt = Time.deltaTime;
            elapsed += dt;
            bool skip = OpeningSequence.SkipPressed() && !IslandInput.Used;
            if (elapsed < Catch)
            {
                if (skip && elapsed > .35f) { IslandInput.Use(); SkipIntro(); }
                else
                {
                    if (!casting && elapsed >= 1.08f)
                    {
                        casting = true;
                        FreyjaAudio.Play("Barco_Bater", AudioBus.Effects, .62f);
                    }
                    drift = Mathf.SmoothStep(0, 1, (elapsed - 1.1f) / 2.25f);
                    return;
                }
            }
            if (!began)
            {
                began = true;
                if (book != null) book.SetActive(true);
                FreyjaAudio.Play("Livro_Abrir", AudioBus.Effects, .4f);
                artur.Write(2.4f);
                artur.Bow();
            }
            if (!wave.Done)
            {
                if (IslandInput.Hint) { help = !help; IslandInput.Use(); }
                if (!PullHeld()) blocked = false;
                bool held = !blocked && PullHeld();
                float phase = wave.Phase;
                wave.Advance(dt, held);
                if (phase < RescueWave.Warning && wave.Phase >= RescueWave.Warning)
                    FreyjaAudio.Play("Madeira_Ranger", AudioBus.Effects, .65f);
                if (phase < RescueWave.Surge && wave.Phase >= RescueWave.Surge && wave.Slipped)
                    FreyjaAudio.Play("Barco_Bater", AudioBus.Effects, .38f);
                float strain = wave.Signal switch
                {
                    RescueWave.Cue.Slip => 0f,
                    RescueWave.Cue.Secured => 1f,
                    RescueWave.Cue.Wait => .55f,
                    _ => wave.Effort * .82f
                };
                pull = Mathf.MoveTowards(pull, strain, dt * 4f);
                drift = Mathf.Lerp(drift, wave.Distance, 1 - Mathf.Exp(-dt * 3.6f));
                if (wave.Done)
                {
                    artur.Look(breno.transform, default);
                    // Ao lado do caderno: por cima dele, a palma parecia bater na capa.
                    artur.Offer(Point(-.06f, 1.16f, 1.09f), Counts, barAfter: .78f);
                    FreyjaAudio.Play("Barco_Bater", AudioBus.Effects, .4f);
                }
                return;
            }
            home += dt;
            // Sem ajudar ninguém, a mão volta à página e anota Breno enquanto Artur o encara.
            if (home >= Counts && home - dt < Counts) artur.Write(2.4f);
            drift = Mathf.MoveTowards(drift, 0, dt * .92f);
            if (home >= Return && home - dt < Return)
            {
                FreyjaAudio.Play("Passo_Madeira_2", AudioBus.Effects, .8f);
                breno.Disembark();
                breno.Turn(23, .54f);
                breno.Look(artur.transform, default);
                lara.Look(artur.transform, default);
                nilo.Look(artur.transform, default);
            }
            if (home > Return + 1 && skip) { IslandInput.Use(); Finished = true; }
            if (home > End) Finished = true;
        }

        private void LateUpdate()
        {
            if (!closed) Frame();
        }

        private void Frame()
        {
            float tug = Mathf.Sin(wave.Phase * (2 * Mathf.PI / RescueWave.Period));
            var position = berth.Berth + new Vector3(-drift * 3.6f, .15f * drift * tug, .25f * drift);
            SeaSwell.Float(boat, position, Quaternion.LookRotation(berth.Heading * Vector3.right),
                berth.Amplitude, Time.timeSinceLevelLoad);
            Vector3 bench = boat.TransformPoint(.48f, .604f, .22f);
            Vector3 landing = Point(.29f, 0, .36f);
            float jump = Mathf.Clamp01((elapsed - .32f) / .83f);
            float climb = Mathf.Clamp01((home - .53f) / (Return - .53f));
            breno.transform.position = Vector3.Lerp(landing, bench, jump) + Vector3.up * (1.95f * jump * (1 - jump));
            if (climb > 0)
                breno.transform.position = Vector3.Lerp(bench, landing, climb) + Vector3.up * (1.6f * climb * (1 - climb));
            if (home < Return)
                breno.transform.rotation = Quaternion.Euler(0, Mathf.Lerp(-90, 93, Mathf.SmoothStep(0, 1, (elapsed - 1) / .73f)), 0);
            if (jump > 0 && jump < 1) LeapPose(jump);
            else if (climb > 0 && climb < 1) ClimbPose(climb);
            rope.enabled = elapsed >= 1.55f && home < .78f;
            if (rope.enabled) PoseRope();
            CameraShot();
        }

        private void LeapPose(float progress)
        {
            float lift = Mathf.Sin(progress * Mathf.PI);
            for (int side = -1; side <= 1; side += 2)
            {
                var arm = b.GetBoneTransform(side < 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                arm.rotation = Quaternion.AngleAxis(-side * lift * 54, breno.transform.forward) * arm.rotation;
                var leg = b.GetBoneTransform(side < 0 ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                leg.rotation = Quaternion.AngleAxis(lift * (side < 0 ? 62 : 37), breno.transform.right) * leg.rotation;
            }
        }

        private void ClimbPose(float t)
        {
            // A mão direita se apoia na borda e o pé esquerdo sobe primeiro.
            float load = Mathf.Sin(t * Mathf.PI);
            var spine = b.GetBoneTransform(HumanBodyBones.Spine);
            spine.rotation = Quaternion.AngleAxis(25 * load, breno.transform.right) * spine.rotation;
            var hand = b.GetBoneTransform(HumanBodyBones.RightHand);
            var foot = b.GetBoneTransform(HumanBodyBones.LeftFoot);
            Quaternion flat = foot.rotation;
            Vector3 brace = Point(.04f, .08f, .12f);
            HandPose.Reach(hand.parent.parent, hand.parent, hand, Vector3.Lerp(hand.position, brace,
                Mathf.Clamp01(load * 1.65f)), breno.transform.right - Vector3.up);
            Vector3 step = Point(.14f, .12f, .51f);
            HandPose.Reach(foot.parent.parent, foot.parent, foot, Vector3.Lerp(foot.position, step,
                Mathf.Clamp01(load * 1.4f)), breno.transform.forward);
            foot.rotation = flat;
        }

        private void PoseRope()
        {
            float cast = Mathf.Clamp01((elapsed - 1.55f) / 1.08f);
            float taut = wave.Signal switch
            {
                RescueWave.Cue.Slip => 1f,
                RescueWave.Cue.Wait => .28f,
                RescueWave.Cue.Pull => 1f - wave.Effort,
                _ => 0f
            };
            sag = Mathf.MoveTowards(sag, taut, Time.deltaTime * 2);
            Vector3 start = Grip(b, .2f, .12f, 1);
            Vector3 finish = Grip(n, pull, -.03f, -1);
            // As mãos de Lara caem quando a corda escapa e sobem ao firmar, sem saltar de um quadro para o outro.
            lift = Mathf.MoveTowards(lift, wave.Slipped ? -.18f : wave.Signal == RescueWave.Cue.Secured ? .025f : -.06f, Time.deltaTime * .5f);
            Vector3 tail = Grip(l, pull, lift, -1);
            for (int i = 0; i <= 20; i++)
            {
                float t = i / 20f * cast;
                float curve = 4 * t * (1 - t);
                Vector3 point = Vector3.Lerp(start, finish, t);
                point.y += curve * (-.035f - sag * (.16f + drift * .41f)) + (1 - cast) * 2 * t;
                rope.SetPosition(i, point);
            }
            for (int i = 21; i <= 24; i++)
                rope.SetPosition(i, Vector3.Lerp(rope.GetPosition(20), tail + Vector3.right * .16f,
                    Mathf.Clamp01((cast - .8f) * 5) * (i - 20) / 4));
        }

        // As mãos avançam juntas pela corda. Os pés permanecem apoiados durante o repuxo.
        private static Vector3 Grip(Animator a, float strain, float lift, float sign)
        {
            Transform spine = a.GetBoneTransform(HumanBodyBones.Spine);
            spine.rotation = Quaternion.AngleAxis(sign * Mathf.Lerp(-17, 12, strain), Vector3.forward) * spine.rotation;
            Vector3 center = a.GetBoneTransform(HumanBodyBones.Chest).position +
                new Vector3(sign * Mathf.Lerp(.38f, .29f, strain), lift - .14f, 0);
            for (int i = 0; i < 2; i++)
            {
                bool left = i == 0;
                var hand = a.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                Transform arm = a.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                float side = left ? -1 : 1;
                var fingers = a.transform.right * -side;
                Vector3 goal = center + Vector3.right * (sign * side * .096f) - fingers * HandPose.Palm(a, left);
                HandPose.Reach(arm, hand.parent, hand, goal, fingers * -1.2f - Vector3.up);
                HandPose.Turn(a, left, fingers, Vector3.up);
                HandPose.Curl(a, left, 49, 55);
            }
            return center;
        }

        private void CameraShot()
        {
            Vector3 eye, focus;
            float fov;
            if (home < .55f)
            {
                eye = Point(-2.8f, 2.65f, -6.6f);
                focus = Point(-1.42f, .26f, 0);
                fov = 37;
            }
            else if (home < 1.54f)
            {
                // Vê-se a mão de Artur avançar antes do corte para o pé.
                eye = Point(-.94f, 1.31f, .26f);
                focus = Point(.43f, 1.25f, 1.03f);
                fov = 38;
            }
            else if (home < 4.3f)
            {
                eye = Point(-2.3f, .70f, -1.05f);
                focus = Vector3.Lerp(Point(-.2f, .13f, .34f), artur.Head.position - Vector3.up * .38f, Mathf.SmoothStep(0, 1, (home - 1.95f) / .96f));
                fov = 39;
            }
            else if (home < 10.25f)
            {
                eye = Point(-2.8f, 1.85f, .11f);
                focus = Point(.49f, 1.31f, .36f);
                fov = 38;
            }
            else
            {
                eye = Point(-.78f, 1.55f, .04f);
                focus = artur.Head.position - Vector3.up * .115f;
                fov = Mathf.Lerp(33, 27, (home - 10.25f) / 4.3f);
            }
            rig.ShowConversation(eye, Quaternion.LookRotation(focus - eye), fov);
            rig.Tick(1);
        }

        internal void Draw(DialogueMemory memory)
        {
            void Say(string who, string text, float start, float duration) =>
                CinematicSubtitles.Draw(who, text, home - start, duration, .035f);
            if (elapsed < Catch)
            {
                CinematicSubtitles.Draw("Breno", "Nilo, segura!", elapsed - 1.03f, 2.3f);
                return;
            }
            if (!wave.Done || home < .78f)
            {
                DrawCue();
                CinematicSubtitles.Draw("Artur", "Trinta e dois…", elapsed - Catch, 2.55f, .14f);
                return;
            }
            Say("Artur", "Trinta e três.", Return, 2.25f);
            Say("Breno", "Podia ter dado uma mão. Ou um dedo.", 4.3f, 2.25f);
            Say("Artur", "Artur. Esse bote flutua?", 6.6f, 1.95f);
            if (home >= 6.95f && home < 8.55f) memory.Introduce("Artur Marçal");
            Say("Lara", "Com esse rombo? Adivinha.", 8.6f, 1.9f);
            Say("Artur", "Então hoje, quando o sol baixar, alguém aqui vai morrer.", 10.6f, 3.95f);
            if (home > Return + 1) CinematicSubtitles.DrawSkipHint(home - Return);
        }

        private void DrawCue()
        {
            float height = Mathf.Clamp(Screen.height * .047f, 19, 46);
            cue ??= new GUIStyle { font = IslandUiArt.Serif, alignment = TextAnchor.MiddleLeft };
            var (action, call) = wave.Signal switch
            {
                RescueWave.Cue.Slip => ("A corda escapou!", "Escapou! Na próxima, solta antes da onda!"),
                RescueWave.Cue.Secured => ("Puxada firme!  1 de 2", "Uma foi, gênio! Falta só mais uma!"),
                RescueWave.Cue.Wait => ("Espere a onda passar", "Espera, Nilo. Deixa a onda passar."),
                RescueWave.Cue.Release => ("Solte agora", "Solta! Eu seguro!"),
                _ => ("Segure para puxar", "Agora, Nilo! Puxa!")
            };
            if (wave.Done) action = "Puxada firme!  2 de 2";
            else if (blocked) (action, call) = ("Solte antes de puxar", "Solta primeiro, Nilo!");
            void Line(string text, IslandInput.Button key, float y, float size, bool command = true)
            {
                cue.fontSize = Mathf.RoundToInt(size * .89f);
                cue.normal.textColor = IslandUiArt.Tone(IslandUiArt.Ivory);
                float keyWidth = command ? KeyGlyph.Width(key, size) + .4f * size : 0f;
                float width = keyWidth + cue.CalcSize(new GUIContent(text)).x;
                float x = (Screen.width - width) / 2;
                if (command) KeyGlyph.Draw(new Vector2(x, y), size, key);
                GUI.Label(new Rect(x + keyWidth, y - .1f * size, width, size * 1.2f), text, cue);
            }
            Line(action, IslandInput.Button.Act, Screen.height - 2.52f * height, height,
                blocked || wave.Signal is RescueWave.Cue.Pull or RescueWave.Cue.Release);
            if (wave.Done) return;
            if (!help) Line("Pedir ajuda a Lara", IslandInput.Button.Hint, Screen.height - 1.23f * height, height * .68f);
            else if (elapsed - Catch > 2.55f)
            {
                CinematicSubtitles.Draw("Lara", call, 1, 2, .14f);
            }
        }

        internal void Close()
        {
            closed = true;
            if (barrier != null) barrier.forceRenderingOff = false;
            foreach (var actor in new[] { nilo, lara, breno, artur })
                if (actor != null) Destroy(actor.gameObject);
            if (rope != null) { Destroy(rope.sharedMaterial); Destroy(rope.gameObject); }
            if (book != null) Destroy(book);
        }
    }
}
