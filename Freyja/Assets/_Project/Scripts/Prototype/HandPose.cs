using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Orienta a mão depois que o braço foi levado a um ponto. Os eixos vêm dos próprios ossos da mão, então vale
    /// para qualquer rig humanoide. Usar em LateUpdate: o Animator reescreve os ossos a cada quadro.
    /// </summary>
    internal static class HandPose
    {
        /// <summary>Do punho à base do dedo médio, em metros.</summary>
        public static float Palm(Animator animator, bool left) => Vector3.Distance(
            animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand).position,
            animator.GetBoneTransform(left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal).position);

        public static Vector3 Fingers(Animator animator, bool left) => Frame(animator, left,
            animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand)) * Vector3.forward;

        public static Vector3 Back(Animator animator, bool left) => Frame(animator, left,
            animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand)) * Vector3.up;

        /// <summary>Leva o punho ao alvo sem mudar o comprimento do braço; <paramref name="pole"/> diz para onde vai o cotovelo.</summary>
        public static void Reach(Transform root, Transform middle, Transform tip, Vector3 target, Vector3 pole)
        {
            float first = Vector3.Distance(root.position, middle.position);
            float second = Vector3.Distance(middle.position, tip.position);
            Vector3 offset = target - root.position;
            float distance = Mathf.Clamp(offset.magnitude, Mathf.Abs(first - second) + .01f, first + second - .005f);
            Vector3 direction = offset.normalized;
            Vector3 end = root.position + direction * distance;
            float along = (first * first + distance * distance - second * second) / (2f * distance);
            float away = Mathf.Sqrt(Mathf.Max(0f, first * first - along * along));
            Vector3 joint = root.position + direction * along + Vector3.ProjectOnPlane(pole, direction).normalized * away;
            root.rotation = Quaternion.FromToRotation(middle.position - root.position, joint - root.position) * root.rotation;
            middle.rotation = Quaternion.FromToRotation(tip.position - middle.position, end - middle.position) * middle.rotation;
        }

        /// <param name="fingers">Para onde os dedos apontam.</param>
        /// <param name="back">Para onde fica o dorso da mão; a palma olha para o lado oposto.</param>
        public static void Turn(Animator animator, bool left, Vector3 fingers, Vector3 back, float weight = 1f)
        {
            Transform wrist = animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            Transform forearm = animator.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
            Quaternion turn = Quaternion.LookRotation(fingers, back) * Quaternion.Inverse(Frame(animator, left, wrist));
            Quaternion turned = Quaternion.Slerp(Quaternion.identity, turn, weight) * wrist.rotation;
            // O antebraço leva metade do giro: sozinho, o punho torceria a malha.
            Vector3 axis = (wrist.position - forearm.position).normalized;
            float twist = Twist(turned * Quaternion.Inverse(wrist.rotation), axis);
            forearm.rotation = Quaternion.AngleAxis(twist * .5f, axis) * forearm.rotation;
            wrist.rotation = turned;
        }

        /// <summary>Dobra os quatro dedos em direção à palma, em graus somados à pose do clipe.</summary>
        public static void Curl(Animator animator, bool left, float knuckle, float joints)
        {
            Vector3 axis = Frame(animator, left,
                animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand)) * Vector3.right;
            HumanBodyBones first = left ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal;
            for (int joint = 0; joint < 12; joint++)
            {
                Transform finger = animator.GetBoneTransform(first + joint);
                if (finger != null) finger.rotation = Quaternion.AngleAxis(joint % 3 == 0 ? knuckle : joints, axis) * finger.rotation;
            }
        }

        /// <summary>
        /// Dobra os quatro dedos até estes ângulos, em graus, sem somar o que o clipe já dobrou: no de espera eles abrem
        /// e fecham com a respiração.
        /// </summary>
        public static void Bend(Animator animator, bool left, float knuckle, float joints)
        {
            Quaternion hand = Frame(animator, left, animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand));
            Quaternion toHand = Quaternion.Inverse(hand);
            Vector3 axis = hand * Vector3.right;
            Quaternion To(float angle, Vector3 bone)
            {
                bone = toHand * bone;
                return Quaternion.AngleAxis(angle - Mathf.Atan2(-bone.y, bone.z) * Mathf.Rad2Deg, axis);
            }
            HumanBodyBones first = left ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal;
            for (int finger = 0; finger < 4; finger++)
            {
                Transform root = animator.GetBoneTransform(first + finger * 3), middle = animator.GetBoneTransform(first + finger * 3 + 1);
                Transform tip = animator.GetBoneTransform(first + finger * 3 + 2);
                if (!root || !middle || !tip) continue;
                root.rotation = To(knuckle, middle.position - root.position) * root.rotation;
                // A última junta dobra tanto quanto a do meio.
                Quaternion turn = To(knuckle + joints, tip.position - middle.position);
                middle.rotation = turn * middle.rotation;
                tip.rotation = turn * tip.rotation;
            }
        }

        /// <summary>Tira o polegar de baixo da palma e o abre para o lado, em graus somados à pose do clipe.</summary>
        public static void OpenThumb(Animator animator, bool left, float degrees)
        {
            Transform thumb = animator.GetBoneTransform(left ? HumanBodyBones.LeftThumbProximal : HumanBodyBones.RightThumbProximal);
            if (thumb != null) thumb.rotation = Quaternion.AngleAxis(left ? degrees : -degrees, Fingers(animator, left)) * thumb.rotation;
        }

        // Z: dedos. Y: dorso da mão.
        private static Quaternion Frame(Animator animator, bool left, Transform wrist)
        {
            Vector3 index = animator.GetBoneTransform(left ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal).position;
            Vector3 middle = animator.GetBoneTransform(left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal).position;
            Vector3 little = animator.GetBoneTransform(left ? HumanBodyBones.LeftLittleProximal : HumanBodyBones.RightLittleProximal).position;
            Vector3 back = Vector3.Cross(index - wrist.position, little - wrist.position) * (left ? -1f : 1f);
            return Quaternion.LookRotation(middle - wrist.position, back);
        }

        // Quanto a rotação gira em torno do eixo, em graus.
        private static float Twist(Quaternion rotation, Vector3 axis)
        {
            float along = rotation.x * axis.x + rotation.y * axis.y + rotation.z * axis.z;
            return Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(along, rotation.w) * Mathf.Rad2Deg);
        }
    }
}
