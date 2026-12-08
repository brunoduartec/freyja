using System;
using System.Collections.Generic;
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
        private static readonly Color Ink = new Color32(24, 44, 57, 255);
        private static readonly Color Paper = new Color32(234, 219, 188, 255);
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
        private GUIStyle title, heading, line, button, paperHeading, paperLine, largeLine;
        private Texture2D focusTexture, buttonTexture;

        public string InspectionAction => session != null && session.IsCaptured && !session.IsModalOpen &&
            boardingNotice != null && player != null &&
            (player.position - boardingNotice.position).sqrMagnitude <= inspectionRange * inspectionRange
            ? "Examinar aviso de embarque" : null;

        private void Awake()
        {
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
            dialogue?.RegisterObservedClue("E01", "Aviso de embarque", "Galpão do cais", BoardingNotice);
            return true;
        }

        // O fluxo de campanha fornece o destinatário e recebe os índices das peças selecionadas.
        public bool RequestDelivery(string recipientName, IReadOnlyList<string> pieces, Action<IReadOnlyList<int>> confirm)
        {
            if (string.IsNullOrWhiteSpace(recipientName) || confirm == null || !Open(Panel.Delivery))
                return false;

            recipient = recipientName;
            evidence = new string[pieces?.Count ?? 0];
            included = new bool[evidence.Length];
            for (int i = 0; i < evidence.Length; i++) evidence[i] = pieces[i];
            evidenceScroll = Vector2.zero;
            confirmDelivery = confirm;
            return true;
        }

        public bool PresentDayEnd(string headingText, string resultText, Action advance)
        {
            if (string.IsNullOrWhiteSpace(headingText) || string.IsNullOrWhiteSpace(resultText) ||
                advance == null || !Open(Panel.DayEnd)) return false;

            dayHeading = headingText;
            dayResult = resultText;
            dayScroll = Vector2.zero;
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
            return true;
        }

        private void Close(bool takeControl = false)
        {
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
            var area = new Rect(40, (height - 274) * 0.5f, 300, 274);
            Begin(area, Navy);
            GUILayout.Label(titleScreen ? "FREYJA" : "Pausa", title);
            if (GUILayout.Button(titleScreen ? "Novo jogo" : "Continuar", button))
                Close(true);
            if (GUILayout.Button("Configurações", button))
            {
                returnTo = panel;
                panel = Panel.Settings;
            }
            if (titleScreen && GUILayout.Button("Sair", button))
                Application.Quit();
            GUILayout.EndArea();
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
            float bodyTop = (height - 340) * .5f;
            Begin(new Rect((width - 840) * .5f, bodyTop, 450, 340), Paper);
            GUILayout.FlexibleSpace();
            GUILayout.Label("Aviso de embarque", paperHeading);
            GUILayout.Space(12);
            GUILayout.Label(NoticeText, paperLine);
            GUILayout.FlexibleSpace();
            GUILayout.EndArea();

            Begin(new Rect((width - 840) * .5f + 470, bodyTop, 370, 340), Navy);
            GUILayout.Label("Registro do cais", heading);
            GUILayout.Space(12);
            if (enlarged)
                GUILayout.Label(NoticeText, largeLine);
            else if (GUILayout.Button("Leitura ampliada", button))
                enlarged = true;
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Voltar", button)) Close();
            GUILayout.EndArea();
        }

        private void DrawDelivery(float width, float height)
        {
            Begin(new Rect((width - 540) * .5f, height - 285, 540, 252), Navy);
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
            Begin(new Rect((width - 540) * .5f, height - 212, 540, 182), Navy);
            dayScroll = GUILayout.BeginScrollView(dayScroll);
            GUILayout.Label(dayHeading, heading);
            GUILayout.Label(dayResult, line);
            GUILayout.EndScrollView();
            bool advance = GUILayout.Button("Continuar", button);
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
            title = MakeLabel(48, Ivory, FontStyle.Bold);
            line = MakeLabel(19, Ivory, FontStyle.Normal);
            paperHeading = MakeLabel(32, Ink, FontStyle.Bold);
            paperLine = MakeLabel(21, Ink, FontStyle.Normal);
            largeLine = MakeLabel(28, Ivory, FontStyle.Normal);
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
            if (focusTexture != null) Destroy(focusTexture);
            if (buttonTexture != null) Destroy(buttonTexture);
        }
    }
}
