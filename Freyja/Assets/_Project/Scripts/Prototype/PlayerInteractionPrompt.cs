using System;
using System.Collections.Generic;
using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
using Freyja.Prototype.Missions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Freyja.Prototype
{
    public sealed class PlayerInteractionPrompt : MonoBehaviour
    {
        [SerializeField] private PlayerInteractionController interaction;
        [SerializeField] private CaisSessionController session;
        [SerializeField] private Text promptText;
        [SerializeField] private InputActionReference interactAction;
        [SerializeField] private IslandDialogue dialogue;
        [SerializeField] private IslandInterfacePanels panels;
        [SerializeField] private CoastalDayNight clock;
        [SerializeField] private NpcWorldRuntimeDriver calendar;
        [SerializeField] private CaisCameraRig cameraRig;

        private const float ShortcutSeconds = 240f;
        private const float ShortcutReminder = 12f;

        private HudPlate actionPlate, noticePlate, placePlate, savePlate;
        private SaveKeeper saves;
        private Shortcut notebookShortcut, inventoryShortcut, hintShortcut;
        private FirstRain firstRain;
        private SunDial dial;
        private CrabCounter crabs;
        private MissionHud missions;
        private InputAction interact;
        private InteractionHighlight highlight;
        // A lista do contorno fraco é refeita poucas vezes por segundo, nas mesmas listas.
        private const float AroundSeconds = .2f;
        private readonly List<HighlightCandidate> candidates = new List<HighlightCandidate>(), around = new List<HighlightCandidate>();
        private Func<Vector3, bool> sameRoom;
        private Transform announced;
        private float nextAround;

        /// <summary>Atalho lembrado nos primeiros minutos, até o jogador usar.</summary>
        private sealed class Shortcut
        {
            private readonly HudPlate plate;
            private readonly string text;
            private float seconds = ShortcutSeconds;
            private bool used;
            private int items;

            internal Shortcut(HudPlate plate, string text)
            {
                this.plate = plate;
                this.text = text;
            }

            /// <param name="count">Itens guardados ali: um novo relembra o atalho que nunca foi usado.</param>
            internal void Refresh(bool exploring, bool open, int count)
            {
                used |= open;
                if (count > items) seconds = Mathf.Max(seconds, ShortcutReminder);
                items = count;
                if (exploring) seconds -= Time.unscaledDeltaTime;
                plate.Refresh(used || seconds <= 0f ? null : text, exploring);
            }

            internal void Hide() => plate.Hide();
        }

        private void Awake()
        {
            if (promptText == null) return;

            RectTransform root = promptText.rectTransform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            promptText.enabled = false;
            // Sem isto a letra cai entre dois pixels e sai borrada.
            if (promptText.canvas != null) promptText.canvas.rootCanvas.pixelPerfect = true;

            actionPlate = new HudPlate(root, "Ação contextual", new Vector2(.5f, 0f), new Vector2(0f, 30f), 42f, 25, IslandInput.Button.Act);
            noticePlate = new HudPlate(root, "Aviso", new Vector2(.5f, 0f), new Vector2(0f, 82f), 34f, 19);
            placePlate = new HudPlate(root, "Lugar", new Vector2(.5f, 1f), new Vector2(0f, -20f), 40f, 24);
            savePlate = new HudPlate(root, "Partida salva", Vector2.zero, new Vector2(22f, 22f), 28f, 16);
            notebookShortcut = new Shortcut(new HudPlate(root, "Atalho do caderno", Vector2.right, new Vector2(-22f, 62f), 34f, 18,
                IslandInput.Button.Notebook), "Caderno");
            inventoryShortcut = new Shortcut(new HudPlate(root, "Atalho do inventário", Vector2.right, new Vector2(-22f, 22f), 34f, 18,
                IslandInput.Button.Inventory), "Inventário");
            hintShortcut = new Shortcut(new HudPlate(root, "Atalho da dica", Vector2.right, new Vector2(-22f, 102f), 34f, 18,
                IslandInput.Button.Hint), "Dica");
            dial = new SunDial(root);
            crabs = new CrabCounter(root);
            missions = new MissionHud(root);
            highlight = new InteractionHighlight();
            sameRoom = place => BuildingReveal.SameInterior(dialogue.PlayerPosition, place);
            if (cameraRig == null) cameraRig = FindFirstObjectByType<CaisCameraRig>();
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
            if (dialogue != null) dialogue.UsesExplorationHud = true;
        }

        private void LateUpdate()
        {
            if (interaction == null || actionPlate == null || interact == null) return;

            bool exploring = session == null || (session.HasFocus && session.IsCaptured && !session.IsModalOpen);
            if (dialogue != null && dialogue.Pursued && interaction.State == PlayerInteractionState.Idle)
                exploring = false;
            PlayerInteractionPromptInfo physical = interaction.CurrentPrompt;
            string storyAction = exploring &&
                interaction.State == PlayerInteractionState.Idle && dialogue != null && dialogue.isActiveAndEnabled
                ? dialogue.ExplorationActionLabel : null;
            if (physical.Visible && storyAction != null && (dialogue.OffersCompanion || dialogue.OffersTouch)) storyAction = null;

            string inspectionAction = exploring && interaction.State == PlayerInteractionState.Idle
                ? panels?.InspectionAction : null;

            // O botão que fechou uma tela neste quadro não age também no mundo.
            if (exploring && !IslandInput.Used && interact.WasPressedThisFrame())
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
            actionPlate.Refresh(action, exploring);
            RefreshHighlight(exploring, inspectionAction, storyAction);
            noticePlate.Refresh(dialogue != null ? dialogue.ExplorationNotice : null, exploring);

            // O diretor das cenas cria quem salva depois desta tela.
            if (saves == null && cameraRig != null && exploring) saves = FindFirstObjectByType<SaveKeeper>();
            savePlate.Refresh(saves != null ? saves.Notice : null, exploring);

            // Enquanto o jogador está dentro de uma construção, o nome do lugar fica no alto da tela.
            BuildingReveal building = cameraRig != null ? cameraRig.OccupiedBuilding : null;
            placePlate.Refresh(building != null ? building.DisplayName : null, exploring);

            bool timed = clock != null && clock.isActiveAndEnabled;
            dial.Refresh(exploring && timed, calendar != null ? calendar.CurrentGameTime?.AbsoluteDay ?? 1 : 1, timed ? clock.Hour : 0f);

            crabs.Refresh(dialogue != null ? dialogue.CrabMission : null, exploring, building != null);
            missions.Refresh(dialogue != null ? dialogue.Missions : null, exploring, building != null);

            if (dialogue == null) return;
            if (firstRain == null && dialogue.Missions != null) firstRain = dialogue.Missions.GetComponent<FirstRain>();
            bool shortcuts = exploring && (firstRain == null || !firstRain.Calling);
            notebookShortcut.Refresh(shortcuts, dialogue.AudioNotebook && !dialogue.AudioMap, dialogue.AudioNotebookCount);
            inventoryShortcut.Refresh(shortcuts, dialogue.AudioInventory, dialogue.InventoryCount);
            hintShortcut.Refresh(shortcuts && dialogue.OffersHints, dialogue.HintAsked, 0);
        }

        // O contorno cheio segue a placa; o fraco mostra o resto que dá para usar por perto.
        private void RefreshHighlight(bool exploring, string inspectionAction, string storyAction)
        {
            if (!exploring || dialogue == null || !dialogue.ShowsHighlights || interaction.State != PlayerInteractionState.Idle)
            {
                // Sentar ou usar um objeto também apaga o contorno fraco.
                highlight.Clear();
                nextAround = 0f;
                return;
            }
            Transform target = inspectionAction != null ? panels.InspectionTarget
                : storyAction != null ? dialogue.ExplorationTarget : null;
            if (target != announced || Time.unscaledTime >= nextAround)
            {
                announced = target;
                nextAround = Time.unscaledTime + AroundSeconds;
                candidates.Clear();
                dialogue.GatherHighlights(candidates);
                if (panels != null) panels.GatherHighlights(candidates);
                NearbyHighlights.Select(dialogue.PlayerPosition, candidates, target, sameRoom, around);
                highlight.SetAround(around);
            }
            highlight.Refresh(cameraRig != null ? cameraRig.ViewCamera : null, target, dialogue.PlayerPosition, Time.unscaledDeltaTime);
        }

        private void OnDisable()
        {
            if (dialogue != null) dialogue.UsesExplorationHud = false;
            if (actionPlate != null)
            {
                actionPlate.Hide();
                noticePlate.Hide();
                placePlate.Hide();
                savePlate.Hide();
                notebookShortcut.Hide();
                inventoryShortcut.Hide();
                hintShortcut.Hide();
                dial.Refresh(false, 0, 0f);
                crabs.Hide();
                missions.Hide();
                highlight.Clear();
            }

            interact?.Dispose();
            interact = null;
        }

        private void OnDestroy() => highlight?.Dispose();
    }
}
