using System.Collections.Generic;
using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
using UnityEngine;

namespace Freyja.Prototype
{
    public sealed partial class IslandDialogue
    {
        private enum NotebookView { Questions, Facts, Testimony, Hypotheses, Map }

        private const float NotebookOpeningSeconds = 0.45f;
        private double notebookOpenedAt;
        private float NotebookOpening => Mathf.Clamp01((float)(Time.unscaledTimeAsDouble - notebookOpenedAt)
            / NotebookOpeningSeconds);

        private sealed class NotebookEntry
        {
            public readonly string Id, Source, Location, Content, Time;
            public readonly EntryKind Kind;

            public NotebookEntry(string id, EntryKind kind, string source, string location, string content, string time)
            {
                Id = id;
                Kind = kind;
                Source = source;
                Location = location;
                Content = content;
                Time = time;
            }

            public string Metadata => Location + " · " + Time;
        }

        private readonly List<NotebookEntry> notebook = new();
        private static readonly string[] ViewLabels = { "Perguntas", "Fatos", "Depoimentos", "Hipóteses", "Mapa" };
        private static readonly Color PaperLight = new Color32(246, 232, 201, 255);
        private static readonly Color PaperInk = new Color32(39, 48, 52, 255);
        private static readonly Color BlueInk = new Color32(43, 76, 93, 255);

        private CoastalDayNight clock;
        private NpcWorldRuntimeDriver calendar;
        private NotebookView notebookView;
        private NotebookEntry selectedEntry, pinnedEntry;
        private bool choosingEvidence;
        private string hypothesis = string.Empty;
        private GUIStyle hypothesisField;
        private Vector2 notebookScroll, detailScroll, evidenceScroll;
        private GUIStyle paperTitle, paperBody, paperHeading, paperSmall, paperButton, paperSelected, paperTab, paperTabSelected;
        private Texture2D paperButtonFill, paperSelectedFill;

        public bool RegisterObservedClue(string id, string source, string location, string content) =>
            RegisterEntry(id, EntryKind.Observação, source, location, content);

        private bool RegisterEntry(string id, EntryKind kind, string source, string location, string content)
        {
            if (string.IsNullOrWhiteSpace(id) || notebook.Exists(entry => entry.Id == id))
                return false;

            int day = calendar != null ? calendar.CurrentGameTime?.AbsoluteDay ?? 1 : 1;
            int minute = clock != null ? Mathf.FloorToInt(clock.Hour * 60f) : -1;
            string time = minute >= 0 ? $"Dia {day} · {minute / 60:00}:{minute % 60:00}" : $"Dia {day}";
            notebook.Add(new NotebookEntry(id, kind, source, location, content, time));
            if (id == "E01") NoticeRead = true;
            pendingNotebookNotice = true;
            return true;
        }

        // Próximos passos deixados por cinematics puladas (spec 230) ou por pistas lidas (231), pelo id da origem.
        private readonly List<(string Scene, string Text)> leads = new();

        internal void AddLead(string scene, string text)
        {
            if (string.IsNullOrWhiteSpace(text) || leads.Exists(lead => lead.Scene == scene)) return;
            leads.Add((scene, text));
            pendingNotebookNotice = true;
        }

        /// <summary>Lê um papel do mundo: registra o fato e troca o próximo passo da cena pelo da pista.</summary>
        internal void RegisterReading(ReadableClue clue)
        {
            if (!string.IsNullOrEmpty(clue.Scene)) CloseLead(clue.Scene);
            bool answered = clue.Id == "E15" && (Knows(EntryId.CaioLizard) || Knows(EntryId.LizardInHand));
            if (RegisterObservedClue(clue.Id, clue.Source, clue.Location, clue.Fact) && !answered) AddLead(clue.Id, clue.Lead);
        }

        private const string LizardLead = "lagarto", GardenLead = "lagarto-horta";

