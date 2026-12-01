using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Freyja.Studio.ToolUse
{
    /// <summary>
    /// Reproduz um ToolUseTemplate num personagem humanoide: prende o prop à mão e toca o clip.
    /// O estado de execução fica neste componente; o asset do template não é alterado.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class ToolUseTemplatePlayer : MonoBehaviour
    {
        [SerializeField] private ToolUseTemplate template;
        [SerializeField] private bool playOnStart = true;

        private PlayableGraph graph;
        private GameObject propInstance;

        public ToolUseTemplate Template { get => template; set => template = value; }
        public GameObject PropInstance => propInstance;
        public bool IsPlaying => graph.IsValid() && graph.IsPlaying();

        private void Start()
        {
            if (playOnStart && template) Play();
        }

        public void Play()
        {
            Stop();
            if (!template)
            {
                Debug.LogWarning("ToolUseTemplatePlayer sem template em " + name + ".", this);
                return;
            }
            var animator = GetComponent<Animator>();
            propInstance = template.AttachProp(animator);
            var clipPlayable = AnimationPlayableUtilities.PlayClip(animator, template.Clip, out graph);
            if (!template.Clip.isLooping) clipPlayable.SetDuration(template.Clip.length);
        }

        public void Stop()
        {
            if (graph.IsValid()) graph.Destroy();
            if (propInstance)
            {
                if (Application.isPlaying) Destroy(propInstance);
                else DestroyImmediate(propInstance);
            }
            propInstance = null;
        }

        private void OnDisable() => Stop();
    }
}
