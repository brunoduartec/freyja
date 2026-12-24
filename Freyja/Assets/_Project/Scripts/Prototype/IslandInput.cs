using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.Switch;

// Os testes de Editor conferem as peças internas da interface.
[assembly: InternalsVisibleTo("Assembly-CSharp-Editor")]

namespace Freyja.Prototype
{
    /// <summary>
    /// Entrada das telas e dos atalhos, igual para teclado e controle (spec 241). Cada leitura vale para o
    /// quadro inteiro, e o último aparelho usado decide os nomes dos botões mostrados.
    /// </summary>
    internal static class IslandInput
    {
        internal enum Button { Confirm, Back, Notebook, Map, Inventory, Act, Skip, Cats, Hint }

        private const float RepeatDelay = 0.4f;
        private const float RepeatInterval = 0.12f;
        private const float StickEngage = 0.55f;
        private const float StickRelease = 0.35f;
        private const float PointerWake = 2f;

        private static int readFrame = -1;
        private static int usedFrame = -1;
        private static bool gamepadActive;
        private static Vector2Int held;
        private static Vector2Int step;
        private static float repeatAt;

        internal static bool GamepadActive
        {
            get
            {
                Read();
                return gamepadActive;
            }
        }

        /// <summary>Um passo de foco neste quadro: x para a direita, y para cima. Segurar repete.</summary>
        internal static Vector2Int Step
        {
            get
            {
                Read();
                return step;
            }
        }

        internal static bool Confirm => Pressed(Keyboard.current?.enterKey) || Pressed(Keyboard.current?.numpadEnterKey) ||
            Pressed(Gamepad.current?.buttonSouth);
        internal static bool Back => Pressed(Keyboard.current?.escapeKey) || Pressed(Gamepad.current?.buttonEast);
        internal static bool Pause => Pressed(Keyboard.current?.escapeKey) || Pressed(Gamepad.current?.startButton);
        internal static bool Notebook => Pressed(Keyboard.current?.tabKey) || Pressed(Gamepad.current?.buttonNorth);
        internal static bool Inventory => Pressed(Keyboard.current?.iKey) || Pressed(Gamepad.current?.rightShoulder);
        internal static bool Map => Pressed(Keyboard.current?.mKey) || Pressed(Gamepad.current?.leftShoulder);
        /// <summary>Só no teclado. No controle, os gatos aparecem por uma opção da página do mapa.</summary>
        internal static bool Cats => Pressed(Keyboard.current?.gKey);
        /// <summary>Pede uma dica a Lara e Breno (spec 244).</summary>
        internal static bool Hint => Pressed(Keyboard.current?.hKey) || Pressed(Gamepad.current?.dpad.up);

        /// <summary>Página anterior ou seguinte nos botões de ombro.</summary>
        internal static int Page => Pressed(Gamepad.current?.rightShoulder) ? 1 : Pressed(Gamepad.current?.leftShoulder) ? -1 : 0;

        /// <summary>Rolagem contínua, em telas por segundo: positivo desce.</summary>
        internal static float Scroll
        {
            get
            {
                float stick = Gamepad.current?.rightStick.y.ReadValue() ?? 0f;
                if (Mathf.Abs(stick) > StickRelease) return -stick;
                Keyboard keyboard = Keyboard.current;
                return keyboard == null ? 0f : (keyboard.pageDownKey.isPressed ? 1f : 0f) - (keyboard.pageUpKey.isPressed ? 1f : 0f);
            }
        }

        /// <summary>Uma tela já usou o botão neste quadro: agir no mundo com ele reabriria o que acabou de fechar.</summary>
        internal static bool Used => usedFrame == Time.frameCount;
        internal static void Use() => usedFrame = Time.frameCount;

        /// <summary>Quem abre uma tela andando não deve ver o foco correr sozinho.</summary>
        internal static void IgnoreHeldDirection()
        {
            Read();
            step = Vector2Int.zero;
            repeatAt = float.PositiveInfinity;
        }

