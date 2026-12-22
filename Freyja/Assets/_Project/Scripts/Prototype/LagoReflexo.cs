using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Spec 235: reflexo real do lago. Uma câmera espelhada no plano da água desenha só a gruta e o jogador,
    /// numa textura pequena e em ritmo próprio. Desligado (ou em qualidade baixa), o shader usa as faixas de luz calculadas.
    /// </summary>
    public sealed class LagoReflexo : MonoBehaviour
    {
        public enum Modo { Automatico, Alto, Leve }

        public Modo modo = Modo.Automatico;
        public Renderer agua;
        [Tooltip("O teto da gruta: fora do enquadramento do jogo, mas visível na água.")]
        public Renderer[] soNoReflexo = System.Array.Empty<Renderer>();
        public int largura = 512, altura = 256;
        [Range(5, 60)] public int vezesPorSegundo = 30;
        [HideInInspector] public LayerMask camadas = 1 << 11;

        static readonly int Textura = Shader.PropertyToID("_GrutaReflexo"), Ligado = Shader.PropertyToID("_GrutaReflexoLigado"),
            Espelho = Shader.PropertyToID("_GrutaEspelho");

        Camera espelho;
        RenderTexture alvo;
        float proximo;

        /// <summary>Automático usa o reflexo real a partir da qualidade High.</summary>
        public bool ReflexoReal => modo == Modo.Alto || (modo == Modo.Automatico && QualitySettings.pixelLightCount >= 2);

        void OnEnable()
        {
            proximo = 0f;
            Teto(false);
            Camera.onPreCull += Refletir;
        }

        void OnDisable()
        {
            Camera.onPreCull -= Refletir;
            Shader.SetGlobalFloat(Ligado, 0f);
            Shader.SetGlobalFloat(Espelho, 0f);
            if (espelho) Destroy(espelho.gameObject);
            if (alvo) { alvo.Release(); Destroy(alvo); }
            espelho = null; alvo = null;
        }

        void Teto(bool visivel)
        {
            foreach (Renderer r in soNoReflexo) if (r) r.forceRenderingOff = !visivel;
        }

        void Refletir(Camera vista)
        {
            if (!agua || vista == espelho || vista != Camera.main) return;
            bool real = ReflexoReal && agua.isVisible;
            Shader.SetGlobalFloat(Ligado, ReflexoReal && alvo ? 1f : 0f);
            if (!real || Time.unscaledTime < proximo) return;
            proximo = Time.unscaledTime + 1f / vezesPorSegundo;
            if (!alvo) alvo = new RenderTexture(largura, altura, 16) { name = "Reflexo do lago", filterMode = FilterMode.Point };
            if (!espelho)
            {
                espelho = new GameObject("Câmera do reflexo") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
                espelho.enabled = false;
                espelho.targetTexture = alvo;
            }

            float y = agua.bounds.max.y;
            Matrix4x4 reflexao = Matrix4x4.identity;
            reflexao.m11 = -1f; reflexao.m13 = 2f * y;
            espelho.clearFlags = CameraClearFlags.SolidColor;
            espelho.backgroundColor = vista.backgroundColor * .5f;
            espelho.cullingMask = camadas;
            espelho.orthographic = vista.orthographic;
            espelho.orthographicSize = vista.orthographicSize;
            espelho.nearClipPlane = vista.nearClipPlane; espelho.farClipPlane = vista.farClipPlane;
            espelho.transform.position = reflexao.MultiplyPoint(vista.transform.position);
            espelho.worldToCameraMatrix = vista.worldToCameraMatrix * reflexao;
            espelho.projectionMatrix = vista.projectionMatrix;

            bool antes = GL.invertCulling;
            GL.invertCulling = !antes;
            Shader.SetGlobalFloat(Espelho, 1f);
            Teto(true);
            espelho.Render();
            Teto(false);
            Shader.SetGlobalFloat(Espelho, 0f);
            GL.invertCulling = antes;
            Shader.SetGlobalTexture(Textura, alvo);
            Shader.SetGlobalFloat(Ligado, 1f);
        }
    }
}
