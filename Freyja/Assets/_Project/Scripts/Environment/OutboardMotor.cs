using Freyja.Prototype;
using UnityEngine;
using UnityEngine.Rendering;

namespace Freyja.Environment
{
    /// <summary>
    /// Motor de popa do bote dos três (248). Está no casco em todas as cenas: funciona no hotel e, depois do tiro, segue
    /// parado, com o rombo na capota e fumaça, até o conserto. Usa os tufos das chaminés (242).
    /// </summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(210)]
    public sealed class OutboardMotor : MonoBehaviour
    {
        // Topo do espelho de popa no eixo do bote dos visitantes (Z: proa).
        private static readonly Vector3 Transom = new Vector3(0f, .62f, -1.83f);
        private static readonly int Flow = Shader.PropertyToID("_Fluxo"), Blow = Shader.PropertyToID("_Blow");
        private const int OutlinePass = 2;

        [SerializeField] private Transform body, tiller, vent;
        [SerializeField] private GameObject damage;
        [SerializeField] private Material smoke;

        private MeshRenderer plume;
        private Mesh puffs;
        private Material ink;
        private MaterialPropertyBlock block;
        private CommandBuffer outline;
        private Camera view;
        private float volume, target, from = -1e6f, until = -1e6f, fold, kick;

        /// <summary>Gira: o corpo treme e a cana fica na mão de quem pilota.</summary>
        public bool Running { get; set; }

        /// <summary>Cana erguida, para alguém sentar no banco da popa.</summary>
        public bool Folded { get; set; }

        public bool Broken
        {
            get => damage.activeSelf;
            set { if (damage.activeSelf != value) damage.SetActive(value); }
        }

        /// <summary>Vento forte que só esta fumaça sente, em metros percorridos na vida de um tufo.</summary>
        public Vector3 Gale { get; set; }

        /// <summary>O rombo do tiro, de onde sai a fumaça.</summary>
        public Vector3 Vent => transform.TransformPoint(.217f, .426f, -.34f);
        /// <summary>Punho da cana de leme.</summary>
        public Vector3 Grip => transform.TransformPoint(-.294f, .32f, .355f);
        /// <summary>Puxador da partida, na frente da capota.</summary>
        public Vector3 Cord => body.TransformPoint(.03f, .43f, .1f);

        /// <param name="bow">Para onde aponta a proa, no eixo do casco.</param>
        public static OutboardMotor Mount(Transform hull, Vector3 bow)
        {
            var made = Instantiate(Resources.Load<OutboardMotor>("Hotel248/Motor"), hull);
            made.name = "Motor de popa";
            // A malha do motor faz parte do barco. Este componente controla fumaça e partida.
            foreach (Renderer part in made.GetComponentsInChildren<Renderer>(true)) part.enabled = false;
            Quaternion ahead = Quaternion.LookRotation(bow);
            made.transform.SetLocalPositionAndRotation(ahead * Transom, ahead);
            foreach (Transform part in made.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = hull.gameObject.layer;
            return made;
        }

        /// <param name="amount">0 a 1.</param>
        /// <param name="already">Segundos de fumaça que já estão no ar.</param>
        public void Smoke(float amount, float already = 0f)
        {
            if (amount > 0f && target <= 0f)
            {
                from = Time.timeSinceLevelLoad - already;
                until = 1e6f;
                if (already > 0f) volume = amount;
            }
            else if (amount <= 0f && target > 0f) until = Time.timeSinceLevelLoad;
            target = amount;
        }

        /// <summary>O tiro acertou.</summary>
        public void Hit()
        {
            Running = false;
            Broken = true;
            kick = 1f;
            Smoke(1f, 1.1f);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime, now = Time.timeSinceLevelLoad;
            fold = Mathf.MoveTowards(fold, Folded ? 1f : 0f, dt * 3f);
            kick *= Mathf.Exp(-dt * 6f);
            float shiver = Running ? Mathf.Sin(now * 71f) * .5f : 0f;
            body.localRotation = Quaternion.Euler(shiver * .8f - kick * 9f * Mathf.Cos(now * 38f), 0f, shiver + kick * 6f * Mathf.Sin(now * 31f));
            tiller.localRotation = body.localRotation * Quaternion.Euler(-84f * fold, 0f, 0f);
            Drift(now, dt);
        }

        private void Drift(float now, float dt)
        {
            volume = Mathf.MoveTowards(volume, target > 0f ? target : volume, dt * .6f);
            bool alive = smoke != null && now < until + smoke.GetFloat("_Life") && volume > 0f;
            if (!alive)
            {
                if (plume != null) plume.enabled = false;
                outline?.Clear();
                return;
            }
            if (plume == null) Light();
            plume.transform.position = Vent;
            block.SetVector(Flow, new Vector4(from, until, volume, .37f));
            plume.SetPropertyBlock(block);
            ink.SetVector(Blow, Gale);
            plume.enabled = true;
            // O contorno da câmera não conhece os tufos. Desenhar só quando o bote aparece.
            outline.Clear();
            if (!plume.forceRenderingOff && view != null && (view.cullingMask & 1 << plume.gameObject.layer) != 0)
                outline.DrawRenderer(plume, ink, 0, OutlinePass);
        }

        private void Light()
        {
            ink = new Material(smoke) { hideFlags = HideFlags.DontSave };
            puffs = ChimneySmoke.BuildPuffs(new Bounds(Vector3.up, new Vector3(6f, 4f, 6f)));
            block = new MaterialPropertyBlock();
            var made = new GameObject("Fumaça do motor") { layer = gameObject.layer };
            made.transform.SetParent(transform, false);
            made.AddComponent<MeshFilter>().sharedMesh = puffs;
            plume = made.AddComponent<MeshRenderer>();
            plume.sharedMaterial = ink;
            plume.shadowCastingMode = ShadowCastingMode.Off;
            plume.receiveShadows = false;
            plume.lightProbeUsage = LightProbeUsage.Off;
            plume.reflectionProbeUsage = ReflectionProbeUsage.Off;
            plume.forceRenderingOff = body.GetComponent<Renderer>().forceRenderingOff;
            outline = new CommandBuffer { name = "Contorno da fumaça do motor" };
            view = Camera.main;
            if (view != null) view.AddCommandBuffer(CameraEvent.AfterDepthNormalsTexture, outline);
        }

        private void OnDisable() => outline?.Clear();

        private void OnDestroy()
        {
            if (view != null && outline != null) view.RemoveCommandBuffer(CameraEvent.AfterDepthNormalsTexture, outline);
            outline?.Release();
            if (ink != null) Destroy(ink);
            if (puffs != null) Destroy(puffs);
        }
    }
}
