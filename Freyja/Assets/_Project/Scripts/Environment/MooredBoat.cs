using UnityEngine;

namespace Freyja.Environment
{
    public sealed class MooredBoat : MonoBehaviour
    {
        [SerializeField] private Material sea;
        [SerializeField, Range(0, 1)] private float tiltResponse = 1f;
        private Vector3 berth;
        private Quaternion heading;
        private float amplitude;

        internal Vector3 Berth => berth + BerthOffset;
        internal Vector3 BerthOffset { get; set; }
        internal Quaternion Heading => heading;
        internal float Amplitude => Shader.GetGlobalFloat(IslandEnvironment.Coast) > 0f
            ? amplitude * GlobalWindController.WaveScale : amplitude;

        private void Awake()
        {
            berth = transform.position;
            heading = transform.rotation;
            amplitude = sea.GetFloat("_WaveHeight");
        }

        private void LateUpdate()
        {
            SeaSwell.Float(transform, Berth, heading, Amplitude, Time.timeSinceLevelLoad, tiltResponse, Vector3.right);
        }
    }
}
