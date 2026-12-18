using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace Freyja.Prototype
{
    public sealed class PlayerInteractionPrompt : MonoBehaviour
    {
        private const string KeyboardKeyLabel = "E";
        private const string GamepadKeyLabel = "Botão sul";

        [SerializeField] private PlayerInteractionController interaction;
        [SerializeField] private CaisSessionController session;
        [SerializeField] private Text promptText;
        [SerializeField] private InputActionReference interactAction;
        [SerializeField] private IslandDialogue dialogue;
        [SerializeField] private IslandInterfacePanels panels;
        [SerializeField] private CoastalDayNight clock;
        [SerializeField] private NpcWorldRuntimeDriver calendar;
        [SerializeField] private CaisCameraRig cameraRig;

        private static readonly Color Ink = new Color32(244, 233, 210, 255);
        private static readonly Color Plate = new Color32(18, 34, 43, 235);
        private const int SunsetWarningMinute = 17 * 60 + 30;
        private const int SunsetMinute = 18 * 60;

        private Text actionLabel;
        private Text clockLabel;
        private Text noticeLabel;
        private Text notebookHint;
        private Text placeLabel;
        private int displayedDay;
        private int displayedMinute = -1;

        private InputAction interact;
        private bool gamepadActive;
        private string lastText;

        private void Awake()
        {
            if (dialogue == null || promptText == null) return;

            RectTransform root = promptText.rectTransform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            promptText.enabled = false;

            actionLabel = CreateLabel("Ação contextual", new Vector2(.5f, 0), new Vector2(0, 30),
                new Vector2(345, 40), 25);
            noticeLabel = CreateLabel("Aviso", new Vector2(.5f, 0), new Vector2(0, 80),
                new Vector2(320, 34), 19);
            clockLabel = CreateLabel("Relógio", Vector2.one, new Vector2(-22, -20),
                new Vector2(250, 37), 22);
            notebookHint = CreateLabel("Atalhos", Vector2.right, new Vector2(-22, 20),
                new Vector2(242, 30), 16);
            notebookHint.text = "[Tab] Caderno   [I] Inventário";
            placeLabel = CreateLabel("Lugar", new Vector2(.5f, 1), new Vector2(0, -20),
                new Vector2(300, 40), 24);
            if (cameraRig == null) cameraRig = FindFirstObjectByType<CaisCameraRig>();
        }

        private Text CreateLabel(string name, Vector2 anchor, Vector2 offset, Vector2 size, int fontSize)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            RectTransform bounds = (RectTransform)panel.transform;
            bounds.SetParent(promptText.rectTransform, false);
            bounds.anchorMin = bounds.anchorMax = anchor;
            bounds.pivot = anchor;
            bounds.anchoredPosition = offset;
            bounds.sizeDelta = size;
            Image background = panel.GetComponent<Image>();
            background.color = Plate;
            background.raycastTarget = false;

            var label = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            RectTransform labelBounds = (RectTransform)label.transform;
            labelBounds.SetParent(bounds, false);
            labelBounds.anchorMin = Vector2.zero;
            labelBounds.anchorMax = Vector2.one;
            labelBounds.offsetMin = new Vector2(10, 0);
            labelBounds.offsetMax = new Vector2(-10, 0);
            Text result = label.GetComponent<Text>();
            result.font = IslandUiArt.Serif != null ? IslandUiArt.Serif : promptText.font;
            result.fontSize = fontSize;
            result.resizeTextForBestFit = true;
            result.resizeTextMinSize = 14;
            result.resizeTextMaxSize = fontSize;
            result.alignment = TextAnchor.MiddleCenter;
            result.color = Ink;
            result.raycastTarget = false;
            result.supportRichText = false;
            panel.SetActive(false);
            return result;
        }

        private void OnEnable()
        {
            if (interactAction != null && interactAction.action != null)
            {
                interact = interactAction.action.Clone();
            }
            else
            {
                interact = new InputAction("Interact", InputActionType.Button);
                interact.AddBinding("<Keyboard>/e");
                interact.AddBinding("<Gamepad>/buttonSouth");
            }
            interact.Enable();
            lastText = null;
            if (actionLabel != null && dialogue != null) dialogue.UsesExplorationHud = true;
        }

        private void LateUpdate()
        {
            if (interaction == null || promptText == null || interact == null) return;

            UpdateDevice();
            bool exploring = session == null || (session.HasFocus && session.IsCaptured && !session.IsModalOpen);
            PlayerInteractionPromptInfo physical = interaction.CurrentPrompt;
            string storyAction = exploring && !gamepadActive && actionLabel != null &&
                interaction.State == PlayerInteractionState.Idle && dialogue != null && dialogue.isActiveAndEnabled
                ? dialogue.ExplorationActionLabel : null;

            string inspectionAction = exploring && !gamepadActive && interaction.State == PlayerInteractionState.Idle
                ? panels?.InspectionAction : null;

            if (exploring && interact.WasPressedThisFrame())
            {
                if (inspectionAction != null)
                    panels.TryInspect();
                else if (storyAction != null)
                {
                    dialogue.TryExplorationAction();
                    storyAction = dialogue.ExplorationActionLabel;
                }
                else if (physical.Visible)
                {
                    interaction.RequestInteract();
                    physical = interaction.CurrentPrompt;
                }
            }

            // A conversa pode abrir o modal no mesmo frame que consome a entrada.
            exploring &= session == null || (session.IsCaptured && !session.IsModalOpen);
            string action = exploring ? inspectionAction ?? storyAction ?? (physical.Visible ? physical.Label : null) : null;
            RefreshAction(action);

            if (clockLabel == null) return;
            RefreshClock(exploring);
            RefreshPlace(exploring);
            string notice = exploring && dialogue != null ? dialogue.ExplorationNotice : null;
            if (notice != null && noticeLabel.text != notice) noticeLabel.text = notice;
            SetVisible(noticeLabel, notice != null);
            SetVisible(notebookHint, exploring && !gamepadActive && action == null && notice == null);
        }

        private void RefreshAction(string action)
        {
            Text label = actionLabel != null ? actionLabel : promptText;
            if (actionLabel != null) SetVisible(label, action != null);
            else label.enabled = action != null;

            string text = action == null ? string.Empty :
                "[" + (gamepadActive ? GamepadKeyLabel : KeyboardKeyLabel) + "] " + action;
            if (text == lastText) return;
            lastText = text;
            label.text = text;
        }

        private void RefreshClock(bool exploring)
        {
            bool visible = exploring && clock != null && clock.isActiveAndEnabled;
            SetVisible(clockLabel, visible);
            if (!visible) return;

            int minute = Mathf.FloorToInt(clock.Hour * 60f);
            int day = calendar != null ? calendar.CurrentGameTime?.AbsoluteDay ?? 1 : 1;
            if (minute == displayedMinute && day == displayedDay) return;

            displayedMinute = minute;
            displayedDay = day;
            string warning = minute >= SunsetWarningMinute && minute < SunsetMinute ? " · Anoitecendo" : "";
            ((RectTransform)clockLabel.transform.parent).SetSizeWithCurrentAnchors(
                RectTransform.Axis.Horizontal, warning.Length == 0 ? 150 : 250);
            clockLabel.text = $"Dia {day} · {minute / 60:00}:{minute % 60:00}{warning}";
        }

        // Enquanto o jogador está dentro de uma construção, o nome do lugar fica no alto da tela.
        private void RefreshPlace(bool exploring)
        {
            BuildingReveal building = exploring && cameraRig != null ? cameraRig.OccupiedBuilding : null;
            string place = building != null ? building.DisplayName : null;
            if (place != null && placeLabel.text != place)
            {
                placeLabel.text = place;
                ((RectTransform)placeLabel.transform.parent).SetSizeWithCurrentAnchors(
                    RectTransform.Axis.Horizontal, Mathf.Clamp(place.Length * 13 + 50, 160, 420));
            }
            SetVisible(placeLabel, place != null);
        }

        private static void SetVisible(Text label, bool visible)
        {
            GameObject panel = label.transform.parent.gameObject;
            if (panel.activeSelf != visible) panel.SetActive(visible);
        }

        private void UpdateDevice()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.wasPressedThisFrame)
            {
                gamepadActive = false;
                return;
            }

            Gamepad gamepad = Gamepad.current;
            if (gamepad != null && AnyButtonPressedThisFrame(gamepad))
                gamepadActive = true;
        }

        private static bool AnyButtonPressedThisFrame(Gamepad gamepad)
        {
            foreach (InputControl control in gamepad.allControls)
            {
                if (control is ButtonControl button && button.wasPressedThisFrame)
                    return true;
            }
            return false;
        }

        private void OnDisable()
        {
            if (actionLabel != null)
            {
                if (dialogue != null) dialogue.UsesExplorationHud = false;
                SetVisible(actionLabel, false);
                SetVisible(noticeLabel, false);
                SetVisible(clockLabel, false);
                SetVisible(notebookHint, false);
                if (placeLabel != null) SetVisible(placeLabel, false);
            }
            else if (promptText != null)
            {
                promptText.enabled = false;
            }

            interact?.Dispose();
            interact = null;
        }
    }
}
