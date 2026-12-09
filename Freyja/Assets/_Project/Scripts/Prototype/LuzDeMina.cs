using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Protótipo rústico da spec 183: com o jogador dentro dos limites desta mina, a luz do céu e do sol
    /// some e uma névoa escura esconde o fundo da galeria; o lampião vira a luz principal. Roda depois do
    /// ciclo de dia e noite (LateUpdate), que regrava o ambiente a cada quadro, e devolve a névoa ao sair.
    /// </summary>
    public sealed class LuzDeMina : MonoBehaviour
    {
        public Color ambiente = new Color(.04f, .036f, .032f);
        public Color nevoa = new Color(.02f, .016f, .013f);
        public float densidade = .2f;

        Bounds limites; Transform jogador; bool dentro;
        bool fogAntes; Color corAntes; float densAntes; FogMode modoAntes; float solAntes;

        void OnEnable()
        {
            var rs = GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            limites = rs[0].bounds; foreach (var r in rs) limites.Encapsulate(r.bounds); limites.Expand(1f);
        }

        void LateUpdate()
        {
            if (!jogador) { var p = FindAnyObjectByType<CaisPlayerController>(); if (p) jogador = p.transform; else return; }
            bool agora = limites.Contains(jogador.position);
            if (agora && !dentro)
            {
                fogAntes = RenderSettings.fog; corAntes = RenderSettings.fogColor; densAntes = RenderSettings.fogDensity; modoAntes = RenderSettings.fogMode;
                if (RenderSettings.sun) solAntes = RenderSettings.sun.intensity;
            }
            if (!agora && dentro)
            {
                RenderSettings.fog = fogAntes; RenderSettings.fogColor = corAntes; RenderSettings.fogDensity = densAntes; RenderSettings.fogMode = modoAntes;
            }
            dentro = agora;
            Shader.SetGlobalFloat("_FreyjaMina", dentro ? 1 : 0);
            if (!dentro) return;
            RenderSettings.ambientSkyColor = RenderSettings.ambientEquatorColor = RenderSettings.ambientGroundColor = ambiente;
            if (RenderSettings.sun) RenderSettings.sun.intensity = 0;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogColor = nevoa; RenderSettings.fogDensity = densidade;
            var cam = Camera.main; if (cam && cam.clearFlags == CameraClearFlags.Skybox) { cam.backgroundColor = nevoa; }
        }

        void OnDisable()
        {
            Shader.SetGlobalFloat("_FreyjaMina", 0);
            if (!dentro) return;
            RenderSettings.fog = fogAntes; RenderSettings.fogColor = corAntes; RenderSettings.fogDensity = densAntes; RenderSettings.fogMode = modoAntes;
            dentro = false;
        }
    }
}
