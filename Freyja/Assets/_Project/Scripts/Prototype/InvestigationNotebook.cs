using System.Collections.Generic;
using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
using UnityEngine;

namespace Freyja.Prototype
{
    public sealed partial class IslandDialogue
    {
        private enum NotebookView { Questions, Facts, Testimony, Hypotheses, Faces, Map }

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
        private static readonly string[] ViewLabels = { "Perguntas", "Fatos", "Depoimentos", "Hipóteses", "Rostos", "Mapa" };
        private static readonly Color PaperLight = new Color32(246, 232, 201, 255);
        private static readonly Color PaperInk = new Color32(39, 48, 52, 255);
        private static readonly Color BlueInk = new Color32(43, 76, 93, 255);

        private CoastalDayNight clock;
        private NpcWorldRuntimeDriver calendar;
        private NotebookView notebookView;
        private NotebookEntry selectedEntry, pinnedEntry;
        private bool choosingEvidence;
        private const string HypothesisField = "hipótese";
        private static readonly Color FocusWash = new Color32(190, 204, 206, 255);
        private static readonly Color PaperFill = new Color32(224, 208, 175, 255);
        private string hypothesis = string.Empty;
        private bool typing;
        private int typingSince;
        private GUIStyle hypothesisField;
        private Vector2 notebookScroll, detailScroll, evidenceScroll;
        private GUIStyle paperTitle, paperBody, paperHeading, paperSmall, paperButton, paperSelected, paperTab, paperTabSelected;
        private Texture2D paperFieldFill;

        public bool RegisterObservedClue(string id, string source, string location, string content) =>
            RegisterEntry(id, EntryKind.Observação, source, location, content);

        private string NotebookTime
        {
            get
            {
                int day = calendar != null ? calendar.CurrentGameTime?.AbsoluteDay ?? 1 : 1;
                int minute = clock != null ? Mathf.FloorToInt(clock.Hour * 60f) : -1;
                return minute >= 0 ? $"Dia {day} · {minute / 60:00}:{minute % 60:00}" : $"Dia {day}";
            }
        }

        private bool RegisterEntry(string id, EntryKind kind, string source, string location, string content)
        {
            if (string.IsNullOrWhiteSpace(id) || notebook.Exists(entry => entry.Id == id))
                return false;

            notebook.Add(new NotebookEntry(id, kind, source, location, content, NotebookTime));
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
            {
                RegisterEntry(EntryId.CaioNotMine.ToString(), EntryKind.Depoimento, "Caio Marçal", "Horta",
                    "Ele não é meu. Dizem que ele só sossega na mão certa.");
                MeetPerson("Caio Marçal", "Horta", "Horta");
            }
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
            if (note.Testimony && FindResident(note.Source) != null) MeetPerson(note.Source, note.Location, note.Location);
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
            screenFocus.Reset();
        }

        private void CloseEvidencePicker()
        {
            choosingEvidence = false;
            IslandInput.IgnoreHeldDirection();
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
                RegisterEntry("E05", EntryKind.Depoimento, speaker.Name, TalkPlace, NoticeReaction);
            BeginExchange();
            AddLine(LineKind.Question, "Pista mostrada · " + entry.Source);
            if (reaction != null) AddLine(LineKind.Speech, reaction, registered);
        }

        private void DrawEvidencePicker(float width, float height)
        {
            InitializeNotebookStyles();
            var bounds = new Rect((width - 620f) / 2f, (height - 416f) / 2f, 620f, 416f);
            IslandUiArt.Page(bounds, false);
            GUILayout.BeginArea(new Rect(bounds.x + 38f, bounds.y + 18f, bounds.width - 72f, bounds.height - 44f));
            GUILayout.Label("Mostrar pista", paperTitle);
            GUILayout.Label(speaker.Name, paperSmall);
            evidenceScroll = GUILayout.BeginScrollView(evidenceScroll);
            if (notebook.Count == 0)
                GUILayout.Label("Nenhum fato ou depoimento registrado.", paperBody);
            foreach (NotebookEntry entry in notebook)
            {
                PaperOption(entry.Kind + " · " + entry.Source, false, () => ShowEvidence(entry));
                GUILayout.Label(entry.Content, paperBody);
                GUILayout.Label(entry.Metadata, paperSmall);
                GUILayout.Space(6);
            }
            GUILayout.EndScrollView();
            GUILayout.Space(8);
            Rect back = GUILayoutUtility.GetRect(10f, 34f, GUILayout.ExpandWidth(true));
            PaperOption(back, "‹  Voltar à conversa", false, CloseEvidencePicker);
            KeyGlyph.Draw(new Vector2(back.xMax - 10f - KeyGlyph.Width(IslandInput.Button.Back, 22f), back.y + 6f), 22f, IslandInput.Button.Back);
            GUILayout.EndArea();
        }

