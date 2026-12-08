using System.Collections.Generic;
using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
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
        // spec 128 (US5): rotinas de morador que pausam enquanto o residente da conversa fala com o jogador.
        [SerializeField] private NpcActivityController[] routinesPausedInConversation = System.Array.Empty<NpcActivityController>();
        private readonly List<NpcActivityController> pausedRoutines = new List<NpcActivityController>();

        private enum EntryId { None, NextBoat, Helena, BlueRibbon, IvoDeparture }
        private enum EntryKind { Depoimento, Observação }

        private sealed class Topic
        {
            public readonly string Question;
            public readonly string Answer;
            public readonly EntryId Entry;
            public readonly EntryKind Kind;

            public Topic(string question, string answer, EntryId entry = EntryId.None,
                EntryKind kind = EntryKind.Depoimento)
            {
                Question = question;
                Answer = answer;
                Entry = entry;
                Kind = kind;
            }
        }

        private sealed class Resident
        {
            public readonly Transform Anchor;
            public readonly string Name;
            public readonly string Greeting;
            public readonly Topic[] Topics;

            public Resident(Transform anchor, string name, string greeting, params Topic[] topics)
            {
                Anchor = anchor;
                Name = name;
                Greeting = greeting;
                Topics = topics;
            }
        }

        private Resident[] residents;
        private Resident nearby;
        private Resident speaker;
        private ConversationFraming framing;
        private Topic reply;
        private bool readingNotebook;
        private bool readingInventory;
        private Vector2 inventoryScroll;
        private InventoryPickup nearbyPickup;
        private const float ExplorationNoticeDuration = 2.5f;
        private string explorationNotice;
        private float explorationNoticeUntil;
        private bool pendingNotebookNotice;
        private GUIStyle promptStyle;
        private GUIStyle inventoryTitle, inventoryName, inventoryQuantity, inventoryBack;
        private Texture2D inventoryPouch, floatIcon, spoolIcon;
        private GUIStyle subtitleName, subtitleLine, subtitleChoice, subtitleFocus, subtitleExit;
        private Texture2D subtitleGradient, choiceBackground, focusBackground;
        private int focusedChoice = -1;

        public bool HasLocalModal => speaker != null || readingNotebook || readingInventory;

        public bool UsesExplorationHud { get; set; }

        public string ExplorationActionLabel
        {
            get
            {
                if (!CanExplore) return null;
                if (nearbyPickup != null) return "Pegar " + nearbyPickup.DisplayName;
                return nearby != null ? "Conversar com " + nearby.Name : null;
            }
        }

        public string ExplorationNotice => CanExplore && Time.unscaledTime < explorationNoticeUntil
            ? explorationNotice : null;

        private bool CanExplore => isActiveAndEnabled && session != null && session.IsInitialized &&
            session.IsCaptured && !session.IsModalOpen && player != null &&
            speaker == null && !readingNotebook && !readingInventory;

        private void Awake()
        {
            clock = FindFirstObjectByType<CoastalDayNight>();
            calendar = FindFirstObjectByType<NpcWorldRuntimeDriver>();
            residents = new[]
            {
                new Resident(nuno, "Nuno Pires", "Se é sobre o barco, fale baixo, por favor.",
                    new Topic("Quando sai o próximo barco?",
                        "O barco do continente volta antes do nascimento. Artur e eu combinamos de pôr Ivo a bordo nessa viagem.",
                        EntryId.NextBoat)),
                new Resident(luana, "Luana Batista", "Se está procurando meu pai, deve estar nos degraus.",
                    new Topic("Como está Helena?",
                        "Minha mãe está grávida. Ela queria que meu pai estivesse aqui quando o bebê nascer. Agora todo mundo só fala de quando ele vai embora.",
                        EntryId.Helena)),
                new Resident(ivo, "Ivo Batista", "Cuidado com a beirada. Ainda falta firmar umas pedras.",
                    new Topic("O que você está fazendo?",
                        "Consertando os degraus. Quero deixar o caminho em ordem para Helena e Luana."),
                    new Topic("Observar a manga",
                        "Uma tira de pano azul está presa à manga de Ivo.", EntryId.BlueRibbon, EntryKind.Observação),
                    new Topic("Por que você precisa partir antes do nascimento?",
                        "O bebê passa a contar quando nasce. A vila já me escolheu para partir antes. Queria estar aqui com Helena e Luana quando ele chegasse.",
                        EntryId.IvoDeparture))
            };
        }

        private void Update()
        {
            if (session == null || player == null || !session.IsInitialized) return;
            var keyboard = Keyboard.current;
            if (HasLocalModal)
            {
                bool escape = keyboard?.escapeKey.wasPressedThisFrame == true;
                if (readingNotebook && NotebookOpening < 1f)
                {
                    if (escape) ClosePanel();
                    return;
                }

                if (speaker != null && !InReach(speaker))
                    ClosePanel();
                else if (escape && choosingEvidence)
                    choosingEvidence = false;
                else if (escape && shownEvidence != null)
                    shownEvidence = null;
                else if (readingNotebook && keyboard?.mKey.wasPressedThisFrame == true)
                    SelectNotebookView(notebookView == NotebookView.Map ? NotebookView.Questions : NotebookView.Map);
                else if (escape && readingNotebook && notebookView == NotebookView.Map)
                    SelectNotebookView(NotebookView.Questions);
                else if (escape || (readingNotebook && keyboard?.tabKey.wasPressedThisFrame == true) ||
                    (readingInventory && keyboard?.iKey.wasPressedThisFrame == true))
                    ClosePanel();
                else if (speaker != null && !choosingEvidence && keyboard != null)
                    HandleChoiceInput(keyboard);
                return;
            }

            nearby = session.IsCaptured ? FindNearby() : null;
            float residentDistance = nearby == null ? float.PositiveInfinity :
                (nearby.Anchor.position - player.position).sqrMagnitude;
            nearbyPickup = session.IsCaptured && inventory != null
                ? inventory.FindNearby(player.position, residentDistance)
                : null;
            if (!CanExplore) return;
            if (pendingNotebookNotice)
            {
                pendingNotebookNotice = false;
                ShowExplorationNotice("Registrado no caderno");
            }

            if (keyboard == null) return;
            if (keyboard.mKey.wasPressedThisFrame)
            {
                if (OpenNotebook()) SelectNotebookView(NotebookView.Map);
            }
            else if (keyboard.tabKey.wasPressedThisFrame)
                OpenNotebook();
            else if (inventory != null && keyboard.iKey.wasPressedThisFrame)
            {
                readingInventory = true;
                inventoryScroll = Vector2.zero;
                session.SetModalOpen(true);
            }
            else if (!UsesExplorationHud && keyboard.eKey.wasPressedThisFrame)
                TryExplorationAction();
        }

        public bool OpenNotebook()
        {
            if (!CanExplore) return false;
            readingNotebook = true;
            notebookOpenedAt = Time.unscaledTimeAsDouble;
            SelectNotebookView(NotebookView.Questions);
            session.SetModalOpen(true);
            return true;
        }

        public bool TryExplorationAction()
        {
            if (!CanExplore) return false;
            if (nearbyPickup != null)
            {
                var pickup = nearbyPickup;
                nearbyPickup = null;
                nearby = null;
                if (inventory == null || !inventory.TryCollect(pickup)) return false;
                ShowExplorationNotice("Guardado: " + pickup.DisplayName);
                return true;
            }

            if (nearby == null || !InReach(nearby)) return false;
            OpenConversation(nearby);
            return true;
        }

        private void ShowExplorationNotice(string message)
        {
            explorationNotice = message;
            explorationNoticeUntil = Time.unscaledTime + ExplorationNoticeDuration;
        }

        private bool InReach(Resident resident) =>
            resident.Anchor != null && resident.Anchor.gameObject.activeInHierarchy &&
            (resident.Anchor.position - player.position).sqrMagnitude <= talkDistance * talkDistance;

        private Resident FindNearby()
        {
            Resident result = null;
            float closest = float.PositiveInfinity;
            foreach (var resident in residents)
            {
                if (!InReach(resident)) continue;
                float distance = (resident.Anchor.position - player.position).sqrMagnitude;
                if (distance >= closest) continue;
                result = resident;
                closest = distance;
            }
            return result;
        }

        // Cancela a rotina só das rotinas listadas cujo transform é o do residente; null-safe e sem efeito nos demais.
        private void PauseRoutinesAt(Transform anchor)
        {
            if (routinesPausedInConversation == null || anchor == null) return;
            foreach (NpcActivityController routine in routinesPausedInConversation)
            {
                if (routine == null || !routine.isActiveAndEnabled || routine.transform != anchor) continue;
                if (routine.CancelExternal("conversation") != null && !pausedRoutines.Contains(routine))
                    pausedRoutines.Add(routine);
            }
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
        }

        private void OpenConversation(Resident resident)
        {
            PauseRoutinesAt(resident.Anchor);
            speaker = resident;
            reply = null;
            focusedChoice = -1;
            session.SetModalOpen(true);
            framing = ConversationFraming.Begin(session.CameraRig, player, resident.Anchor);
        }

        private void ClosePanel()
        {
            ResumeRoutines();
            framing?.End();
            framing = null;
            speaker = nearby = null;
            reply = null;
            readingNotebook = readingInventory = choosingEvidence = false;
            shownEvidence = null;
            nearbyPickup = null;
            session.SetModalOpen(false);
        }

        private bool Knows(EntryId id)
        {
            string key = id.ToString();
            return notebook.Exists(entry => entry.Id == key);
        }

        private bool IsAvailable(Topic topic) => topic.Entry != EntryId.IvoDeparture ||
            (Knows(EntryId.NextBoat) && Knows(EntryId.Helena));

        private void SelectTopic(Topic topic)
        {
            if (speaker == null || !IsAvailable(topic)) return;
            reply = topic;
            focusedChoice = -1;
            if (topic.Entry == EntryId.None) return;
            string source = topic.Kind == EntryKind.Observação ? "Manga de Ivo Batista" : speaker.Name;
            RegisterEntry(topic.Entry.ToString(), topic.Kind, source,
                FindNearestLandmark(speaker.Anchor.position).Name, topic.Answer);
        }

        private void HandleChoiceInput(Keyboard keyboard)
        {
            if (shownEvidence != null)
            {
                if (keyboard.enterKey.wasPressedThisFrame)
                    shownEvidence = null;
                return;
            }

            int count = CountChoices();
            if (keyboard.downArrowKey.wasPressedThisFrame)
                focusedChoice = (focusedChoice + 1) % count;
            if (keyboard.upArrowKey.wasPressedThisFrame)
                focusedChoice = focusedChoice < 0 ? count - 1 : (focusedChoice + count - 1) % count;

            if (!keyboard.enterKey.wasPressedThisFrame) return;
            if (reply != null && focusedChoice < 0)
            {
                reply = null;
                return;
            }

            int chosen = Mathf.Max(0, focusedChoice);
            if (chosen == count - 1)
            {
                OpenEvidencePicker();
                return;
            }

            foreach (var topic in speaker.Topics)
            {
                if (IsAvailable(topic) && chosen-- == 0)
                {
                    SelectTopic(topic);
                    return;
                }
            }
        }

        private int CountChoices()
        {
            int count = 1;
            if (reply == null)
                foreach (var topic in speaker.Topics)
                    if (IsAvailable(topic)) count++;
            return count;
        }

        private void OnDisable()
        {
            if ((speaker != null || readingNotebook || readingInventory) && session != null)
                ClosePanel();
        }

        private void OnDestroy()
        {
            Destroy(subtitleGradient);
            Destroy(choiceBackground);
            Destroy(focusBackground);
            DestroyNotebookStyles();
        }

        private void OnGUI()
        {
            bool exploring = session != null && session.IsCaptured;
            if (!exploring && speaker == null && !readingNotebook && !readingInventory) return;

            InitializeStyles();
            Matrix4x4 previousMatrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 900f, Screen.height / 560f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float width = Screen.width / scale;
            float height = Screen.height / scale;

            if (choosingEvidence)
                DrawEvidencePicker(width, height);
            else if (readingNotebook)
                DrawNotebookPanel(width, height);
            else if (readingInventory)
                DrawInventoryPanel(width, height);
            else if (speaker != null)
                DrawConversation(width, height);
            else if (exploring)
                DrawExplorationPrompts(width, height);

            GUI.matrix = previousMatrix;
        }

        private void DrawExplorationPrompts(float width, float height)
        {
            if (UsesExplorationHud) return;

            float left = (width - 380f) * 0.5f;
            if (inventory != null)
                GUI.Label(new Rect(width - 168f, height - 44f, 150f, 28f), "[I] Inventário", promptStyle);

            string action = ExplorationActionLabel;
            if (action != null)
                GUI.Label(new Rect(left, height - 75f, 380f, 38f), "[E]  " + action, promptStyle);

            string notice = ExplorationNotice;
            if (notice != null)
                GUI.Label(new Rect(left, height - 118f, 380f, 32f), notice, promptStyle);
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
                    Texture2D icon = item.Key switch
                    {
                        "fishing-float" => floatIcon,
                        "line-spool" => spoolIcon,
                        _ => null
                    };
                    if (icon != null)
                        GUI.DrawTexture(new Rect(2f, y + 8f, 67f, 64f), icon, ScaleMode.ScaleToFit);
                    float nameX = icon != null ? 80f : 4f;
                    GUI.Label(new Rect(nameX, y, listWidth - nameX - 60f, rowHeight), item.Value.Name, inventoryName);
                    GUI.Label(new Rect(listWidth - 56f, y, 51f, rowHeight), $"×{item.Value.Quantity}", inventoryQuantity);
                    IslandUiArt.Fill(new Rect(0f, y + rowHeight - 1f, listWidth, 1f), rule);
                }
                GUI.EndScrollView();
            }

            if (GUI.Button(new Rect(right - 146f, panel.y + panel.height * .763f, 146f, 35f),
                "Voltar · I / Esc", inventoryBack))
                ClosePanel();
        }

        private void InitializeInventoryStyles()
        {
            if (inventoryTitle != null) return;

            inventoryPouch = Resources.Load<Texture2D>("IslandUI/InventoryPouch");
            floatIcon = Resources.Load<Texture2D>("IslandUI/InventoryFloat");
            spoolIcon = Resources.Load<Texture2D>("IslandUI/InventorySpool");
            inventoryName = new GUIStyle(GUI.skin.label)
            {
                font = IslandUiArt.Serif, fontSize = 24, alignment = TextAnchor.MiddleLeft, wordWrap = true
            };
            inventoryName.normal.textColor = IslandUiArt.Ink;
            inventoryTitle = new GUIStyle(inventoryName) { fontSize = 43, fontStyle = FontStyle.Bold };
            inventoryQuantity = new GUIStyle(inventoryName) { alignment = TextAnchor.MiddleRight, fontSize = 27 };
            inventoryBack = new GUIStyle(GUI.skin.button)
            {
                font = IslandUiArt.Serif, fontSize = 21, alignment = TextAnchor.MiddleCenter
            };
            inventoryBack.normal.background = focusBackground;
            inventoryBack.hover.background = inventoryBack.active.background = focusBackground;
            inventoryBack.normal.textColor = IslandUiArt.Ivory;
            inventoryBack.hover.textColor = inventoryBack.active.textColor = Color.white;
        }

        private void DrawConversation(float width, float height)
        {
            const float rowHeight = 26f;
            const float rowPitch = 30f;
            const float actionHeight = 24f;
            const float bottom = 18f;

            float textWidth = Mathf.Min(640f, width - 70f);
            float left = (width - textWidth) * 0.5f;
            subtitleLine.fontSize = Mathf.RoundToInt(24f * IslandInterfacePanels.SubtitleScale);
            string reaction = shownEvidence == null ? null : ReactionTo(shownEvidence);
            string line = reaction ?? reply?.Answer ?? speaker.Greeting;
            float lineHeight = subtitleLine.CalcHeight(new GUIContent(line), textWidth);
            bool hasReply = reply != null || shownEvidence != null;
            int choiceCount = shownEvidence != null ? 0 : CountChoices();
            float actionsY = height - bottom - actionHeight;
            float choicesY = actionsY - choiceCount * rowPitch;
            float lineY = choicesY - lineHeight - 9f;
            float nameY = lineY - 23f;

            GUI.DrawTexture(new Rect(0, nameY - 42f, width, height - nameY + 42f), subtitleGradient);
            GUI.Label(new Rect(left, nameY, textWidth, 21f),
                reaction == null && reply?.Kind == EntryKind.Observação ? "Observação" : speaker.Name, subtitleName);
            if (shownEvidence != null && reaction == null)
                GUI.Label(new Rect(left + textWidth - 260f, nameY, 260f, 21f),
                    "Pista mostrada · " + shownEvidence.Source, subtitleExit);
            GUI.Label(new Rect(left, lineY, textWidth, lineHeight), line, subtitleLine);

            if (GUI.Button(new Rect(left + textWidth - 156f, actionsY, 156f, actionHeight),
                    shownEvidence != null ? "Encerrar conversa" : "Encerrar conversa  ·  Esc", subtitleExit))
            {
                ClosePanel();
                return;
            }

            if (hasReply && GUI.Button(new Rect(left, actionsY, 180f, actionHeight),
                    shownEvidence != null ? "‹  Voltar à conversa" : "‹  Voltar aos assuntos", subtitleChoice))
            {
                if (shownEvidence != null)
                    shownEvidence = null;
                else
                {
                    reply = null;
                    focusedChoice = -1;
                }
                return;
            }

            if (shownEvidence != null) return;

            int index = 0;
            if (reply == null)
            {
                foreach (var topic in speaker.Topics)
                {
                    if (!IsAvailable(topic)) continue;
                    var style = index == Mathf.Max(0, focusedChoice) ? subtitleFocus : subtitleChoice;
                    var row = new Rect(left, choicesY + index * rowPitch, textWidth, rowHeight);
                    if (GUI.Button(row, topic.Question, style))
                    {
                        SelectTopic(topic);
                        return;
                    }
                    index++;
                }
            }

            if (GUI.Button(new Rect(left, choicesY + index * rowPitch, textWidth, rowHeight),
                    "Mostrar pista", index == focusedChoice ? subtitleFocus : subtitleChoice))
                OpenEvidencePicker();
        }

        private void InitializeStyles()
        {
            if (promptStyle != null) return;
            promptStyle = new GUIStyle(GUI.skin.box) { fontSize = 17, alignment = TextAnchor.MiddleCenter };
            promptStyle.normal.textColor = new Color(0.92f, 0.93f, 0.87f);

            subtitleGradient = CreateGradient();
            choiceBackground = CreateSwatch(new Color(0.025f, 0.045f, 0.055f, 0.42f));
            focusBackground = CreateSwatch(new Color(0.17f, 0.32f, 0.40f, 0.94f));
            subtitleName = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
            subtitleName.normal.textColor = new Color(0.68f, 0.84f, 0.92f);
            subtitleLine = new GUIStyle(GUI.skin.label) { fontSize = 24, wordWrap = true };
            subtitleLine.normal.textColor = IslandUiArt.Ivory;
            subtitleLine.font = subtitleName.font = IslandUiArt.Serif;
            subtitleChoice = new GUIStyle
            {
                font = GUI.skin.label.font,
                fontSize = 16,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(10, 10, 0, 0)
            };
            subtitleChoice.normal.background = choiceBackground;
            subtitleChoice.normal.textColor = new Color(0.91f, 0.94f, 0.95f);
            subtitleChoice.hover.background = subtitleChoice.active.background = focusBackground;
            subtitleChoice.hover.textColor = subtitleChoice.active.textColor = Color.white;
            subtitleFocus = new GUIStyle(subtitleChoice);
            subtitleFocus.normal.background = focusBackground;
            subtitleFocus.normal.textColor = Color.white;
            subtitleExit = new GUIStyle(subtitleChoice) { fontSize = 13, alignment = TextAnchor.MiddleRight };
            subtitleExit.normal.background = null;
            subtitleExit.normal.textColor = new Color(0.77f, 0.83f, 0.85f);
        }

        private static Texture2D CreateGradient()
        {
            const int height = 64;
            var gradient = new Texture2D(1, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < height; y++)
            {
                float opacity = 0.98f * Mathf.SmoothStep(0f, 1f, (1f - y / (height - 1f)) * 1.17f);
                gradient.SetPixel(0, y, new Color(0.018f, 0.029f, 0.036f, opacity));
            }
            gradient.Apply(false, true);
            return gradient;
        }

        private static Texture2D CreateSwatch(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, color);
            texture.Apply(false, true);
            return texture;
        }
    }
}
