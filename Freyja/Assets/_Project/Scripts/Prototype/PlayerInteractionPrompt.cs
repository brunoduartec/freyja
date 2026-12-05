using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace Freyja.Prototype
{
    // Mostra o prompt da acao contextual e le a entrada de interacao (E / botao sul do gamepad).
    public sealed class PlayerInteractionPrompt : MonoBehaviour
    {
        private const string KeyboardKeyLabel = "E";
        private const string GamepadKeyLabel = "Botão sul";

        [SerializeField] private PlayerInteractionController interaction;
        [SerializeField] private CaisSessionController session;
        [SerializeField] private Text promptText;
        [SerializeField] private InputActionReference interactAction;

        private InputAction interact;
        private bool gamepadActive;
        private string lastText;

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
        }

        private void Update()
        {
            if (interaction == null || promptText == null || interact == null) return;

            UpdateDevice();
            if (IsPromptAllowed() && interact.WasPressedThisFrame())
                interaction.RequestInteract();

            Refresh();
        }

        private bool IsPromptAllowed()
        {
            PlayerInteractionPromptInfo prompt = interaction.CurrentPrompt;
            if (!prompt.Visible) return false;
            return session == null || (session.HasFocus && session.IsCaptured && !session.IsModalOpen);
        }

        private void Refresh()
        {
            bool visible = IsPromptAllowed();
            PlayerInteractionPromptInfo prompt = interaction.CurrentPrompt;
            string text = visible ? "[" + (gamepadActive ? GamepadKeyLabel : KeyboardKeyLabel) + "] " + prompt.Label : string.Empty;

            promptText.enabled = visible;
            if (text == lastText) return;
            lastText = text;
            promptText.text = text;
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
            interact?.Dispose();
            interact = null;
        }
    }
}