        private void SelectNotebookView(NotebookView view)
        {
            notebookView = view;
            notebookScroll = detailScroll = Vector2.zero;
            selectedEntry = null;
            typing = false;
            if (view == NotebookView.Map) SelectDestination();
            // Depois de “Fechar” vêm as abas e, na página de rostos, os rostos; no mapa, os lugares com nome.
            screenFocus.Focus(view switch
            {
                NotebookView.Map => 1 + NamedPlacesBefore(selectedLandmark),
                NotebookView.Faces when selectedFace != null => 1 + ViewLabels.Length + faces.IndexOf(selectedFace),
                _ => 1 + (int)view
            });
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
        internal bool CanShowObjective => CanExplore && PierObjective != null;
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
            var title = new Rect(bounds.x + 30f, bounds.y + 12f, 600f, 50f);
            GUI.Label(title, notebookView == NotebookView.Map ? "Mapa da ilha" : "Caderno", paperTitle);
            PaperOption(new Rect(bounds.xMax - 121f, bounds.y + 22f, 89f, 30f), "Fechar", false, ClosePanel, header: true);

            if (notebookView == NotebookView.Map)
            {
                DrawMap(bounds);
                return;
            }

            for (int i = 0; i < ViewLabels.Length; i++)
            {
                var tab = (NotebookView)i;
                float x = i < 3 ? bounds.x + 30f + 111f * i : bounds.center.x + 25f + 111f * (i - 3);
                bool open = tab == notebookView;
                PaperOption(new Rect(x, bounds.y + 65f, 106f, 28f), ViewLabels[i], open, () => SelectNotebookView(tab), true, true);
            }

            var ruleInk = new Color32(43, 76, 93, 95);
            Fill(new Rect(bounds.x + 30f, bounds.y + 100f, 330f, 1f), ruleInk);
            Fill(new Rect(bounds.center.x + 25f, bounds.y + 100f, 330f, 1f), ruleInk);
            var left = new Rect(bounds.x + 30f, bounds.y + 118f, 331f, 320f);
            var right = new Rect(bounds.center.x + 25f, bounds.y + 118f, 331f, 320f);
            if (notebookView == NotebookView.Faces)
            {
                DrawFaceList(left);
                DrawFaceDetail(right);
                return;
            }
            DrawNotebookList(left);
            DrawNotebookDetail(right);
        }

        private void DrawNotebookList(Rect bounds)
        {
            GUILayout.BeginArea(bounds);
            notebookScroll = GUILayout.BeginScrollView(notebookScroll);

            if (notebookView == NotebookView.Questions)
            {
                PaperOption("Pergunta em aberto", selectedEntry == null, () => SelectEntry(null));
                GUILayout.Space(14);
            }
            if (notebookView == NotebookView.Hypotheses)
            {
                GUILayout.Label("Hipóteses", paperHeading);
                GUILayout.Label("Anote uma leitura das pistas.", paperSmall);
                DrawHypothesisField();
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
                    PaperOption(entry.Source, entry == selectedEntry, () => SelectEntry(entry));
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
                PaperOption("Encerrar confronto", false, () => pinnedEntry = null);
            }
            else if (selectedEntry != null)
                PaperOption("Confrontar", false, () => pinnedEntry = selectedEntry);
            GUILayout.EndArea();
        }

        private void SelectEntry(NotebookEntry entry)
        {
            selectedEntry = entry;
            detailScroll = Vector2.zero;
        }

        private void UpdateNotebook(bool back)
        {
            if (NotebookOpening < 1f)
            {
                if (back) ClosePanel();
                return;
            }
            if (typing)
            {
                // Quem escreve usa as setas e o Enter no texto; Esc ou um clique fora devolve o foco à página.
                typing = !back && !screenFocus.HasClick;
                if (typing || back) return;
            }

            bool map = notebookView == NotebookView.Map;
            int page = IslandInput.Page;
            if (page != 0)
                SelectNotebookView((NotebookView)(((int)notebookView + page + ViewLabels.Length) % ViewLabels.Length));
            else if (back && map) SelectNotebookView(NotebookView.Questions);
            else if (back || IslandInput.Notebook) ClosePanel();
            else if (IslandInput.Cats) ToggleCatsOnMap();
            else if (IslandInput.Map) SelectNotebookView(map ? NotebookView.Questions : NotebookView.Map);
            else if (!screenFocus.Tick()) detailScroll.y += IslandInput.Scroll * 320f * Time.unscaledDeltaTime;
        }

