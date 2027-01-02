using System.Collections.Generic;
using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
using Freyja.Prototype.Cinematics;
using Freyja.Prototype.Missions;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Freyja.Prototype
{
    public sealed partial class IslandDialogue : MonoBehaviour
    {
        [SerializeField] private CaisSessionController session;
        [SerializeField] private Transform player;
        [SerializeField] private IslandInventory inventory;
        [SerializeField] private Transform nuno;
        [SerializeField] private Transform luana;
        [SerializeField] private Transform ivo;
        [SerializeField, Min(1f)] private float talkDistance = 2.5f;
        private readonly List<NpcActivityController> pausedRoutines = new List<NpcActivityController>();

        private enum EntryId
        {
            None, NextBoat, Helena, BlueRibbon, IvoDeparture, Celina, CaioSentAway, RosaCrossedNames, CaioLizard,
            RosaGarden, MauroMessage, LizardInHand, CaioNotMine, RosaAfterCure, SaraOnLuana, HelenaOnIvo, CrabPlea, HatOrigin,
            RescueCount, SunsetWarning, Aboard, IvoListed, LandingRule, BoatDelay, IvoLunch, ColdLunch, RibbonAtHome, CaioTired, CaioAdmits, VillageBelief, LizardCalms, NunoNumbers, LidiaOnNuno,
            DalvaOnRosa, CaioOnRosa, IvoOnVoice, OsvaldoHeardIvo, DudaOnSara, HelenaCovers, HelenaAdmits, DudaOnMauro, ElisaOnMauro, LuanaCovers,
            LuanaAdmits, OsvaldoOnIvo, SailorDeath, FourOutside, ArturOnRosa, BiaOnNuno, LuanaOnRita, JoanaOnRita, MarinaOnRita
        }
        private enum EntryKind { Depoimento, Observação }

        private sealed class Topic
        {
            public readonly string Question;
            public readonly string Answer;
            public readonly EntryId Entry;
            public readonly EntryKind Kind;
            /// <summary>Id da cinematic que libera a pergunta; nulo, sempre disponível.</summary>
            public readonly string Scene;
            /// <summary>Id do registro do caderno que libera a pergunta; nulo, sempre disponível.</summary>
            public readonly string Clue;
            /// <summary>Outra condição para a pergunta aparecer; nulo, sempre disponível.</summary>
            public readonly System.Func<bool> When;
            /// <summary>Encerra a conversa e faz isto, em vez de responder.</summary>
            public System.Action Do;
            /// <summary>Acontece junto com a resposta, sem encerrar a conversa.</summary>
            public System.Action Then;
            /// <summary>Entrega algo junto com a resposta. Devolve o aviso que aparece sob ela, ou nulo.</summary>
            public System.Func<string> Hand;
            /// <summary>Id do registro de um assunto de missão, no lugar de <see cref="Entry"/>.</summary>
            public string Record;
            public bool FromMission;
            public string FollowUp;
            /// <summary>A mesma resposta sem o jeito da pessoa, para quando ela está possuída; nulo, vale <see cref="Answer"/> (spec 250).</summary>
            public string Plain;
            public bool Familiar;

            public Topic(string question, string answer, EntryId entry = EntryId.None,
                EntryKind kind = EntryKind.Depoimento, string scene = null, string clue = null,
                System.Func<bool> when = null)
            {
                Question = question;
                Answer = answer;
                Entry = entry;
                Kind = kind;
                Scene = scene;
                Clue = clue;
                When = when;
            }
        }

        private sealed class Resident
        {
            public readonly Transform Anchor;
            public readonly string Name;
            public readonly string Portrait;
            public readonly string Greeting;
            public readonly Topic[] Topics;
            /// <summary>Saudação que muda com a história; nula ou sem texto, vale a de sempre.</summary>
            public System.Func<string> Mood;

            public Resident(Transform anchor, string name, string portrait, string greeting, params Topic[] topics)
            {
                Anchor = anchor;
                Name = name;
                Portrait = portrait;
                Greeting = greeting;
                Topics = topics;
            }
        }

        private Resident[] residents;
        private OpeningSequence pierConversation;
        internal IslandInterfacePanels PierPanels { private get; set; }
        internal Animator HarbourMaster => nuno != null && nuno.parent != null
            ? nuno.parent.Find("Artur Marçal")?.GetComponentInChildren<Animator>() : null;
        internal Animator NunoModel => nuno != null ? nuno.GetComponentInChildren<Animator>() : null;

        /// <summary>Modelo animado de um morador pelo nome ou retrato (por exemplo, "Lara").</summary>
        internal Animator ResidentModel(string name)
        {
            if (residents == null) return null;
            Resident resident = System.Array.Find(residents, r => r.Name == name || r.Portrait == name);
            return resident != null && resident.Anchor != null ? resident.Anchor.GetComponentInChildren<Animator>() : null;
        }
        internal Animator PossessedModel => Campaign.Possessed(StoryDay) is { } name ? ResidentModel(name) : null;
        // O figurino usa uma cópia do rig de Raul, mesmo quando o morador já morreu.
        internal Animator OfficerTemplate => System.Array.Find(residents, r => r.Portrait == "RetratoRaul")
            ?.Anchor?.GetComponentInChildren<Animator>(true);
        private CinematicDirector cinematics;
        // Entre Caio e o lagarto, vale quem está mais à frente do jogador.
        private bool lizardFirst;
        private LizardKeeper Lizard => cinematics != null ? cinematics.Lizard : null;
        private LunchErrand Lunch => cinematics != null ? cinematics.Lunch : null;
        internal IslandInventory Inventory => inventory;
        // Quem leva o lagarto pode entregá-lo a qualquer um, e é aí que se erra (spec 237).
        private Resident WithDelivery(Resident resident)
        {
            var topics = new List<Topic>(resident.Topics)
            {
                new Topic("Entregar o lagarto", string.Empty, when: () => CarryingLizard)
                {
                    Do = () => cinematics.Campaign.Offer(resident.Name)
                }
            };
            return new Resident(resident.Anchor, resident.Name, resident.Portrait, resident.Greeting, topics.ToArray())
            {
                Mood = resident.Mood
            };
        }

        private bool Today(int day) => cinematics != null && cinematics.HasPlayed(Campaign.Today(day));
        private bool Cured(int day) => cinematics != null && cinematics.HasPlayed(Campaign.Cure(day));
        private bool CarryingLizard => Lizard != null && Lizard.Held;

        /// <summary>O lagarto pode ser pego e está mais perto do jogador do que este ponto.</summary>
        internal bool LizardNearer(Vector3 point) => Lizard != null && Lizard.InReach(player.position) &&
            (Lizard.Position - player.position).sqrMagnitude < (point - player.position).sqrMagnitude;
        private ShopkeeperRoutine heldShopkeeper;
        private Resident nearby;
        private Resident speaker;
        private ConversationFraming framing;
        private bool readingNotebook;
        private bool readingInventory;
        // Caderno, mapa, inventário e escolha de pista; a conversa tem foco próprio.
        private readonly FocusRing screenFocus = new();
        private Vector2 inventoryScroll;
        private InventoryPickup nearbyPickup;
        private const float ExplorationNoticeDuration = 2.5f;
        /// <summary>Tempo do aviso na tela, conforme o tamanho do texto.</summary>
        internal static float NoticeSeconds(string message) => Mathf.Clamp(2.4f + (message?.Length ?? 0) * .06f, ExplorationNoticeDuration, 7f);
        private string explorationNotice;
        private float explorationNoticeUntil;
        private bool pendingNotebookNotice;
        private GUIStyle promptStyle;
        private GUIStyle inventoryTitle, inventoryName, inventoryNameTight, inventoryQuantity, inventoryBack, inventoryBackWord, inventoryNote;
        private Texture2D inventoryPouch;
        private readonly Dictionary<string, Texture2D> itemImages = new();
        private string selectedItem;
        private Texture2D focusBackground;

        public bool HasLocalModal => speaker != null || readingNotebook || readingInventory || openScreen != null;

        public bool UsesExplorationHud { get; set; }

        public string ExplorationActionLabel
        {
            get
            {
                if (!CanExplore) return null;
                if (activeUse != null) return "Interromper";
                if (CrabInReach) return "Pegar o caranguejo";
                if (lizardFirst) return "Pegar o lagarto";
                if (nearbySpot?.Label is string task) return task;
                if (nearbyPickup != null) return "Pegar " + char.ToLowerInvariant(nearbyPickup.DisplayName[0]) + nearbyPickup.DisplayName.Substring(1);
                if (nearbyUse != null) return nearbyUse.Label;
                if (DoorAtHand != null && (nearby == null || IsCompanion(nearby))) return "Bater à porta";
                return nearby != null ? "Conversar com " + nearby.Name : null;
            }
        }

        /// <summary>O objeto que <see cref="ExplorationActionLabel"/> anuncia, para o contorno; nulo para pessoas.</summary>
        internal Transform ExplorationTarget
        {
            get
            {
                if (!CanExplore || activeUse != null) return null;
                if (CrabInReach) return Crabs.InReach.transform;
                if (lizardFirst) return Lizard.Animal.transform;
                if (nearbySpot?.Label != null) return nearbySpot.Thing?.Invoke();
                if (nearbyPickup != null) return nearbyPickup.transform;
                return nearbyUse?.Prop;
            }
        }

        public string ExplorationNotice => CanExplore && Time.unscaledTime < explorationNoticeUntil
            ? explorationNotice : null;

        private bool CanExplore => isActiveAndEnabled && session != null && session.IsInitialized &&
            session.IsCaptured && !session.IsModalOpen && player != null &&
            !HasLocalModal;

        /// <summary>Com quem Nilo conversa agora, ou nulo.</summary>
        internal Transform Partner => speaker?.Anchor;

        /// <summary>A única conversa ao alcance é com quem já anda com Nilo: qualquer outra ação vem antes (spec 244).</summary>
        internal bool OffersCompanion => activeUse == null && !lizardFirst && nearbySpot == null && nearbyPickup == null && nearbyUse == null &&
            DoorAtHand == null && IsCompanion(nearby);

        private bool IsCompanion(Resident resident) => resident != null && cinematics != null && cinematics.Party != null &&
            cinematics.Party.Has(resident.Anchor);

        /// <summary>O jogador explora sem conversa, painel ou uso de objeto em andamento.</summary>
        internal bool Pursued => cinematics != null && cinematics.Pursued;
        internal bool ReadyForCinematic => CanExplore && activeUse == null;

        private void Awake()
        {
            cinematics = FindFirstObjectByType<CinematicDirector>();
            clock = FindFirstObjectByType<CoastalDayNight>();
            calendar = FindFirstObjectByType<NpcWorldRuntimeDriver>();
            residents = new[]
            {
                new Resident(nuno, "Nuno Pires", "RetratoNuno", "Nuno. Embarque é comigo. Desembarque é com o Artur. Reclamação… também é com o Artur.",
                    new Topic("Desculpa, mas e se o Breno ficar a bordo?",
                        "Tecnicamente, pode. É o que eu peço aos homens do barco de mantimentos: nem um pé no cais. Já levei prato de comida até a amurada, seu Nilo. Com guardanapo.",
                        EntryId.Aboard, when: () => StoryDay == 1 && !NoticeRead)
                        { Plain = "Tecnicamente, pode! Homem nenhum do barco de mantimentos desce no cais! Nem um pé! É a regra!" },
                    new Topic("Se o Ivo for embora, ainda ficam trinta e dois. Por que ele?",
                        "Fala baixo, seu Nilo. O nome dele já tava aí antes de vocês chegarem. A filha dele, a Luana, veio me pedir uma coisa. Não cabia na coluna. Pergunta pra ela.",
                        EntryId.IvoListed, when: () => StoryDay == 1 && NoticeRead && !Knows(EntryId.Aboard))
                        { Plain = "O nome dele já tava aí antes de vocês chegarem! A filha dele, a Luana, veio me pedir uma coisa. Eu não atendi. Pergunta pra ela!" },
                    new Topic("Quando sai o próximo barco?",
                        "Antes de o bebê nascer. O Artur e eu reservamos um lugar pro Ivo no barco do continente. Quer dizer, o Artur falou e eu segurei a caneta. A filha dele, a Luana, trabalha no salão comunitário, lá no largo.",
                        EntryId.NextBoat, when: () => StoryDay == 1 && (NoticeRead || Knows(EntryId.Aboard)))
                        { Plain = "Antes de o bebê nascer! O lugar do Ivo tá reservado no barco do continente! A filha dele, a Luana, trabalha no salão comunitário, lá no largo!" },
                    new Topic("O embarque do Ivo foi combinado quando?",
                        "Antes da tempestade. Tenho a data, tenho a hora, tenho até a cor da tinta. Reservei a passagem do Ivo sem saber que vocês vinham, seu Nilo. A filha dele, a Luana, veio me procurar no cais.",
                        EntryId.NextBoat, when: () => StoryDay is 2 or 3 && !Knows(EntryId.NextBoat) && !HasEntry("M07_Adiado"))),
                new Resident(luana, "Luana Batista", "RetratoLuana", "Luana, filha do Ivo. Se for “sinto muito”, já ouvi onze hoje. Faz uma pergunta ou pega uma vassoura.",
                    new Topic("Por que os homens do barco não podem descer?",
                        "Quem disse que não podem? O Artur. Dez homens lá no barco e ele não conta nenhum. Um pé no cais e ele abre o caderno. Me explica você, que eu já desisti.",
                        EntryId.LandingRule, clue: nameof(EntryId.Aboard))
                        { Plain = "O Artur pode ver dez homens lá no barco que ele não conta nenhum. Basta um pôr o pé no cais que ele abre o caderno." },
                    new Topic("O que você pediu ao Nuno?",
                        "Que atrasasse o barco até minha mãe dar à luz. Pro meu pai pegar o bebê no colo uma vez. Uma! Ele foi ver no livro se podia. Colo! No livro!",
                        EntryId.BoatDelay, clue: nameof(EntryId.IvoListed))
                        { Plain = "Que atrasasse o barco até minha mãe dar à luz. Queria que meu pai pegasse o bebê no colo, nem que fosse uma vez." },
                    new Topic("E na sua casa, como estão as coisas?",
                        "Minha mãe, a Helena, tá grávida e quer o meu pai aqui no parto. Sabe o que vêm perguntar pra ela? A data do barco. E ele? Consertando a escadaria entre o largo e a igreja. Pra quem? Boa pergunta. Faz pra ele.",
                        EntryId.Helena, when: () => StoryDay <= Campaign.LastDay && !HasEntry("M07_Adiado"))
                        { Plain = "Minha mãe, a Helena, tá grávida. Ela queria o pai aqui no dia do parto. Agora só perguntam a data do barco. Ele anda consertando a escadaria entre o largo e a igreja." },
                    new Topic("Alguém amanheceu estranho hoje?",
                        "A Rita. Ela fechou o caderno quando eu cheguei e sentou em cima. Quem é que senta num caderno? E com que palavras eu pergunto isso pra ela?",
                        EntryId.LuanaOnRita, when: () => Today(1) && !Cured(1) && Knows(EntryId.VillageBelief)),
                    new Topic("Por que ele fica mexendo na tira azul?",
                        "Pergunta pra ele. Ele vai te mostrar uma pedra. Quando alguém olha pra manga, ele cobre a tira com a mão. Quando acha que tá sozinho, fica alisando o pano. Ninguém me contou. Eu vi.",
                        EntryId.RibbonAtHome, clue: "TiraAzul", when: () => StoryDay <= Campaign.LastDay && !HasEntry("M07_Adiado"))
                        { Plain = "Quando alguém olha pra manga, ele cobre a tira com a mão. Quando acha que tá sozinho, fica alisando o pano." },
                    new Topic("O almoço dele ficou lá nas pedras. Ele costuma fazer isso?",
                        "Antes ele comia até frio. Agora é só falar do barco e ele “tá sem fome”. Com essas palavras. Eu uso as mesmas com a minha mãe.",
                        EntryId.ColdLunch, clue: "E01b")
                        { Plain = "Antes, se esfriasse, ele comia frio. Agora, quando a gente fala do barco, ele diz que tá sem fome. Eu também digo isso pra mãe." },
                    // Dia 3: ela cobre o pai, até Nilo contar o que a mãe viu.
                    new Topic("Seu pai está bem hoje?",
                        "Quem disse que não tá? Acordou cedo e foi pra escada. Todo dia ele faz isso. Desde quando isso é pergunta?",
                        EntryId.LuanaCovers, when: () => Today(3) && !Cured(3) && !Knows(EntryId.LuanaAdmits)),
                    new Topic("Sua mãe disse que ele nem fez piada.",
                        "Tá. Quem contou a do degrau hoje fui eu. A dele! Pra ver se ele ria. Ele esperou eu acabar e perguntou de quem eu era filha. Com essas palavras.",
                        EntryId.LuanaAdmits, clue: nameof(EntryId.HelenaOnIvo), when: () => Today(3) && !Cured(3) && Knows(EntryId.LuanaCovers)),
                    new Topic("Quer que eu leve o almoço pro seu pai?",
                        "Leva. Tá embrulhado nesse pano. Se eu for, ele diz “já vou”. Aí eu fico lá em pé, esperando um “já” que não chega.",
                        when: () => Knows(EntryId.Helena) && inventory != null && Lunch != null && Lunch.Offered)
                    {
                        Hand = () => Lunch.Take(TalkPlace),
                        Plain = "Leva, sim. Eu embrulhei nesse pano. Se eu for lá, ele diz “já vou”. Aí eu fico esperando."
                    }),
                new Resident(ivo, "Ivo Batista", "RetratoIvo", "Cuidado com esse degrau, menino. E com aquele. Olha, aprende a voar que é mais rápido. Ivo Batista.",
                    new Topic("Como você sabe qual pedra precisa de conserto?",
                        "Pergunto com a ponta da bota. Se a pedra responde, tá solta. Minha mulher, a Helena, sobe devagar agora e acha todas com o pé inteiro. Acha e avisa a rua toda.")
                        { Familiar = true, FollowUp = "Pisa com o calcanhar, menino. Se a pedra mexer, me chama. Se você cair, me chama mais alto." },
                    new Topic("Você me chamou lá da escola?",
                        "Eu? Menino, pra eu estar aqui e na escola ao mesmo tempo, só se a escada tivesse dois fins. Não saí desse degrau. Pergunta pra ele.",
                        EntryId.IvoOnVoice, when: () => Today(2) && !Cured(2) && (HasEntry("C11") || HasEntry("M05_Voz"))),
                    new Topic("Trouxe o almoço que a Luana mandou.",
                        "A Luana mandou? Eu disse que ia pra casa assim que acabasse esse degrau. Foi uns três degraus atrás. É o problema da escada, menino: sempre tem mais um.",
                        EntryId.IvoLunch, when: () => Lunch != null && Lunch.Carrying)
                    {
                        Then = () => Lunch.HandOver(),
                        Plain = "A Luana mandou? Eu disse que ia pra casa assim que acabasse esse degrau. Foi uns três degraus atrás.",
                        FollowUp = "A Luana ficou brava? Quantas perguntas ela fez? Até três tá tudo bem."
                    },
                    new Topic("Observar a manga",
                        "Uma tira de pano azul está presa à manga de Ivo.", EntryId.BlueRibbon, EntryKind.Observação, when: () => StoryDay <= Campaign.LastDay),
                    new Topic("Por que você precisa partir antes do nascimento?",
                        "O bebê entra na conta quando nasce. A vila me escolheu pra sair antes. Só ida, que sai mais barato. … Queria ver a Luana pegar o bebê no colo. Olha, menino, se passar na horta, avisa o Mauro que termino o muro dele antes de ir.",
                        EntryId.IvoDeparture, when: () => StoryDay <= Campaign.LastDay && !HasEntry("M07_Adiado") && !IsDeadResident("Mauro Neves"))
                        { Plain = "O bebê entra na conta quando nasce. A vila me escolheu pra sair antes. Se passar na horta, avisa o Mauro que termino o muro dele antes de ir." })
            };
            var everyone = new List<Resident>(residents);
            everyone.AddRange(AmbientCast());
            residents = everyone.ConvertAll(person => WithDelivery(WithMemories(WithPolice(person)))).ToArray();
        }

        private void Update()
        {
            UpdateIslandUses();
            if (session == null || player == null || !session.IsInitialized) return;
            if (HasLocalModal)
            {
                UpdatePanel(IslandInput.Back);
                return;
            }

            nearby = session.IsCaptured ? FindNearby() : null;
            bool alone = nearby == null || IsCompanion(nearby);
            float residentDistance = alone ? float.PositiveInfinity :
                (nearby.Anchor.position - player.position).sqrMagnitude;
            nearbyPickup = session.IsCaptured && inventory != null
                ? inventory.FindNearby(player.position, residentDistance)
                : null;
            lizardFirst = false;
            nearbySpot = null;
            if (!CanExplore) return;
            nearbyUse = FindNearbyUse();
            // Com um uso ao alcance a conversa já não apareceria: o lagarto passa na frente dos dois.
            lizardFirst = Lizard != null && Lizard.InReach(player.position) && (alone || nearbyUse != null ||
                LizardCost(Lizard.Position) <= LizardCost(nearby.Anchor.position));
            nearbySpot = FindMissionSpot(alone) ?? FindTouch();
            // O aviso que já está na tela termina primeiro.
            if (pendingNotebookNotice && Time.unscaledTime >= explorationNoticeUntil)
            {
                pendingNotebookNotice = false;
                ShowExplorationNotice("Registrado no caderno");
            }

            Keyboard keyboard = Keyboard.current;
            if (IslandInput.Cats)
            {
                if (OpenNotebook()) ToggleCatsOnMap();
            }
            else if (IslandInput.Map)
            {
                if (OpenNotebook()) SelectNotebookView(NotebookView.Map);
            }
            else if (IslandInput.Notebook)
            {
                if (OpenNotebook()) OpenMarked();
            }
            else if (inventory != null && IslandInput.Inventory)
            {
                readingInventory = true;
                selectedItem = null;
                inventoryScroll = Vector2.zero;
                screenFocus.Reset();
                session.SetModalOpen(true);
            }
            else if (!UsesExplorationHud && keyboard != null && keyboard.eKey.wasPressedThisFrame)
                TryExplorationAction();
        }

        private void UpdatePanel(bool back)
        {
            if (speaker != null && (pierConversation != null ? !pierConversation.IsPlaying : speaker != knocked && !InReach(speaker)))
                ClosePanel();
            else if (openScreen != null)
                UpdateScreen(back);
            else if (readingPlan)
            {
                if (back) ClosePlan();
                else screenFocus.Tick();
            }
            else if (choosingEvidence)
            {
                if (back) CloseEvidencePicker();
                else screenFocus.Tick();
            }
            else if (readingNotebook)
                UpdateNotebook(back);
            else if (back || (readingInventory && IslandInput.Inventory))
                ClosePanel();
            else if (readingInventory)
            {
                if (!screenFocus.Tick())
                    inventoryScroll.y += IslandInput.Scroll * 300f * Time.unscaledDeltaTime;
            }
            else
                HandleChoiceInput();
        }

        public bool OpenNotebook()
        {
            if (!CanExplore) return false;
            readingNotebook = true;
            notebookOpenedAt = Time.unscaledTimeAsDouble;
            screenFocus.Reset();
            SelectNotebookView(NotebookView.Today);
            session.SetModalOpen(true);
            return true;
        }

        public bool TryExplorationAction()
        {
            if (Pursued && activeUse == null) return false;
            if (!CanExplore) return false;
            if (activeUse != null)
            {
                EndUse();
                return true;
            }
            if (CrabInReach) return Crabs.TryCatch();
            if (lizardFirst) return Lizard.Take();
            if (nearbySpot?.Label != null)
            {
                MissionSpot spot = nearbySpot;
                nearbySpot = null;
                spot.Act();
                return true;
            }
            if (nearbyPickup != null)
            {
                var pickup = nearbyPickup;
                nearbyPickup = null;
                nearby = null;
                if (inventory == null || !inventory.TryCollect(pickup, FindNearestLandmark(pickup.transform.position).Name)) return false;
                ShowExplorationNotice("Guardado: " + pickup.DisplayName);
                return true;
            }

            if (nearbyUse != null) return BeginUse(nearbyUse);
            if (DoorAtHand != null && (nearby == null || IsCompanion(nearby))) return Knock();
            if (nearby == null || !InReach(nearby) || Flees(nearby)) return false;
            OpenConversation(nearby);
            return true;
        }

        private float LizardCost(Vector3 point) =>
            PlayerInteractionSelector.ConversationCost(player.position, player.forward, talkDistance, point);

        /// <summary>Solta banco ou tarefa antes de uma cena que não pode esperar.</summary>
        internal void StopUse()
        {
            if (activeUse != null) EndUse();
        }

        internal void Announce(string message) => ShowExplorationNotice(message);

        private void ShowExplorationNotice(string message)
        {
            explorationNotice = message;
            explorationNoticeUntil = Time.unscaledTime + NoticeSeconds(message);
        }

        private bool Flees(Resident resident) => cinematics != null && cinematics.Shelter != null &&
            cinematics.Shelter.Flees(resident.Anchor);

        private bool InReach(Resident resident) =>
            resident.Anchor != null && resident.Anchor.gameObject.activeInHierarchy &&
            (cinematics == null || !cinematics.Busy(resident.Name)) && !WaitingForCrabs(resident) &&
            (resident.Anchor.position - player.position).sqrMagnitude <= talkDistance * talkDistance &&
            ClearInteractionPath(resident.Anchor.position);

        private bool ClearInteractionPath(Vector3 target)
        {
            var origin = player.position;
            if (!BuildingReveal.SameInterior(origin, target)) return false;
            // Acima de tampos e bancos. Os corpos de outros moradores não são divisórias.
            var eye = Vector3.up * 1.35f;
            return !Physics.Linecast(origin + eye, target + eye, out var hit, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) || hit.collider.GetComponentInParent<NpcActivityController>() ||
                hit.collider.GetComponentInParent<ShopkeeperRoutine>();
        }

        private Resident FindNearby()
        {
            Resident result = null, companion = null;
            float lowest = float.PositiveInfinity, closest = float.PositiveInfinity;
            foreach (var resident in residents)
            {
                if (!InReach(resident) || Flees(resident)) continue;
                if (IsCompanion(resident))
                {
                    // Quem anda junto está sempre perto: só conversa com Nilo parado e virado para ele.
                    float turn = FacesCompanion(resident.Anchor.position);
                    if (turn >= closest) continue;
                    companion = resident;
                    closest = turn;
                    continue;
                }
                float cost = PlayerInteractionSelector.ConversationCost(player.position, player.forward,
                    talkDistance, resident.Anchor.position);
                if (cost >= lowest) continue;
                result = resident;
                lowest = cost;
            }
            return result ?? companion;
        }

        private const float CompanionAngle = 40f;

        // Ângulo até a frente de Nilo, ou infinito se ele anda ou está de lado.
        private float FacesCompanion(Vector3 point)
        {
            Vector3 offset = Vector3.ProjectOnPlane(point - player.position, Vector3.up);
            float angle = Vector3.Angle(player.forward, offset);
            if (body == null) player.TryGetComponent(out body);
            return body != null && body.HasMoveIntent || angle > CompanionAngle
                ? float.PositiveInfinity : angle;
        }

        private CaisPlayerController body;

        // Quem conversa para de andar, para não sair do alcance e encerrar a conversa (spec 215).
        private void PauseRoutinesAt(Transform anchor)
        {
            if (anchor == null) return;
            if (anchor.TryGetComponent(out heldShopkeeper) || (heldShopkeeper = anchor.GetComponentInChildren<ShopkeeperRoutine>()) != null)
                heldShopkeeper.SetHeld(true);
            if (!anchor.TryGetComponent(out NpcActivityController routine)) return;
            if (!routine.isActiveAndEnabled || routine.Suspended || pausedRoutines.Contains(routine)) return;
            if (routine.CancelExternal("conversation") != null) pausedRoutines.Add(routine);
        }

        // Retoma as rotinas pausadas pela conversa (a atividade atual é retomada pelo próprio controlador).
        private void ResumeRoutines()
        {
            for (int i = 0; i < pausedRoutines.Count; i++)
            {
                NpcActivityController routine = pausedRoutines[i];
                if (routine != null && routine.isActiveAndEnabled && routine.CurrentIntent != null)
                    routine.Resume(routine.CurrentIntent);
            }
            pausedRoutines.Clear();
            if (heldShopkeeper != null) heldShopkeeper.SetHeld(false);
            heldShopkeeper = null;
        }

        // O plano do cais já enquadra Nuno. Reutiliza seus assuntos, respostas e reações a pistas.
        internal bool BeginPierConversation(OpeningSequence scene)
        {
            if (!isActiveAndEnabled || HasLocalModal || Knows(EntryId.NextBoat)) return false;
            speaker = System.Array.Find(residents, resident => resident.Anchor == nuno);
            if (speaker == null) return false;
            pierConversation = scene;
            StartConversationLines();
            return true;
        }

        private void OpenConversation(Resident resident)
        {
            PauseRoutinesAt(resident.Anchor);
            speaker = resident;
            StartConversationLines();
            session.SetModalOpen(true);
            framing = ConversationFraming.Begin(session.CameraRig, player, resident.Anchor, true, ClearScreenCenter);
        }

        private void ClosePanel()
        {
            bool askedAboard = speaker != null && speaker.Anchor == nuno && !NoticeRead && Knows(EntryId.Aboard);
            ResumeRoutines();
            framing?.End();
            framing = null;
            // A coluna já mostrou o selo do caderno na própria fala.
            if (speaker != null) pendingNotebookNotice = false;
            speaker = nearby = knocked = null;
            nearbySpot = null;
            MissionScreen cut = openScreen;
            openScreen = null;
            cut?.Dropped();
            conversationLines.Clear();
            readingNotebook = readingInventory = readingPlan = choosingEvidence = false;
            CancelAccusation();
            // O confronto vale enquanto o caderno está aberto.
            pinnedEntry = null;
            nearbyPickup = null;
            var pier = pierConversation;
            pierConversation = null;
            if (pier != null) pier.EndPierConversation();
            else if (askedAboard && isActiveAndEnabled && PierPanels != null && PierPanels.DiscussNotice(true)) return;
            else session.SetModalOpen(false);
            if (noticeAfterTalk != null) ShowExplorationNotice(noticeAfterTalk);
            noticeAfterTalk = null;
        }

        private bool Knows(EntryId id)
        {
            string key = id.ToString();
            return HasEntry(key);
        }

        private bool IsAvailable(Topic topic)
        {
            // Durante a troca a pergunta fica marcada. Em outra visita sai da lista.
            if (askedTopics.Contains(topic) && !thisVisit.Contains(topic)) return false;
            if (topic.Familiar && !CanChat(speaker.Name)) return false;
            if (topic.When != null && !topic.When()) return false;
            if (topic.Clue != null) return notebook.Exists(entry => entry.Id == topic.Clue);
            if (topic.Scene != null) return cinematics != null && cinematics.HasPlayed(topic.Scene);
            return topic.Entry != EntryId.IvoDeparture || (Knows(EntryId.NextBoat) && Knows(EntryId.Helena));
        }

        private void SelectTopic(Topic topic)
        {
            if (speaker == null || !IsAvailable(topic) || askedTopics.Contains(topic)) return;
            if (topic.Do != null)
            {
                ClosePanel();
                topic.Do();
                return;
            }
            bool observation = topic.Kind == EntryKind.Observação;
            bool registered = false;
            string record = topic.Record ?? (topic.Entry != EntryId.None ? topic.Entry.ToString() : null);
            string answer = topic.Plain != null && Subdued(speaker.Name) ? topic.Plain : topic.Answer;
            if (record != null)
            {
                string source = !observation || topic.FromMission ? speaker.Name : "Manga de Ivo Batista";
                registered = RegisterEntry(record, topic.Kind, source, TalkPlace, answer);
            }

            if (!observation) Hear(speaker.Name, answer, Altered(speaker.Name) && answer == topic.Plain);
            string stamp = topic.Hand?.Invoke();
            BeginExchange();
            if (!observation) AddLine(LineKind.Question, topic.Question);
            LineKind reply = observation ? LineKind.Observation : LineKind.Speech;
            if (stamp != null) AddLine(reply, answer, stamp);
            else AddLine(reply, answer, registered);
            askedTopics.Add(topic);
            thisVisit.Add(topic);
            RememberReply(speaker.Name, topic.FollowUp);
            topic.Then?.Invoke();
            foreach (string place in MentionedPlaces(topic.Entry)) NamePlace(place);
            if (!observation) NameCited(answer);
            if (topic.Scene != null) CloseLead(topic.Scene);
            if (topic.Entry == EntryId.IvoDeparture || record == "M01_Tira") CloseLead("TiraAzul");
            if (topic.Clue != null) CloseLead(topic.Clue);
            // Perguntado na horta, Caio responde também ao rastro (spec 232).
            if (topic.Entry == EntryId.CaioLizard) CloseLead("E15");
            FocusNextTopic();
        }

        private void OnDisable()
        {
            EndUse();
            if (HasLocalModal && session != null)
                ClosePanel();
        }

        private void OnDestroy()
        {
            Destroy(columnShade);
            Destroy(planDrawing);
            DestroyMissionArt();
            foreach (Texture2D portrait in portraits.Values) Destroy(portrait);
            foreach (var image in itemImages)
                if (InventoryCatalog.ById.ContainsKey(image.Key)) Destroy(image.Value);
            Destroy(focusBackground);
        }

        private void OnGUI()
        {
            bool exploring = session != null && session.IsCaptured;
            if (!exploring && !HasLocalModal) return;

            IslandUiArt.UseSkin();
            InitializeStyles();
            screenFocus.Begin();
            Matrix4x4 previousMatrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 900f, Screen.height / 560f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float width = Screen.width / scale;
            float height = Screen.height / scale;

            if (openScreen != null)
                openScreen.Draw(width, height);
            else if (readingPlan)
                DrawPlan(width, height);
            else if (choosingEvidence)
                DrawEvidencePicker(width, height);
            else if (readingNotebook)
                DrawNotebookPanel(width, height);
            else if (readingInventory)
                DrawInventoryPanel(width, height);
            else if (speaker != null)
                DrawConversationColumn(width, height);
            else if (exploring)
                DrawExplorationPrompts(width, height);

            GUI.matrix = previousMatrix;
        }

        private void DrawExplorationPrompts(float width, float height)
        {
            if (UsesExplorationHud) return;

            float left = (width - 380f) * 0.5f;
            string action = ExplorationActionLabel;
            if (action != null)
            {
                GUI.Label(new Rect(left, height - 75f, 380f, 38f), action, promptStyle);
                KeyGlyph.Draw(new Vector2(left + 8f, height - 69f), 26f, IslandInput.Button.Act);
            }

            string notice = ExplorationNotice;
            if (notice != null)
                GUI.Label(new Rect(left, height - 118f, 380f, 32f), notice, promptStyle);
        }

        private void RestoreInventoryFocus()
        {
            // A lista ordenada pode ter mudado enquanto o papel estava aberto.
            int index = 0;
            foreach (var item in inventory.Items)
            {
                if (item.Key == selectedItem)
                {
                    screenFocus.Reset(index);
                    return;
                }
                index++;
            }
            selectedItem = null;
            inventoryScroll = Vector2.zero;
            screenFocus.Reset();
        }

        private void DrawInventoryPanel(float width, float height)
        {
            InitializeInventoryStyles();
            float panelHeight = Mathf.Min(500f, height - 42f);
            float panelWidth = Mathf.Min(panelHeight * .88f, width * .51f);
            var panel = new Rect(width - panelWidth - 28f, (height - panelHeight) * .5f, panelWidth, panelHeight);
            if (inventoryPouch != null)
                GUI.DrawTexture(panel, inventoryPouch);
            else
                IslandUiArt.Page(panel, false);

            float left = panel.x + panel.width * .128f;
            float right = panel.xMax - panel.width * .128f;
            float contentWidth = right - left;
            GUI.Label(new Rect(left, panel.y + panel.height * .116f, contentWidth, 49f), "Inventário", inventoryTitle);
            Color rule = new Color32(64, 96, 118, 160);
            float rowsTop = panel.y + panel.height * .232f;
            IslandUiArt.Fill(new Rect(left, rowsTop, contentWidth, 1.5f), rule);
            var view = new Rect(left, rowsTop + 3f, contentWidth, panel.height * .465f);
            const float rowHeight = 81f;
            int count = inventory.ItemTypeCount;
            if (count == 0)
            {
                GUI.Label(new Rect(view.x, view.y + 12f, view.width, 42f), "Nenhum item guardado.", inventoryName);
            }
            else
            {
                float listWidth = count * rowHeight > view.height ? view.width - 16f : view.width;
                inventoryScroll = GUI.BeginScrollView(view, inventoryScroll,
                    new Rect(0f, 0f, listWidth, count * rowHeight));
                int index = 0;
                foreach (var item in inventory.Items)
                {
                    float y = index++ * rowHeight;
                    string key = item.Key;
                    var row = new Rect(0f, y, listWidth, rowHeight - 1f);
                    itemUses.TryGetValue(key, out System.Action examine);
                    if (key == CrabHunt.HatId) examine = ExamineHat;
                    // Uma opção por linha. A área de Examinar faz parte do mesmo botão.
                    bool rowFocused = screenFocus.Add(row, () =>
                    {
                        selectedItem = key;
                        examine?.Invoke();
                    });
                    if (rowFocused) selectedItem = key;
                    if (selectedItem == key) IslandUiArt.Fill(row, new Color(IslandUiArt.Blue.r, IslandUiArt.Blue.g, IslandUiArt.Blue.b, .28f));
                    Texture2D icon = ItemImage(key);
                    DrawItemImage(new Rect(2f, y + 8f, 67f, 64f), key, selectedItem == key);
                    float nameX = icon != null ? 80f : 4f;
                    bool readable = examine != null;
                    var name = new Rect(nameX, y, listWidth - nameX - 60f, readable ? rowHeight - 34f : rowHeight);
                    // Nome comprido em duas linhas menores, para não encostar em "Examinar".
                    bool tight = readable && inventoryName.CalcHeight(new GUIContent(item.Value.Name), name.width) > name.height;
                    GUI.Label(name, item.Value.Name, tight ? inventoryNameTight : inventoryName);
                    if (readable) DrawExamine(new Rect(nameX, y + rowHeight - 34f, 104f, 26f), rowFocused);
                    GUI.Label(new Rect(listWidth - 56f, y, 51f, rowHeight), $"×{item.Value.Quantity}", inventoryQuantity);
                    IslandUiArt.Fill(new Rect(0f, y + rowHeight - 1f, listWidth, 1f), rule);
                }
                GUI.EndScrollView();
                DrawSelectedItem(panel.x, height);
            }

            var back = new Rect(right - 146f, panel.y + panel.height * .763f, 146f, 35f);
            bool focused = screenFocus.Add(back, ClosePanel);
            GUI.Label(back, GUIContent.none, inventoryBack);
            var word = new GUIContent("Voltar");
            float wordWidth = Mathf.Ceil(inventoryBackWord.CalcSize(word).x), keyWidth = KeyGlyph.Width(IslandInput.Button.Back, 23f);
            float start = back.center.x - (keyWidth + 8f + wordWidth) * .5f;
            KeyGlyph.Draw(new Vector2(start, back.y + 6f), 23f, IslandInput.Button.Back);
            GUI.Label(new Rect(start + keyWidth + 8f, back.y, wordWidth, back.height), word, inventoryBackWord);
            if (focused) IslandUiArt.Frame(back, IslandUiArt.Blue);
        }

        // O item escolhido, de perto, na folha à esquerda da bolsa.
        private void DrawSelectedItem(float right, float height)
        {
            if (selectedItem == null) return;
            foreach (var item in inventory.Items)
            {
                if (item.Key != selectedItem) continue;
                var page = new Rect((right - 330f) * .5f, (height - 430f) * .5f, 330f, 430f);
                IslandUiArt.Page(page, false);
                float x = page.x + 34f, width = page.width - 62f;
                DrawItemImage(new Rect(x, page.y + 28f, width, 182f), item.Key, true);
                GUI.Label(new Rect(x, page.y + 220f, width, 36f), item.Value.Name, inventoryName);
                IslandUiArt.Fill(new Rect(x, page.y + 258f, width, 1.5f), new Color32(64, 96, 118, 160));
                if (InventoryCatalog.ById.TryGetValue(item.Key, out InventoryCatalog.Look look))
                    GUI.Label(new Rect(x, page.y + 266f, width, 88f), look.Description, inventoryNote);
                if (item.Value.Origin != null)
                    GUI.Label(new Rect(x, page.y + 358f, width, 52f), item.Value.Origin, inventoryNote);
                return;
            }
        }

        private Texture2D ItemImage(string itemId)
        {
            if (!itemImages.TryGetValue(itemId, out Texture2D image))
                itemImages[itemId] = image = InventoryCatalog.ById.TryGetValue(itemId, out InventoryCatalog.Look look)
                    ? IslandUiArt.Image(look.Image) : IconOf(itemId);
            return image;
        }

        private void InitializeInventoryStyles()
        {
            if (inventoryTitle != null) return;

            inventoryPouch = IslandUiArt.Image("InventoryPouch");
            inventoryName = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24, alignment = TextAnchor.MiddleLeft, wordWrap = true
            };
            IslandUiArt.SetInk(inventoryName, IslandUiArt.Ink);
            inventoryTitle = new GUIStyle(inventoryName) { fontSize = 43, fontStyle = FontStyle.Bold };
            inventoryQuantity = new GUIStyle(inventoryName) { alignment = TextAnchor.MiddleRight, fontSize = 27 };
            inventoryNameTight = new GUIStyle(inventoryName) { fontSize = 17, padding = new RectOffset(inventoryName.padding.left, 0, 0, 0) };
            inventoryNote = new GUIStyle(inventoryName) { fontSize = 19, alignment = TextAnchor.UpperLeft };
            inventoryBack = new GUIStyle(inventoryName) { fontSize = 21, alignment = TextAnchor.MiddleCenter };
            inventoryBack.normal.background = focusBackground;
            IslandUiArt.SetInk(inventoryBack, IslandUiArt.Ivory);
            inventoryBackWord = new GUIStyle(inventoryBack) { wordWrap = false, padding = new RectOffset() };
            inventoryBackWord.normal.background = null;
        }

        private void InitializeStyles()
        {
            if (promptStyle != null) return;
            promptStyle = new GUIStyle(GUI.skin.box) { fontSize = 17, alignment = TextAnchor.MiddleCenter };
            promptStyle.normal.textColor = IslandUiArt.Tone(new Color(0.92f, 0.93f, 0.87f));

            focusBackground = CreateSwatch(new Color(0.17f, 0.32f, 0.40f, 0.94f));
            InitializeConversationStyles();
        }

        private static Texture2D CreateSwatch(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, IslandUiArt.Tone(color));
            texture.Apply(false, true);
            return texture;
        }
    }
}
