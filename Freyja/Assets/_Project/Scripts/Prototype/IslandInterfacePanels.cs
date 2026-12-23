using System;
using System.Collections.Generic;
using Freyja.Audio;
using Freyja.Environment;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Freyja.Prototype
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-150)]
    public sealed class IslandInterfacePanels : MonoBehaviour
    {
        internal enum Panel { None, Title, Pause, Settings, Inspection, Delivery, DayEnd }

        private const string BoardingNotice = "A passagem de Ivo está prevista no próximo barco do continente.";
        private const string NoticeText = "Passageiro: Ivo Batista\nEmbarque: próximo barco do continente";
        private const string VolumePreference = "freyja.volume";
        private const string SubtitlePreference = "freyja.subtitleScale";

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
        private int selected;
        private Vector2 lastPointer;
        private float menuOpenedAt;
        private bool titleView;
        private bool started;
        private bool enlarged;
        private bool recapture;
        private float volume;
        private string recipient;
        private string[] evidence;
        private bool[] included;
        private Vector2 evidenceScroll;
        private Action<IReadOnlyList<int>> confirmDelivery;
        private Action continueDay;
        private string dayHeading;
        private string dayResult;
        private Vector2 dayScroll;
        private CoastalDayNight lighting;
        private ConversationFraming deliveryFraming;
        private bool presentationCamera;
        private GUIStyle title, heading, line, evidenceLine, button, paperHeading, paperLine, largeLine, menuOption, outcomeHeading, outcomeLine;
        private Texture2D focusTexture, buttonTexture;
        private float objectiveSeconds;
        private bool firstNoticeReading;
        private ReadableClue reading;
        private GUIStyle clueLine, clueLineLarge;
        private GUIStyle objectiveTitle, objectiveText;

        internal Transform NoticeAnchor => boardingNotice;
        // Estado lido pelo diretor de áudio (spec 228).
        internal Panel CurrentPanel => panel;
        internal Panel ReturnPanel => returnTo;
        internal int MenuSelection => selected;
        internal string DayResult => dayResult;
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
                return clue != null ? clue.Action : NoticeInReach ? "Examinar aviso de embarque" : null;
            }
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
            lighting = FindFirstObjectByType<CoastalDayNight>();
            volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePreference, 1f));
            AudioListener.volume = volume;
            SubtitleScale = Mathf.Clamp(PlayerPrefs.GetFloat(SubtitlePreference, 1f), 1f, 1.4f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRestartRequest() => restartIntoOpening = false;

        private void Update()
        {
            if (session == null || !session.IsInitialized) return;
            if (!started)
            {
                started = true;
                bool playOpening = restartIntoOpening;
                restartIntoOpening = false;
                if (playOpening && opening != null && opening.Play()) return;
                Open(Panel.Title);
                return;
            }

            if (titleView) DriftTitleView();
            if (ShowingObjective)
                objectiveSeconds -= Time.unscaledDeltaTime;

            var keyboard = Keyboard.current;
            if (keyboard != null && panel is Panel.Title or Panel.Pause)
            {
                int count = MenuLabels.Length;
                if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame)
                    selected = (selected + 1) % count;
                if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame)
                    selected = (selected + count - 1) % count;
            }
            if (keyboard?.enterKey.wasPressedThisFrame == true)
            {
                if (panel is Panel.Title or Panel.Pause) ActivateMenu(selected);
                else if (panel == Panel.DayEnd) AdvanceDay();
                else if (panel == Panel.Inspection) enlarged = true;
                return;
            }

            if (keyboard?.escapeKey.wasPressedThisFrame != true) return;
            if (panel == Panel.Settings)
                CloseSettings();
            else if (panel is Panel.Pause or Panel.Inspection or Panel.Delivery)
                Close();
            else if (panel == Panel.None && session.IsCaptured && !session.IsModalOpen)
                Open(Panel.Pause);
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
        public bool RequestDelivery(string recipientName, IReadOnlyList<string> pieces,
            Action<IReadOnlyList<int>> confirm, Transform recipientAnchor = null)
        {
            if (string.IsNullOrWhiteSpace(recipientName) || confirm == null || !Open(Panel.Delivery))
                return false;

            recipient = recipientName;
            evidence = new string[pieces?.Count ?? 0];
            included = new bool[evidence.Length];
            for (int i = 0; i < evidence.Length; i++) evidence[i] = pieces[i];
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
            panel = next;
            selected = 0;
            menuOpenedAt = Time.unscaledTime;
            session.SetModalOpen(true);
            if (next == Panel.Title)
            {
                titleView = true;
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
            included = null;
            if (discussNotice)
            {
                // Mantém o relógio e o controle na mesma pausa da leitura, inclusive ao clicar em Voltar.
                if (opening != null && opening.PlayArgument(this, dialogue, player, recapture)) return;
                ShowPierObjective();
            }
            session.SetModalOpen(false, takeControl || recapture);
        }

        private bool ShowingObjective => objectiveSeconds > 0f && dialogue != null && dialogue.CanShowObjective;

        private void OnGUI()
        {
            if (panel == Panel.None)
            {
                if (ShowingObjective) DrawFirstMission();
                return;
            }
            InitializeStyles();
            Matrix4x4 previous = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1000f, Screen.height / 620f);
            GUI.matrix = previous * Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            switch (panel)
            {
                case Panel.Title:
                case Panel.Pause: DrawMenu(width, height); break;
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
            float textWidth = 372 * unit, textHeight = objectiveText.CalcHeight(objective, textWidth);
            var box = new Rect(22 * unit, 54 * unit, 399 * unit, Mathf.Max(76 * unit, textHeight + 49 * unit));
            IslandUiArt.Fill(box, new Color(Navy.r, Navy.g, Navy.b, Navy.a * GUI.color.a));
            IslandUiArt.Fill(new Rect(box.x, box.y, 3 * unit, box.height), IslandUiArt.Blue * GUI.color);
            box.x += 15 * unit;
            box.y += 8 * unit;
            GUI.Label(box, "Trinta e três", objectiveTitle);
            box.y += 29 * unit;
            GUI.Label(new Rect(box.x, box.y, textWidth, textHeight), objective, objectiveText);
            GUI.color = previous;
        }

        private static readonly string[] TitleLabels = { "Novo jogo", "Configurações", "Sair" };
        private static readonly string[] PauseLabels = { "Continuar", "Configurações" };
        private static readonly string[] PauseLabelsWithOpening = { "Continuar", "Configurações", "Reiniciar e ver abertura" };
        private string[] MenuLabels => panel == Panel.Title ? TitleLabels :
            opening != null ? PauseLabelsWithOpening : PauseLabels;

        private void ActivateMenu(int option)
        {
            if (option == 0)
            {
                bool newGame = panel == Panel.Title;
                Close(true);
                if (newGame && opening != null) opening.Play();
            }
            else if (option == 1)
            {
                returnTo = panel;
                panel = Panel.Settings;
            }
            else if (panel == Panel.Title) Application.Quit();
            else if (panel == Panel.Pause && opening != null && !restartIntoOpening)
            {
                restartIntoOpening = true;
                SceneManager.LoadScene(gameObject.scene.buildIndex);
            }
        }

        private void DrawMenu(float width, float height)
        {
            bool titleScreen = panel == Panel.Title;
            float age = titleScreen ? Time.unscaledTime - menuOpenedAt : 10f;
            if (titleScreen)
            {
                // A câmera chega ao enquadramento sob o escuro e a cena se abre em seguida.
                IslandUiArt.Fill(new Rect(0, 0, width, height), new Color(.026f, .038f, .05f, 1f - Ease(age, .45f, 1.6f)));
                IslandUiArt.SideShade(new Rect(0, 0, width * .42f, height), .42f * Ease(age, .6f, 1.2f));
            }
            else IslandUiArt.SideShade(new Rect(0, 0, width * .72f, height));

            float left = 64f;
            float y = height * .15f;
            float shown = Ease(age, .9f, 1.1f);
            ShadowLabel(new Rect(left - 4, y + (1f - shown) * 10f, 480, 112), titleScreen ? "FREYJA" : "Pausa", title, shown);
            y += 112;
            IslandUiArt.Fill(new Rect(left, y, 208f * shown, 1.5f), Fade(Ivory, .75f * shown));
            y += 26;

            string[] labels = MenuLabels;
            Vector2 pointer = Event.current.mousePosition;
            bool pointerMoved = (pointer - lastPointer).sqrMagnitude > .01f;
            if (Event.current.type == EventType.Repaint) lastPointer = pointer;
            int chosen = -1;
            for (int i = 0; i < labels.Length; i++)
            {
                var row = new Rect(left, y + i * 46, titleScreen ? 230 : 340, 42);
                if (pointerMoved && row.Contains(pointer)) selected = i;
                float visible = Ease(age, 1.3f + i * .14f, .7f);
                if (DrawOption(row, labels[i], i == selected, visible)) chosen = i;
            }
            if (chosen >= 0) ActivateMenu(chosen);
        }

        // A opção destacada avança um pouco e ganha o traço azul; as outras ficam mais discretas.
        private bool DrawOption(Rect row, string label, bool highlighted, float visible)
        {
            bool pressed = GUI.Button(row, GUIContent.none, GUIStyle.none);
            float indent = highlighted ? 22f : 0f;
            if (highlighted)
                IslandUiArt.Fill(new Rect(row.x, row.center.y, 13f * visible, 2f), Fade(IslandUiArt.Blue, visible));
            ShadowLabel(new Rect(row.x + indent, row.y, row.width, row.height), label, menuOption,
                visible * (highlighted ? 1f : .82f));
            return pressed;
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
            style.normal.textColor = IslandUiArt.Tone(new Color(.026f, .038f, .05f, 1f));
            GUI.Label(new Rect(area.x + 1.5f, area.y + 2f, area.width, area.height), text, style);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            style.normal.textColor = ink;
            GUI.Label(area, text, style);
            GUI.color = previous;
        }

        private void DrawSettings(float width, float height)
        {
            Begin(new Rect((width - 430) * .5f, (height - 452) * .5f, 430, 452), Navy);
            GUILayout.Label("Configurações", heading);
            GUILayout.Label($"Volume geral  {Mathf.RoundToInt(volume * 100)}%", line);
            volume = GUILayout.HorizontalSlider(volume, 0f, 1f);
            AudioListener.volume = volume;
            GUILayout.Space(10);
            FreyjaAudio.MusicVolume = VolumeSlider("Música", FreyjaAudio.MusicVolume);
            FreyjaAudio.AmbientVolume = VolumeSlider("Ambiente", FreyjaAudio.AmbientVolume);
            FreyjaAudio.EffectsVolume = VolumeSlider("Efeitos e interface", FreyjaAudio.EffectsVolume);
            GUILayout.Space(14);
            GUILayout.Label($"Tamanho da legenda  {Mathf.RoundToInt(SubtitleScale * 100)}%", line);
            SubtitleScale = GUILayout.HorizontalSlider(SubtitleScale, 1f, 1.4f);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Voltar", button)) CloseSettings();
            GUILayout.EndArea();
        }

        private float VolumeSlider(string label, float value)
        {
            GUILayout.Label($"{label}  {Mathf.RoundToInt(value * 100)}%", line);
            value = GUILayout.HorizontalSlider(value, 0f, 1f);
            GUILayout.Space(8);
            return value;
        }

        private void CloseSettings()
        {
            FreyjaAudio.SavePreferences();
            PlayerPrefs.SetFloat(VolumePreference, volume);
            PlayerPrefs.SetFloat(SubtitlePreference, SubtitleScale);
            PlayerPrefs.Save();
            panel = returnTo;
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
            if (reading != null) DrawClueLines();
            else GUILayout.Label(NoticeText, enlarged ? largeLine : paperLine);
            GUILayout.FlexibleSpace();
            if (!enlarged && GUILayout.Button("Leitura ampliada", button)) enlarged = true;
            if (GUILayout.Button("Voltar", button)) Close();
            GUILayout.EndArea();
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
            float tall = 232 + Mathf.Clamp(evidence.Length - 2, 0, 3) * 30;
            var bounds = new Rect((width - 540) * .5f, height - 32 - tall, 540, tall);
            IslandUiArt.Fill(bounds, IslandUiArt.Blue);
            bounds = new Rect(bounds.x+1, bounds.y+1, bounds.width-2, bounds.height-2);
            Begin(bounds, Navy);
            GUILayout.Label($"Entregar o lagarto a {recipient}?", heading);
            if (evidence.Length != 0)
            {
                GUILayout.Label("Pistas que sustentam sua decisão", line);
                evidenceScroll = GUILayout.BeginScrollView(evidenceScroll);
                for (int i = 0; i < evidence.Length; i++) included[i] = EvidenceOption(evidence[i], included[i]);
                GUILayout.EndScrollView();
            }
            else GUILayout.FlexibleSpace(); // com pistas, a sobra é da lista
            GUILayout.BeginHorizontal();
            bool deliver = GUILayout.Button("Entregar", button);
            bool back = GUILayout.Button("Voltar", button);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
            if (back) Close();
            if (deliver) ConfirmDelivery();
        }

        private bool EvidenceOption(string text, bool chosen)
        {
            var content = new GUIContent(text);
            Rect row = GUILayoutUtility.GetRect(content, evidenceLine, GUILayout.ExpandWidth(true));
            chosen = GUI.Toggle(row, chosen, content, evidenceLine);
            var box = new Rect(row.x, row.y + 6, 16, 16);
            IslandUiArt.Fill(box, Ivory);
            IslandUiArt.Fill(new Rect(box.x + 2, box.y + 2, 12, 12), new Color(Navy.r, Navy.g, Navy.b));
            if (chosen) IslandUiArt.Fill(new Rect(box.x + 4, box.y + 4, 8, 8), Ivory);
            return chosen;
        }

        private void ConfirmDelivery()
        {
            var selected = new List<int>();
            for (int i = 0; i < included.Length; i++)
                if (included[i]) selected.Add(i);
            var confirm = confirmDelivery;
            Close();
            confirm(selected);
        }

        private void DrawDayEnd(float width, float height)
        {
            IslandUiArt.BottomShade(new Rect(0, height * .56f, width, height * .44f));
            GUILayout.BeginArea(new Rect((width - 540) * .5f, height - 179, 540, 150));
            dayScroll = GUILayout.BeginScrollView(dayScroll);
            GUILayout.Label(dayHeading, outcomeHeading);
            GUILayout.Label(dayResult, outcomeLine);
            GUILayout.EndScrollView();
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            bool advance = MenuOption("Continuar");
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
            if (advance) AdvanceDay();
        }

        private bool MenuOption(string label)
        {
            Rect row = GUILayoutUtility.GetRect(150, 40, GUILayout.ExpandWidth(true));
            bool pressed = GUI.Button(row, label, menuOption);
            IslandUiArt.Fill(new Rect(row.x + 2, row.yMax - 3, menuOption.CalcSize(new GUIContent(label)).x, 2),
                IslandUiArt.Blue);
            return pressed;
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
            heading = MakeLabel(25, Ivory, FontStyle.Bold);
            title = MakeLabel(88, Ivory, FontStyle.Normal);
            title.font = heading.font = IslandUiArt.Serif;
            outcomeHeading = new GUIStyle(heading) { alignment = TextAnchor.MiddleCenter, fontSize = 33 };
            outcomeLine = new GUIStyle(MakeLabel(22, Ivory, FontStyle.Normal)) { alignment = TextAnchor.MiddleCenter };
            menuOption = new GUIStyle(MakeLabel(26, Ivory, FontStyle.Normal))
            {
                font = IslandUiArt.Serif, alignment = TextAnchor.MiddleLeft, wordWrap = false
            };
            line = MakeLabel(19, Ivory, FontStyle.Normal);
            evidenceLine = new GUIStyle(line) { padding = new RectOffset(28, 0, 2, 4), margin = new RectOffset(4, 4, 0, 0) };
            evidenceLine.onNormal.textColor = line.normal.textColor;
            paperHeading = MakeLabel(32, Ink, FontStyle.Bold);
            paperLine = MakeLabel(21, Ink, FontStyle.Normal);
            largeLine = MakeLabel(28, Ink, FontStyle.Normal);
            paperHeading.font = paperLine.font = largeLine.font = IslandUiArt.Serif;
            focusTexture = Swatch(Focus);
            buttonTexture = Swatch(new Color32(25, 51, 67, 255));
            button = new GUIStyle(GUI.skin.button) { fontSize = 18, fixedHeight = 38 };
            button.normal.background = buttonTexture;
            button.normal.textColor = button.hover.textColor = button.focused.textColor = IslandUiArt.Tone(Ivory);
            button.hover.background = button.focused.background = button.active.background = focusTexture;
        }

        private static Texture2D Swatch(Color color)
        {
            var texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, IslandUiArt.Tone(color));
            texture.Apply();
            return texture;
        }

        private static GUIStyle MakeLabel(int size, Color color, FontStyle weight)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = weight, wordWrap = true };
            style.normal.textColor = IslandUiArt.Tone(color);
            return style;
        }

        private void OnDestroy()
        {
            RestoreView();
            if (focusTexture != null) Destroy(focusTexture);
            if (buttonTexture != null) Destroy(buttonTexture);
        }
    }
}
