using System;
using System.Collections.Generic;
using Freyja.Environment;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Freyja.Prototype
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-150)]
    public sealed class IslandInterfacePanels : MonoBehaviour
    {
        private enum Panel { None, Title, Pause, Settings, Inspection, Delivery, DayEnd }

        private const string BoardingNotice = "A passagem de Ivo está prevista no próximo barco do continente.";
        private const string NoticeText = "Passageiro: Ivo Batista\nEmbarque: próximo barco do continente";
        private const string VolumePreference = "freyja.volume";
        private const string SubtitlePreference = "freyja.subtitleScale";

        [SerializeField] private CaisSessionController session;
        [SerializeField] private IslandDialogue dialogue;
        [SerializeField] private Transform player;
        [SerializeField] private Transform boardingNotice;
        [SerializeField, Min(0.5f)] private float inspectionRange = 2f;

        private static readonly Color Ivory = new Color32(248, 238, 217, 255);
        private static readonly Color Ink = IslandUiArt.Ink;
        private static readonly Color Navy = new Color32(13, 28, 39, 244);
        private static readonly Color Focus = new Color32(49, 88, 110, 255);

        internal static float SubtitleScale { get; private set; } = 1f;
        private Panel panel;
        private Panel returnTo;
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
        private GUIStyle title, heading, line, button, paperHeading, paperLine, largeLine, menuOption, outcomeHeading, outcomeLine;
        private Texture2D focusTexture, buttonTexture;

        public string InspectionAction => session != null && session.IsCaptured && !session.IsModalOpen &&
            boardingNotice != null && player != null &&
            (player.position - boardingNotice.position).sqrMagnitude <= inspectionRange * inspectionRange
            ? "Examinar aviso de embarque" : null;

        private void Awake()
        {
            lighting = FindFirstObjectByType<CoastalDayNight>();
            volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePreference, 1f));
            AudioListener.volume = volume;
            SubtitleScale = Mathf.Clamp(PlayerPrefs.GetFloat(SubtitlePreference, 1f), 1f, 1.4f);
        }

        private void Update()
        {
            if (session == null || !session.IsInitialized) return;
            if (!started)
            {
                started = true;
                Open(Panel.Title);
                return;
            }

            var keyboard = Keyboard.current;
            if (keyboard?.enterKey.wasPressedThisFrame == true)
            {
                if (panel is Panel.Title or Panel.Pause) Close(true);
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
            if (InspectionAction == null || !Open(Panel.Inspection)) return false;
            enlarged = false;
            Vector3 origin = boardingNotice.position;
            SetView(origin + new Vector3(-.48f, .71f, -.82f),
                origin + new Vector3(.24f, -.13f, .10f), 48f);
            dialogue?.RegisterObservedClue("E01", "Aviso de embarque", "Galpão do cais", BoardingNotice);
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

        private bool Open(Panel next)
        {
            if (session == null || !session.IsInitialized || session.IsModalOpen || panel != Panel.None)
                return false;

            recapture = session.IsCaptured;
            panel = next;
            session.SetModalOpen(true);
            if (next == Panel.Title && boardingNotice != null)
            {
                Vector3 shore = boardingNotice.position;
                SetView(shore + new Vector3(-14, 3.4f, -18f), shore + new Vector3(-2, 3.4f, 0), 45f);
                if (lighting != null) lighting.PreviewHour = 6.35f;
            }

            return true;
        }

        private void SetView(Vector3 position, Vector3 focus, float fov)
        {
            if (session.CameraRig == null || session.CameraRig.ViewCamera == null) return;
            session.CameraRig.ShowConversation(position, Quaternion.LookRotation(focus - position), fov);
            presentationCamera = true;
        }

        private void RestoreView()
        {
            if (lighting != null) lighting.PreviewHour = null;
            deliveryFraming?.End();
            deliveryFraming = null;
            if (presentationCamera && session != null && session.CameraRig != null)
                session.CameraRig.EndConversation();
            presentationCamera = false;
        }

        private void Close(bool takeControl = false)
        {
            RestoreView();
            panel = Panel.None;
            confirmDelivery = null;
            continueDay = null;
            evidence = null;
            included = null;
            session.SetModalOpen(false, takeControl || recapture);
        }

        private void OnGUI()
        {
            if (panel == Panel.None) return;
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

        private void DrawMenu(float width, float height)
        {
            bool titleScreen = panel == Panel.Title;
            IslandUiArt.SideShade(new Rect(0, 0, width * .72f, height));
            var area = new Rect(48, height * .135f, Mathf.Min(340, width * .50f), 340);
            GUILayout.BeginArea(area);
            GUILayout.Label(titleScreen ? "FREYJA" : "Pausa", title);
            GUILayout.Space(19);
            if (MenuOption(titleScreen ? "Novo jogo" : "Continuar", true))
                Close(true);
            if (MenuOption("Configurações"))
            {
                returnTo = panel;
                panel = Panel.Settings;
            }
            if (titleScreen && MenuOption("Sair"))
                Application.Quit();
            GUILayout.EndArea();
        }

        private bool MenuOption(string label, bool primary = false)
        {
            Rect row = GUILayoutUtility.GetRect(150, 40, GUILayout.ExpandWidth(true));
            bool highlighted = primary || row.Contains(Event.current.mousePosition);
            bool pressed = GUI.Button(row, label, menuOption);
            if (highlighted)
                IslandUiArt.Fill(new Rect(row.x + 2, row.yMax - 3, menuOption.CalcSize(new GUIContent(label)).x, 2),
                    IslandUiArt.Blue);
            return pressed;
        }

        private void DrawSettings(float width, float height)
        {
            Begin(new Rect((width - 430) * .5f, (height - 284) * .5f, 430, 284), Navy);
            GUILayout.Label("Configurações", heading);
            GUILayout.Label($"Volume geral  {Mathf.RoundToInt(volume * 100)}%", line);
            volume = GUILayout.HorizontalSlider(volume, 0f, 1f);
            AudioListener.volume = volume;
            GUILayout.Space(14);
            GUILayout.Label($"Tamanho da legenda  {Mathf.RoundToInt(SubtitleScale * 100)}%", line);
            SubtitleScale = GUILayout.HorizontalSlider(SubtitleScale, 1f, 1.4f);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Voltar", button)) CloseSettings();
            GUILayout.EndArea();
        }

        private void CloseSettings()
        {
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
            GUILayout.Label("Registro do cais", paperHeading);
            GUILayout.Space(12);
            IslandUiArt.Fill(GUILayoutUtility.GetRect(120, 1, GUILayout.ExpandWidth(true)), IslandUiArt.Blue);
            GUILayout.Space(20);
            GUILayout.Label(NoticeText, enlarged ? largeLine : paperLine);
            GUILayout.FlexibleSpace();
            if (!enlarged && GUILayout.Button("Leitura ampliada", button)) enlarged = true;
            if (GUILayout.Button("Voltar", button)) Close();
            GUILayout.EndArea();
        }

        private void DrawDelivery(float width, float height)
        {
            var bounds = new Rect((width - 540) * .5f, height - 250, 540, 218);
            IslandUiArt.Fill(bounds, IslandUiArt.Blue);
            bounds = new Rect(bounds.x+1, bounds.y+1, bounds.width-2, bounds.height-2);
            Begin(bounds, Navy);
            GUILayout.Label($"Entregar a lagarta a {recipient}?", heading);
            if (evidence.Length != 0)
            {
                GUILayout.Label("Pistas que sustentam sua decisão", line);
                evidenceScroll = GUILayout.BeginScrollView(evidenceScroll);
                for (int i = 0; i < evidence.Length; i++)
                    included[i] = GUILayout.Toggle(included[i], evidence[i]);
                GUILayout.EndScrollView();
            }
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            bool deliver = GUILayout.Button("Entregar", button);
            bool back = GUILayout.Button("Voltar", button);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
            if (back) Close();
            if (deliver) ConfirmDelivery();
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
            bool advance = MenuOption("Continuar", true);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
            if (advance) AdvanceDay();
        }

        private void AdvanceDay()
        {
            var next = continueDay;
            Close();
            next();
        }

        private static void Begin(Rect bounds, Color background)
        {
            Color previous = GUI.color;
            GUI.color = background;
            GUI.DrawTexture(bounds, Texture2D.whiteTexture);
            GUI.color = previous;
            GUILayout.BeginArea(new Rect(bounds.x+24, bounds.y+18, bounds.width-48, bounds.height-36));
        }

        private void InitializeStyles()
        {
            if (heading != null) return;
            heading = MakeLabel(25, Ivory, FontStyle.Bold);
            title = MakeLabel(72, Ivory, FontStyle.Normal);
            title.font = heading.font = IslandUiArt.Serif;
            outcomeHeading = new GUIStyle(heading) { alignment = TextAnchor.MiddleCenter, fontSize = 33 };
            outcomeLine = new GUIStyle(MakeLabel(22, Ivory, FontStyle.Normal)) { alignment = TextAnchor.MiddleCenter };
            menuOption = new GUIStyle(MakeLabel(23, Ivory, FontStyle.Normal))
            {
                font = IslandUiArt.Serif, alignment = TextAnchor.MiddleLeft
            };
            line = MakeLabel(19, Ivory, FontStyle.Normal);
            paperHeading = MakeLabel(32, Ink, FontStyle.Bold);
            paperLine = MakeLabel(21, Ink, FontStyle.Normal);
            largeLine = MakeLabel(28, Ink, FontStyle.Normal);
            paperHeading.font = paperLine.font = largeLine.font = IslandUiArt.Serif;
            focusTexture = Swatch(Focus);
            buttonTexture = Swatch(new Color32(25, 51, 67, 255));
            button = new GUIStyle(GUI.skin.button) { fontSize = 18, fixedHeight = 38 };
            button.normal.background = buttonTexture;
            button.normal.textColor = button.hover.textColor = button.focused.textColor = Ivory;
            button.hover.background = button.focused.background = button.active.background = focusTexture;
        }

        private static Texture2D Swatch(Color color)
        {
            var texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        private static GUIStyle MakeLabel(int size, Color color, FontStyle weight)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = weight, wordWrap = true };
            style.normal.textColor = color;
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