        /// <summary>O lagarto subiu na mão de Nilo (spec 236).</summary>
        /// <param name="withCaio">Caio estava ao lado e falou.</param>
        internal void RegisterLizard(bool withCaio)
        {
            CloseLead("E15");
            CloseLead(GardenLead);
            RegisterEntry(EntryId.LizardInHand.ToString(), EntryKind.Observação, "Lagarto rosa", "Horta",
                "O lagarto rosa subiu na minha mão.");
            if (withCaio)
                RegisterEntry(EntryId.CaioNotMine.ToString(), EntryKind.Depoimento, "Caio Marçal", "Horta",
                    "Ele não é meu. Dizem que ele só sossega na mão certa.");
            AddLead(LizardLead, "Descubra quem precisa do lagarto.");
        }

        private const string CampaignLead = "campanha";

        internal void OpenCampaignLead(string text)
        {
            CloseCampaignLeads();
            if (text != null) AddLead(CampaignLead, text);
        }

        /// <summary>O possuído do dia foi curado: a busca acabou.</summary>
        internal void CloseCampaignLeads()
        {
            foreach (string lead in new[] { CampaignLead, LizardLead, GardenLead, "E15" }) CloseLead(lead);
        }

        /// <summary>A vila se sentou à mesa: o pedido de Joaquim (C16) foi cumprido.</summary>
        internal void CloseFeastLead() => CloseLead("C16");

        /// <summary>Peças do caderno que o jogador pode apontar ao entregar o lagarto.</summary>
        internal IReadOnlyList<string> NotebookPieces() => notebook.ConvertAll(entry => entry.Source + ": " + entry.Content);

        internal void RegisterDeath(string victim, int day) => RegisterEntry("morte_" + day, EntryKind.Observação, victim,
            "Vila", victim + " morreu ao pôr do sol.");

        /// <summary>O que uma cena deixa escrito, vista ou pulada (spec 237).</summary>
        internal void RegisterScene(Cinematics.CinematicScript.Record note)
        {
            RegisterEntry(note.Id, note.Testimony ? EntryKind.Depoimento : EntryKind.Observação, note.Source, note.Location, note.Text);
            AddLead(note.Id, note.Lead);
        }

        /// <param name="elsewhere">Depois do primeiro dia ele não volta à horta de Mauro.</param>
        internal void LoseLizard(bool elsewhere = false)
        {
            CloseLead(LizardLead);
            AddLead(GardenLead, elsewhere ? "O lagarto fugiu para onde estava. Busque-o durante o dia."
                : "O lagarto voltou à horta de Mauro. Busque-o durante o dia.");
            // Este aviso diz mais do que o do caderno.
            pendingNotebookNotice = false;
            Announce(elsewhere ? "O lagarto fugiu para onde estava." : "O lagarto fugiu de volta à horta.");
        }

        private void CloseLead(string scene) => leads.RemoveAll(lead => lead.Scene == scene);

        private void OpenEvidencePicker()
        {
            choosingEvidence = true;
            evidenceScroll = Vector2.zero;
        }

        private const string NoticeReaction = "O visto registra a entrega do aviso.";

        private string ReactionTo(NotebookEntry entry)
        {
            if (speaker.Anchor != nuno) return null;
            if (entry.Id == "E01") return NoticeReaction;
            return entry.Id == "E29" ? "O visto só prova a entrega." : null;
        }

        private void ShowEvidence(NotebookEntry entry)
        {
            choosingEvidence = false;
            string reaction = ReactionTo(entry);
            bool registered = speaker.Anchor == nuno && entry.Id == "E01" &&
                RegisterEntry("E05", EntryKind.Depoimento, speaker.Name,
                    pierConversation != null ? "Galpão do cais" : FindNearestLandmark(speaker.Anchor.position).Name, NoticeReaction);
            BeginExchange();
            AddLine(LineKind.Question, "Pista mostrada · " + entry.Source);
            if (reaction != null) AddLine(LineKind.Speech, reaction, registered);
        }

