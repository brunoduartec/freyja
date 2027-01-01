using System.Collections;
using Freyja.Prototype.Cinematics;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Freyja.Prototype
{
    public sealed partial class OpeningSequence
    {
        private static readonly CinematicScript.Line[] ArrivalLines =
        {
            new() { Speaker = "Breno", Text = "Isso foi gente?", Start = 6.6f, Seconds = 1.75f },
            new() { Speaker = "Lara", Text = "Foi.", Start = 8.42f, Seconds = 1.26f },
            new() { Speaker = "Breno", Text = "Vamos embora.", Start = 9.94f, Seconds = 1.64f },
            new() { Speaker = "Nilo", Text = "Com que motor?", Start = 11.68f, Seconds = 1.83f },
            new() { Card = true, Text = "Um marinheiro morreu.", Start = 19.8f, Seconds = 2.3f }
        };

        private const float Shelter = 13.55f, Morning = 22.1f;
        private float arrivalTime = -1;
        private GameObject arrivalSet;
        private LineRenderer mooring;
        private Material mooringYarn, ink, uniform;
        private HotelActor assailant, sailor;
        private Vector3 attack, across;
        private PlayableGraph fallGraph;
        private AnimationMixerPlayable fallMixer;
        private BoatPassenger arrivalNilo, arrivalLara, arrivalBreno;

        private static float Progress(float value, float from, float to) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));

        private IEnumerator WitnessArrival()
        {
            arrivalSet = new GameObject("Noite no cais");
            arrivalNilo = Passenger("Nilo");
            arrivalLara = Passenger("Lara");
            arrivalBreno = Passenger("Breno");
            mooring = PoliceDock.Cord(arrivalSet, out mooringYarn);
            StageAttack();
            bool heard = false;
            for (arrivalTime = 0; arrivalTime < Morning + landingSeconds; arrivalTime += Time.deltaTime)
            {
                float t = arrivalTime;
                Sail(1f);
                TieUp(t);
                if (!heard && t >= 1.97f)
                {
                    heard = true;
                    var clip = Resources.Load<AudioClip>("Hotel248/Grito");
                    if (clip != null)
                    {
                        var scream = arrivalSet.AddComponent<AudioSource>();
                        scream.PlayOneShot(clip, .7f * Freyja.Audio.FreyjaAudio.EffectsVolume);
                    }
                }
                if (t < Shelter)
                {
                    WatchFromDeck(t);
                    MoveAttack(t);
                }
                else if (t < Morning) TakeShelter(t);
                else
                {
                    clock.PreviewHour = Mathf.Max(6.4f, arrivalHour);
                    Land(t - Morning);
                }
                yield return null;
            }
            ClearArrival();
        }

        private void ShotAt(Vector3 eye, Vector3 target, float fov)
        {
            session.CameraRig.ShowConversation(eye, Quaternion.LookRotation(target - eye), fov);
            session.CameraRig.Tick(1);
        }

        private Vector3 Deck(float x, float y, float z) => boat.TransformPoint(x, y, z);
        private Vector3 Bollard => new Vector3(mooredBoat.Berth.x + 1.6f, landings[0].position.y + .24f, mooredBoat.Berth.z + .2f);

        private void TieUp(float t)
        {
            float tie = Progress(t, .3f, 1.46f);
            Vector3 loop = Vector3.Lerp(Deck(-.18f, 1.08f, .45f), Bollard, tie);
            loop += Vector3.up * (.49f * Mathf.Sin(tie * Mathf.PI));
            PoliceDock.Hang(mooring, Deck(.96f, .84f, .32f), loop);
        }

        private void WatchFromDeck(float t)
        {
            float startle = Progress(t, 1.97f, 2.38f);
            foreach (BoatPassenger friend in passengers)
            {
                friend.Gaze = t < 1.97f ? Bollard : attack + Vector3.up * 1.1f;
                friend.Attention = .8f + startle * .2f;
                friend.Brace = .32f * startle;
            }
            arrivalNilo.Sway = new Vector2(10, -22) * (1 - Progress(t, .76f, 1.65f));
            if (t < 1.97f)
                ShotAt(Deck(-2.54f, 2.56f, -2.98f), Bollard + Vector3.left * .98f, 44);
            else if (t < 6.58f)
            {
                // Parado atrás dos três, sem aproximar a câmera dos rostos na vila.
                float hold = Progress(t, 2.45f, 5.2f);
                ShotAt(Deck(-.62f, 2.53f, -2.75f), attack + Vector3.up * .39f, Mathf.Lerp(37, 22, hold));
            }
            else
            {
                Vector3 lamp = Deck(.65f, 1.15f, .68f);
                if (t >= 8.2f && t < 9.95f)
                {
                    arrivalLara.Gaze = lamp;
                    ShotAt(Deck(.38f, 1.79f, -.89f), lamp - boat.right * .27f, 53);
                }
                else
                {
                    arrivalBreno.Gaze = arrivalNilo.transform.position + Vector3.up * 1.21f;
                    if (t > 11.45f) arrivalNilo.Gaze = Deck(0, 1, -2);
                    ShotAt(Deck(-2.82f, 1.82f, .61f), Deck(0, 1.13f, -.25f), 43);
                }
                cabin.Light(t < 9.27f);
                if (lantern != null) lantern.enabled = t < 9.27f;
            }
        }

        private void TakeShelter(float time)
        {
            float t = time - Shelter;
            if (assailant != null) assailant.gameObject.SetActive(false);
            if (t < 4.5f)
            {
                cabin.Open(Progress(t, 0, .51f) * (1 - .9f * Progress(t, 3.7f, 4.49f)));
                Enter(arrivalLara, t - .41f, .43f, .22f);
                Enter(arrivalNilo, t - 1.39f, -.43f, .22f);
                Enter(arrivalBreno, t - 1.93f, 0, -.73f);
                ShotAt(Deck(-1.91f, 2.18f, -2.96f), Deck(0, 1.03f, .44f), 40);
            }
            else if (t < 6.4f)
            {
                cabin.Open(0);
                cabin.IlluminateBerths(true);
                RestCrew();
                ShotAt(boat.TransformPoint(CabinBoat.BedsideCamera), boat.TransformPoint(CabinBoat.BerthFocus), 80);
            }
            else
            {
                RestCrew();
                cabin.IlluminateBerths(false);
                ShotAt(Deck(-.63f, 2.46f, -2.52f), attack + Vector3.up * 1.74f, 31);
                shade = Progress(t, 6.53f, 7.15f);
            }
        }

        private void RestCrew()
        {
            arrivalLara.RestOnBerth(boat, .55f, 1f);
            arrivalNilo.RestOnBerth(boat, -.55f, 1f);
            arrivalBreno.RestOnBerth(boat, 0f, 1f);
        }

        private void Enter(BoatPassenger person, float t, float x, float z)
        {
            if (t < 0 || !person.gameObject.activeSelf) return;
            float travel = z < 0 ? 1.73f : 1.1f;
            float u = Progress(t, 0, travel);
            float along = Mathf.Lerp(z + .21f, 1.52f, u);
            float step = z < 0 ? Mathf.Clamp01(1 - Mathf.Abs(along - .22f) / .38f) : 0f;
            person.StepAt(Deck(x * (1 - Progress(u, 0, .44f)), .21f + .39f * step, along),
                boat.rotation, 1.15f, Progress(along, .33f, .68f));
            if (u >= 1f)
                person.RestOnBerth(boat, x > 0 ? .55f : x < 0 ? -.55f : 0f, 1f);
        }

        private void Land(float t)
        {
            float duration = Mathf.Max(3.6f, landingSeconds);
            float seconds = t * duration / landingSeconds;
            shade = Mathf.Max(1 - Progress(seconds, 0, .4f), Progress(seconds, duration - .36f, duration));
            cabin.IlluminateBerths(false);
            cabin.Open(1);
            for (int i = 0; i < passengers.Length; ++i)
            {
                var actor = passengers[i];
                float local = seconds - i * .8f;
                if (local < 0)
                {
                    float side = actor == arrivalNilo ? -.55f : actor == arrivalLara ? .55f : 0f;
                    actor.RestOnBerth(boat, side, 1f);
                    continue;
                }
                Vector3 start = Deck(.10f, .21f, .58f);
                Vector3 rail = Deck(1.04f, .85f, .35f);
                Vector3 pier = landings[i].position;
                float cross = Progress(local, 0, .72f);
                float jump = Progress(local, .72f, 1.35f);
                Vector3 point = Vector3.Lerp(Vector3.Lerp(start, rail, cross), pier, jump);
                point += Vector3.up * (.26f * Mathf.Sin(jump * Mathf.PI));
                point += landings[i].forward * (Mathf.Max(0, local - 1.35f) * walkSpeed);
                Quaternion facing = Quaternion.LookRotation(Vector3.ProjectOnPlane(pier - start, Vector3.up));
                actor.StepAt(point, Quaternion.Slerp(facing, landings[i].rotation, jump), walkSpeed, 1 - cross);
            }
            session.CameraRig.ShowConversation(pierView.position, pierView.rotation, pierFov);
            session.CameraRig.Tick(1f);
        }

        private void StageAttack()
        {
            // A escadaria de Ivo fica a mais de 70 m. Na chuva encenamos a queda junto ao acesso do cais.
            attack = PoliceDock.Second;
            Vector3 shore = Vector3.ProjectOnPlane(attack - boat.position, Vector3.up).normalized;
            across = Vector3.Cross(Vector3.up, shore);
            Vector3 post = attack + shore * .75f + across * 1.09f;
            var pole = new GameObject("Poste do lampião").AddComponent<LineRenderer>();
            pole.transform.SetParent(arrivalSet.transform, false);
            pole.sharedMaterial = mooringYarn;
            pole.positionCount = 3;
            pole.widthMultiplier = .11f;
            pole.SetPosition(0, post - .16f * Vector3.up);
            pole.SetPosition(1, post + 2.81f * Vector3.up);
            pole.SetPosition(2, post + 2.81f * Vector3.up - .56f * across);
            var lamp = Instantiate(cabin.transform.Find("Lamp"), arrivalSet.transform);
            lamp.gameObject.SetActive(true);
            lamp.position = post + 2.78f * Vector3.up - .43f * across;
            lamp.localScale = Vector3.one * 1.6f;
            var glow = lamp.gameObject.AddComponent<Light>();
            glow.range = 6;
            glow.color = new Color(1, .65f, .29f);
            glow.intensity = 4.5f;

            if (!dawn.SailorModel || !dawn.FallenPose) return;
            var controller = Resources.Load<RuntimeAnimatorController>("Hotel248/Elenco");
            HotelActor Actor(string role, Material costume)
            {
                var model = Instantiate(dawn.SailorModel, arrivalSet.transform);
                model.name = role;
                var animator = model.GetComponentInChildren<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Rebind();
                animator.Update(0);
                foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
                    renderer.sharedMaterial = costume;
                return new HotelActor(animator, 1.77f, 3.6f, 5);
            }

            Material original = dawn.SailorSkin ? dawn.SailorSkin : dawn.SailorModel.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial;
            uniform = new Material(original) { color = new Color(.56f, .71f, .87f) };
            ink = new Material(original) { color = Color.black, mainTexture = null };
            sailor = Actor("Marinheiro", uniform);
            assailant = Actor("Vulto", ink);
            float yaw = Quaternion.LookRotation(across).eulerAngles.y;
            sailor.Place(attack + across * .97f, yaw);
            assailant.Place(attack + across * 2.36f, yaw + 180);
            MoveAttack(0);
        }

        private void MoveAttack(float t)
        {
            if (assailant == null) return;
            float yaw = Quaternion.LookRotation(across).eulerAngles.y;
            // A mão alcança o peito antes da queda. Depois, a silhueta fica imóvel e vira para o mar.
            float reach = Progress(t, 2.29f, 3.64f);
            assailant.Move(attack + across * Mathf.Lerp(2.36f, .59f, reach),
                yaw + 180 - 90 * Progress(t, 5.2f, 6.34f), Time.deltaTime);
            if (!fallGraph.IsValid())
            {
                sailor.Move(attack + across * (.97f * (1 - Progress(t, 2.04f, 3.46f))), yaw, Time.deltaTime);
                if (t < 3.7f) return;
                // Mistura a pose de pé à pose final da virada de dia. Não há poça nem close.
                fallGraph = PlayableGraph.Create("Queda do marinheiro");
                fallMixer = AnimationMixerPlayable.Create(fallGraph, 2);
                var idle = AnimatorControllerPlayable.Create(fallGraph, sailor.Body.runtimeAnimatorController);
                var fallen = AnimationClipPlayable.Create(fallGraph, dawn.FallenPose);
                fallen.SetApplyFootIK(false);
                fallen.SetTime(dawn.FallenPose.length);
                fallen.SetSpeed(0);
                fallGraph.Connect(idle, 0, fallMixer, 0);
                fallGraph.Connect(fallen, 0, fallMixer, 1);
                AnimationPlayableOutput.Create(fallGraph, "Marinheiro", sailor.Body).SetSourcePlayable(fallMixer);
                fallGraph.Play();
                HitStop.Hold(.12f);
            }
            float fall = Progress(t, 3.7f, 4.49f);
            fallMixer.SetInputWeight(0, 1 - fall);
            fallMixer.SetInputWeight(1, fall);
            sailor.transform.position = attack - across * (.49f * fall);
        }

        private void PoseArrival()
        {
            float t = arrivalTime;
            if (t < 1.4f)
                arrivalNilo.ReachFor(mooring.GetPosition(mooring.positionCount - 1), 1 - Progress(t, .68f, 1.18f));
            if (t >= 8.45f && t < 10)
                arrivalLara.ReachFor(Deck(.65f, 1.15f, .68f), Progress(t, 8.45f, 9.25f) * (1 - Progress(t, 9.58f, 10)));
            if (assailant == null || t < 3 || t > 4.6f) return;
            float thrust = Progress(t, 3.13f, 3.62f) * (1 - Progress(t, 3.81f, 4.51f));
            assailant.Bend(HumanBodyBones.Spine, thrust * 24f);
            var hand = assailant.Bone(HumanBodyBones.RightHand);
            Vector3 chest = sailor.Bone(HumanBodyBones.Chest).position;
            HandPose.Reach(hand.parent.parent, hand.parent, hand, Vector3.Lerp(hand.position, chest, thrust), Vector3.down);
        }

        private void DrawArrival()
        {
            CinematicSubtitles.Draw(ArrivalLines, arrivalTime);
        }

        private void ClearArrival()
        {
            if (arrivalSet == null) return;
            arrivalTime = -1;
            foreach (BoatPassenger actor in passengers)
            {
                actor.gameObject.SetActive(true);
                actor.Sway = Vector2.zero;
                actor.Attention = actor.Brace = 0;
            }
            cabin.Open(0);
            cabin.Light(false);
            cabin.IlluminateBerths(false);
            if (fallGraph.IsValid()) fallGraph.Destroy();
            Destroy(arrivalSet);
            Destroy(mooringYarn);
            if (ink != null) Destroy(ink);
            if (uniform != null) Destroy(uniform);
            arrivalSet = null;
            assailant = sailor = null;
        }
    }
}
