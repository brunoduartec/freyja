using System;
using System.Collections;
using System.Collections.Generic;
using Freyja.NpcScheduling.Unity;
using UnityEngine;

namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// As duas noites para jogar (spec 258), entre o pôr do sol e o galo. Lara e Breno dormem a bordo, a vila se tranca e
    /// Nilo anda só, de lanterna, com o relógio parado. A noite acaba quando ele se deita.
    /// </summary>
    internal sealed class IslandNight : CampaignMission
    {
        private const string LeadId = "noite";
        private const float CheckSeconds = .25f, FadeSeconds = .8f, CardSeconds = 1.6f, AutoSleepSeconds = 1.5f;
        // Partida retomada: as rotinas precisam nascer antes de sumir, e a tela ainda está escura neste quadro.
        private const int ResumeFrames = 10;
        private const int MineLayer = 11;
        private const string Joaquim = "Joaquim Neves";

        private static readonly Color Warm = new Color(1f, .76f, .44f), Dark = new Color(.003f, .005f, .008f, 1f);
        private static readonly Vector3 Ashore = PoliceDock.Lead, Boat = PoliceDock.Pier, Hut = new Vector3(399.7f, 3.29f, 93.9f),
            Garden = new Vector3(404.75f, 3.26f, 93.7f), MineMouth = new Vector3(407.7f, 19.3f, 36.3f),
            Cistern = new Vector3(412f, 10.3f, 8.9f), Sand = new Vector3(417f, 1.7f, -36f);

        private readonly List<GameObject> asleep = new List<GameObject>();
        private GrutaDaMina mine;
        private Light lantern;
        private GameObject guide, hat;
        private NpcActivityController host;
        private bool ran, sleeping;
        private NightLight lit;
        private int hideAtFrame = -1;
        private float nextCheck, startedAt, shade, cardAlpha;
        private GUIStyle card;

        /// <summary>Nilo está jogando a noite.</summary>
        internal bool Active { get; private set; }

        /// <summary>O próximo passo desta noite, para quem pede uma dica sem Lara nem Breno por perto.</summary>
        internal string Step => NightPlan.Lead(NightPlan.Next(Campaign.Day, Facts));

        protected override void Prepare()
        {
            mine = FindFirstObjectByType<GrutaDaMina>();
            Spot(Boat + Vector3.up * .5f, 3f, BedLabel, Sleep, reaching: true);
            Spot(HutPlace, 2.6f, BedLabel, Sleep, reaching: true);
            Spot(() => hat != null ? hat.transform.position : Sand, 2f, () => HatWaits ? "Pegar o chapéu" : null, TakeHat, reaching: true)
                .Thing = () => hat != null ? hat.transform : null;
        }

        private static Vector3 HutPlace() => BuildingReveal.Named(NightPlan.JoaquimHouse) is { } home
            ? home.transform.TransformPoint(home.EntryBounds.center) : Hut;

        private string BedLabel() => Active && !sleeping ? "Deitar até amanhecer" : null;

        // Começo e fim

        /// <summary>Chamada no escuro, depois das cenas do pôr do sol. Falso se a tela ainda está ocupada.</summary>
        internal bool Begin()
        {
            if (Active) return true;
            if (!NightPlan.Follows(Campaign.Day) || Scenes.IsPlaying || Board.Session.IsModalOpen) return false;
            Scenes.MarkPlayed("noite_" + Campaign.Day);
            Settle();
            if (Player.TryGetComponent(out CaisPlayerController walker)) walker.ResetTo(Ground(Ashore) + Vector3.up * .04f, Quaternion.identity);
            Board.Session.CameraRig.ResetView(0f);
            Hide();
            StartCoroutine(Fall());
            return true;
        }

        // O mundo da noite. Vale também para a partida retomada.
        private void Settle()
        {
            Active = true;
            sleeping = false;
            startedAt = Time.unscaledTime;
            Scenes.StopPatrol();
            Campaign.Police.Sleep();
            ran = Clock.AdvancesAutomatically;
            Clock.AdvancesAutomatically = false;
            Clock.SetHour(NightPlan.Hour);
            // O passo do dia já não vale; o de amanhã o substitui.
            Dialogue.CloseCampaignLeads();
            if (lantern == null) lantern = Lamp("Lanterna de Nilo", Player, new Vector3(.3f, 1.25f, .5f), 9f, 1.5f);
            Look();
        }

        private static Light Lamp(string name, Transform parent, Vector3 place, float range, float power)
        {
            Light light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = place;
            light.type = LightType.Point;
            light.color = Warm;
            light.range = range;
            light.intensity = power;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            light.cullingMask = ~(1 << MineLayer);
            return light;
        }

        private IEnumerator Fall()
        {
            Board.Session.SetModalOpen(true);
            shade = 1f;
            cardAlpha = 0f;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / FadeSeconds)
            {
                cardAlpha = t;
                yield return null;
            }
            cardAlpha = 1f;
            yield return new WaitForSecondsRealtime(CardSeconds);
            Board.Session.SetModalOpen(false);
            for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / FadeSeconds)
            {
                shade = cardAlpha = t;
                yield return null;
            }
            shade = cardAlpha = 0f;
            startedAt = Time.unscaledTime;
            Dialogue.Tell("A vila se trancou. Lara e Breno dormem a bordo." + (guide.activeSelf ? " Há uma luz acesa onde não devia." : ""));
        }

        private void Sleep()
        {
            if (!Active || sleeping) return;
            sleeping = true;
            StartCoroutine(Rest());
        }

        private IEnumerator Rest()
        {
            Board.Session.SetModalOpen(true);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / FadeSeconds)
            {
                shade = t;
                yield return null;
            }
            shade = 1f;
            Wake();
            Board.Session.SetModalOpen(false);
            Campaign.EndNight();
            // O escuro daqui fica até a virada trazer o dela.
            for (float limit = Time.unscaledTime + 6f; !Scenes.Staged && Time.unscaledTime < limit;) yield return null;
            yield return new WaitForSecondsRealtime(1f);
            shade = 0f;
        }

        // Todo mundo volta antes do galo: as rotinas precisam ver a meia-noite passar.
        private void Wake()
        {
            Active = sleeping = false;
            hideAtFrame = -1;
            foreach (GameObject resident in asleep)
                if (resident != null) resident.SetActive(true);
            asleep.Clear();
            if (host != null)
            {
                if (host.TryGetComponent(out IslandWaypointWalker walker)) walker.EndFollowing();
                host.EndSuspension();
                host = null;
            }
            if (lantern != null) lantern.enabled = false;
            if (guide != null) guide.SetActive(false);
            if (hat != null) hat.SetActive(false);
            Dialogue.SetLead(LeadId, null);
            Clock.AdvancesAutomatically = ran;
            // Na primeira manhã, quem os traz de volta é a cena do desembarque.
            if (Campaign.Day > 1) Campaign.Police.Reunite();
            if (Player.TryGetComponent(out CaisPlayerController nilo)) nilo.ResetTo(Ground(Ashore) + Vector3.up * .04f, Quaternion.identity);
        }

        // Quem dorme e quem não

        private void Hide()
        {
            hideAtFrame = -1;
            foreach (GameObject resident in Dialogue.Bodies())
            {
                if (!resident.activeInHierarchy || asleep.Contains(resident)) continue;
                asleep.Add(resident);
                resident.SetActive(false);
            }
            KeepJoaquim();
        }

        // Joaquim espera acordado, entre as mudas, onde a M04 o encontra.
        private void KeepJoaquim()
        {
            if (host == null)
            {
                Animator model = Dialogue.ResidentModel(Joaquim);
                host = model != null ? model.GetComponentInParent<NpcActivityController>() : null;
                if (host == null) return;
            }
            // A chuva pode ter soltado a rotina dele no meio da noite.
            if (!host.Suspended) host.Suspend("noite");
            if (Scenes.Staged || Dialogue.Partner == host.transform || Flat(host.transform.position, Garden) < 2f) return;
            if (!host.TryGetComponent(out IslandWaypointWalker walker)) return;
            walker.BeginFollowing(50);
            walker.PlaceAt(Garden, Quaternion.Euler(0f, 180f, 0f));
            walker.Halt();
        }

        /// <summary>A voz atrás da porta. Na segunda noite, da casa dos Marçal sai também a ordem que Caio guardou.</summary>
        internal void Knock(string house)
        {
            MissionBoard.Sound("Madeira_Ranger", .4f);
            if (Campaign.Day >= 2 && HouseAccess.SameHouse(house, NightPlan.OrderHouse) && Board.Get<PumpMission>().SlipOrder())
            {
                Look();
                return;
            }
            Dialogue.Announce(NightPlan.Behind(house, Campaign.Day, Campaign.IsDead));
        }

        // O caminho

        private NightFacts Facts
        {
            get
            {
                var tunnel = Board.Get<MineMission>();
                return new NightFacts
                {
                    Register = Dialogue.HasEntry(MineMission.Register),
                    Hat = Dialogue.Has(CrabHunt.HatId),
                    Plan = Dialogue.HasEntry(IslandDialogue.MinePlan),
                    Crowbar = Dialogue.Has(MineMission.Crowbar),
                    MineOpen = tunnel.MineOpen,
                    MineLit = tunnel.Lit,
                    Maura = Dialogue.HasEntry(MineMission.Maura),
                    Order = Dialogue.Has(PumpMission.Order),
                    Crank = Dialogue.Has(SluiceMission.Crank),
                    Receipt = Dialogue.Has(PhotoMission.Receipt),
                    Matched = Dialogue.HasEntry(PumpMission.Matched),
                    Canal = Dialogue.HasEntry(PumpMission.Canal),
                    Told = Dialogue.HasEntry(PumpMission.Joaquim)
                };
            }
        }

        private void Look()
        {
            NightFacts facts = Facts;
            Dialogue.SetLead(LeadId, NightPlan.Lead(NightPlan.Next(Campaign.Day, facts)));
            PlaceLight(NightPlan.LightFor(Campaign.Day, facts));
            if (HatWaits && hat == null) DropHat();
            if (hat != null) hat.SetActive(HatWaits);
        }

        private void PlaceLight(NightLight where)
        {
            if (guide == null)
            {
                guide = Put("Lampiao", Vector3.zero);
                var flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(flame.GetComponent<Collider>());
                flame.name = "Chama";
                flame.transform.position = Vector3.up * .3f;
                flame.transform.localScale = Vector3.one * .2f;
                flame.GetComponent<Renderer>().sharedMaterial = MissionBurst.Bright;
                flame.transform.SetParent(guide.transform, true);
                Light glow = Lamp("Luz", null, Vector3.up * 1.6f, 20f, 3.2f);
                glow.transform.SetParent(guide.transform, true);
            }
            guide.SetActive(where != NightLight.None);
            if (where == lit) return;
            lit = where;
            if (where != NightLight.None) guide.transform.position = Ground(where == NightLight.Cistern ? Cistern : MineMouth);
        }

        // O chapéu de Tomás

        private bool HatWaits => Active && Scenes.Crabs != null && Scenes.Crabs.HatLoose && !Dialogue.HasEntry(IslandDialogue.MinePlan);

        private void DropHat()
        {
            hat = Scenes.Crabs.Settings.DropHat(Ground(Sand) + Vector3.up * .05f);
            if (hat == null) return;
            MissionItem call = hat.AddComponent<MissionItem>();
            call.Player = Player;
            call.Ready = () => HatWaits;
        }

        private void TakeHat()
        {
            MissionBoard.Sound("Bolsa");
            Scenes.Crabs.FindHat();
            Look();
        }

        private void Update()
        {
            if (!Active || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + CheckSeconds;
            if (hideAtFrame >= 0)
            {
                if (Time.frameCount < hideAtFrame) return;
                Hide();
            }
            if (sleeping) return;
            // Dentro da mina, quem ilumina é a própria gruta.
            lantern.enabled = mine == null || !mine.Dentro;
            KeepJoaquim();
            Look();
            // O roteiro automático não tem o que fazer no escuro.
            if (CaisSessionController.Unattended && shade <= 0f && Time.unscaledTime - startedAt >= AutoSleepSeconds && !Scenes.Staged) Sleep();
        }

        // Partida guardada

        internal override void Capture(SavedPage page)
        {
            page.Write("acordado", Active);
            page.Write("relogio", ran);
        }

        internal override void Restore(SavedPage page)
        {
            if (!page.Is("acordado") || !NightPlan.Follows(Campaign.Day)) return;
            Settle();
            ran = page.Is("relogio");
            hideAtFrame = Time.frameCount + ResumeFrames;
        }

        internal override IEnumerable<(string Name, Action Go)> Rehearsals
        {
            get
            {
                yield return ("Noite: começar agora (Dia 1 ou 2; feche o painel)", () => StartCoroutine(Uncovered(() => Begin())));
                yield return ("Noite: deitar (feche o painel)", () => StartCoroutine(Uncovered(Sleep)));
            }
        }

        // O próprio painel do F3 conta como janela aberta, e a noite não começa por baixo de uma.
        private IEnumerator Uncovered(Action go)
        {
            while (Board.Session.IsModalOpen) yield return null;
            go();
        }

        private void OnGUI()
        {
            if (shade <= 0f || Event.current.type != EventType.Repaint) return;
            // Atrás da virada do dia, para o cartão dela aparecer sobre este escuro.
            GUI.depth = -99;
            IslandUiArt.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(Dark.r, Dark.g, Dark.b, shade));
            if (cardAlpha <= 0f) return;
            card ??= new GUIStyle { font = IslandUiArt.Serif, alignment = TextAnchor.MiddleCenter };
            card.fontSize = Mathf.RoundToInt(Screen.height * .09f);
            Color ivory = IslandUiArt.Ivory;
            card.normal.textColor = IslandUiArt.Tone(new Color(ivory.r, ivory.g, ivory.b, cardAlpha));
            GUI.Label(new Rect(0f, Screen.height * .4f, Screen.width, Screen.height * .2f), Campaign.Day == 1 ? "Primeira noite" : "Segunda noite", card);
        }
    }
}