        private void DrawEvidencePicker(float width, float height)
        {
            InitializeNotebookStyles();
            var bounds = new Rect((width - 620f) / 2f, (height - 416f) / 2f, 620f, 416f);
            IslandUiArt.Page(bounds, false);
            GUILayout.BeginArea(new Rect(bounds.x + 24f, bounds.y + 17f, bounds.width - 48f, bounds.height - 34f));
            GUILayout.Label("Mostrar pista", paperTitle);
            GUILayout.Label(speaker.Name, paperSmall);
            evidenceScroll = GUILayout.BeginScrollView(evidenceScroll);
            if (notebook.Count == 0)
                GUILayout.Label("Nenhum fato ou depoimento registrado.", paperBody);
            NotebookEntry selection = null;
            foreach (NotebookEntry entry in notebook)
            {
                if (GUILayout.Button(entry.Kind + " · " + entry.Source, paperButton))
                    selection = entry;
                GUILayout.Label(entry.Content, paperBody);
                GUILayout.Label(entry.Metadata, paperSmall);
                GUILayout.Space(6);
            }
            GUILayout.EndScrollView();
            if (GUILayout.Button("‹  Voltar à conversa  ·  Esc", paperButton))
                choosingEvidence = false;
            GUILayout.EndArea();
            if (selection != null) ShowEvidence(selection);
        }

        private void SelectNotebookView(NotebookView view)
        {
            notebookView = view;
            notebookScroll = detailScroll = Vector2.zero;
            selectedEntry = null;
            if (view == NotebookView.Map) SelectDestination();
            if (view == NotebookView.Questions && (PierObjective != null || leads.Count > 0)) return;
            for (int i = notebook.Count - 1; i >= 0; i--)
            {
                if (!IsEntryVisible(notebook[i])) continue;
                selectedEntry = notebook[i];
                break;
            }
        }

        private bool IsEntryVisible(NotebookEntry entry) => notebookView switch
        {
            NotebookView.Questions => true,
            NotebookView.Facts => entry.Kind == EntryKind.Observação,
            NotebookView.Testimony => entry.Kind == EntryKind.Depoimento,
            _ => false
        };

        internal bool NoticeRead { get; private set; }
        internal bool FirstMissionStarted { get; set; }
        internal bool CanShowObjective => CanExplore && !catMinimapOpen && PierObjective != null;
        internal FirstMission.Step MissionStep => FirstMission.Current(NoticeRead, Knows(EntryId.NextBoat),
            Knows(EntryId.Helena), Knows(EntryId.IvoDeparture), Knows(EntryId.MauroMessage),
            cinematics != null && cinematics.HasPlayed("M02_FolhaRasgada"));
        internal string PierObjective => FirstMissionStarted ? FirstMission.Objective(MissionStep) : null;

        private string LeadingQuestion
        {
            get
            {
                if (Knows(EntryId.IvoDeparture)) return "Por que a vila decidiu que Ivo deveria partir?";
                if (Knows(EntryId.NextBoat) && Knows(EntryId.Helena))
                    return "Por que Ivo precisa partir antes do nascimento?";
                if (NoticeRead || Knows(EntryId.NextBoat)) return "Por que Ivo vai embora no próximo barco?";
                return "Por que Artur quer que a gente vá embora antes do pôr do sol?";
            }
        }

