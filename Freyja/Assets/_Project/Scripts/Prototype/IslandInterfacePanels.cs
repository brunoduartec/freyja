using System;
using System.Collections.Generic;
using Freyja.Audio;
using Freyja.Environment;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Freyja.Prototype
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-150)]
    public sealed partial class IslandInterfacePanels : MonoBehaviour
    {
        internal enum Panel { None, Title, Pause, Settings, Leave, Inspection, Delivery, DayEnd }

        private const string BoardingNotice = "A passagem de Ivo está prevista no próximo barco do continente. Há uma marca a tinta sob o texto.";
        private const string NoticeText = "Passageiro: Ivo Batista\nEmbarque: próximo barco do continente";
        private const string VolumePreference = "freyja.volume";
        private const string SubtitlePreference = "freyja.subtitleScale";
        private const string QualityPreference = "freyja.quality";

        [SerializeField] private CaisSessionController session;
        [SerializeField] private IslandDialogue dialogue;
        [SerializeField] private Transform player;
        [SerializeField] private Transform boardingNotice;
        [SerializeField, Min(0.5f)] private float inspectionRange = 2f;
        [Tooltip("Toca ao escolher Novo jogo. Vazio: vai direto ao cais.")]
        [SerializeField] private OpeningSequence opening;

        private static readonly Color Ivory = new Color32(248, 238, 217, 255);
        private static readonly Color Ink = IslandUiArt.Ink;
        private static readonly Color Navy = new Color32(13, 28, 39, 244);
        private static readonly Color Focus = new Color32(49, 88, 110, 255);
        private static readonly Color NavyButton = new Color32(39, 66, 83, 255);
        private static readonly Color PaperButton = new Color32(224, 208, 175, 255);

        // Vista de chegada do menu: manhã com o sol atrás da câmera, batendo de frente na vila.
        private const float TitleHour = 7.2f;
        private const float TitleFov = 45f;
        private const float TitleDriftSeconds = 48f;
        private static readonly Vector3 TitleEye = new Vector3(353f, 10.5f, -87f);
        private static readonly Vector3 TitleFocus = new Vector3(362f, 6f, -51f);

        internal static float SubtitleScale { get; private set; } = 1f;
        private static bool restartIntoOpening;
        private Panel panel;
        private Panel returnTo;
        private readonly FocusRing focus = new(true);
        private float menuOpenedAt;
        private bool titleView;
        private bool started;
        private SaveKeeper saves;
        // A partida que o título oferece, lida ao abri-lo.
        private SavedGame saved;
        private SaveFile.Found found;
        private bool enlarged;
        private bool recapture;
        private float volume;
        private string recipient;
        private string[] evidence;
        // Na ordem em que foram marcadas: a terceira entra no lugar da mais antiga.
        private readonly List<int> included = new();
        // Diz se as peças marcadas não convencem os amigos (spec 254).
        private Func<IReadOnlyList<int>, bool> doubts;
        private bool doubtful;
        private bool evidenceDecided;
        private Vector2 evidenceScroll;
        private Action<IReadOnlyList<int>> confirmDelivery;
        private Action continueDay;
        private string dayHeading;
        private string dayResult;
        private Vector2 dayScroll;
        private CoastalDayNight lighting;
        private ConversationFraming deliveryFraming;
        private bool presentationCamera;
        private GUIStyle title, heading, line, evidenceLine, decidedLine, buttonLabel, paperButtonLabel, paperHeading, paperLine, largeLine, menuOption, outcomeHeading, outcomeLine;
        private float objectiveSeconds;
        private bool firstNoticeReading, noticeDiscussed;
        private ReadableClue reading;
        private GUIStyle clueLine, clueLineLarge;
        private GUIStyle objectiveTitle, objectiveText;

        internal Transform NoticeAnchor => boardingNotice;
        // Estado lido pelo diretor de áudio (spec 228).
        internal Panel CurrentPanel => panel;
        /// <summary>O título ou uma tela aberta a partir dele.</summary>
        internal bool OnTitle => titleView;
        internal string DayResult => dayResult;
        /// <summary>A entrega aberta já traz as peças da acusação do caderno.</summary>
        internal bool DeliveryDecided => panel == Panel.Delivery && evidenceDecided;
        /// <summary>Do título direto para a ilha, sem abertura nem gravação: só para o roteiro automático.</summary>
        internal void LeaveTitle()
        {
            if (panel == Panel.Title) Close(true);
        }

        internal void StopReading()
        {
            if (panel == Panel.Inspection) Close();
        }
        internal bool ObjectiveVisible => ShowingObjective;
        internal Animator HarbourMaster => dialogue != null ? dialogue.HarbourMaster : null;
        internal IslandDialogue Dialogue => dialogue;
        internal Transform Player => player;

        internal void ShowPierObjective()
        {
            if (dialogue == null || boardingNotice == null) return;
            dialogue.FirstMissionStarted = true;
            RemindObjective();
        }

        /// <summary>Mostra o objetivo atual assim que o jogador estiver explorando.</summary>
        internal void RemindObjective() => objectiveSeconds = dialogue.PierObjective != null ? 7f : 0f;

        public string InspectionAction
        {
            get
            {
                if (session == null || !session.IsCaptured || session.IsModalOpen || player == null) return null;
                ReadableClue clue = ClueInReach;
                if (clue == null && !NoticeInReach) return null;
                if (dialogue != null && dialogue.TaskNearer(clue != null ? clue.transform.position : boardingNotice.position, clue?.Id)) return null;
                return clue != null ? clue.Action : "Examinar aviso de embarque";
            }
        }

        /// <summary>O que <see cref="InspectionAction"/> anuncia, para o contorno.</summary>
        internal Transform InspectionTarget
        {
            get
            {
                ReadableClue clue = ClueInReach;
                return clue != null ? clue.transform : NoticeInReach ? boardingNotice : null;
            }
        }

        /// <summary>Aviso e papéis soltos, para o contorno fraco.</summary>
        internal void GatherHighlights(List<HighlightCandidate> into)
        {
            if (boardingNotice != null) into.Add(new HighlightCandidate(boardingNotice, boardingNotice.position, true));
            foreach (ReadableClue clue in ReadableClue.Active)
                into.Add(new HighlightCandidate(clue.transform, clue.transform.position, true));
        }

        private bool NoticeInReach => boardingNotice != null &&
            (player.position - boardingNotice.position).sqrMagnitude <= inspectionRange * inspectionRange;

        // Aviso e papel solto podem estar ao alcance juntos: vale o mais próximo.
        private ReadableClue ClueInReach
        {
            get
            {
                ReadableClue clue = ReadableClue.Nearest(player.position);
                if (clue != null && dialogue != null && dialogue.LizardNearer(clue.transform.position)) return null;
                return clue != null && NoticeInReach && (player.position - boardingNotice.position).sqrMagnitude <
                    (player.position - clue.transform.position).sqrMagnitude ? null : clue;
            }
        }

        private void Awake()
        {
            if (dialogue != null) dialogue.PierPanels = this;
            lighting = FindFirstObjectByType<CoastalDayNight>();
            volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePreference, 1f));
            AudioListener.volume = volume;
            SubtitleScale = Mathf.Clamp(PlayerPrefs.GetFloat(SubtitlePreference, 1f), 1f, 1.4f);
            LoadQuality();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRestartRequest() => restartIntoOpening = false;

        private void Update()
        {
            if (session == null || !session.IsInitialized) return;
            if (!started)
            {
                started = true;
                saves = FindFirstObjectByType<SaveKeeper>();
                if (saves != null && saves.TryResume()) return;
                bool playOpening = restartIntoOpening;
                restartIntoOpening = false;
                if (playOpening && opening != null && opening.Play())
                {
                    if (saves != null) saves.Begin();
                    return;
                }
                Open(Panel.Title);
                return;
            }

            if (titleView) DriftTitleView();
            if (ShowingObjective)
                objectiveSeconds -= Time.unscaledDeltaTime;

            if (session.IsModalOpen) Cursor.visible = !IslandInput.GamepadActive;
            if (panel == Panel.None)
            {
                if (IslandInput.Pause && session.IsCaptured && !session.IsModalOpen)
                {
                    // Antes de abrir: daqui se sai para o título ou do jogo.
                    if (saves != null) saves.Save();
                    Open(Panel.Pause);
                }
                return;
            }
            if (focus.Tick()) return;
            if (panel == Panel.DayEnd) dayScroll.y += IslandInput.Scroll * 260f * Time.unscaledDeltaTime;
            if (IslandInput.Back || (panel == Panel.Pause && IslandInput.Pause)) GoBack();
        }

        private void GoBack()
        {
            if (panel == Panel.Settings) CloseSettings();
            else if (panel == Panel.Leave) Show(titleView ? Panel.Title : Panel.Pause, leaveOption);
            else if (panel is Panel.Pause or Panel.Inspection or Panel.Delivery) Close();
        }

        private void Show(Panel next, int option = 0)
        {
            panel = next;
            focus.Reset(option);
        }

        public bool TryInspect()
        {
            if (InspectionAction == null) return false;
            ReadableClue clue = ClueInReach;
            if (!Open(Panel.Inspection)) return false;
            enlarged = false;
            objectiveSeconds = 0f;
            reading = clue;
            if (reading != null)
            {
                Vector3 paper = reading.transform.position;
                // Vista de cima, com o texto de pé e a folha à esquerda do papel ampliado.
                Vector3 side = -reading.transform.forward, right = reading.transform.right;
                SetView(paper + side * .55f + Vector3.up * 1.05f + right * .22f, paper + right * .22f, 42f);
                if (dialogue != null) dialogue.RegisterReading(reading);
                return true;
            }
            Vector3 origin = boardingNotice.position;
            SetView(origin + new Vector3(-.48f, .71f, -.82f),
                origin + new Vector3(.24f, -.13f, .10f), 48f);
            firstNoticeReading = dialogue != null &&
                dialogue.RegisterObservedClue("E01", "Aviso de embarque", "Galpão do cais", BoardingNotice);
            return true;
        }

        // O fluxo de campanha fornece o destinatário e recebe os índices das peças selecionadas.
        // Decididas no caderno (spec 254), as peças chegam escolhidas e a tela só pede a confirmação.
        public bool RequestDelivery(string recipientName, IReadOnlyList<string> pieces,
            Action<IReadOnlyList<int>> confirm, Transform recipientAnchor = null, bool decided = false,
            Func<IReadOnlyList<int>, bool> unconvincing = null)
        {
            if (string.IsNullOrWhiteSpace(recipientName) || confirm == null || !Open(Panel.Delivery))
                return false;

            recipient = recipientName;
            evidence = new string[pieces?.Count ?? 0];
            included.Clear();
            for (int i = 0; i < evidence.Length; i++)
            {
                evidence[i] = pieces[i];
                if (decided) included.Add(i);
            }
            evidenceDecided = decided;
            doubts = unconvincing;
            Reconsider();
            evidenceScroll = Vector2.zero;
            confirmDelivery = confirm;
            if (player != null && recipientAnchor != null)
                deliveryFraming = ConversationFraming.Begin(session.CameraRig, player, recipientAnchor);
            return true;
        }

        public bool PresentDayEnd(string headingText, string resultText, Action advance)
        {
            if (string.IsNullOrWhiteSpace(headingText) || string.IsNullOrWhiteSpace(resultText) ||
                advance == null || !Open(Panel.DayEnd)) return false;

            dayHeading = headingText;
            dayResult = resultText;
            dayScroll = Vector2.zero;
            if (boardingNotice != null)
            {
                Vector3 shore = boardingNotice.position;
                SetView(shore + new Vector3(0, 1.2f, -15f), shore + new Vector3(2.2f, 2f, 2f), 48f);
            }
            continueDay = advance;
            return true;
        }

        /// <summary>Recomeça a partida do primeiro amanhecer.</summary>
        internal void Restart()
        {
            restartIntoOpening = true;
            SceneManager.LoadScene(gameObject.scene.buildIndex);
        }

        private bool Open(Panel next)
        {
            if (session == null || !session.IsInitialized || session.IsModalOpen || panel != Panel.None)
                return false;

            recapture = session.IsCaptured;
            Show(next);
            menuOpenedAt = Time.unscaledTime;
            session.SetModalOpen(true);
            if (next == Panel.Title)
            {
                titleView = true;
                saved = saves != null ? SaveFile.Read(out found) : null;
                DriftTitleView();
                if (lighting != null) lighting.PreviewHour = TitleHour;
            }

            return true;
        }

        private void DriftTitleView()
        {
            float phase = (Time.unscaledTime - menuOpenedAt) * 2f * Mathf.PI / TitleDriftSeconds;
            var sway = new Vector3(Mathf.Sin(phase) * 1.6f, Mathf.Sin(phase * 2f) * 0.25f, 0f);
            // Em telas mais estreitas a ilha vai para a direita, deixando céu e mar atrás do título.
            float narrow = Mathf.InverseLerp(2f, 1.6f, Screen.width / (float)Mathf.Max(1, Screen.height));
            SetView(TitleEye + sway, TitleFocus + sway * 0.4f + Vector3.left * (4.5f * narrow), TitleFov);
        }

        private void SetView(Vector3 position, Vector3 focus, float fov)
        {
            if (session.CameraRig == null || session.CameraRig.ViewCamera == null) return;
            session.CameraRig.ShowConversation(position, Quaternion.LookRotation(focus - position), fov);
            presentationCamera = true;
        }

        private void RestoreView()
        {
            titleView = false;
            if (lighting != null) lighting.PreviewHour = null;
            deliveryFraming?.End();
            deliveryFraming = null;
            if (presentationCamera && session != null && session.CameraRig != null)
                session.CameraRig.EndConversation();
            presentationCamera = false;
        }

        private void Close(bool takeControl = false)
        {
            bool discussNotice = panel == Panel.Inspection && firstNoticeReading;
            firstNoticeReading = false;
            reading = null;
            RestoreView();
            panel = Panel.None;
            confirmDelivery = null;
            continueDay = null;
            evidence = null;
            included.Clear();
            doubts = null;
            doubtful = false;
            if (discussNotice && DiscussNotice(recapture)) return;
            session.SetModalOpen(false, takeControl || recapture);
        }

        // A leitura e a conversa cedem a mesma pausa à discussão. E01 só se registra ao ler o papel.
        internal bool DiscussNotice(bool capture)
        {
            if (noticeDiscussed) return false;
            noticeDiscussed = opening != null && opening.PlayArgument(this, dialogue, player, capture);
            if (!noticeDiscussed) ShowPierObjective();
            return noticeDiscussed;
        }

        private bool ShowingObjective => objectiveSeconds > 0f && dialogue != null && dialogue.CanShowObjective;

        private void OnGUI()
        {
            if (panel == Panel.None)
            {
                if (ShowingObjective) DrawFirstMission();
                return;
            }
            IslandUiArt.UseSkin();
            InitializeStyles();
            focus.Begin();
            Matrix4x4 previous = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1000f, Screen.height / 620f);
            GUI.matrix = previous * Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            switch (panel)
            {
                case Panel.Title:
                case Panel.Pause:
                case Panel.Leave: DrawMenu(width, height); break;
                case Panel.Settings: DrawSettings(width, height); break;
                case Panel.Inspection: DrawInspection(width, height); break;
                case Panel.Delivery: DrawDelivery(width, height); break;
                case Panel.DayEnd: DrawDayEnd(width, height); break;
            }
            GUI.matrix = previous;
        }

        private void DrawFirstMission()
        {
            float unit = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
            Color previous = GUI.color;
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01(objectiveSeconds * 2f));
            objectiveTitle ??= new GUIStyle { font = IslandUiArt.Serif, normal = { textColor = IslandUiArt.Tone(IslandUiArt.Blue) } };
            objectiveText ??= new GUIStyle { font = IslandUiArt.Serif, normal = { textColor = IslandUiArt.Tone(Ivory) }, wordWrap = true };
            objectiveTitle.fontSize = Mathf.RoundToInt(20 * unit);
            objectiveText.fontSize = Mathf.RoundToInt(18 * unit);
            var objective = new GUIContent(dialogue.PierObjective);
            float textWidth = 317 * unit, textHeight = objectiveText.CalcHeight(objective, textWidth);
            // Largura que deixa livre o nome do lugar, no alto e no meio da tela.
            var box = new Rect(22 * unit, 20 * unit, 344 * unit, Mathf.Max(76 * unit, textHeight + 49 * unit));
            IslandUiArt.Fill(box, new Color(Navy.r, Navy.g, Navy.b, Navy.a * GUI.color.a));
            IslandUiArt.Fill(new Rect(box.x, box.y, 3 * unit, box.height), IslandUiArt.Blue * GUI.color);
            box.x += 15 * unit;
            box.y += 8 * unit;
            GUI.Label(box, "Trinta e três", objectiveTitle);
            box.y += 29 * unit;
            GUI.Label(new Rect(box.x, box.y, textWidth, textHeight), objective, objectiveText);
            GUI.color = previous;
        }

        private static float Ease(float age, float delay, float duration) =>
            Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((age - delay) / duration));

        private static Color Fade(Color color, float alpha) => new Color(color.r, color.g, color.b, color.a * alpha);

        private static void ShadowLabel(Rect area, string text, GUIStyle style, float alpha)
        {
            if (alpha <= 0f) return;
            Color previous = GUI.color;
            Color ink = style.normal.textColor;
            GUI.color = new Color(1f, 1f, 1f, alpha * .55f);
            style.normal.textColor = style.hover.textColor = IslandUiArt.Tone(new Color(.026f, .038f, .05f, 1f));
            GUI.Label(new Rect(area.x + 1.5f, area.y + 2f, area.width, area.height), text, style);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            style.normal.textColor = style.hover.textColor = ink;
            GUI.Label(area, text, style);
            GUI.color = previous;
        }

        private void DrawInspection(float width, float height)
        {
            var bounds = new Rect(width - 394, height * .12f, 346, height * .76f);
            IslandUiArt.Page(bounds, false);
            GUILayout.BeginArea(new Rect(bounds.x + 34, bounds.y + 36, bounds.width - 68, bounds.height - 72));
            GUILayout.Label(reading != null ? reading.Heading : "Registro do cais", paperHeading);
            GUILayout.Space(12);
            IslandUiArt.Fill(GUILayoutUtility.GetRect(120, 1, GUILayout.ExpandWidth(true)), IslandUiArt.Blue);
            GUILayout.Space(20);
            Rect tick = default;
            if (reading != null) DrawClueLines();
            else
            {
                GUILayout.Label(NoticeText, enlarged ? largeLine : paperLine);
                tick = GUILayoutUtility.GetRect(10f, enlarged ? 44f : 34f, GUILayout.ExpandWidth(true));
            }
            GUILayout.FlexibleSpace();
            if (!enlarged) DrawButton("Leitura ampliada", () => enlarged = true, true);
            GUILayout.Space(8);
            DrawButton("Voltar", () => Close(), true);
            GUILayout.EndArea();
            if (tick.height > 1f) DrawTick(new Vector2(bounds.x + 34 + tick.xMax, bounds.y + 36 + tick.yMax - 5f), tick.height - 12f);
        }

        // Fora da área da página: dentro dela, o giro de cada traço giraria junto o deslocamento e jogaria o visto para fora da tela.
        private static void DrawTick(Vector2 corner, float size)
        {
            Vector2 tip = corner - Vector2.right * size;
            IslandDialogue.DrawInkLine(tip - new Vector2(.36f, .42f) * size, tip, 3f, IslandUiArt.Blue);
            IslandDialogue.DrawInkLine(tip, tip + new Vector2(.82f, -1f) * size, 3f, IslandUiArt.Blue);
        }

        private void DrawClueLines()
        {
            clueLine ??= new GUIStyle(paperLine) { wordWrap = false, alignment = TextAnchor.MiddleLeft, padding = new RectOffset() };
            clueLineLarge ??= new GUIStyle(largeLine) { wordWrap = false, alignment = TextAnchor.MiddleLeft, padding = new RectOffset() };
            GUIStyle style = enlarged ? clueLineLarge : clueLine;
            // Alturas fixas: a lista ampliada também cabe acima dos botões.
            foreach (string entry in reading.Lines)
            {
                bool struck = entry.StartsWith("~");
                var text = new GUIContent(struck ? entry.Substring(1) : entry);
                Rect row = GUILayoutUtility.GetRect(10f, enlarged ? 32f : 25f, GUILayout.ExpandWidth(true));
                GUI.Label(row, text, style);
                if (struck)
                    IslandUiArt.Fill(new Rect(row.x - 4f, row.center.y, style.CalcSize(text).x + 8f, enlarged ? 3f : 2f), Ink);
            }
        }

        private void DrawDelivery(float width, float height)
        {
            // Até cinco pistas à vista; as demais ficam na rolagem.
            float tall = 240 + Mathf.Clamp(evidence.Length - 2, 0, 3) * 30;
            if (evidenceDecided)
            {
                // A acusação do caderno cabe inteira, porque não há opção que role a lista.
                float text = 0f;
                foreach (string piece in evidence) text += decidedLine.CalcHeight(new GUIContent(piece), 480);
                tall = Mathf.Clamp(190 + text, 240, height - 64);
            }
            // O lugar do aviso fica reservado: a tela não pula quando ele aparece.
            if (doubts != null) tall = Mathf.Min(tall + 34f, height - 64);
            var bounds = new Rect((width - 540) * .5f, height - 32 - tall, 540, tall);
            IslandUiArt.Fill(bounds, IslandUiArt.Blue);
            bounds = new Rect(bounds.x+1, bounds.y+1, bounds.width-2, bounds.height-2);
            Begin(bounds, Navy);
            GUILayout.Label($"Entregar o lagarto a {recipient}?", heading);
            if (evidence.Length != 0)
            {
                GUILayout.Label(evidenceDecided ? "Pistas que sustentam sua decisão"
                    : $"Escolha até duas pistas: uma coisa e uma fala ({included.Count} de {Accusations.Pieces})", line);
                evidenceScroll = GUILayout.BeginScrollView(evidenceScroll);
                for (int i = 0; i < evidence.Length; i++) DrawEvidence(i);
                GUILayout.EndScrollView();
            }
            else GUILayout.FlexibleSpace(); // com pistas, a sobra é da lista
            if (doubts != null) GUILayout.Label(doubtful ? Accusations.Doubt : " ", decidedLine);
            GUILayout.Space(8);
            GUILayout.BeginHorizontal();
            DrawButton("Entregar", ConfirmDelivery, false);
            GUILayout.Space(12);
            DrawButton("Voltar", () => Close(), false);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawEvidence(int piece)
        {
            var content = new GUIContent(evidence[piece]);
            if (evidenceDecided)
            {
                GUILayout.Label(content, decidedLine);
                return;
            }
            Rect row = GUILayoutUtility.GetRect(content, evidenceLine, GUILayout.ExpandWidth(true));
            if (focus.Add(row, () => { Accusations.Toggle(included, piece); Reconsider(); })) IslandUiArt.Fill(row, Focus);
            GUI.Label(row, content, evidenceLine);
            var box = new Rect(row.x + 6, row.y + 7, 16, 16);
            IslandUiArt.Fill(box, Ivory);
            IslandUiArt.Fill(new Rect(box.x + 2, box.y + 2, 12, 12), new Color(Navy.r, Navy.g, Navy.b));
            if (included.Contains(piece)) IslandUiArt.Fill(new Rect(box.x + 4, box.y + 4, 8, 8), Ivory);
        }

        // Botão de largura inteira. No papel ele é mais claro que a página; no painel, mais claro que o azul.
        private void DrawButton(string label, Action choose, bool onPaper)
        {
            Rect row = GUILayoutUtility.GetRect(10f, 38f, GUILayout.ExpandWidth(true));
            DrawButton(row, label, choose, onPaper);
        }

        private void DrawButton(Rect row, string label, Action choose, bool onPaper)
        {
            bool focused = focus.Add(row, choose);
            IslandUiArt.Fill(row, focused ? Focus : onPaper ? PaperButton : NavyButton);
            if (focused) IslandUiArt.Frame(row, IslandUiArt.Blue);
            GUI.Label(row, label, onPaper && !focused ? paperButtonLabel : buttonLabel);
        }

        private List<int> Chosen() => new(included);

        private void Reconsider() => doubtful = doubts != null && doubts(Chosen());

        internal void ConfirmDelivery()
        {
            List<int> chosen = Chosen();
            var confirm = confirmDelivery;
            Close();
            confirm(chosen);
        }

        private void DrawDayEnd(float width, float height)
        {
            // A última página traz a conta da partida e precisa de mais linhas que o fim de um dia.
            float text = outcomeHeading.CalcHeight(new GUIContent(dayHeading), 500) + outcomeLine.CalcHeight(new GUIContent(dayResult), 500) + 24;
            float tall = Mathf.Clamp(text + 40, 150, height * .7f);
            float shade = Mathf.Max(height * .54f, tall + 90);
            IslandUiArt.BottomShade(new Rect(0, height - shade, width, shade));
            GUILayout.BeginArea(new Rect((width - 540) * .5f, height - 29 - tall, 540, tall));
            dayScroll = GUILayout.BeginScrollView(dayScroll);
            GUILayout.Label(dayHeading, outcomeHeading);
            GUILayout.Label(dayResult, outcomeLine);
            GUILayout.EndScrollView();
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            DrawContinue();
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawContinue()
        {
            const string label = "Continuar";
            float span = menuOption.CalcSize(new GUIContent(label)).x;
            Rect row = GUILayoutUtility.GetRect(span, 40, GUILayout.Width(span));
            focus.Add(row, AdvanceDay);
            GUI.Label(row, label, menuOption);
            IslandUiArt.Fill(new Rect(row.x, row.yMax - 3, span, 2), IslandUiArt.Blue);
        }

        private void AdvanceDay()
        {
            var next = continueDay;
            Close();
            next();
        }

        private static void Begin(Rect bounds, Color background)
        {
            IslandUiArt.Fill(bounds, background);
            GUILayout.BeginArea(new Rect(bounds.x+24, bounds.y+18, bounds.width-48, bounds.height-36));
        }

        private void InitializeStyles()
        {
            if (heading != null) return;
            heading = MakeLabel(28, Ivory, FontStyle.Bold);
            title = MakeLabel(88, Ivory, FontStyle.Normal);
            outcomeHeading = new GUIStyle(heading) { alignment = TextAnchor.MiddleCenter, fontSize = 33 };
            outcomeLine = new GUIStyle(MakeLabel(23, Ivory, FontStyle.Normal)) { alignment = TextAnchor.MiddleCenter };
            menuOption = new GUIStyle(MakeLabel(26, Ivory, FontStyle.Normal))
            {
                alignment = TextAnchor.MiddleLeft, wordWrap = false
            };
            line = MakeLabel(21, Ivory, FontStyle.Normal);
            evidenceLine = new GUIStyle(line) { padding = new RectOffset(32, 6, 2, 4), margin = new RectOffset(0, 0, 0, 0) };
            decidedLine = new GUIStyle(line) { fontSize = 19, padding = new RectOffset(6, 6, 2, 6), margin = new RectOffset(0, 0, 0, 0) };
            paperHeading = MakeLabel(32, Ink, FontStyle.Bold);
            paperLine = MakeLabel(21, Ink, FontStyle.Normal);
            largeLine = MakeLabel(28, Ink, FontStyle.Normal);
            buttonLabel = new GUIStyle(MakeLabel(21, Ivory, FontStyle.Normal)) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            paperButtonLabel = new GUIStyle(MakeLabel(21, Ink, FontStyle.Normal)) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            InitializeSettingsStyles();
        }

        private static GUIStyle MakeLabel(int size, Color color, FontStyle weight)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = weight, wordWrap = true };
            IslandUiArt.SetInk(style, color);
            return style;
        }

        private void OnDestroy()
        {
            RestoreView();
            RestoreEditorQuality();
        }
    }
}
