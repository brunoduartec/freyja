using Freyja.Audio;
using Freyja.Environment;
using Freyja.Prototype.Cinematics;
using UnityEngine;

namespace Freyja.Prototype
{
    /// <summary>
    /// A possessão cresce com o dia, como no teste 3D: ao meio-dia ouve-se um grito ao longe, e dali em diante a pessoa
    /// tem trancos curtos, mais frequentes no fim da tarde. Não escreve no caderno nem vale como prova.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PossessionSigns : MonoBehaviour
    {
        internal const float Noon = 12f, Late = 15f;
        private const float CheckSeconds = .5f;
        // Mais perto que isto, o grito não seria "ao longe": espera Nilo se afastar.
        private const float Away = 18f;
        private const float InSight = 30f;

        private CinematicDirector scenes;
        private CampaignDirector campaign;
        private IslandInterfacePanels panels;
        private CoastalDayNight clock;
        private Animator body;
        private Renderer skin;
        private int stage;
        private float nextCheck, nextJolt, jolt, joltSeconds;

        internal void Init(CinematicDirector director, CampaignDirector owner, IslandInterfacePanels panel, CoastalDayNight time)
        {
            scenes = director;
            campaign = owner;
            panels = panel;
            clock = time;
        }

        /// <summary>0 de manhã e à noite, 1 depois do meio-dia, 2 no fim da tarde.</summary>
        internal static int StageAt(float hour) => hour < Noon || hour >= CoastalDayNight.DayEnd ? 0 : hour < Late ? 1 : 2;

        /// <summary>Quanto dura um tranco e o intervalo mais curto até o próximo, em segundos.</summary>
        internal static (float Length, float Pause) Fit(int stage) => stage > 1 ? (.5f, 1.4f) : (.34f, 3f);

        private static string Heard(int day) => "longe_" + day;

        private void Update()
        {
            if (Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + CheckSeconds;
                Look();
            }
            if (body == null) return;
            jolt -= Time.deltaTime;
            if ((nextJolt -= Time.deltaTime) > 0f) return;
            var (length, pause) = Fit(stage);
            jolt = joltSeconds = length;
            nextJolt = length + pause + Random.value * 2.5f;
        }

        private void Look()
        {
            stage = clock == null || panels == null || panels.Dialogue == null || panels.Player == null ||
                campaign.Day > Campaign.LastDay || campaign.CuredToday || scenes.Staged ? 0 : StageAt(clock.Hour);
            Animator now = stage == 0 ? null : panels.Dialogue.ResidentModel(Campaign.Possessed(campaign.Day));
            if (now != null && (!now.isHuman || !now.isActiveAndEnabled)) now = null;
            if (now != body)
            {
                body = now;
                skin = now != null ? now.GetComponentInChildren<SkinnedMeshRenderer>() : null;
                jolt = 0f;
            }
            if (body == null || scenes.HasPlayed(Heard(campaign.Day)) || !scenes.Quiet) return;
            Vector3 way = body.transform.position - panels.Player.position;
            if (way.sqrMagnitude < Away * Away) return;
            scenes.MarkPlayed(Heard(campaign.Day));
            Camera view = Camera.main;
            float pan = view != null ? Vector3.Dot(view.transform.right, way.normalized) * .6f : 0f;
            FreyjaAudio.Play("Grito_Longe", AudioBus.Effects, Mathf.Lerp(.8f, .45f, Mathf.InverseLerp(Away, 90f, way.magnitude)), 0f, pan);
            panels.Dialogue.Tell($"Um grito ao longe, perto de: {IslandDialogue.PlaceNear(body.transform.position)}. Todos fingem que não ouviram.");
        }

        // Só com o corpo à vista: fora do quadro o Animator não reescreve os ossos, e o giro se acumularia.
        private void LateUpdate()
        {
            if (body == null || jolt <= 0f || Time.deltaTime <= 0f || skin == null || !skin.isVisible || skin.forceRenderingOff) return;
            if ((body.transform.position - panels.Player.position).sqrMagnitude > InSight * InSight) return;
            float swell = Mathf.Sin(Mathf.Clamp01(jolt / joltSeconds) * Mathf.PI);
            PossessedBody.Pose(body, body.transform, 0f, .8f * swell, swell);
        }
    }
}
