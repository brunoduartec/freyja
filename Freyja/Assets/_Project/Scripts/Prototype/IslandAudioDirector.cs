using Freyja.Audio;
using Freyja.Environment;
using UnityEngine;
using Panel = Freyja.Prototype.IslandInterfacePanels.Panel;

namespace Freyja.Prototype
{
    /// <summary>
    /// Traduz o estado da ilha em som (spec 228). De dia, só o ambiente. A música entra para pensar
    /// (caderno, mapa), confrontar, revelar e à noite. Menus abafam o mundo sem desligá-lo, e cada pista
    /// anotada tem som próprio.
    /// </summary>
    [DefaultExecutionOrder(90)]
    public sealed class IslandAudioDirector : MonoBehaviour
    {
        private const float RevealSeconds = 46f;
        private const float MourningSeconds = 50f;
        private const float TensionSeconds = 30f;
        private const float BaseMusicVolume = 0.14f;

        private CaisSessionController session;
        private IslandInterfacePanels panels;
        private IslandDialogue dialogue;
        private IslandInventory inventory;
        private CoastalDayNight clock;
        private OpeningSequence opening;
        private DayTransitionSequence transition;

        private Panel lastPanel;
        private int lastSelection, lastChoice, lastView, lastClues, lastCollected;
        private bool lastNotebook, lastMap, lastConversation, lastEvidence, lastInventory;
        private bool lastIndoors, lastObjective, lastTransition, primed;
        private float lastHour = -1f;
        private float nextGull, revealUntil, mourningUntil, tensionUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Attach()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            AttachToScene();
        }

