using UnityEngine;

namespace Freyja.Prototype
{
    public sealed class CoopChicken : MonoBehaviour
    {
        [SerializeField] private Vector3[] route;
        [SerializeField] private float startOffset;
        [SerializeField] private float speed = 0.48f;
        [SerializeField] private float pauseDuration = 0.65f;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private Transform rightAnkle;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform leftAnkle;
        [SerializeField] private Transform head;

        private float[] distances;
        private float routeLength;
        private float startTime;
        private float walkWeight;
        private Joint rightLegPose;
        private Joint rightAnklePose;
        private Joint leftLegPose;
        private Joint leftAnklePose;
        private Joint headPose;
        private float peckUntil;

        private void Awake()
        {
            if (route == null || route.Length < 3 || speed <= 0f)
            {
                enabled = false;
                return;
            }

            distances = new float[route.Length + 1];
            for (int i = 0; i < route.Length; i++)
                distances[i + 1] = distances[i] + Vector3.Distance(route[i], route[(i + 1) % route.Length]);

            routeLength = distances[route.Length];
            startTime = Time.time;
            rightLegPose = new Joint(rightLeg, transform.right);
            rightAnklePose = new Joint(rightAnkle, transform.right);
            leftLegPose = new Joint(leftLeg, transform.right);
            leftAnklePose = new Joint(leftAnkle, transform.right);
            headPose = new Joint(head, transform.right);
            PositionAt(Mathf.Repeat(startOffset, 1f) * routeLength, true);
        }

        private void Update()
        {
            if (routeLength <= Mathf.Epsilon)
                return;

            if (Time.time < peckUntil)
            {
                // Parada, com o relógio da volta parado junto: depois do milho ela segue de onde estava.
                startTime += Time.deltaTime;
                walkWeight = Mathf.MoveTowards(walkWeight, 0f, Time.deltaTime * 8f);
                headPose.Apply(26f + 26f * Mathf.Sin((Time.time + startOffset * 5f) * 11f));
                return;
            }

            float walkDuration = routeLength / speed;
            float period = walkDuration + pauseDuration;
            float elapsed = Mathf.Repeat(Time.time - startTime + startOffset * period, period);
            bool walking = elapsed < walkDuration;
            float distance = Mathf.Min(elapsed, walkDuration) * speed;
            PositionAt(distance, false);

            walkWeight = Mathf.MoveTowards(walkWeight, walking ? 1f : 0f, Time.deltaTime * 8f);
            float stride = distance * 2f * Mathf.PI / 0.28f;
            float step = Mathf.Sin(stride);
            rightLegPose.Apply(24f * step * walkWeight);
            leftLegPose.Apply(-24f * step * walkWeight);
            rightAnklePose.Apply(-28f * Mathf.Max(0f, step) * walkWeight);
            leftAnklePose.Apply(-28f * Mathf.Max(0f, -step) * walkWeight);
            headPose.Apply((walking ? 6f * Mathf.Sin(stride * 2f) : 2f * Mathf.Sin(Time.time * 2f)) * (walking ? walkWeight : 1f));
        }

        /// <summary>Cisca o milho jogado no chão.</summary>
        internal void Peck(float seconds) => peckUntil = Time.time + seconds;

        private void PositionAt(float distance, bool immediate)
        {
            Vector3 position = PointAt(distance);
            Vector3 forward = PointAt(distance + 0.09f) - PointAt(distance - 0.09f);
            forward.y = 0f;
            transform.position = position;
            if (forward.sqrMagnitude > 0.0001f)
            {
                Quaternion facing = Quaternion.LookRotation(forward);
                transform.rotation = immediate
                    ? facing
                    : Quaternion.RotateTowards(transform.rotation, facing, 240f * Time.deltaTime);
            }
        }

        private Vector3 PointAt(float distance)
        {
            if (routeLength <= Mathf.Epsilon)
                return route[0];

            float wrappedDistance = Mathf.Repeat(distance, routeLength);
            int segment = 0;
            while (segment < route.Length - 1 && distances[segment + 1] < wrappedDistance)
                segment++;
            float blend = Mathf.InverseLerp(distances[segment], distances[segment + 1], wrappedDistance);
            return Vector3.Lerp(route[segment], route[(segment + 1) % route.Length], blend);
        }

        private readonly struct Joint
        {
            private readonly Transform bone;
            private readonly Quaternion rest;
            private readonly Vector3 pitchAxis;

            public Joint(Transform bone, Vector3 axis)
            {
                this.bone = bone;
                rest = bone != null ? bone.localRotation : Quaternion.identity;
                pitchAxis = bone != null ? bone.parent.InverseTransformDirection(axis) : axis;
            }

            public void Apply(float angle)
            {
                if (bone != null)
                    bone.localRotation = Quaternion.AngleAxis(angle, pitchAxis) * rest;
            }
        }
    }
}
