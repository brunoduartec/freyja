using UnityEngine;

namespace Freyja.Prototype
{
    // A origem fica entre os bancos. +Z aponta para a proa.
    internal sealed class CabinBoat : MonoBehaviour
    {
        [SerializeField] private Transform left, right;
        [SerializeField] private GameObject lamp, hit, repair;
        private Light bunkLight;

        internal Transform Motor => transform.Find("Motor");

        internal static CabinBoat Mount(Transform vessel, Vector3 bow, Renderer oldHull)
        {
            var model = Instantiate(Resources.Load<GameObject>("Boat255/Cabin"), vessel, false);
            model.name = "Barco com cabine";
            model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.LookRotation(bow));
            var cabin = model.AddComponent<CabinBoat>();
            cabin.left = model.transform.Find("DoorL");
            cabin.right = model.transform.Find("DoorR");
            cabin.hit = model.transform.Find("Hit").gameObject;
            cabin.repair = model.transform.Find("Repair").gameObject;
            cabin.lamp = model.transform.Find("Lamp").gameObject;
            foreach (var part in model.GetComponentsInChildren<MeshRenderer>(true))
                part.gameObject.layer = vessel.gameObject.layer;
            oldHull.enabled = false;
            cabin.Condition(false);
            return cabin;
        }

        // A cópia do hotel também precisa da textura na primeira ativação.
        private void Awake()
        {
            var texture = Resources.Load<Texture2D>("Boat255/Madeira");
            texture.filterMode = FilterMode.Point;
            var block = new MaterialPropertyBlock();
            block.SetTexture("_MainTex", texture);
            foreach (var part in GetComponentsInChildren<MeshRenderer>(true))
                part.SetPropertyBlock(block);
        }

        internal void Condition(bool damaged, bool repaired = false)
        {
            if (hit.activeSelf != damaged) hit.SetActive(damaged);
            if (repair.activeSelf != repaired) repair.SetActive(repaired);
        }

        internal void Open(float fraction)
        {
            float angle = 84f * Mathf.Clamp01(fraction);
            left.localRotation = Quaternion.Euler(0, -angle, 0);
            right.localRotation = Quaternion.Euler(0, angle, 0);
        }

        internal void IlluminateBerths(bool on)
        {
            if (bunkLight == null && on)
            {
                var glow = new GameObject("Luz da cabine");
                glow.transform.SetParent(transform, false);
                glow.transform.localPosition = new Vector3(0f, 1.42f, 1.53f);
                bunkLight = glow.AddComponent<Light>();
                bunkLight.color = new Color(1f, .73f, .42f);
                bunkLight.range = 2.4f;
                bunkLight.intensity = .75f;
            }
            if (bunkLight != null) bunkLight.enabled = on;
        }

        internal static void LieDown(Animator actor, Transform boat, float side, float blend)
        {
            Transform body = actor.transform;
            Transform head = actor.GetBoneTransform(HumanBodyBones.Head);
            body.rotation = Quaternion.Slerp(body.rotation, boat.rotation * Quaternion.Euler(-90f, 0f, 0f), blend);
            Vector3 pillow = boat.TransformPoint(side, .83f, 1.36f);
            body.position += (pillow - head.position) * blend;
            RestLeg(actor, boat, side, -.106f, HumanBodyBones.LeftUpperLeg,
                HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, blend);
            RestLeg(actor, boat, side, .106f, HumanBodyBones.RightUpperLeg,
                HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, blend);
        }

        private static void RestLeg(Animator actor, Transform boat, float side, float offset,
            HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones foot, float blend)
        {
            Transform thigh = actor.GetBoneTransform(upper);
            Transform shin = actor.GetBoneTransform(lower);
            Transform ankle = actor.GetBoneTransform(foot);
            float length = Vector3.Distance(thigh.position, shin.position) + Vector3.Distance(shin.position, ankle.position);
            Vector3 footEnd = thigh.position + boat.forward * (length * .97f);
            Vector3 target = boat.InverseTransformPoint(footEnd);
            target.x = side + offset;
            target.y = .77f;
            target.z = Mathf.Min(target.z, 3.08f);
            Vector3 position = Vector3.Lerp(ankle.position, boat.TransformPoint(target), blend);
            HandPose.Reach(thigh, shin, ankle, position, boat.up);
            ankle.rotation = Quaternion.Slerp(ankle.rotation, Quaternion.LookRotation(boat.up, -boat.forward), blend);
        }

        internal static readonly Vector3 BedsideCamera = new(0, 1.48f, .95f);
        internal static readonly Vector3 BerthFocus = new(0, .76f, 2.18f);

        internal void Light(bool on) => lamp.SetActive(on);
    }
}
