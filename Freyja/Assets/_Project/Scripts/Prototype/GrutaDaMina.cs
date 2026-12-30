using System;
using System.Collections.Generic;
using Freyja.Environment;
using UnityEngine;
using UnityEngine.Rendering;

namespace Freyja.Prototype
{
    /// <summary>
    /// Spec 235: a gruta sob a ilha. Com o jogador dentro, mostra só o nível em que ele está, troca o céu por escuro,
    /// apaga o sol, envia as luzes da mina aos shaders e abre o enquadramento no lago. Ao sair, devolve tudo à ilha.
    /// Roda depois do ciclo de dia e noite, que regrava o ambiente a cada quadro.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class GrutaDaMina : MonoBehaviour
    {
        [Serializable]
        public struct Luz
        {
            public Vector3 posicao;
            public Color cor;
            public float alcance, forca;
            public int nivel;
            public string tipo;
        }

        [Serializable]
        public struct Zona
        {
            public string nome;
            public int nivel;
            public float enquadramento;
            public Vector2[] contorno;
        }

        const int MaximoDeLuzes = 24;   // GRUTA_LUZES em Gruta.cginc
        const int LuzesReais = 5;       // iluminam o jogador e os objetos com material comum
        const float TrocaDeNivel = -1.9f;
        const float Folga = .25f;

        [Tooltip("Limites locais da gruta inteira, dos dois níveis.")]
        public Bounds limites;
        public GameObject nivelDasEscoras, nivelDoLago, ligacoes;
        public LagoReflexo lago;
        public Luz[] luzes = Array.Empty<Luz>();
        public Zona[] zonas = Array.Empty<Zona>();
        public float alturaDaAgua = -5.85f, alturaDoTeto = -.35f;
        public Transform cascata;
        public Texture2D mapaDoLago;
        [Tooltip("Qualquer material com o shader Freyja/Gruta; serve de base para o contorno.")]
        public Material materialDaRocha;
        public Vector2 mapaCanto, mapaTamanho = Vector2.one;
        public int camadaDaMina = 11;
        public float enquadramento = 4.6f;
        public Color escuro = new Color(.006f, .009f, .014f);
        public Color ambienteEscoras = new Color(.085f, .080f, .088f), ambienteLago = new Color(.050f, .082f, .105f);
        public Color ambienteObjetos = new Color(.10f, .11f, .14f);
        public Color caustica = new Color(.16f, .62f, .60f);
        public Color corDaLanterna = new Color(1f, .78f, .52f);
        public float alcanceDaLanterna = 4.6f, forcaDaLanterna = .62f;
        [Range(0f, 1f), Tooltip("Pulsação dos veios. O roteiro pode elevar este valor nas manifestações.")]
        public float pulsacao = .35f;

        public bool Dentro { get; private set; }
        public int NivelAtual { get; private set; } = 1;

        // Spec 253: a mina abre às escuras. Sem os lampiões restam as duas saídas, os cristais do lago e um palmo em volta de Nilo.
        const float PassoDaLuz = .11f, TempoDoLampiao = .5f, UltimoLampiao = 9f, Penumbra = .16f;
        [Header("Às escuras (spec 253)")]
        public float alcanceNoEscuro = 2.3f;
        public float forcaNoEscuro = .30f;

        /// <summary>Os lampiões foram acesos. Quem apaga a mina é a M04, ao começar a partida.</summary>
        internal bool Acesa { get; private set; } = true;
        float acesaEm = -1000f;
        Vector3 alavanca;
        readonly List<(Renderer Peca, int Material, Color Cor, Color Brilho)> vidros = new List<(Renderer, int, Color, Color)>();
        MaterialPropertyBlock tinta;
        bool vidrosProntos;

        internal void Apagar()
        {
            Acesa = false;
            vidrosProntos = false;
        }

        /// <summary>Os lampiões acendem um a um, a partir da alavanca.</summary>
        /// <param name="jaAcesa">Partida retomada: sem a luz correr de lampião em lampião.</param>
        internal void Acender(Vector3 daqui, bool jaAcesa = false)
        {
            if (Acesa) return;
            Acesa = true;
            acesaEm = jaAcesa ? -1000f : Time.time;
            alavanca = daqui;
            vidrosProntos = false;
        }

        /// <summary>Quanto um lampião já acendeu, pela distância até a alavanca.</summary>
        internal static float Chama(float segundos, float distancia) =>
            Mathf.Clamp01((segundos - Mathf.Min(distancia * PassoDaLuz, UltimoLampiao - TempoDoLampiao)) / TempoDoLampiao);

        float ChamaEm(Vector3 lugar) => Acesa ? Chama(Time.time - acesaEm, Vector3.Distance(lugar, alavanca)) : 0f;
        float Clareou => Acesa ? Mathf.Clamp01((Time.time - acesaEm) / UltimoLampiao) : 0f;

        // O vidro dos lampiões brilha pelo material: apagado, fica escuro junto com a luz.
        void Vidros()
        {
            if (vidrosProntos) return;
            if (tinta == null)
            {
                tinta = new MaterialPropertyBlock();
                foreach (GameObject nivel in new[] { nivelDasEscoras, nivelDoLago })
                    if (nivel)
                        foreach (Renderer r in nivel.GetComponentsInChildren<Renderer>(true))
                        {
                            Material[] ms = r.sharedMaterials;
                            for (int i = 0; i < ms.Length; i++)
                                if (ms[i] && ms[i].name.Contains("Vidro_Ambar") && ms[i].HasProperty(Emissao))
                                    vidros.Add((r, i, ms[i].color, ms[i].GetColor(Emissao)));
                        }
            }
            foreach (var (peca, material, cor, brilho) in vidros)
            {
                if (!peca) continue;
                float chama = ChamaEm(peca.bounds.center);
                tinta.Clear();
                tinta.SetColor(CorDoVidro, Color.Lerp(cor * .12f, cor, chama));
                tinta.SetColor(Emissao, brilho * chama);
                peca.SetPropertyBlock(tinta, material);
            }
            vidrosProntos = !Acesa || Time.time - acesaEm > UltimoLampiao;
        }

        static readonly int Pos = Shader.PropertyToID("_GrutaPos"), Cor = Shader.PropertyToID("_GrutaCor"),
            Quantas = Shader.PropertyToID("_GrutaQuantas"), Nivel = Shader.PropertyToID("_GrutaNivel"),
            Agua = Shader.PropertyToID("_GrutaAgua"), Amb1 = Shader.PropertyToID("_GrutaAmbiente1"),
            Amb2 = Shader.PropertyToID("_GrutaAmbiente2"), Jogador = Shader.PropertyToID("_GrutaJogador"),
            Pulso = Shader.PropertyToID("_GrutaPulso"), Caustica = Shader.PropertyToID("_GrutaCaustica"),
            Mapa = Shader.PropertyToID("_GrutaMapa"), MapaLago = Shader.PropertyToID("_GrutaMapaLago"),
            Queda = Shader.PropertyToID("_GrutaQueda"), Mina = Shader.PropertyToID("_FreyjaMina"),
            Dia = Shader.PropertyToID("_GrutaDia"), Emissao = Shader.PropertyToID("_EmissionColor"), CorDoVidro = Shader.PropertyToID("_Color");

        readonly Vector4[] posicoes = new Vector4[MaximoDeLuzes], cores = new Vector4[MaximoDeLuzes];
        readonly List<int> proximas = new List<int>();
        readonly Light[] reais = new Light[LuzesReais];
        CaisPlayerController jogador;
        CaisCameraRig rig;
        Camera camera;
        CoastalDayNight relogio;
        CommandBuffer normais;
        Material matNormais;
        int contornoDe;
        Renderer[] corpo = Array.Empty<Renderer>();
        float claridade = 1f;
        static readonly Color Luar = new Color(.36f, .48f, .82f);
        Bounds seguro;
        bool registrado;
        float mostra1, mostra2, ordenarEm;

        // Estado da ilha a devolver na saída.
        CameraClearFlags fundoAntes;
        Color corDeFundoAntes, nevoaCorAntes;
        int mascaraAntes;
        LayerMask obstaculosAntes;
        float tamanhoAntes, nevoaDensAntes, solAntes;
        bool nevoaAntes;
        FogMode nevoaModoAntes;
        Light sol;

        void OnEnable()
        {
            seguro = new Bounds(transform.TransformPoint(limites.center), limites.size);
            seguro.Expand(2f);
            CaisSessionController.SafeVolumes.Add(seguro);
            registrado = true;
            Mostrar(false, false);
        }

        void OnDisable()
        {
            if (registrado) CaisSessionController.SafeVolumes.Remove(seguro);
            registrado = false;
            if (Dentro) Sair();
        }

        void LateUpdate()
        {
            if (!jogador) jogador = FindAnyObjectByType<CaisPlayerController>();
            if (!rig) rig = FindAnyObjectByType<CaisCameraRig>();
            if (!jogador || !rig || !rig.ViewCamera) return;
            camera = rig.ViewCamera;
            Vector3 local = transform.InverseTransformPoint(jogador.transform.position);
            bool agora = limites.Contains(local);
            if (agora && !Dentro) Entrar(local);
            else if (!agora && Dentro) Sair();
            if (!Dentro) return;

            if (NivelAtual == 1 && local.y < TrocaDeNivel - Folga) NivelAtual = 2;
            else if (NivelAtual == 2 && local.y > TrocaDeNivel + Folga) NivelAtual = 1;
            float passo = Time.deltaTime / .35f;
            mostra1 = Mathf.MoveTowards(mostra1, NivelAtual == 1 ? 1f : 0f, passo);
            mostra2 = Mathf.MoveTowards(mostra2, NivelAtual == 2 ? 1f : 0f, passo);
            Mostrar(mostra1 > 0f, mostra2 > 0f);

            Ambiente();
            Iluminar();
            Vidros();
            Enquadrar(local);
        }

        void Entrar(Vector3 local)
        {
            Dentro = true;
            NivelAtual = local.y < TrocaDeNivel ? 2 : 1;
            mostra1 = NivelAtual == 1 ? 1f : 0f;
            mostra2 = 1f - mostra1;
            fundoAntes = camera.clearFlags; corDeFundoAntes = camera.backgroundColor; mascaraAntes = camera.cullingMask;
            tamanhoAntes = rig.ExperimentalSize;
            // A ilha acima da gruta não encobre ninguém: sem isto a câmera desenharia o jogador como silhueta.
            obstaculosAntes = rig.ObstacleMask; rig.ObstacleMask = 0;
            nevoaAntes = RenderSettings.fog; nevoaCorAntes = RenderSettings.fogColor;
            nevoaDensAntes = RenderSettings.fogDensity; nevoaModoAntes = RenderSettings.fogMode;
            sol = RenderSettings.sun;
            if (sol) solAntes = sol.intensity;
            corpo = jogador.GetComponentsInChildren<Renderer>(true);
            camera.clearFlags = CameraClearFlags.SolidColor;
            contornoDe = 0;     // montado logo adiante, depois que o nível é ligado
            if (normais == null) normais = new CommandBuffer { name = "Contorno da gruta" };
            camera.AddCommandBuffer(CameraEvent.AfterDepthNormalsTexture, normais);
            Shader.SetGlobalFloat(Mina, 1f);
            Shader.SetGlobalTexture(MapaLago, mapaDoLago);
            Vector3 canto = transform.TransformPoint(new Vector3(mapaCanto.x, 0f, mapaCanto.y));
            Shader.SetGlobalVector(Mapa, new Vector4(canto.x, canto.z, 1f / mapaTamanho.x, 1f / mapaTamanho.y));
            Shader.SetGlobalVector(Agua, new Vector4(transform.position.y + alturaDaAgua, transform.position.y + alturaDoTeto, 0f, 0f));
            if (cascata) Shader.SetGlobalVector(Queda, cascata.position);
            ordenarEm = 0f;
        }

        void Sair()
        {
            Dentro = false;
            if (camera)
            {
                if (normais != null) camera.RemoveCommandBuffer(CameraEvent.AfterDepthNormalsTexture, normais);
                camera.clearFlags = fundoAntes; camera.backgroundColor = corDeFundoAntes; camera.cullingMask = mascaraAntes;
            }
            if (rig) { rig.ExperimentalSize = tamanhoAntes; rig.ObstacleMask = obstaculosAntes; }
            RenderSettings.fog = nevoaAntes; RenderSettings.fogColor = nevoaCorAntes;
            RenderSettings.fogDensity = nevoaDensAntes; RenderSettings.fogMode = nevoaModoAntes;
            if (sol) sol.intensity = solAntes;
            Shader.SetGlobalFloat(Mina, 0f);
            foreach (Light l in reais) if (l) l.enabled = false;
            Mostrar(false, false);
        }

        void Mostrar(bool escoras, bool doLago)
        {
            if (nivelDasEscoras && nivelDasEscoras.activeSelf != escoras) nivelDasEscoras.SetActive(escoras);
            if (nivelDoLago && nivelDoLago.activeSelf != doLago) nivelDoLago.SetActive(doLago);
            if (ligacoes && ligacoes.activeSelf != (escoras || doLago)) ligacoes.SetActive(escoras || doLago);
            if (lago) lago.enabled = doLago;
        }

        // Só a mina, o jogador e a interface: a ilha e o fundo do mar deixam de ser desenhados.
        // Refeito a cada quadro porque o pós-processo troca a camada dos personagens quando o ambiente escurece.
        void Mascara()
        {
            int mascara = 1 << camadaDaMina | LayerMask.GetMask("CaisPlayer", "UI", "TransparentFX", "Water");
            foreach (Renderer r in corpo) if (r) mascara |= 1 << r.gameObject.layer;
            camera.cullingMask = mascara;
            if (lago) lago.camadas = mascara & ~LayerMask.GetMask("UI", "TransparentFX", "Water");
        }

        // Objetos postos pelas missões (spec 243): não usam o shader da rocha, mas entram no contorno.
        readonly HashSet<Renderer> pecas = new HashSet<Renderer>();

        /// <summary>Põe um objeto num nível da mina: camada, visibilidade e contorno.</summary>
        internal void Acrescentar(GameObject peca, bool noLago)
        {
            peca.transform.SetParent((noLago ? nivelDoLago : nivelDasEscoras).transform, true);
            foreach (Transform t in peca.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = camadaDaMina;
            foreach (Renderer r in peca.GetComponentsInChildren<Renderer>(true)) pecas.Add(r);
            RefazerContorno();
        }

        /// <summary>Algo apareceu ou sumiu na mina.</summary>
        internal void RefazerContorno() => contornoDe = 0;

        // Refaz a textura de normais só com o que está à vista: os níveis ligados, a água e o jogador.
        void Contorno()
        {
            int estado = (mostra1 > 0f ? 1 : 0) | (mostra2 > 0f ? 2 : 0);
            if (estado == contornoDe) return;
            contornoDe = estado;
            if (!matNormais) matNormais = new Material(materialDaRocha) { hideFlags = HideFlags.DontSave };
            int passe = matNormais.FindPass("NORMAIS");
            matNormais.SetFloat("_SemRecorte", 1f);
            normais.Clear();
            normais.ClearRenderTarget(true, true, new Color(.5f, .5f, 1f, 1f));
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                if (r.forceRenderingOff || !r.enabled) continue;
                Material[] ms = r.sharedMaterials;
                // A água e a queda entram lisas, para a rocha de trás não riscar por cima delas.
                bool agua = (lago && r == lago.agua) || (ms[0] && ms[0].HasProperty("_Tipo") && ms[0].GetFloat("_Tipo") < .5f);
                for (int i = 0; i < ms.Length; i++)
                    if (agua) normais.DrawRenderer(r, matNormais, i, passe);
                    else if (ms[i] && ms[i].shader == matNormais.shader) normais.DrawRenderer(r, ms[i], i, passe);
                    else if (pecas.Contains(r)) normais.DrawRenderer(r, matNormais, i, passe);
            }
            foreach (Renderer r in corpo)
                if (r is SkinnedMeshRenderer) for (int i = 0; i < r.sharedMaterials.Length; i++) normais.DrawRenderer(r, matNormais, i, passe);
        }

        void Ambiente()
        {
            Mascara();
            Contorno();
            float geral = Mathf.Lerp(Penumbra, 1f, Clareou);
            RenderSettings.ambientMode = RenderSettings.ambientMode == AmbientMode.Skybox ? AmbientMode.Trilight : RenderSettings.ambientMode;
            RenderSettings.ambientSkyColor = RenderSettings.ambientEquatorColor = RenderSettings.ambientGroundColor =
                RenderSettings.ambientLight = ambienteObjetos * geral;
            RenderSettings.fog = false;
            if (sol) sol.intensity = 0f;
            camera.backgroundColor = escuro;
            // As duas saídas acompanham a hora da ilha: claras de dia, luar fraco à noite.
            if (!relogio) relogio = FindAnyObjectByType<CoastalDayNight>();
            float h = relogio ? relogio.Hour : 12f;
            claridade = Mathf.Lerp(.12f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5f, 7f, h)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(19.5f, 17.5f, h)));
            Shader.SetGlobalFloat(Dia, claridade);
            Shader.SetGlobalVector(Nivel, new Vector4(mostra1, mostra2, 0f, 0f));
            Shader.SetGlobalColor(Amb1, ambienteEscoras * geral);
            Shader.SetGlobalColor(Amb2, ambienteLago * geral);
            Shader.SetGlobalColor(Caustica, caustica);
            Shader.SetGlobalVector(Pulso, new Vector4(pulsacao, 0f, 0f, 0f));
            Vector3 peito = jogador.transform.position + Vector3.up;
            Shader.SetGlobalVector(Jogador, new Vector4(peito.x, peito.y, peito.z, 1.15f));
        }

        void Iluminar()
        {
            Vector3 centro = jogador.transform.position;
            if (Time.time >= ordenarEm)
            {
                ordenarEm = Time.time + .2f;
                proximas.Clear();
                bool espelho = lago && lago.ReflexoReal;   // com o reflexo real, os cristais do teto já aparecem na água
                for (int i = 0; i < luzes.Length; i++)
                    if (luzes[i].tipo == "teto" && espelho) continue;
                    else if (luzes[i].nivel == NivelAtual || (mostra1 > 0f && mostra2 > 0f)) proximas.Add(i);
                proximas.Sort((a, b) => Distancia(a, centro).CompareTo(Distancia(b, centro)));
            }

            int n = 0;
            if (LuzDeMina.jogadorTemLanterna)
            {
                Vector3 mao = centro + new Vector3(0f, 1.7f, 0f);
                posicoes[n] = new Vector4(mao.x, mao.y, mao.z, Mathf.Lerp(alcanceNoEscuro, alcanceDaLanterna, Clareou));
                cores[n++] = Linear(corDaLanterna, Mathf.Lerp(forcaNoEscuro, forcaDaLanterna, Clareou));
            }
            int real = 0;
            foreach (int i in proximas)
            {
                if (n >= MaximoDeLuzes) break;
                Luz l = luzes[i];
                if (l.tipo == "dia") l.cor = Color.Lerp(Luar, l.cor, claridade);
                float vida = Vida(l, i), nivel = l.nivel == 1 ? mostra1 : mostra2;
                Vector3 p = transform.TransformPoint(l.posicao);
                if (l.tipo == "lampiao") vida *= ChamaEm(p);
                posicoes[n] = new Vector4(p.x, p.y, p.z, l.alcance);
                cores[n++] = Linear(l.cor, l.forca * vida * nivel);
                if (real >= LuzesReais || l.tipo == "teto") continue;
                Light luz = LuzReal(real++);
                luz.transform.position = p;
                luz.color = l.cor; luz.range = l.alcance; luz.intensity = l.forca * vida * nivel * .9f;
                luz.enabled = true;
            }
            for (; real < LuzesReais; real++) if (reais[real]) reais[real].enabled = false;
            Shader.SetGlobalVectorArray(Pos, posicoes);
            Shader.SetGlobalVectorArray(Cor, cores);
            Shader.SetGlobalFloat(Quantas, n);
        }

        float Distancia(int i, Vector3 centro) => (transform.TransformPoint(luzes[i].posicao) - centro).sqrMagnitude;

        // Lampião treme de leve; cristais e veios respiram devagar, cada grupo no seu tempo.
        float Vida(Luz l, int i)
        {
            float t = Time.time;
            switch (l.tipo)
            {
                case "lampiao": return .93f + .07f * Mathf.PerlinNoise(t * 5.5f, i * 7.3f) * 2f;
                case "dia": return Mathf.Max(.3f, claridade);
                case "veio": return Mathf.Lerp(1f, .60f + .75f * (.5f + .5f * Mathf.Sin(t * 1.1f + i)), pulsacao);
                default: return .90f + .16f * Mathf.Sin(t * .8f + i * 1.7f) * Mathf.Lerp(.5f, 1.6f, pulsacao);
            }
        }

        static Vector4 Linear(Color c, float forca)
        {
            c = c.linear;
            return new Vector4(c.r * forca * 1.9f, c.g * forca * 1.9f, c.b * forca * 1.9f, 0f);
        }

        Light LuzReal(int i)
        {
            if (reais[i]) return reais[i];
            var luz = new GameObject("Luz próxima " + i).AddComponent<Light>();
            luz.transform.SetParent(transform, false);
            luz.type = LightType.Point; luz.shadows = LightShadows.None; luz.renderMode = LightRenderMode.ForcePixel;
            luz.cullingMask = ~0;
            return reais[i] = luz;
        }

        void Enquadrar(Vector3 local)
        {
            float tamanho = enquadramento;
            foreach (Zona z in zonas)
                if (z.nivel == NivelAtual && Contem(z.contorno, new Vector2(local.x, local.z))) { tamanho = z.enquadramento; break; }
            rig.ExperimentalSize = Mathf.MoveTowards(rig.ExperimentalSize, tamanho, Time.deltaTime * 1.6f);
        }

        internal static bool Contem(Vector2[] c, Vector2 p)
        {
            bool dentro = false;
            for (int i = 0, j = c.Length - 1; i < c.Length; j = i++)
                if (c[i].y > p.y != c[j].y > p.y && p.x < (c[j].x - c[i].x) * (p.y - c[i].y) / (c[j].y - c[i].y) + c[i].x) dentro = !dentro;
            return dentro;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(limites.center, limites.size);
            foreach (Luz l in luzes) { Gizmos.color = l.cor; Gizmos.DrawWireSphere(l.posicao, .25f); }
        }
    }
}
