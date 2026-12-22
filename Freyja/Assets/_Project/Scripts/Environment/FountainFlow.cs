using UnityEngine;

namespace Freyja.Environment
{
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class FountainFlow : MonoBehaviour
    {
        private static readonly int FlowStart = Shader.PropertyToID("_FlowStart");
        [SerializeField] private Transform player;
        [SerializeField, Min(1f)] private float startDistance = 7f;
        private MeshRenderer water;
        private MaterialPropertyBlock properties;

        private void Awake()
        {
            water = GetComponent<MeshRenderer>();
            properties = new MaterialPropertyBlock();
            SetStartTime(float.MaxValue);
        }

        private void OnWillRenderObject()
        {
            // A vista panorâmica do menu também enquadra o largo.
            if (properties == null || Camera.current != Camera.main) return;
            if (player && (player.position - transform.position).sqrMagnitude > startDistance * startDistance)
                return;

            SetStartTime(Time.time);
            properties = null;
        }

        private void SetStartTime(float time)
        {
            water.GetPropertyBlock(properties);
            properties.SetFloat(FlowStart, time);
            water.SetPropertyBlock(properties);
        }
    }
}
