using System.Collections.Generic;
using Freyja.Environment;
using Freyja.NpcScheduling.Unity;
using UnityEngine;

namespace Freyja.Prototype
{
    public sealed partial class IslandDialogue
    {
        private enum NotebookView { Questions, Facts, Testimony, Hypotheses, Map }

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
        private static readonly Color Paper = new Color32(235, 219, 185, 255);
        private static readonly Color PaperLight = new Color32(246, 232, 201, 255);
        private static readonly Color PaperInk = new Color32(39, 48, 52, 255);
        private static readonly Color BlueInk = new Color32(43, 76, 93, 255);

        private CoastalDayNight clock;
        private NpcWorldRuntimeDriver calendar;
        private NotebookView notebookView;
        private NotebookEntry selectedEntry, pinnedEntry, shownEvidence;
        private bool choosingEvidence;
        private string hypothesis = string.Empty;
        private GUIStyle hypothesisField;
        private Vector2 notebookScroll, detailScroll, evidenceScroll;
        private GUIStyle paperTitle, paperBody, paperHeading, paperSmall, paperButton, paperSelected;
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
            pendingNotebookNotice = true;
            return true;
        }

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
            shownEvidence = entry;
            choosingEvidence = false;
            if (speaker.Anchor == nuno && entry.Id == "E01")
                RegisterEntry("E05", EntryKind.Depoimento, speaker.Name,
                    FindNearestLandmark(speaker.Anchor.position).Name, NoticeReaction);
        }

        private void DrawEvidencePicker(float width, float height)
        {
            InitializeNotebookStyles();
            var bounds = new Rect((width - 620f) / 2f, (height - 416f) / 2f, 620f, 416f);
            DrawPaper(bounds);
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
        }

        private void DrawNotebookPanel(float width, float height)
        {
            InitializeNotebookStyles();
            var bounds = new Rect((width - 770f) / 2f, (height - 476f) / 2f, 770f, 476f);
            DrawPaper(bounds);
            var title = new Rect(bounds.x + 23f, bounds.y + 14f, 600f, 38f);
            GUI.Label(title, notebookView == NotebookView.Map ? "Mapa da ilha" : "Caderno", paperTitle);
            if (GUI.Button(new Rect(bounds.xMax - 111f, bounds.y + 20f, 88f, 29f), "Fechar", paperButton))
                ClosePanel();

            if (notebookView == NotebookView.Map)
            {
                DrawMap(bounds);
                return;
            }

            for (int i = 0; i < ViewLabels.Length; i++)
            {
                var tab = (NotebookView)i;
                if (GUI.Button(new Rect(bounds.x + 23f + 138f * i, bounds.y + 63f, 130f, 32f), ViewLabels[i],
                    tab == notebookView ? paperSelected : paperButton))
                    SelectNotebookView(tab);
            }

            Fill(new Rect(bounds.x + 23f, bounds.y + 102f, bounds.width - 46f, 1f), BlueInk);
            Fill(new Rect(bounds.center.x - 1f, bounds.y + 110f, 2f, bounds.height - 127f),
                new Color32(130, 103, 70, 50));
            DrawNotebookList(new Rect(bounds.x + 23f, bounds.y + 116f, 344f, 326f));
            DrawNotebookDetail(new Rect(bounds.center.x + 18f, bounds.y + 116f, 344f, 326f));
        }

        private void DrawNotebookList(Rect bounds)
        {
            GUILayout.BeginArea(bounds);
            notebookScroll = GUILayout.BeginScrollView(notebookScroll);

            if (notebookView == NotebookView.Questions)
            {
                GUILayout.Label("Perguntas em aberto", paperHeading);
                GUILayout.Label(Knows(EntryId.IvoDeparture) ? "Por que a vila decidiu que Ivo deveria partir?" :
                    "Por que Ivo precisa partir antes do nascimento?", paperBody);
                GUILayout.Space(14);
                GUILayout.Label("Registros recentes", paperHeading);
            }
            if (notebookView == NotebookView.Hypotheses)
            {
                GUILayout.Label("Hipóteses", paperHeading);
                GUILayout.Label("Anote uma leitura das pistas.", paperSmall);
                hypothesis = GUILayout.TextArea(hypothesis, 800, hypothesisField, GUILayout.Height(175f));
            }
            else
            {
                bool hasEntries = false;
                for (int i = notebook.Count - 1; i >= 0; i--)
                {
                    NotebookEntry entry = notebook[i];
                    if ((notebookView == NotebookView.Facts && entry.Kind != EntryKind.Observação) ||
                        (notebookView == NotebookView.Testimony && entry.Kind != EntryKind.Depoimento))
                        continue;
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
            if (pinnedEntry != null && selectedEntry != null && selectedEntry != pinnedEntry)
            {
                GUILayout.Label("Confronto", paperHeading);
                GUILayout.BeginHorizontal();
                GUILayout.BeginVertical(GUILayout.Width(150f));
                DrawEntry(pinnedEntry);
                GUILayout.EndVertical();
                GUILayout.Space(12f);
                GUILayout.BeginVertical(GUILayout.Width(150f));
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
                GUILayout.Label("Selecione um registro para ler.", paperBody);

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
            paperTitle = PaperLabel(29, FontStyle.Bold);
            paperHeading = PaperLabel(19, FontStyle.Bold);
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
            paperButton.hover.background = paperButton.active.background = paperSelectedFill;
            paperButton.hover.textColor = paperButton.active.textColor = PaperLight;
            paperSelected = new GUIStyle(paperButton);
            paperSelected.normal.background = paperSelectedFill;
            paperSelected.normal.textColor = PaperLight;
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
        }

        private static void DrawPaper(Rect bounds)
        {
            Fill(new Rect(bounds.x + 4f, bounds.y + 7f, bounds.width, bounds.height), new Color32(18, 28, 31, 155));
            Fill(bounds, new Color32(60, 52, 44, 255));
            Fill(new Rect(bounds.x + 4f, bounds.y + 3f, bounds.width - 8f, bounds.height - 6f), Paper);
            Fill(new Rect(bounds.x + 8f, bounds.y + 6f, bounds.width - 16f, bounds.height - 13f), PaperLight);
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