        private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene,
            UnityEngine.SceneManagement.LoadSceneMode mode) => AttachToScene();

        private static void AttachToScene()
        {
            if (!FreyjaAudio.Available || FindFirstObjectByType<IslandAudioDirector>() != null) return;
            var session = FindFirstObjectByType<CaisSessionController>();
            if (session != null) session.gameObject.AddComponent<IslandAudioDirector>();
        }

        private void Start()
        {
            session = GetComponent<CaisSessionController>();
            panels = FindFirstObjectByType<IslandInterfacePanels>();
            dialogue = FindFirstObjectByType<IslandDialogue>();
            inventory = FindFirstObjectByType<IslandInventory>();
            clock = FindFirstObjectByType<CoastalDayNight>();
            opening = FindFirstObjectByType<OpeningSequence>();
            transition = FindFirstObjectByType<DayTransitionSequence>();
            nextGull = Time.unscaledTime + 4f;
            if (panels != null && panels.Player != null) PlayerFootsteps.Attach(panels.Player);
        }

        private void Update()
        {
            if (session == null || !session.IsInitialized) return;
            Panel panel = panels != null ? panels.CurrentPanel : Panel.None;
            bool titleMenu = panels != null && panels.OnTitle;
            bool notebook = dialogue != null && dialogue.AudioNotebook;
            bool map = dialogue != null && dialogue.AudioMap;
            bool conversation = dialogue != null && dialogue.AudioConversation;
            bool evidence = dialogue != null && dialogue.AudioEvidence;
            bool inventoryOpen = dialogue != null && dialogue.AudioInventory;
            bool openingPlaying = opening != null && opening.IsPlaying;
            bool transitionPlaying = transition != null && transition.IsPlaying;
            bool indoors = session.CameraRig != null && session.CameraRig.OccupiedBuilding != null;
            float hour = clock != null ? clock.VisualHour : 9f;

            if (primed) PlayTransitions(panel, notebook, map, conversation, evidence, inventoryOpen,
                indoors, transitionPlaying, hour, openingPlaying);
            Remember(panel, notebook, map, conversation, evidence, inventoryOpen, indoors, transitionPlaying, hour);
            primed = true;

            float day = Daylight(hour);
            bool muffled = panel is Panel.Pause or Panel.Inspection or Panel.Delivery ||
                (panel is Panel.Settings or Panel.Leave && !titleMenu) || notebook || inventoryOpen || evidence;
            UpdateBeds(day, indoors, muffled, openingPlaying, transitionPlaying);
            UpdateMusic(day, titleMenu, notebook, evidence || panel == Panel.Delivery, conversation,
                openingPlaying, transitionPlaying, panel);
            if (!openingPlaying && !muffled && !titleMenu && !indoors) UpdateGulls(day);
        }

        // 1 de dia, 0 à noite, com uma hora de transição no amanhecer e no anoitecer.
        private static float Daylight(float hour) =>
            Mathf.Clamp01(Mathf.Min(Mathf.InverseLerp(5.5f, 6.5f, hour), Mathf.InverseLerp(19f, 18f, hour)));

        private void UpdateBeds(float day, bool indoors, bool muffled, bool openingPlaying, bool transitionPlaying)
        {
            FreyjaAudio.AmbientCutoff = muffled ? 650f : indoors ? 1400f : 22000f;
            if (openingPlaying) return; // A abertura tem a própria tempestade.
            float level = (indoors ? 0.55f : 1f) * (muffled ? 0.7f : 1f) * (transitionPlaying ? 0.6f : 1f);
            float night = 1f - day;
            FreyjaAudio.SetBed("Mar_Dia", 0.3f * day * level);
            FreyjaAudio.SetBed("Campo_Vento", 0.32f * day * level);
            FreyjaAudio.SetBed("Mar_Noite", 0.28f * night * level);
            FreyjaAudio.SetBed("Noite_Grilos", 0.42f * night * level);

            // Água batendo no cais, mais forte perto do galpão do aviso.
            Transform pier = panels != null ? panels.NoticeAnchor : null;
            Transform listener = session.CameraRig != null && session.CameraRig.ViewCamera != null
                ? session.CameraRig.ViewCamera.transform : null;
            if (pier != null && listener != null)
            {
                float distance = Vector3.Distance(listener.position, pier.position);
                FreyjaAudio.SetBed("Cais_Agua", 0.3f * Mathf.Clamp01(1f - distance / 45f) * level);
            }
        }

        private void UpdateMusic(float day, bool titleMenu, bool thinking, bool confronting, bool conversation,
            bool openingPlaying, bool transitionPlaying, Panel panel)
        {
            FreyjaAudio.MusicDuck = conversation ? 0.4f : 1f;
            if (openingPlaying) return;
            float now = Time.unscaledTime;
            // A corrida dos caranguejos toma a frente enquanto o tempo corre; com um menu aberto ela só abaixa.
            CrabHunt crabs = dialogue != null && dialogue.CrabMission != null && dialogue.CrabMission.Running ? dialogue.CrabMission : null;
            if (titleMenu) FreyjaAudio.SetMusic("Titulo_SpookyWaltz", 0.5f, 2f);
            else if (crabs != null) FreyjaAudio.SetMusic(CrabHunt.Music, crabs.Paused ? .14f : .5f, .6f);
            else if (now < mourningUntil) FreyjaAudio.SetMusic("Luto_Intervention", 0.5f, 4f, false);
            else if (now < revealUntil) FreyjaAudio.SetMusic("Revelacao_UnsolvedInvestigation", 0.55f, 1.5f, false);
            else if (confronting) FreyjaAudio.SetMusic("Investigacao_InvestigationTheme", 0.45f, 2.5f);
            else if (thinking) FreyjaAudio.SetMusic("Caderno_Intervention_SemMelodia", 0.42f, 2.5f);
            else if (now < tensionUntil) FreyjaAudio.SetMusic("Tensao_Drone", 0.5f, 3f);
            else if (!transitionPlaying)
            {
                // Música ambiente sempre presente e bem baixa: de dia o piano do caderno (que só cresce ao
                // abrir o caderno), à noite Mysterious. Um cruza com o outro no amanhecer e no anoitecer.
                FreyjaAudio.SetMusic("Caderno_Intervention_SemMelodia", BaseMusicVolume * day, 6f);
                FreyjaAudio.SetMusic("Noite_Mysterious", BaseMusicVolume * (1f - day), 6f);
            }
        }

        private void UpdateGulls(float day)
        {
            if (day < 0.3f || Time.unscaledTime < nextGull) return;
            nextGull = Time.unscaledTime + Random.Range(6f, 17f);
            FreyjaAudio.Play("Gaivota", AudioBus.Ambient, Random.Range(0.18f, 0.4f) * day, 0.08f, Random.Range(-0.8f, 0.8f));
            // Às vezes outra gaivota responde.
            if (Random.value < 0.35f)
                FreyjaAudio.Play("Gaivota", AudioBus.Ambient, Random.Range(0.1f, 0.25f) * day, 0.08f,
                    Random.Range(-0.9f, 0.9f), Random.Range(0.6f, 1.4f));
        }

        private void PlayTransitions(Panel panel, bool notebook, bool map, bool conversation,
            bool evidence, bool inventoryOpen, bool indoors, bool transitionPlaying, float hour, bool openingPlaying)
        {
            // Menus de título e pausa.
            if (panel != lastPanel) PanelChanged(lastPanel, panel);
            else if (FocusRing.Moves != lastSelection)
                FreyjaAudio.Play("Navegar", AudioBus.Interface, 0.45f);

            // Caderno, abas e mapa.
            if (notebook && !lastNotebook && !map) FreyjaAudio.Play("Livro_Abrir", AudioBus.Interface, 0.8f);
            else if (!notebook && lastNotebook) FreyjaAudio.Play("Livro_Fechar", AudioBus.Interface, 0.8f);
            if (map != lastMap)
                FreyjaAudio.Play("Mapa_Desdobrar", AudioBus.Interface, 0.7f);
            else if (notebook && lastNotebook && dialogue.AudioNotebookView != lastView)
                FreyjaAudio.Play("Livro_Pagina", AudioBus.Interface, 0.7f, 0.08f);

            // Conversa: abrir, escolher, mostrar pista.
            if (conversation && !lastConversation) FreyjaAudio.Play("Pagina_Folha", AudioBus.Interface, 0.35f);
            else if (!conversation && lastConversation) FreyjaAudio.Play("Voltar", AudioBus.Interface, 0.35f);
            else if (conversation && !evidence && dialogue.AudioChoice != lastChoice)
                FreyjaAudio.Play("Navegar", AudioBus.Interface, 0.3f, 0.06f);
            if (evidence && !lastEvidence) FreyjaAudio.Play("Livro_Folhear", AudioBus.Interface, 0.6f);
            else if (!evidence && lastEvidence && conversation) FreyjaAudio.Play("Pagina_Virar", AudioBus.Interface, 0.7f);

            if (inventoryOpen != lastInventory) FreyjaAudio.Play("Item_Bolsa", AudioBus.Interface, 0.6f);

            // Pista anotada: lápis e uma nota de caixinha de música, o som mais reconhecível do jogo.
            int clues = dialogue != null ? dialogue.AudioNotebookCount : 0;
            if (clues > lastClues)
            {
                FreyjaAudio.Play("Lapis_Escrever", AudioBus.Effects, 0.75f);
                FreyjaAudio.Play("Caixinha", AudioBus.Effects, 0.55f, 0.02f, 0f, 0.35f);
            }

            // Item guardado: som do material.
            int collected = inventory != null ? inventory.CollectedCount : 0;
            if (collected > lastCollected)
            {
                FreyjaAudio.Play(MaterialCue(inventory.LastCollected), AudioBus.Effects, 0.8f, 0.06f);
                FreyjaAudio.Play("Item_Bolsa", AudioBus.Effects, 0.45f, 0.05f, 0f, 0.18f);
            }

            bool objective = panels != null && panels.ObjectiveVisible;
            if (objective && !lastObjective) FreyjaAudio.Play("Pista_Revelar", AudioBus.Effects, 0.6f);

            // Entrar numa construção: a porta range e o mundo lá fora fica abafado.
            if (indoors && !lastIndoors) FreyjaAudio.Play("Madeira_Ranger", AudioBus.Effects, 0.4f, 0.1f);

            // Virada do dia: luto quando há vítima, tensão quando há possessão.
            if (transitionPlaying && !lastTransition)
            {
                if (transition.HasVictim) mourningUntil = Time.unscaledTime + MourningSeconds;
                if (transition.Possessed)
                {
                    tensionUntil = Time.unscaledTime + TensionSeconds;
                    FreyjaAudio.Play("Tensao_Braam", AudioBus.Effects, 0.7f, 0f, 0f, 1.2f);
                }
            }

            // Sino da igreja às 6 h, ao meio-dia e às 18 h (Ave-Maria).
            if (!openingPlaying && lastHour >= 0f && panel == Panel.None)
                foreach (float bell in new[] { 6f, 12f, 18f })
                    if (lastHour < bell && hour >= bell && hour - lastHour < 2f)
                        FreyjaAudio.Play("Sino_Longe", AudioBus.Ambient, indoors ? 0.35f : 0.6f, 0f);
        }

        private void PanelChanged(Panel from, Panel to)
        {
            if (to == Panel.Title)
                FreyjaAudio.Play("Caixinha_Corda", AudioBus.Interface, 0.5f, 0f, 0f, 0.4f);
            else if (to == Panel.Pause && from == Panel.None) FreyjaAudio.Play("Abrir", AudioBus.Interface, 0.55f);
            else if (to is Panel.Settings or Panel.Leave) FreyjaAudio.Play("Confirmar", AudioBus.Interface, 0.5f);
            // Só um novo jogo confirmado sai do aviso direto para a ilha.
            else if (from == Panel.Leave && to == Panel.None) FreyjaAudio.Play("Confirmar", AudioBus.Interface, 0.6f);
            else if (from is Panel.Settings or Panel.Leave) FreyjaAudio.Play("Voltar", AudioBus.Interface, 0.5f);
            else if (to == Panel.Inspection) FreyjaAudio.Play("Pagina_Folha", AudioBus.Interface, 0.8f);
            else if (to == Panel.Delivery) FreyjaAudio.Play("Livro_Folhear", AudioBus.Interface, 0.6f);
            else if (to == Panel.DayEnd)
            {
                FreyjaAudio.Play("Sino_Perto", AudioBus.Effects, 0.55f, 0f);
                string result = panels.DayResult ?? string.Empty;
                if (result.Contains("morreu") && !result.Contains("Ninguém")) mourningUntil = Time.unscaledTime + MourningSeconds;
                else revealUntil = Time.unscaledTime + RevealSeconds;
            }
            else if (to == Panel.None)
            {
                if (from == Panel.Title) FreyjaAudio.Play("Confirmar", AudioBus.Interface, 0.6f);
                else if (from == Panel.Delivery)
                {
                    FreyjaAudio.Play("Revelacao_Acorde", AudioBus.Effects, 0.6f, 0f);
                    revealUntil = Time.unscaledTime + RevealSeconds;
                }
                else if (from != Panel.DayEnd) FreyjaAudio.Play("Voltar", AudioBus.Interface, 0.5f);
            }
        }

        private static string MaterialCue(string item)
        {
            string name = (item ?? string.Empty).ToLowerInvariant();
            if (Has(name, "moeda", "dinheiro", "troco")) return "Item_Moedas";
            if (Has(name, "chave", "metal", "faca", "anzol", "lata", "ferro", "prego")) return "Item_Metal";
            if (Has(name, "papel", "folha", "bilhete", "carta", "aviso", "lápis", "lapis", "caderno", "livro")) return "Pagina_Virar";
            if (Has(name, "pano", "fita", "tira", "lenço", "lenco", "roupa", "corda", "rede")) return "Item_Pano";
            if (Has(name, "couro", "bolsa", "carteira", "sapato")) return "Item_Couro";
            if (Has(name, "madeira", "caixa", "galho", "remo", "concha", "pedra")) return "Item_Madeira";
            if (Has(name, "trinco", "cadeado", "fechadura")) return "Item_Trinco";
            return "Item_Pano";
        }

        private static bool Has(string text, params string[] words)
        {
            foreach (string word in words)
                if (text.Contains(word)) return true;
            return false;
        }

        private void Remember(Panel panel, bool notebook, bool map, bool conversation, bool evidence,
            bool inventoryOpen, bool indoors, bool transitionPlaying, float hour)
        {
            lastPanel = panel;
            lastSelection = FocusRing.Moves;
            lastNotebook = notebook;
            lastMap = map;
            lastConversation = conversation;
            lastEvidence = evidence;
            lastInventory = inventoryOpen;
            lastIndoors = indoors;
            lastTransition = transitionPlaying;
            lastObjective = panels != null && panels.ObjectiveVisible;
            lastHour = hour;
            if (dialogue != null)
            {
                lastChoice = dialogue.AudioChoice;
                lastView = dialogue.AudioNotebookView;
                lastClues = dialogue.AudioNotebookCount;
            }
            lastCollected = inventory != null ? inventory.CollectedCount : 0;
        }
    }
}
