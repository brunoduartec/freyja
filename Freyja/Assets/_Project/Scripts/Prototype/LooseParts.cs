using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Freyja.Prototype
{
    /// <summary>
    /// Movimento secundário de saias, cabelos e mochila: atrasam e balançam de leve quando o corpo anda.
    /// Um objeto só cuida de todos, sem componente no personagem: as cópias das cinemáticas entram sozinhas.
    /// </summary>
    [DefaultExecutionOrder(470)] // depois da animação, das mãos e das cenas
    internal sealed partial class LooseParts : MonoBehaviour
    {
        private const float ScanSeconds = 1f, ViewHeight = 30f, Drag = 1.2f, Inertia = .5f;

        private sealed class Wearer
        {
            public SkinnedMeshRenderer Skin;
            public Built Built;
            public Transform[] Bones; // um por parte
            public LooseTracker[] Trackers;
            public LooseSpring[] Pitch, Roll, Bob;
            public bool Moving;
        }

        private readonly List<Wearer> wearers = new List<Wearer>();
        private readonly HashSet<SkinnedMeshRenderer> known = new HashSet<SkinnedMeshRenderer>();
        // Por malha de origem e pela própria cópia, que é o que os clones trazem.
        private readonly Dictionary<Mesh, Built> meshes = new Dictionary<Mesh, Built>();
        private float nextScan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var host = new GameObject("Partes soltas") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(host);
            host.AddComponent<LooseParts>();
        }

        private void OnEnable() => SceneManager.sceneLoaded += Loaded;
        private void OnDisable() => SceneManager.sceneLoaded -= Loaded;
        private void OnDestroy()
        {
            // As cópias não pertencem à cena: sem isto, cada sessão do Editor deixaria as suas na memória.
            foreach (Built built in new HashSet<Built>(meshes.Values))
                if (built != null) Destroy(built.Mesh);
        }

        private void Loaded(Scene scene, LoadSceneMode mode) => nextScan = 0f;

        private void LateUpdate()
        {
            Camera view = Camera.main;
            if (view == null) return;
            if (Time.unscaledTime >= nextScan)
            {
                nextScan = Time.unscaledTime + ScanSeconds;
                Scan(view);
            }
            float dt = Time.deltaTime;
            if (!(dt > 0f)) return; // pausa: fica como está
            foreach (Wearer wearer in wearers)
            {
                if (wearer.Skin == null || wearer.Skin.sharedMesh != wearer.Built.Mesh) continue;
                if (wearer.Skin.isVisible && Near(view, wearer.Skin.bounds.center)) Move(wearer, dt);
                else if (wearer.Moving) Rest(wearer);
            }
        }

        // Quanto do mundo cabe na altura da tela, na distância do personagem.
        private static bool Near(Camera view, Vector3 point) => ViewHeight >= 2f * (view.orthographic
            ? view.orthographicSize
            : Vector3.Distance(view.transform.position, point) * Mathf.Tan(view.fieldOfView * .5f * Mathf.Deg2Rad));

        private void Scan(Camera view)
        {
            wearers.RemoveAll(w => w.Skin == null || w.Skin.sharedMesh != w.Built.Mesh);
            known.RemoveWhere(s => s == null);
            foreach (SkinnedMeshRenderer skin in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
            {
                Mesh mesh = skin.sharedMesh;
                if (mesh == null || known.Contains(skin) || !Near(view, skin.bounds.center)) continue;
                var animator = skin.GetComponentInParent<Animator>();
                if (animator == null || !animator.isHuman) continue;
                bool fresh = !meshes.TryGetValue(mesh, out Built built);
                if (fresh)
                {
                    Material material = skin.sharedMaterial;
                    // O material leva o nome do modelo; nas malhas do Blender, a malha também.
                    if (material == null || !Models.TryGetValue(material.name, out Part[] parts) &&
                        !Models.TryGetValue(mesh.name.Replace("Mesh", ""), out parts))
                    {
                        known.Add(skin);
                        continue;
                    }
                    meshes[mesh] = null; // se a montagem falhar, não tenta de novo a cada segundo
                    meshes[mesh] = built = Build(skin, animator, parts);
                    if (built != null) meshes[built.Mesh] = built;
                }
                known.Add(skin);
                // Montar custa: um modelo por quadro, e a busca continua no seguinte.
                if (fresh) nextScan = 0f;
                if (built == null)
                {
                    if (fresh) return;
                    continue;
                }
                skin.sharedMesh = built.Mesh;
                var wearer = new Wearer
                {
                    Skin = skin, Built = built,
                    Bones = new Transform[built.Swings.Length],
                    Trackers = new LooseTracker[built.Swings.Length],
                    Pitch = new LooseSpring[built.Swings.Length],
                    Roll = new LooseSpring[built.Swings.Length],
                    Bob = new LooseSpring[built.Swings.Length]
                };
                Transform[] bones = skin.bones;
                for (int i = 0; i < wearer.Bones.Length; i++) wearer.Bones[i] = bones[built.Swings[i].Bone];
                Rest(wearer); // a cópia de um clone chega com os pesos do original
                wearers.Add(wearer);
                if (fresh) return;
            }
        }

        private static void Rest(Wearer wearer)
        {
            for (int i = 0; i < wearer.Built.Swings.Length; i++)
            {
                wearer.Trackers[i].Reset();
                wearer.Pitch[i] = wearer.Roll[i] = wearer.Bob[i] = default;
            }
            for (int i = 0; i < wearer.Built.Mesh.blendShapeCount; i++) wearer.Skin.SetBlendShapeWeight(i, 0f);
            wearer.Moving = false;
        }

        private static void Move(Wearer wearer, float dt)
        {
            wearer.Moving = true;
            for (int i = 0; i < wearer.Built.Swings.Length; i++)
            {
                Swing swing = wearer.Built.Swings[i];
                Transform bone = wearer.Bones[i];
                if (bone == null) continue;
                Part part = swing.Part;
                if (!wearer.Trackers[i].Track(bone.TransformPoint(swing.Local), dt, out Vector3 speed, out Vector3 push))
                    wearer.Pitch[i] = wearer.Roll[i] = wearer.Bob[i] = default;
                Vector3 right = bone.TransformDirection(swing.Right), forward = bone.TransformDirection(swing.Forward);
                // Quem anda arrasta a ponta para trás; quem arranca ou freia a faz balançar.
                float swingPerMetre = Inertia * Mathf.Rad2Deg / part.Length;
                wearer.Pitch[i].Step(Drag * Vector3.Dot(speed, forward), swingPerMetre * Vector3.Dot(push, forward),
                    part.Hertz, part.Damping, -part.Front, part.Back, dt);
                wearer.Roll[i].Step(-Drag * Vector3.Dot(speed, right), -swingPerMetre * Vector3.Dot(push, right),
                    part.Hertz, part.Damping, -part.Side, part.Side, dt);
                Set(wearer.Skin, swing.Shape, wearer.Pitch[i].Value, part.Back, part.Front);
                Set(wearer.Skin, swing.Shape + 2, wearer.Roll[i].Value, part.Side, part.Side);
                if (part.Kind != Kind.Pack) continue;
                // A mochila ainda quica: 1 é o curso inteiro para baixo.
                wearer.Bob[i].Step(0f, Vector3.Dot(push, bone.TransformDirection(swing.Up)) * 60f, part.Hertz, part.Damping, -1f, 1f, dt);
                Set(wearer.Skin, swing.Shape + 4, wearer.Bob[i].Value, 1f, 1f);
            }
        }

        // Um par de formas por eixo: a positiva e a negativa.
        private static void Set(SkinnedMeshRenderer skin, int shape, float value, float positive, float negative)
        {
            skin.SetBlendShapeWeight(shape, Mathf.Clamp01(value / positive) * 100f);
            skin.SetBlendShapeWeight(shape + 1, Mathf.Clamp01(-value / negative) * 100f);
        }
    }
}
