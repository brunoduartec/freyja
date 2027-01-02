using System;
using System.Collections.Generic;
using Freyja.Audio;
using Freyja.Environment;
using Freyja.Prototype.Cinematics;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// Junta as missões da campanha (spec 243): lugares de agir, assuntos, contador, avisos e comemoração. Criado pelo
    /// <see cref="CinematicDirector"/>, vive na cena: reiniciar zera tudo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MissionBoard : MonoBehaviour
    {
        private const float BannerSeconds = 3.4f;

        private readonly List<MissionSpot> spots = new List<MissionSpot>();
        private readonly List<CampaignMission> missions = new List<CampaignMission>();

        internal CinematicDirector Scenes { get; private set; }
        internal IslandInterfacePanels Panels { get; private set; }
        internal CoastalDayNight Clock { get; private set; }
        internal CaisSessionController Session { get; private set; }
        internal IReadOnlyList<CampaignMission> Missions => missions;

        /// <summary>Menu aberto ou jogo sem o controle: o tempo dos desafios não corre.</summary>
        internal bool Paused => Session.IsModalOpen || !Session.IsCaptured;
        internal bool Running => missions.Exists(mission => mission.Running);

        internal string BannerTitle { get; private set; }
        internal string BannerDetail { get; private set; }
        internal float BannerAge => Time.unscaledTime - bannerAt;
        private float bannerAt = float.NegativeInfinity;

        internal void Init(CinematicDirector director, IslandInterfacePanels owner, CoastalDayNight time, CaisSessionController session)
        {
            Scenes = director;
            Panels = owner;
            Clock = time;
            Session = session;
            if (owner == null || owner.Dialogue == null || time == null)
            {
                enabled = false;
                return;
            }
            Open<LureMission>();
            Open<MineMission>();
            Open<VoiceMission>();
            Open<GutterMission>();
            Open<SluiceMission>();
            Open<PierMission>();
            Open<StepMission>();
            Open<CrossingMission>();
            Open<FeastMission>();
            Open<PumpMission>();
            Open<PhotoMission>();
            Open<FishingMission>();
            Open<Lighthouse>();
            Open<ChurchBell>();
            Open<HouseSearch>();
            Open<VillageChoices>();
            Open<IslandTouches>();
            Open<CompanionTasks>();
            Open<IslandNight>();
            Open<FirstRules>();
            Open<MemoryWalk>();
        }

        // A cena tem milhares de objetos: os nomes são lidos uma vez só, na primeira busca.
        private Dictionary<string, Transform> scenery;

        /// <summary>Um objeto da cena pelo nome, ligado ou não.</summary>
        internal Transform Locate(string name)
        {
            if (scenery == null)
            {
                scenery = new Dictionary<string, Transform>();
                foreach (Transform thing in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    scenery.TryAdd(thing.name, thing);
            }
            if (scenery.TryGetValue(name, out Transform found) && found != null) return found;
            Debug.LogError("Falta na cena: " + name);
            return null;
        }

        /// <summary>De vários objetos com este nome, o mais perto do lugar.</summary>
        internal static Transform Locate(string name, Vector3 near)
        {
            Transform best = null;
            foreach (Transform thing in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (thing.name == name && (best == null || (thing.position - near).sqrMagnitude < (best.position - near).sqrMagnitude)) best = thing;
            return best;
        }

        private void Open<T>() where T : CampaignMission
        {
            var mission = gameObject.AddComponent<T>();
            missions.Add(mission);
            mission.Join(this);
        }

        internal T Get<T>() where T : CampaignMission => missions.Find(mission => mission is T) as T;

        // Os objetos de pegar, pelo id do item. Fora da cena, já foi pego ou ainda não apareceu.
        private readonly Dictionary<string, GameObject> things = new Dictionary<string, GameObject>();

        internal void Track(string item, GameObject thing) => things[item] = thing;

        internal void Capture(SavedGame game)
        {
            var kept = new SavedPage(game, "objeto");
            foreach (var (item, thing) in things) kept.Write(item, !thing.activeSelf);
            foreach (CampaignMission mission in missions) mission.Capture(PageOf(game, mission));
        }

        /// <summary>Depois do caderno, da bolsa e da campanha, com Nilo já no lugar.</summary>
        internal void Restore(SavedGame game)
        {
            var kept = new SavedPage(game, "objeto");
            foreach (var (item, thing) in things) thing.SetActive(!kept.Is(item));
            foreach (CampaignMission mission in missions) mission.Restore(PageOf(game, mission));
        }

        private static SavedPage PageOf(SavedGame game, CampaignMission mission) => new SavedPage(game, mission.GetType().Name);

        internal MissionSpot Add(MissionSpot spot)
        {
            spots.Add(spot);
            return spot;
        }

        /// <summary>O lugar que oferece esta ação agora, onde quer que esteja, ou nulo.</summary>
        internal MissionSpot Offering(string label) => spots.Find(spot => spot.Label == label);

        /// <summary>O lugar de agir ao alcance, o mais à frente de quem joga.</summary>
        internal MissionSpot Nearest(Vector3 player, Vector3 forward, Func<Vector3, bool> clear, out float cost)
        {
            MissionSpot best = null;
            cost = float.PositiveInfinity;
            foreach (MissionSpot spot in spots)
            {
                Vector3 place = spot.Place;
                if ((place - player).sqrMagnitude > spot.Range * spot.Range || spot.Label == null) continue;
                float price = PlayerInteractionSelector.ConversationCost(player, forward, spot.Range, place);
                if (price >= cost || !spot.Reaching && !clear(place)) continue;
                best = spot;
                cost = price;
            }
            return best;
        }

        /// <summary>Os objetos dos pontos em volta, para o contorno fraco.</summary>
        internal void GatherHighlights(Vector3 player, List<HighlightCandidate> into)
        {
            foreach (MissionSpot spot in spots)
            {
                if (spot.Thing == null) continue;
                Vector3 place = spot.Place;
                if ((place - player).sqrMagnitude > NearbyHighlights.Range * NearbyHighlights.Range || spot.Label == null) continue;
                into.Add(new HighlightCandidate(spot.Thing(), place, true));
            }
        }

        /// <summary>Todos os lugares de que a dupla se afasta agora.</summary>
        internal void GatherQuiet(List<QuietZone> into)
        {
            foreach (CampaignMission mission in missions)
                if (mission.Quiet is QuietZone zone) into.Add(zone);
            if (Scenes.Crabs != null && Scenes.Crabs.Quiet is QuietZone shore) into.Add(shore);
        }

        internal bool Holds(string scene) => missions.Exists(mission => mission.Holds(scene));

        internal MissionMeter? Meter
        {
            get
            {
                foreach (CampaignMission mission in missions)
                    if (mission.Meter is MissionMeter meter) return meter;
                return null;
            }
        }

        internal CompanionHints.Hint HintFor(string lead)
        {
            foreach (CampaignMission mission in missions)
                if (mission.HintFor(lead) is CompanionHints.Hint hint) return hint;
            return null;
        }

        /// <summary>Desafio vencido: faixa dourada, acorde e faíscas no lugar. Espera a tela ficar livre.</summary>
        internal void Win(string title, string detail, Vector3 place) => wins.Enqueue((title, detail, place));

        private readonly Queue<(string Title, string Detail, Vector3 Place)> wins = new Queue<(string, string, Vector3)>();

        private void Update()
        {
            if (wins.Count == 0 || BannerVisible || Paused || Scenes.Staged) return;
            (string title, string detail, Vector3 place) = wins.Dequeue();
            BannerTitle = title;
            BannerDetail = detail;
            bannerAt = Time.unscaledTime;
            FreyjaAudio.Play("Vitoria", AudioBus.Effects, .75f, 0f);
            MissionBurst.Sparks(place + Vector3.up * .8f, 26);
        }

        internal bool BannerVisible => BannerTitle != null && BannerAge < BannerSeconds;
        internal float BannerShare => BannerAge / BannerSeconds;

        internal static void Sound(string key, float volume = .8f, float variation = .04f) =>
            FreyjaAudio.Play(key, AudioBus.Effects, volume, variation);
    }
}
