using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    // Aba “Ilha”: as grandes perguntas em lacunas, os registros de cada uma e o que as missões deixam no ar.
    public sealed partial class IslandDialogue
    {
        // Lacunas preenchidas, certas ou não, pelo id da frase.
        private readonly Dictionary<string, string[]> filled = new();
        private GUIStyle inked;

        /// <summary>A linha da última página sobre a ilha, já com a quebra; vazia sem pergunta resolvida.</summary>
        internal string IslandUnderstood => IslandQuestions.Understood(filled) is string line ? "\n" + line : string.Empty;

        private void DrawIsland(Rect left, Rect right)
        {
            inked ??= Flat(PaperLabel(19, FontStyle.Bold), BlueInk);
            List<IslandQuestions.Word> learned = IslandQuestions.Learned(notebook.ConvertAll(entry => entry.Id));

            GUILayout.BeginArea(left);
            notebookScroll = GUILayout.BeginScrollView(notebookScroll);
            bool any = false;
            foreach (IslandQuestions.Question question in IslandQuestions.All)
            {
                if (!System.Array.Exists(question.Records, HasEntry)) continue;
                any = true;
                DrawHeading(question.Title);
                foreach (IslandQuestions.Part part in question.Parts)
                    if (part.When == null || learned.Exists(word => word.Id == part.When)) DrawPart(part, learned);
                foreach (string id in question.Records)
                    if (FindEntry(id) is { } entry) DrawIslandRecord(entry);
                GUILayout.Space(12f);
            }
            if (!any) GUILayout.Label("Nenhuma pergunta grande ainda. Elas aparecem com as pistas.", paperBody);
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            GUILayout.BeginArea(right);
            detailScroll = GUILayout.BeginScrollView(detailScroll);
            if (selectedEntry != null)
            {
                DrawRecordPage(selectedEntry);
                DrawRecordActions(selectedEntry);
            }
            else
            {
                DrawHeading("O que ficou no ar");
                if (Knows(EntryId.RescueCount)) GUILayout.Label("O que mudou na conta quando Breno pisou no cais?", paperBody);
                foreach (string question in wondered) GUILayout.Label(question, paperBody);
            }
            GUILayout.EndScrollView();
            if (pinnedEntry != null) DrawPinned();
            GUILayout.EndArea();
        }

        private void DrawIslandRecord(NotebookEntry entry)
        {
            FocusIfAsked(entry);
            DrawRecord(entry, () => ToggleRecord(entry), entry == selectedEntry || entry == pinnedEntry);
        }

        private void DrawPart(IslandQuestions.Part part, List<IslandQuestions.Word> learned)
        {
            filled.TryGetValue(part.Id, out string[] given);
            if (given == null || given.Length != part.Answers.Length) given = new string[part.Answers.Length];
            var shown = new object[given.Length];
            for (int i = 0; i < given.Length; i++)
                shown[i] = IslandQuestions.Find(given[i]).Text ?? (given.Length > 1 ? $"___({i + 1})" : "___");
            bool solved = IslandQuestions.Solved(part, given);
            GUILayout.Label(string.Format(part.Sentence, shown), solved ? inked : paperBody);
            // Escrita à tinta, não se apaga.
            if (!solved)
            {
                for (int i = 0; i < given.Length; i++)
                {
                    int blank = i;
                    IslandQuestions.Kind kind = IslandQuestions.Find(part.Answers[i]).Kind;
                    string word = IslandQuestions.Find(given[i]).Text;
                    string label = (given.Length > 1 ? i + 1 + ": " : string.Empty) +
                        (word ?? (learned.Exists(one => one.Kind == kind) ? "escolher palavra" : "ainda sem palavra"));
                    PaperOption(label, false, () => FillBlank(part, blank, IslandQuestions.Next(given[blank], kind, learned)));
                }
                if (IslandQuestions.Full(part, given)) GUILayout.Label("Algo não fecha.", paperMeta);
            }
            GUILayout.Space(8f);
        }

        private void FillBlank(IslandQuestions.Part part, int blank, string word)
        {
            if (!filled.TryGetValue(part.Id, out string[] given) || given.Length != part.Answers.Length)
            {
                given = new string[part.Answers.Length];
                for (int i = 0; i < given.Length; i++) given[i] = string.Empty;
                filled[part.Id] = given;
            }
            given[blank] = word;
        }
    }
}
