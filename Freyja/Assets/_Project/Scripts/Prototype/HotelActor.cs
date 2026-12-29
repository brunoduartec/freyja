using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Um intérprete da fuga (248). A cadência segue a velocidade real do corpo, para o pé não patinar, e olhar,
    /// tronco e braços entram e saem com peso. Mover em Update; posar em LateUpdate, depois do Animator.
    /// </summary>
    internal sealed class HotelActor
    {
        private static readonly int Gait = Animator.StringToHash("Gait");
        private static readonly HumanBodyBones[] Turned = { HumanBodyBones.Chest, HumanBodyBones.Neck, HumanBodyBones.Head };
        private static readonly float[] Share = { .2f, .3f, .5f };

        public readonly Animator Body;
        public Vector3? Focus;
        public float Lean;
        private readonly float walk, run, sprint;
        private float pace, paceRate, yaw, yawRate, tilt, tiltRate, turn, turnRate, nod, nodRate;
        private string state;

        public Transform transform => Body.transform;
        public GameObject gameObject => Body.gameObject;
        public float Pace => pace;

        /// <param name="walk">Velocidade natural de cada clipe neste corpo, em m/s.</param>
        public HotelActor(Animator body, float walk, float run, float sprint)
        {
            Body = body;
            this.walk = walk;
            this.run = run;
            this.sprint = sprint;
        }

        public Transform Bone(HumanBodyBones bone) => Body.GetBoneTransform(bone);

        /// <summary>Corte: aparece no lugar, sem herdar movimento.</summary>
        public void Place(Vector3 position, float heading)
        {
            yaw = heading;
            pace = paceRate = yawRate = tilt = tiltRate = 0;
            turn = turnRate = nod = nodRate = 0;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, heading, 0));
            Body.SetFloat(Gait, 0);
        }

        public void Move(Vector3 position, float heading, float dt, float turnTime = .14f)
        {
            if (dt <= 0) return;
            Vector3 travel = position - transform.position;
            travel.y = 0;
            float before = pace;
            pace = Mathf.SmoothDamp(pace, Mathf.Min(travel.magnitude / dt, 7), ref paceRate, .07f, float.PositiveInfinity, dt);
            yaw = Mathf.SmoothDampAngle(yaw, heading, ref yawRate, turnTime, float.PositiveInfinity, dt);
            // O corpo se inclina ao arrancar e recua ao frear.
            float push = Mathf.Clamp((pace - before) / dt * 1.1f, -8, 9) + pace * .7f;
            tilt = Mathf.SmoothDamp(tilt, push + Lean, ref tiltRate, .13f, float.PositiveInfinity, dt);
            float bank = Mathf.Clamp(-yawRate * .035f, -7, 7) * Mathf.Clamp01(pace / 3);
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(tilt, 0, bank));
            Body.SetFloat(Gait, pace < walk ? pace / walk : pace < run ? 1 + (pace - walk) / (run - walk)
                : 2 + Mathf.Clamp01((pace - run) / (sprint - run)));
            if (state == null || state == "Locomotion") Body.speed = Mathf.Max(1, pace / sprint);
        }

        public void Play(string next, float fade = .2f, float offset = 0, float rate = 1)
        {
            if (state == next) return;
            state = next;
            Body.speed = rate;
            Body.CrossFadeInFixedTime("Base Layer." + next, fade * rate, 0, offset);
        }

        public void Rate(float rate) => Body.speed = rate;

        public void Bend(HumanBodyBones bone, float degrees)
        {
            var joint = Bone(bone);
            if (joint) joint.rotation = Quaternion.AngleAxis(degrees, transform.right) * joint.rotation;
        }

        public void Watch(float dt, float glance = 0f)
        {
            float toYaw = glance, toNod = 0;
            if (Focus.HasValue)
            {
                Vector3 local = Quaternion.Inverse(transform.rotation) * (Focus.Value - Bone(HumanBodyBones.Head).position);
                toYaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -74, 74);
                toNod = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -24, 28);
            }
            turn = Mathf.SmoothDamp(turn, toYaw, ref turnRate, .17f, float.PositiveInfinity, dt);
            nod = Mathf.SmoothDamp(nod, toNod, ref nodRate, .2f, float.PositiveInfinity, dt);
            for (int i = 0; i < Turned.Length; i++)
            {
                var joint = Bone(Turned[i]);
                if (joint) joint.rotation = Quaternion.AngleAxis(turn * Share[i], transform.up) *
                    Quaternion.AngleAxis(nod * Share[i], transform.right) * joint.rotation;
            }
        }

        /// <summary>No salto os braços equilibram, sem passar da altura do ombro.</summary>
        public void SteadyArms(float upper, float fore, float weight)
        {
            if (weight <= .001f) return;
            for (int side = -1; side < 2; side += 2)
            {
                var arm = Bone(side < 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                var hand = Bone(side < 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                Vector3 outward = Vector3.ProjectOnPlane(transform.right * side, Vector3.up).normalized;
                Lower(arm, hand.parent, upper, outward, weight);
                Lower(hand.parent, hand, fore, outward, weight);
            }
        }

        private static void Lower(Transform joint, Transform tip, float height, Vector3 outward, float weight)
        {
            // O braço desacelera ao se aproximar do limite, em vez de bater nele.
            const float cushion = .4f;
            Vector3 along = (tip.position - joint.position).normalized;
            float start = height - cushion;
            if (along.y <= start) return;
            height -= cushion * Mathf.Exp((start - along.y) / cushion);
            // Um braço na vertical não aponta para lado nenhum. Nesse caso ele desce abrindo.
            var level = new Vector3(along.x, 0, along.z);
            level += outward * (1 - level.magnitude);
            level = level.normalized * Mathf.Sqrt(1 - height * height) + Vector3.up * height;
            joint.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(along, level), weight) * joint.rotation;
        }

        /// <summary>Põe os quatro dedos num ângulo certo, em graus, seja qual for a mão do clipe. Zero é a mão espalmada.</summary>
        public void Fingers(bool left, float knuckle, float joints, float weight = 1)
        {
            var first = left ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal;
            Transform wrist = Bone(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            Transform index = Bone(first), middle = Bone(first + 3), little = Bone(first + 9);
            if (weight <= .001f || !index || !middle || !little) return;
            Vector3 palm = middle.position - wrist.position;
            // Girar em torno deste eixo leva os dedos para a palma.
            Vector3 axis = Vector3.ProjectOnPlane(index.position - little.position, palm).normalized * (left ? 1 : -1);
            float Bent(Vector3 from, Vector3 to) =>
                Vector3.SignedAngle(Vector3.ProjectOnPlane(from, axis), Vector3.ProjectOnPlane(to, axis), axis);
            for (int finger = 0; finger < 12; finger += 3)
            {
                Transform a = Bone(first + finger), b = Bone(first + finger + 1), c = Bone(first + finger + 2);
                if (!a || !b || !c) continue;
                a.rotation = Quaternion.AngleAxis((knuckle - Bent(palm, b.position - a.position)) * weight, axis) * a.rotation;
                // A última falange não tem ponta para medir. Ela acompanha a do meio.
                var fold = Quaternion.AngleAxis((joints - Bent(b.position - a.position, c.position - b.position)) * weight, axis);
                b.rotation = fold * b.rotation;
                c.rotation = fold * c.rotation;
            }
        }

        /// <summary>Leva a mão ao alvo com peso de 0 a 1, partindo da pose do clipe.</summary>
        public Transform Reach(bool left, Vector3 goal, Vector3 fingers, Vector3 back, float weight, float knuckle = 0, float joints = 0)
        {
            var arm = Bone(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
            var hand = Bone(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            if (weight <= .001f) return hand;
            var elbow = hand.parent;
            Quaternion a = arm.localRotation, e = elbow.localRotation, h = hand.localRotation;
            HandPose.Reach(arm, elbow, hand, goal, Vector3.down + transform.right * (left ? -.45f : .45f));
            HandPose.Turn(Body, left, fingers, back);
            if (weight < 1)
            {
                arm.localRotation = Quaternion.Slerp(a, arm.localRotation, weight);
                elbow.localRotation = Quaternion.Slerp(e, elbow.localRotation, weight);
                hand.localRotation = Quaternion.Slerp(h, hand.localRotation, weight);
            }
            if (knuckle != 0 || joints != 0) HandPose.Curl(Body, left, knuckle * weight, joints * weight);
            return hand;
        }
    }
}