        private void DrawNotebookPanel(float width, float height)
        {
            var bounds = new Rect((width - 770f) / 2f, (height - 476f) / 2f, 770f, 476f);
            float opening = NotebookOpening;
            if (opening < 1f)
            {
                if (Event.current.type == EventType.Repaint)
                    IslandUiArt.OpeningBook(bounds, height, opening);
                return;
            }

            InitializeNotebookStyles();
            IslandUiArt.Page(bounds, true);
            var title = new Rect(bounds.x + 30f, bounds.y + 16f, 600f, 38f);
            GUI.Label(title, notebookView == NotebookView.Map ? "Mapa da ilha" : "Caderno", paperTitle);
            if (GUI.Button(new Rect(bounds.xMax - 115f, bounds.y + 24f, 83f, 26f), "Fechar", paperButton))
                ClosePanel();

            if (notebookView == NotebookView.Map)
            {
                DrawMap(bounds);
                return;
            }

            for (int i = 0; i < ViewLabels.Length; i++)
            {
                var tab = (NotebookView)i;
                float x = i < 3 ? bounds.x + 30f + 111f * i : bounds.center.x + 25f + 111f * (i - 3);
                if (GUI.Button(new Rect(x, bounds.y + 65f, 106f, 27f), ViewLabels[i],
                    tab == notebookView ? paperTabSelected : paperTab))
                    SelectNotebookView(tab);
            }

            var ruleInk = new Color32(43, 76, 93, 95);
            Fill(new Rect(bounds.x + 30f, bounds.y + 100f, 330f, 1f), ruleInk);
            Fill(new Rect(bounds.center.x + 25f, bounds.y + 100f, 330f, 1f), ruleInk);
            DrawNotebookList(new Rect(bounds.x + 30f, bounds.y + 118f, 331f, 320f));
            DrawNotebookDetail(new Rect(bounds.center.x + 25f, bounds.y + 118f, 331f, 320f));
        }

