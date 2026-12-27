using UnityEngine;

namespace Freyja.Prototype
{
    internal sealed partial class HotelEscape
    {
        private static Transform Bone(Animator actor, HumanBodyBones bone) => actor.GetBoneTransform(bone);

        private static Transform Reach(Animator actor, bool left, Vector3 goal, Vector3 fingers)
        {
            var arm = Bone(actor, left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            var hand = Bone(actor, left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            HandPose.Reach(arm, hand.parent, hand, goal, Vector3.down + actor.transform.right * (left ? -.4f : .4f));
            HandPose.Turn(actor, left, fingers, Vector3.up);
            return hand;
        }

        private void Jump(Animator actor, int index, float start, float along)
        {
            var foot = At(3.76f, 0, 27 + along);
            float progress = Mathf.Clamp01((age - start) / .73f);
            var deck = boat.TransformPoint(0, .55f, along);
            var from = Vector3.Lerp(takeOff[index], foot, Ease(age / start));
            Vector3 p = Vector3.Lerp(from, deck, progress) + Vector3.up * (2.16f * progress * (1 - progress));
            float turn = index == 1 ? -90 : index == 2 ? -120 : 0;
            Stand(actor, p, Mathf.Lerp(90, turn, Ease((progress - .56f) / .44f)));
            int state = age < start ? 1 : progress < 1 ? 2 : 3;
            if (action[index] == state) return;
            action[index] = state;
            actor.CrossFadeInFixedTime(state == 1 ? "Base Layer.Run" : state == 2 ? "Base Layer.Jump" : "Base Layer.Idle", .1f);
        }

        private readonly int[] action = new int[3];

        private void Board()
        {
            float launch = Mathf.Max(0, age - Launch);
            // Perde propulsão no impacto, depois deriva com velocidade decrescente.
            float thrust = Mathf.Min(launch, Hit - Launch);
            float coast = 1 - Mathf.Exp(-(launch - thrust));
            FloatBoat(new Vector3(.49f, 0, 1.36f) * (.49f * thrust * (thrust + 2 * coast)));
            Jump(breno, 2, .54f, -.77f);
            Jump(lara, 1, 1.39f, .73f);
            Jump(hero, 0, 2.39f, .02f);
            Stand(woman, At(4.15f + age * .52f, .32f, 29.3f + age * .82f), 195);
            if (age >= Chase && !arrived)
            {
                arrived = true;
                Group(woman, false);
                cape.gameObject.SetActive(false);
                Police(true);
                officer.Play("Base Layer.Run");
                partner.Play("Base Layer.Run");
            }
            float chase = Mathf.Clamp01((age - Chase) / (Shot - .51f - Chase));
            float backup = Mathf.Clamp01((age - Chase) / (Shot - .12f - Chase));
            Stand(officer, At(2.47f, 0, Mathf.Lerp(4.8f, 21.15f, chase)), 22 * Ease(chase));
            Stand(partner, At(1, 0, Mathf.Lerp(3.4f, 20.93f, backup)), 22 * Ease(backup));
            if (chase >= 1 && !aiming)
            {
                aiming = true;
                officer.CrossFadeInFixedTime("Base Layer.Idle", .14f);
                partner.CrossFadeInFixedTime("Base Layer.Idle", .32f);
            }
            if (age < 1.96f)
                Frame(At(7.64f, 2.1f, 23.86f), At(4.4f, .72f, 26.9f), 43);
            else if (age < Chase + .24f)
                Frame(At(2.11f, 1.60f, 30.59f), At(4.38f, 1.09f, 27), 39);
            else if (age < Chase + .24f + HarbourView)
            {
                float pan = Ease((age - Chase - .24f) / HarbourView);
                Frame(At(14.3f - pan * 1.8f, 3.12f + pan, 17.3f + pan * 2),
                    At(.8f, 4.49f - pan * 2, 5.1f + pan * 3.2f), 51);
            }
            else if (age < Hit)
                Frame(officer.transform.position + new Vector3(.16f, 1.68f, -1.57f), boat.position + new Vector3(-1.17f, 1.18f, 0), 37);
            else
                Frame(engine.position + new Vector3(1.24f, .81f, -1.38f), engine.position + new Vector3(0, .51f, .36f), 49);
        }

        private bool aiming;

        private static void Wear(Animator actor, Transform hat)
        {
            var head = Bone(actor, HumanBodyBones.Head);
            hat.SetPositionAndRotation(head.position + Vector3.up * .188f, actor.transform.rotation);
        }

        private void Pose()
        {
            if (beat == Beat.Room && age < 9.4f)
            {
                if (age < 2.65f)
                {
                    var head = Bone(hero, HumanBodyBones.Head);
                    head.rotation = Quaternion.AngleAxis(-57 * Ease((age - .45f) / .78f), Vector3.right) * head.rotation;
                    Reach(breno, false, Upstairs(.13f + .07f * Mathf.Cos(age * 22), 1.46f, .4f), Vector3.left);
                    HandPose.Curl(breno, false, 77, 72);
                }
                else if (age > 3.08f)
                {
                    var sleeve = Bone(hero, HumanBodyBones.RightUpperArm);
                    Reach(lara, false, sleeve.position + Vector3.right * .17f, Vector3.left);
                    HandPose.Curl(lara, false, 38, 35);
                }
                return;
            }
            if (woman.gameObject.activeSelf)
            {
                var t = woman.transform;
                cape.SetPositionAndRotation(t.position, t.rotation);
                float gesture = .5f + .5f * Mathf.Sin(age * 4.6f);
                Reach(woman, true, t.position + t.rotation * new Vector3(-.54f, 1.27f + .22f * gesture, .33f), t.forward + Vector3.up * gesture);
                HandPose.Curl(woman, true, 10 + 44 * gesture, 16);
            }
            if (beat != Beat.Board) return;
            if (age > 1.23f && age < 3.56f)
            {
                Transform back = Bone(breno, HumanBodyBones.Spine);
                back.rotation = Quaternion.AngleAxis(37, breno.transform.right) * back.rotation;
                var left = Reach(breno, true, boat.TransformPoint(-.46f, 1.22f, -.84f), Vector3.down);
                cord.SetPosition(2, left.position);
            }
            if (age > 2.06f && age < 3.37f)
            {
                var hand = Reach(lara, false, hero.transform.position + Vector3.up * 1.14f, Vector3.left);
                Reach(hero, true, hand.position, Vector3.right);
            }
            if (!arrived) return;
            Wear(officer, cap);
            Wear(partner, secondCap);
            if (age < Chase + HarbourView)
            {
                var hand = Bone(officer, HumanBodyBones.RightHand);
                gun.SetPositionAndRotation(hand.position, Quaternion.Euler(48, 0, 0));
                return;
            }
            var shoulder = Bone(officer, HumanBodyBones.RightUpperArm).position;
            float recoil = Mathf.Clamp01(1 - Mathf.Abs(age - Shot - .06f) * 6);
            Vector3 direction = (engine.position - shoulder).normalized + Vector3.up * (.36f * recoil);
            var wrist = Reach(officer, false, shoulder + direction * .64f, direction);
            gun.SetPositionAndRotation(wrist.position + direction * .095f, Quaternion.LookRotation(direction));
            HandPose.Curl(officer, false, 68, 73);
            Reach(officer, true, wrist.position, direction);
            if (age > Hit - .15f)
            {
                var spine = Bone(breno, HumanBodyBones.Spine);
                spine.rotation = Quaternion.AngleAxis(54 * Ease((age - Hit + .15f) / .35f), breno.transform.right) * spine.rotation;
                Reach(breno, true, Bone(breno, HumanBodyBones.Head).position + Vector3.up * .15f, Vector3.right);
            }
        }
    }
}