        private void DrawHypothesisField()
        {
            Rect area = GUILayoutUtility.GetRect(10f, 175f, GUILayout.ExpandWidth(true));
            bool focused = screenFocus.Add(area, StartTyping, clickable: false);
            // Um quadro depois, para o Enter que abriu o campo não virar linha nova.
            if (typing && Time.frameCount > typingSince && GUI.GetNameOfFocusedControl() != HypothesisField)
                GUI.FocusControl(HypothesisField);
            else if (!typing && Event.current.type == EventType.Layout && GUI.GetNameOfFocusedControl() == HypothesisField)
                GUI.FocusControl(null);
            bool clicked = Event.current.type == EventType.MouseDown && area.Contains(Event.current.mousePosition);
            GUI.SetNextControlName(HypothesisField);
            hypothesis = GUI.TextArea(area, hypothesis, 800, hypothesisField);
            if (clicked) StartTyping();
            if (focused || typing) IslandUiArt.Frame(area, typing ? BlueInk : IslandUiArt.Blue);
            GUILayout.Label(typing ? "Esc termina de escrever." : IslandInput.GamepadActive
                ? "Escrever pede um teclado." : "Enter para escrever.", paperSmall);
        }

        private void StartTyping()
        {
            typing = true;
            typingSince = Time.frameCount;
        }

        // Aberta, a opção fica em azul cheio; com o foco, ganha contorno de tinta.
        private void PaperOption(string label, bool chosen, System.Action choose) =>
            PaperOption(GUILayoutUtility.GetRect(new GUIContent(label), paperButton, GUILayout.ExpandWidth(true)), label, chosen, choose);

        private void PaperOption(Rect row, string label, bool chosen, System.Action choose, bool tab = false,
            bool header = false)
        {
            bool focused = screenFocus.Add(row, choose, header: header);
            if (chosen || focused || !tab) Fill(row, chosen ? BlueInk : focused ? FocusWash : PaperFill);
            GUI.Label(row, label, tab || header ? chosen ? paperTabSelected : paperTab : chosen ? paperSelected : paperButton);
            if (focused) IslandUiArt.Frame(row, chosen ? IslandUiArt.Blue : BlueInk);
        }

        private static string KindLabel(NotebookEntry entry) =>
            entry.Kind == EntryKind.Observação ? "Fato observado" : "Depoimento";

        private void DrawEntry(NotebookEntry entry)
        {
            GUILayout.Label(KindLabel(entry), paperSmall);
            GUILayout.Label(entry.Source, paperHeading);
            GUILayout.Label(entry.Metadata, paperSmall);
            GUILayout.Space(6);
            GUILayout.Label(entry.Content, paperBody);
        }

        private void InitializeNotebookStyles()
        {
            if (paperTitle != null) return;
            paperTitle = PaperLabel(35, FontStyle.Bold);
            paperHeading = PaperLabel(23, FontStyle.Bold);
            paperBody = PaperLabel(19, FontStyle.Normal);
            paperSmall = PaperLabel(16, FontStyle.Normal);
            paperButton = new GUIStyle(PaperLabel(19, FontStyle.Normal))
            {
                alignment = TextAnchor.MiddleLeft, padding = new RectOffset(10, 10, 5, 5), margin = new RectOffset(0, 0, 2, 2)
            };
            paperSelected = new GUIStyle(paperButton);
            IslandUiArt.SetInk(paperSelected, PaperLight);
            paperTab = new GUIStyle(paperButton)
            {
                alignment = TextAnchor.MiddleCenter, fontSize = 18, wordWrap = false, padding = new RectOffset(2, 2, 2, 2)
            };
            paperTabSelected = new GUIStyle(paperTab) { fontStyle = FontStyle.Bold };
            IslandUiArt.SetInk(paperTabSelected, PaperLight);
            paperFieldFill = CreateSwatch(PaperFill);
            hypothesisField = new GUIStyle(paperBody) { padding = new RectOffset(10, 10, 8, 8) };
            hypothesisField.normal.background = hypothesisField.focused.background = hypothesisField.hover.background = paperFieldFill;
            hypothesisField.focused.textColor = hypothesisField.hover.textColor = IslandUiArt.Tone(PaperInk);
        }

        private static GUIStyle PaperLabel(int size, FontStyle weight)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = weight, wordWrap = true };
            IslandUiArt.SetInk(style, PaperInk);
            return style;
        }

        private void DestroyNotebookStyles()
        {
            Destroy(paperFieldFill);
            Destroy(mapDrawing);
        }

        private static void Fill(Rect bounds, Color color) => IslandUiArt.Fill(bounds, color);
    }
}