        private void DrawNotebookList(Rect bounds)
        {
            GUILayout.BeginArea(bounds);
            notebookScroll = GUILayout.BeginScrollView(notebookScroll);

            if (notebookView == NotebookView.Questions)
            {
                if (GUILayout.Button("Pergunta em aberto", selectedEntry == null ? paperSelected : paperButton))
                {
                    selectedEntry = null;
                    detailScroll = Vector2.zero;
                }
                GUILayout.Space(14);
            }
            if (notebookView == NotebookView.Hypotheses)
            {
                GUILayout.Label("Hipóteses", paperHeading);
                GUILayout.Label("Anote uma leitura das pistas.", paperSmall);
                hypothesis = GUILayout.TextArea(hypothesis, 800, hypothesisField, GUILayout.Height(175f));
            }
            else
            {
                string section = notebookView == NotebookView.Questions ? "Registros recentes" : ViewLabels[(int)notebookView];
                GUILayout.Label(section, paperHeading);
                GUILayout.Space(7);
                bool hasEntries = false;
                for (int i = notebook.Count - 1; i >= 0; i--)
                {
                    NotebookEntry entry = notebook[i];
                    if (!IsEntryVisible(entry)) continue;
                    hasEntries = true;
                    if (GUILayout.Button(entry.Source, entry == selectedEntry ? paperSelected : paperButton))
                    {
                        selectedEntry = entry;
                        detailScroll = Vector2.zero;
                    }
                    GUILayout.Label(entry.Metadata, paperSmall);
                    GUILayout.Space(7);
                }
                if (!hasEntries)
                    GUILayout.Label("Nenhum registro nesta página.", paperBody);
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawNotebookDetail(Rect bounds)
        {
            GUILayout.BeginArea(bounds);
            detailScroll = GUILayout.BeginScrollView(detailScroll);
            if (selectedEntry == null && notebookView == NotebookView.Questions)
            {
                GUILayout.Label("Pergunta em aberto", paperSmall);
                GUILayout.Space(6);
                GUILayout.Label(LeadingQuestion, paperHeading);
                if (PierObjective is string objective)
                {
                    GUILayout.Space(12);
                    GUILayout.Label("Trinta e três", paperSmall);
                    GUILayout.Label(objective, paperBody);
                }
                foreach (var lead in leads)
                {
                    GUILayout.Space(12);
                    GUILayout.Label("Próximo passo", paperSmall);
                    GUILayout.Label(lead.Text, paperBody);
                }
                if (pinnedEntry != null)
                {
                    GUILayout.Space(14);
                    DrawEntry(pinnedEntry);
                    GUILayout.Label("Escolha outro fato ou depoimento para comparar.", paperSmall);
                }
            }
            else if (pinnedEntry != null && selectedEntry != null && selectedEntry != pinnedEntry)
            {
                GUILayout.Label("Confronto", paperHeading);
                GUILayout.BeginHorizontal();
                GUILayout.BeginVertical(GUILayout.Width(143f));
                DrawEntry(pinnedEntry);
                GUILayout.EndVertical();
                GUILayout.Space(12f);
                GUILayout.BeginVertical(GUILayout.Width(143f));
                DrawEntry(selectedEntry);
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
            }
            else if (pinnedEntry != null || selectedEntry != null)
            {
                DrawEntry(selectedEntry ?? pinnedEntry);
                if (pinnedEntry != null)
                    GUILayout.Label("Escolha outro fato ou depoimento para comparar.", paperSmall);
            }
            else if (notebookView != NotebookView.Hypotheses)
                GUILayout.Label("Nenhum registro nesta página.", paperBody);

            GUILayout.EndScrollView();
            if (pinnedEntry != null)
            {
                if (GUILayout.Button("Encerrar confronto", paperButton))
                    pinnedEntry = null;
            }
            else if (selectedEntry != null && GUILayout.Button("Confrontar", paperButton))
                pinnedEntry = selectedEntry;
            GUILayout.EndArea();
        }

        private void DrawEntry(NotebookEntry entry)
        {
            GUILayout.Label(entry.Kind == EntryKind.Observação ? "Fato observado" : "Depoimento", paperSmall);
            GUILayout.Label(entry.Source, paperHeading);
            GUILayout.Label(entry.Metadata, paperSmall);
            GUILayout.Space(6);
            GUILayout.Label(entry.Content, paperBody);
        }

        private void InitializeNotebookStyles()
        {
            if (paperTitle != null) return;
            paperTitle = PaperLabel(33, FontStyle.Bold);
            paperHeading = PaperLabel(21, FontStyle.Bold);
            if (IslandUiArt.Serif != null)
                paperTitle.font = paperHeading.font = IslandUiArt.Serif;
            paperBody = PaperLabel(17, FontStyle.Normal);
            paperSmall = PaperLabel(14, FontStyle.Normal);
            paperButtonFill = CreateSwatch(new Color32(224, 208, 175, 255));
            paperSelectedFill = CreateSwatch(BlueInk);
            paperButton = new GUIStyle
            {
                font = GUI.skin.label.font, fontSize = 16, alignment = TextAnchor.MiddleLeft,
                wordWrap = true, padding = new RectOffset(10, 10, 6, 6)
            };
            paperButton.normal.background = paperButtonFill;
            paperButton.normal.textColor = PaperInk;
            paperButton.hover.background = paperButton.active.background = paperButton.focused.background = paperSelectedFill;
            paperButton.hover.textColor = paperButton.active.textColor = paperButton.focused.textColor = PaperLight;
            paperSelected = new GUIStyle(paperButton);
            paperSelected.normal.background = paperSelectedFill;
            paperSelected.normal.textColor = PaperLight;
            paperTab = new GUIStyle(paperButton)
            {
                alignment = TextAnchor.MiddleCenter, fontSize = 14, padding = new RectOffset(5, 5, 3, 3)
            };
            paperTab.normal.background = null;
            paperTabSelected = new GUIStyle(paperTab) { fontStyle = FontStyle.Bold };
            paperTabSelected.normal.background = paperSelectedFill;
            paperTabSelected.normal.textColor = PaperLight;
            hypothesisField = new GUIStyle(paperBody)
            {
                padding = new RectOffset(10, 10, 8, 8)
            };
            hypothesisField.normal.background = hypothesisField.focused.background = paperButtonFill;
            hypothesisField.focused.textColor = PaperInk;
        }

        private static GUIStyle PaperLabel(int size, FontStyle weight)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = weight, wordWrap = true };
            style.normal.textColor = PaperInk;
            return style;
        }

        private void DestroyNotebookStyles()
        {
            Destroy(paperButtonFill);
            Destroy(paperSelectedFill);
            Destroy(mapDrawing);
        }

        private static void Fill(Rect bounds, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(bounds, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
