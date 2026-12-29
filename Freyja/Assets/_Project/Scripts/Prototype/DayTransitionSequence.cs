using System;
using System.Collections;
using System.Collections.Generic;
using Freyja.Environment;
using Freyja.Prototype.Cinematics;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Freyja.Prototype
{
    /// <summary>
    /// Virada do dia (spec 221, FR-006 e FR-007): escurece, mostra a vítima quando houver, anuncia "Novo dia"
    /// e aproxima a câmera da janela do galinheiro com o galo cantando. Não decide quem morre nem quem é possuído.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DayTransitionSequence : MonoBehaviour
    {
        [Serializable]
        private struct Victim
        {
            public string Name;
            public GameObject Model;
            public Material Skin;
        }

        private static readonly int IdleState = Animator.StringToHash("Galo_Idle");
        private static readonly int CrowState = Animator.StringToHash("Galo_Canto");
        private static readonly Color Night = new Color(.003f, .005f, .008f, 1f);

        [SerializeField] private CaisSessionController session;
        [SerializeField] private CoastalDayNight clock;

        [Header("Galo")]
        [SerializeField] private Animator rooster;
        [SerializeField] private Material possessedOutline;
        [SerializeField] private AudioSource voice;
        [SerializeField] private AudioClip crow;
        [SerializeField] private AudioClip possessedCrow;

        [Header("Câmera do amanhecer")]
        [SerializeField] private Transform wideView;
        [SerializeField] private Transform closeView;
        [SerializeField, Range(10f, 70f)] private float wideFov = 45f;
        [SerializeField, Range(10f, 70f)] private float closeFov = 32f;

        [Header("Corpo")]
        [SerializeField] private Victim[] victims = Array.Empty<Victim>();
        [SerializeField] private AnimationClip fallenPose;
        [SerializeField] private Transform[] bodySpots = Array.Empty<Transform>();
        [SerializeField] private Material blood;
        [SerializeField, Min(.1f)] private float poolRadius = .8f;
        [SerializeField] private Vector3 bodyCameraOffset = new Vector3(2.4f, 1.9f, -2.6f);
        [SerializeField, Range(10f, 70f)] private float bodyFov = 42f;

        [Header("Horas")]
        [SerializeField, Range(0f, 24f)] private float bodyHour = 20f;
        [SerializeField, Range(0f, 24f)] private float dawnHour = 6.4f;
        [SerializeField, Range(0f, 24f)] private float wakeHour = 8f;

        [Header("Duração em segundos")]
        [SerializeField, Min(.05f)] private float fadeSeconds = .7f;
        [SerializeField, Min(0f)] private float endCardSeconds = .9f;
        [SerializeField, Min(0f)] private float bodySeconds = 1.7f;
        [SerializeField, Min(0f)] private float deathCardSeconds = 1.4f;
        [SerializeField, Min(0f)] private float newDayCardSeconds = 1f;
        [SerializeField, Min(.1f)] private float zoomSeconds = 2.4f;
        [SerializeField, Min(0f)] private float crowDelay = .9f;
        [SerializeField, Min(0f)] private float crowSeconds = 2.9f;

        private readonly List<Renderer> absent = new List<Renderer>();
        private Action finished;
        private SkinnedMeshRenderer outline;
        private GameObject body;
        private GameObject pool;
        private PlayableGraph bodyGraph;
        private GUIStyle card;
        private string label = string.Empty;
        private float labelAlpha;
        private float shade;
        private float cardTop;
        private bool recapture;
        private bool holdsSession;
        private bool dawnOnly;
        private bool endInBlack;

        public bool IsPlaying { get; private set; }
        // Lidos pelo diretor de áudio: luto quando há vítima, tensão quando há possessão (spec 228).
        internal bool HasVictim { get; private set; }
        internal bool Possessed { get; private set; }

        public string RandomVictim() =>
            victims.Length == 0 ? null : victims[UnityEngine.Random.Range(0, victims.Length)].Name;

        /// <param name="victimName">Nome cadastrado em <c>victims</c>, ou nulo quando ninguém morreu.</param>
        /// <param name="possessed">O amanhecer traz uma possessão: galo com contorno vermelho e som arrepiante.</param>
        /// <returns>Falso se outra tela estiver aberta ou se a vítima não estiver cadastrada.</returns>
        public bool Play(string victimName = null, bool possessed = false, Action onFinished = null,
            bool endInBlack = false)
        {
            if (!CanPlay) return false;

            Victim victim = default;
            if (victimName != null)
            {
                victim = Array.Find(victims, entry => entry.Name == victimName);
                if (victim.Model == null || fallenPose == null || bodySpots.Length == 0)
                {
                    Debug.LogError($"Virada do dia: vítima, pose ou ponto do corpo ausente ({victimName}).", this);
                    return false;
                }
            }

            HasVictim = victimName != null;
            Possessed = possessed;
            Begin(onFinished);
            dawnOnly = false;
            this.endInBlack = endInBlack;
            StartCoroutine(Run(victim, victimName != null, possessed));
            return true;
        }

        // A morte da madrugada em que os três chegam (spec 252). Falas sobre a tela preta e o que o clarão mostra.
        private const float ScreamAt = .5f, DoubtAt = 2.1f, AnswerAt = 3.7f, FlashAt = 5f;
        private const string Doubt = "Isso foi gente?", Answer = "Foi.";
        private const string SailorLabel = "Um marinheiro morreu";
        private AudioSource scream;
        private GameObject shadow;
        private Material shadowInk, sailorCloth;
        private float voices = -1f;

        /// <summary>Só o galo, a partir do escuro e sem "Novo dia": encerra a abertura do Dia 1 (spec 222).</summary>
        /// <param name="death">Antes do galo, o grito e o marinheiro morto na vila (spec 252).</param>
        public bool PlayDawn(bool possessed, Action onFinished = null, bool endInBlack = false, bool death = false)
        {
            if (!CanPlay) return false;
            HasVictim = false;
            Possessed = possessed;
            Begin(onFinished);
            dawnOnly = true;
            this.endInBlack = endInBlack;
            shade = 1f;
            labelAlpha = 0f;
            StartCoroutine(death ? RunArrivalDeath(possessed) : RunDawn(possessed));
            return true;
        }

        private IEnumerator RunArrivalDeath(bool possessed)
        {
            // Sem corpo cadastrado o grito ainda se ouve, e o dia segue.
            bool staged = victims.Length > 0 && victims[0].Model != null && fallenPose != null && bodySpots.Length > 0;
            yield return new WaitForSeconds(ScreamAt);
            Scream();
            for (voices = ScreamAt; voices < FlashAt; voices += Time.deltaTime) yield return null;
            voices = -1f;
            if (staged)
            {
                // O marinheiro ainda não tem modelo próprio: é o corpo de Raul, de bruços e com outra roupa.
                Victim sailor = victims[0];
                if (sailor.Skin != null) sailor.Skin = sailorCloth = new Material(sailor.Skin) { color = new Color(.42f, .5f, .62f) };
                ShowBody(sailor);
                StandOver(sailor.Model);
                // Dois clarões: no primeiro há alguém de pé; no segundo, ninguém.
                yield return Animate(.08f, t => shade = 1f - t * .85f);
                yield return new WaitForSeconds(.5f);
                yield return Animate(.12f, t => shade = .15f + t * .85f);
                yield return new WaitForSeconds(.45f);
                RemoveShadow();
                yield return Animate(bodySeconds + fadeSeconds, t =>
                {
                    shade = 1f - Mathf.SmoothStep(0f, 1f, t * 4f) * .9f;
                    if (pool != null) pool.transform.localScale = Vector3.one * Mathf.Lerp(.6f, 1f, t);
                });
                yield return Animate(fadeSeconds * .6f, t => shade = Mathf.Max(shade, t));
                RemoveBody();
            }
            cardTop = .4f;
            label = SailorLabel;
            yield return Animate(fadeSeconds * .5f, t => labelAlpha = t);
            yield return new WaitForSeconds(deathCardSeconds);
            yield return Animate(fadeSeconds * .5f, t => labelAlpha = 1f - t);
            yield return RunDawn(possessed);
        }

        private void Scream()
        {
            var clip = Resources.Load<AudioClip>("Hotel248/Grito");
            if (clip == null) return;
            if (scream == null)
            {
                scream = gameObject.AddComponent<AudioSource>();
                scream.playOnAwake = false;
                scream.spatialBlend = 0f;
            }
            scream.PlayOneShot(clip, .8f * Freyja.Audio.FreyjaAudio.EffectsVolume);
        }

        // Uma silhueta sem rosto ao lado do corpo. Não pode parecer nenhum dos suspeitos.
        private void StandOver(GameObject model)
        {
            Transform spot = body.transform;
            Vector3 side = Quaternion.LookRotation(Vector3.ProjectOnPlane(bodyCameraOffset, Vector3.up)) * new Vector3(.35f, 0f, -1.1f);
            Vector3 place = BloodPool.OnGround(spot.position + spot.rotation * side, spot.position.y, session.CameraRig.ObstacleMask);
            Vector3 toward = Vector3.ProjectOnPlane(spot.position - place, Vector3.up);
            shadow = Instantiate(model, place, toward.sqrMagnitude > .01f ? Quaternion.LookRotation(toward) : spot.rotation);
            shadow.name = "Vulto";
            shadowInk = new Material(blood != null ? blood : victims[0].Skin) { color = Color.black, mainTexture = null };
            foreach (Renderer part in shadow.GetComponentsInChildren<Renderer>()) part.sharedMaterial = shadowInk;
            Animator animator = shadow.GetComponentInChildren<Animator>();
            animator.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>("Hotel248/Elenco");
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            animator.Update(0f);
        }

        private void RemoveShadow()
        {
            if (shadow != null) Destroy(shadow);
            if (shadowInk != null) Destroy(shadowInk);
            shadow = null;
            shadowInk = null;
        }

        /// <summary>Pula o que falta do galo e entrega o mesmo estado final. Vale só na abertura.</summary>
        public void SkipDawn()
        {
            if (!IsPlaying || !dawnOnly) return;
            StopAllCoroutines();
            if (voice != null) voice.Stop();
            if (scream != null) scream.Stop();
            voices = -1f;
            labelAlpha = 0f;
            if (body != null) shade = 1f;
            RemoveBody();
            StartCoroutine(Finish());
        }

        private bool CanPlay => !IsPlaying && isActiveAndEnabled && session != null && session.IsInitialized &&
            !session.IsModalOpen && session.CameraRig != null && clock != null && rooster != null && wideView != null &&
            closeView != null;

        private void Begin(Action onFinished)
        {
            finished = onFinished;
            recapture = session.IsCaptured;
            session.SetModalOpen(true);
            IsPlaying = holdsSession = true;
        }

        private IEnumerator Run(Victim victim, bool death, bool possessed)
        {
            label = "O dia terminou";
            cardTop = .4f;
            yield return Animate(fadeSeconds, t => shade = labelAlpha = t);
            yield return new WaitForSeconds(endCardSeconds);

            if (death)
            {
                ShowBody(victim);
                yield return Animate(fadeSeconds * .5f, t => labelAlpha = 1f - t);
                float shown = fadeSeconds + bodySeconds;
                yield return Animate(shown, t =>
                {
                    shade = 1f - Mathf.SmoothStep(0f, 1f, t * shown / fadeSeconds);
                    if (pool != null) pool.transform.localScale = Vector3.one * Mathf.Lerp(.6f, 1f, t);
                });
                yield return Animate(fadeSeconds * .6f, t => shade = t);
                RemoveBody();
                label = $"{victim.Name} morreu";
                yield return Animate(fadeSeconds * .5f, t => labelAlpha = t);
                yield return new WaitForSeconds(deathCardSeconds);
            }

            yield return Animate(fadeSeconds * .5f, t => labelAlpha = 1f - t);
            label = "Novo dia";
            cardTop = .1f; // No céu, sem cobrir o galinheiro.
            yield return RunDawn(possessed);
        }

        private IEnumerator RunDawn(bool possessed)
        {
            clock.PreviewHour = dawnHour;
            SetOutline(possessed);
            rooster.Play(IdleState, 0, 0f);
            Frame(0f, true);
            float card = dawnOnly ? 0f : 1f;
            yield return Animate(fadeSeconds, t => { labelAlpha = t * card; shade = 1f - t; });
            if (!dawnOnly) yield return new WaitForSeconds(newDayCardSeconds);

            bool sang = false;
            float length = Mathf.Max(zoomSeconds, crowDelay + crowSeconds);
            for (float time = 0f; time < length; time += Time.deltaTime)
            {
                labelAlpha = card * (1f - Mathf.Clamp01(time / .5f));
                Frame(Mathf.SmoothStep(0f, 1f, time / zoomSeconds), false);
                if (!sang && time >= crowDelay)
                {
                    sang = true;
                    Crow(possessed);
                }
                yield return null;
            }

            yield return Finish();
        }

        private IEnumerator Finish()
        {
            float from = shade;
            yield return Animate(fadeSeconds * .6f, t => shade = Mathf.Lerp(from, 1f, t));
            yield return AdvanceCalendar();
            ReleaseSession();
            // A abertura faz a própria entrada no cais, sem revelar a câmera de jogo entre planos.
            if (!endInBlack) yield return Animate(fadeSeconds, t => shade = 1f - t);

            IsPlaying = false;
            Action callback = finished;
            finished = null;
            callback?.Invoke();
        }

        // As rotinas só aceitam um dia novo se virem o relógio passar pela meia-noite. Cada hora precisa durar
        // um quadro inteiro para ser lida por elas.
        private IEnumerator AdvanceCalendar()
        {
            if (clock.Hour >= wakeHour)
            {
                clock.SetHour(23.99f);
                yield return null;
                yield return null;
                clock.SetHour(0f);
                yield return null;
                yield return null;
            }
            clock.SetHour(wakeHour);
        }

        private static IEnumerator Animate(float seconds, Action<float> apply)
        {
            for (float time = 0f; time < seconds; time += Time.deltaTime)
            {
                apply(Mathf.SmoothStep(0f, 1f, time / seconds));
                yield return null;
            }
            apply(1f);
        }

        private void Crow(bool possessed)
        {
            rooster.Play(CrowState, 0, 0f);
            AudioClip clip = possessed ? possessedCrow : crow;
            if (voice != null && clip != null) voice.PlayOneShot(clip);
        }

        private void Frame(float progress, bool cut)
        {
            CaisCameraRig rig = session.CameraRig;
            rig.ShowConversation(Vector3.Lerp(wideView.position, closeView.position, progress),
                Quaternion.Slerp(wideView.rotation, closeView.rotation, progress), Mathf.Lerp(wideFov, closeFov, progress));
            if (cut) rig.Tick(1f);
        }

        private void ShowBody(Victim victim)
        {
            Transform spot = bodySpots[UnityEngine.Random.Range(0, bodySpots.Length)];
            clock.PreviewHour = bodyHour;
            // Ninguém por perto: o corpo aparece sozinho, mesmo num ponto por onde passam moradores.
            foreach (var character in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
            {
                if (character.forceRenderingOff) continue;
                character.forceRenderingOff = true;
                absent.Add(character);
            }
            body = Instantiate(victim.Model, spot.position, spot.rotation);
            body.name = "Corpo da vítima";
            if (victim.Skin != null)
                foreach (Renderer part in body.GetComponentsInChildren<Renderer>()) part.sharedMaterial = victim.Skin;
            Animator animator = body.GetComponentInChildren<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            bodyGraph = PlayableGraph.Create("Corpo da vítima");
            var pose = AnimationClipPlayable.Create(bodyGraph, fallenPose);
            pose.SetTime(fallenPose.length);
            pose.SetSpeed(0d);
            pose.SetApplyFootIK(false); // A pose não tem alvos de pé. Com IK, as pernas dobram sob o corpo.
            AnimationPlayableOutput.Create(bodyGraph, "Pose", animator).SetSourcePlayable(pose);
            bodyGraph.Play();
            bodyGraph.Evaluate(0f);

            RestOnGround(animator);
            Vector3 focus = animator.GetBoneTransform(HumanBodyBones.Hips).position;
            Vector3 chest = Vector3.Lerp(focus, animator.GetBoneTransform(HumanBodyBones.Head).position, .6f);
            if (blood != null)
            {
                pool = BloodPool.Create(new Vector3(chest.x, spot.position.y, chest.z), poolRadius, blood,
                    session.CameraRig.ObstacleMask);
                pool.transform.localScale = Vector3.one * .6f;
            }
            // O capim alto esconderia a poça.
            foreach (CoastalGrass grass in FindObjectsByType<CoastalGrass>(FindObjectsSortMode.None))
            {
                var clearing = new GameObject("Clareira").AddComponent<GrassExclusionVolume>();
                clearing.transform.SetParent(body.transform, false);
                clearing.transform.position = chest;
                clearing.Configure(grass, Vector3.zero, new Vector3(poolRadius * 2.1f, 2f, poolRadius * 2.1f));
            }
            Vector3 eye = focus + spot.rotation * bodyCameraOffset;
            session.CameraRig.ShowConversation(eye, Quaternion.LookRotation(focus - eye), bodyFov);
            session.CameraRig.Tick(1f);
        }

        // Inclina o corpo conforme o chão sob cabeça, pés e mãos e o ergue se alguma ponta ainda afundar.
        private void RestOnGround(Animator animator)
        {
            const float clearance = .07f;
            LayerMask ground = session.CameraRig.ObstacleMask;
            Vector3 Bone(HumanBodyBones bone) => animator.GetBoneTransform(bone).position;
            Vector3 Ground(Vector3 point) => BloodPool.OnGround(point, body.transform.position.y, ground);

            Vector3 feet = (Bone(HumanBodyBones.LeftFoot) + Bone(HumanBodyBones.RightFoot)) * .5f;
            Vector3 along = Ground(Bone(HumanBodyBones.Head)) - Ground(feet);
            Vector3 across = Ground(Bone(HumanBodyBones.LeftHand)) - Ground(Bone(HumanBodyBones.RightHand));
            Vector3 normal = Vector3.Cross(along, across).normalized;
            if (normal.y < 0f) normal = -normal;
            Vector3 hips = Bone(HumanBodyBones.Hips);
            Quaternion tilt = Quaternion.FromToRotation(body.transform.up, normal);
            body.transform.SetPositionAndRotation(hips + tilt * (body.transform.position - hips), tilt * body.transform.rotation);

            float lift = float.NegativeInfinity;
            foreach (HumanBodyBones bone in new[] { HumanBodyBones.Head, HumanBodyBones.LeftHand, HumanBodyBones.RightHand,
                         HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.Hips })
                lift = Mathf.Max(lift, Ground(Bone(bone)).y + clearance - Bone(bone).y);
            body.transform.position += Vector3.up * lift;
        }

        private void RemoveBody()
        {
            RemoveShadow();
            if (sailorCloth != null) Destroy(sailorCloth);
            sailorCloth = null;
            if (bodyGraph.IsValid()) bodyGraph.Destroy();
            BloodPool.Remove(pool);
            pool = null;
            if (body != null) Destroy(body);
            body = null;
            foreach (Renderer character in absent)
                if (character != null) character.forceRenderingOff = false;
            absent.Clear();
        }

        private void SetOutline(bool visible)
        {
            if (visible && outline == null && possessedOutline != null)
            {
                var source = rooster.GetComponentInChildren<SkinnedMeshRenderer>();
                outline = new GameObject("Contorno da possessão").AddComponent<SkinnedMeshRenderer>();
                outline.transform.SetParent(source.transform, false);
                outline.sharedMesh = source.sharedMesh;
                outline.bones = source.bones;
                outline.rootBone = source.rootBone;
                outline.localBounds = source.localBounds;
                outline.sharedMaterial = possessedOutline;
                outline.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                outline.receiveShadows = false;
            }
            if (outline != null) outline.gameObject.SetActive(visible);
        }

        private void ReleaseSession()
        {
            if (!holdsSession) return;
            holdsSession = false;
            SetOutline(false);
            if (clock != null) clock.PreviewHour = null;
            if (session == null) return;
            if (session.CameraRig != null) session.CameraRig.EndConversation();
            session.SetModalOpen(false, recapture);
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            RemoveBody();
            ReleaseSession();
            IsPlaying = false;
            finished = null;
            shade = labelAlpha = 0f;
            voices = -1f;
        }

        private void OnGUI()
        {
            if (!IsPlaying || Event.current.type != EventType.Repaint) return;
            GUI.depth = -100;
            if (shade > 0f)
                IslandUiArt.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(Night.r, Night.g, Night.b, shade));
            if (voices >= 0f)
            {
                CinematicSubtitles.Draw("Breno", Doubt, voices - DoubtAt, 1.4f);
                CinematicSubtitles.Draw("Lara", Answer, voices - AnswerAt, 1.2f);
            }
            if (labelAlpha <= 0f) return;

            card ??= new GUIStyle { font = IslandUiArt.Serif, alignment = TextAnchor.MiddleCenter };
            card.fontSize = Mathf.RoundToInt(Screen.height * .115f);
            float offset = Mathf.Max(1f, Screen.height * .004f);
            var area = new Rect(0f, Screen.height * cardTop, Screen.width, Screen.height * .2f);
            card.normal.textColor = IslandUiArt.Tone(new Color(Night.r, Night.g, Night.b, labelAlpha * .7f));
            GUI.Label(new Rect(area.x + offset, area.y + offset, area.width, area.height), label, card);
            Color ivory = IslandUiArt.Ivory;
            card.normal.textColor = IslandUiArt.Tone(new Color(ivory.r, ivory.g, ivory.b, labelAlpha));
            GUI.Label(area, label, card);
        }
    }
}
