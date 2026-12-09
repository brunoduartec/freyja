using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// Mina da spec 183: com o jogador dentro dos limites desta mina, a luz do céu e do sol some e uma névoa
    /// escura esconde o fundo da galeria; os lampiões e uma luz fraca junto ao jogador iluminam o caminho.
    /// Roda depois do ciclo de dia e noite (LateUpdate), que regrava o ambiente a cada quadro, e devolve a
    /// névoa e o sol ao sair. A luz do jogador é a futura lanterna (ideia no backlog): por ora está sempre acesa.
    /// </summary>
    public sealed class LuzDeMina : MonoBehaviour
    {
        public Color ambiente = new Color(.018f, .016f, .015f);
        public Color nevoa = new Color(.02f, .016f, .013f);
        public float densidade = .26f;
        /// <summary>Se o jogador tem a lanterna. Quando a regra da lanterna for aprovada, a coleta liga isto.</summary>
        public static bool jogadorTemLanterna = true;
        public Color corLanterna = new Color(1f, .8f, .55f);
        public float alcanceLanterna = 5.5f, intensidadeLanterna = 1.2f;

        Bounds limites; Transform jogador; bool dentro; Light lanterna;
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
                if (RenderSettings.sun) RenderSettings.sun.intensity = solAntes;
            }
            dentro = agora;
            Lanterna(dentro && jogadorTemLanterna);
            Shader.SetGlobalFloat("_FreyjaMina", dentro ? 1 : 0);
            if (!dentro) return;
            RenderSettings.ambientSkyColor = RenderSettings.ambientEquatorColor = RenderSettings.ambientGroundColor = ambiente;
            if (RenderSettings.sun) RenderSettings.sun.intensity = 0;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogColor = nevoa; RenderSettings.fogDensity = densidade;
            var cam = Camera.main; if (cam && cam.clearFlags == CameraClearFlags.Skybox) { cam.backgroundColor = nevoa; }
        }

        void Lanterna(bool acesa)
        {
            if (!lanterna && acesa)
            {
                lanterna = new GameObject("Lanterna do jogador").AddComponent<Light>();
                lanterna.transform.SetParent(jogador, false);
                lanterna.transform.localPosition = new Vector3(.25f, 1.25f, .35f);
                lanterna.type = LightType.Point; lanterna.shadows = LightShadows.None;
            }
            if (!lanterna) return;
            lanterna.color = corLanterna; lanterna.range = alcanceLanterna; lanterna.intensity = intensidadeLanterna;
            lanterna.enabled = acesa;
        }

        void OnDisable()
        {
            Shader.SetGlobalFloat("_FreyjaMina", 0);
            if (lanterna) lanterna.enabled = false;
            if (!dentro) return;
            RenderSettings.fog = fogAntes; RenderSettings.fogColor = corAntes; RenderSettings.fogDensity = densAntes; RenderSettings.fogMode = modoAntes;
            if (RenderSettings.sun) RenderSettings.sun.intensity = solAntes;
            dentro = false;
        }
    }
}