        internal static string Name(Button button)
        {
            if (!GamepadActive)
                return button switch
                {
                    Button.Confirm => "Enter", Button.Back => "Esc", Button.Notebook => "Tab",
                    Button.Map => "M", Button.Act => "E", Button.Skip => "Espaço", Button.Cats => "G", Button.Hint => "H", _ => "I"
                };
            if (button is Button.Act or Button.Skip) button = Button.Confirm;
            if (button == Button.Hint) return "Cima";
            return Gamepad.current switch
            {
                DualShockGamepad => button switch
                {
                    Button.Confirm => "Cruz", Button.Back => "Círculo", Button.Notebook => "Triângulo",
                    Button.Map => "L1", _ => "R1"
                },
                SwitchProControllerHID => button switch
                {
                    Button.Confirm => "B", Button.Back => "A", Button.Notebook => "X", Button.Map => "L", _ => "R"
                },
                _ => button switch
                {
                    Button.Confirm => "A", Button.Back => "B", Button.Notebook => "Y", Button.Map => "LB", _ => "RB"
                }
            };
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            readFrame = usedFrame = -1;
            gamepadActive = false;
            held = step = Vector2Int.zero;
            repeatAt = 0f;
        }

        private static void Read()
        {
            if (readFrame == Time.frameCount) return;
            readFrame = Time.frameCount;
            ReadDevice();

            Vector2Int direction = ReadDirection();
            float now = Time.unscaledTime;
            if (direction != held)
            {
                held = step = direction;
                repeatAt = now + RepeatDelay;
            }
            else if (direction != Vector2Int.zero && now >= repeatAt)
            {
                step = direction;
                repeatAt = now + RepeatInterval;
            }
            else step = Vector2Int.zero;
        }

        private static void ReadDevice()
        {
            Mouse mouse = Mouse.current;
            if (Pressed(Keyboard.current?.anyKey) || mouse != null &&
                (mouse.leftButton.wasPressedThisFrame || mouse.delta.ReadValue().sqrMagnitude > PointerWake * PointerWake))
            {
                gamepadActive = false;
                return;
            }

            Gamepad pad = Gamepad.current;
            if (pad == null)
            {
                gamepadActive = false;
                return;
            }
            if (gamepadActive) return;
            if (pad.leftStick.ReadValue().sqrMagnitude > StickEngage * StickEngage ||
                pad.rightStick.ReadValue().sqrMagnitude > StickEngage * StickEngage)
            {
                gamepadActive = true;
                return;
            }
            foreach (InputControl control in pad.allControls)
                if (control is ButtonControl button && !button.synthetic && button.wasPressedThisFrame)
                {
                    gamepadActive = true;
                    return;
                }
        }

        // Um eixo por vez, para o foco nunca andar na diagonal.
        private static Vector2Int ReadDirection()
        {
            Vector2 total = Vector2.zero;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                total.x += (Down(keyboard.rightArrowKey) || Down(keyboard.dKey) ? 1f : 0f) - (Down(keyboard.leftArrowKey) || Down(keyboard.aKey) ? 1f : 0f);
                total.y += (Down(keyboard.upArrowKey) || Down(keyboard.wKey) ? 1f : 0f) - (Down(keyboard.downArrowKey) || Down(keyboard.sKey) ? 1f : 0f);
            }
            Gamepad pad = Gamepad.current;
            if (pad != null) total += pad.dpad.ReadValue() + pad.leftStick.ReadValue();

            bool horizontal = Mathf.Abs(total.x) > Mathf.Abs(total.y);
            float main = horizontal ? total.x : total.y;
            if (Mathf.Abs(main) < (held == Vector2Int.zero ? StickEngage : StickRelease)) return Vector2Int.zero;
            int sign = main > 0f ? 1 : -1;
            return horizontal ? new Vector2Int(sign, 0) : new Vector2Int(0, sign);
        }

        private static bool Down(ButtonControl key) => key.isPressed;
        private static bool Pressed(ButtonControl button) => button != null && button.wasPressedThisFrame;
    }
}
