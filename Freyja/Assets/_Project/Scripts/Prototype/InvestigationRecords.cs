using UnityEngine;

namespace Freyja.Prototype
{
    // Registros do caderno: linha da lista, cartão, página inteira e confronto (spec 241).
    public sealed partial class IslandDialogue
    {
        /// <summary>Largura de uma página já sem a barra de rolagem, para a altura não mudar quando ela aparece.</summary>
        private const float RecordWidth = 318f;
        private const float RecordText = 42f;
        private static readonly Color MetaInk = new Color32(62, 64, 62, 255);
        private static readonly Color CardInk = new Color32(43, 76, 93, 150);

        private GUIStyle paperMeta, recordTitle, recordMeta, recordBody, paperAction;

        private void InitializeRecordStyles()
        {
            paperMeta = Flat(PaperLabel(16, FontStyle.Normal), MetaInk);
            recordTitle = Flat(PaperLabel(19, FontStyle.Normal), PaperInk);
            recordMeta = Flat(PaperLabel(16, FontStyle.Normal), MetaInk);
            recordBody = Flat(PaperLabel(18, FontStyle.Normal), PaperInk);
            paperAction = Flat(PaperLabel(20, FontStyle.Normal), PaperLight);
            paperAction.alignment = TextAnchor.MiddleCenter;
        }

        private static GUIStyle Flat(GUIStyle style, Color ink)
        {
            style.margin = style.padding = new RectOffset();
            IslandUiArt.SetInk(style, ink);
            return style;
        }

        /// <summary>Título de uma parte da página, com o fio azul embaixo.</summary>
        private void DrawHeading(string text)
        {
            var content = new GUIContent(text);
            GUILayout.Label(content, paperHeading);
            Rect line = GUILayoutUtility.GetRect(10f, 9f, GUILayout.ExpandWidth(true));
            NotebookArt.Thread(line.x, line.y, Mathf.Min(paperHeading.CalcSize(content).x + 26f, line.width));
        }

        /// <param name="choose">Nulo para um cartão que só se lê.</param>
        /// <param name="framed">Cartão com moldura; sem ela, linha de lista.</param>
        /// <param name="open">Escreve também o conteúdo.</param>
        private void DrawRecord(NotebookEntry entry, System.Action choose, bool chosen = false, bool framed = false,
            bool open = false, float width = RecordWidth)
        {
            const float top = 6f;
            float inner = width - RecordText - 10f;
            var title = new GUIContent(entry.Title);
            var meta = new GUIContent(entry.Summary);
            var text = new GUIContent(entry.Content);
            float titleHeight = recordTitle.CalcHeight(title, inner), metaHeight = recordMeta.CalcHeight(meta, inner);
            float textHeight = open ? recordBody.CalcHeight(text, inner) + 5f : 0f;
            Rect row = GUILayoutUtility.GetRect(width, titleHeight + metaHeight + textHeight + top * 2f, GUILayout.ExpandWidth(false));

            bool focused = choose != null && screenFocus.Add(row, choose);
            if (chosen) NotebookArt.Card(row, FocusWash);
            if (focused) NotebookArt.Card(row, BlueInk, 2f);
            else if (framed) NotebookArt.Card(row, CardInk, 1f);

            NotebookArt.Sheet(row.x + 9f, row.y + 9f, entry.Kind == EntryKind.Depoimento);
            float y = row.y + top;
            GUI.Label(new Rect(row.x + RecordText, y, inner, titleHeight), title, recordTitle);
            GUI.Label(new Rect(row.x + RecordText, y += titleHeight, inner, metaHeight), meta, recordMeta);
            if (open) GUI.Label(new Rect(row.x + RecordText, y + metaHeight + 5f, inner, textHeight), text, recordBody);
            GUILayout.Space(framed ? 8f : 4f);
        }

        private void DrawRecordPage(NotebookEntry entry)
        {
            GUILayout.BeginHorizontal();
            if (entry.Kind == EntryKind.Depoimento && FindResident(entry.Source) != null)
            {
                DrawPortrait(GUILayoutUtility.GetRect(72f, 80f, GUILayout.ExpandWidth(false)), entry.Source);
                GUILayout.Space(14f);
            }
            GUILayout.BeginVertical();
            GUILayout.Label(entry.Title, paperHeading);
            GUILayout.Label(entry.Origin, paperMeta);
            GUILayout.Label(entry.Metadata, paperMeta);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.Space(8f);
            Rect line = GUILayoutUtility.GetRect(10f, 14f, GUILayout.ExpandWidth(true));
            NotebookArt.Thread(line.x, line.y, 236f);
            GUILayout.Label(entry.Content, paperBody);
        }

        private bool Confronting => pinnedEntry != null && selectedEntry != null && selectedEntry != pinnedEntry;

        /// <summary>O livro aberto: o registro escolhido primeiro à esquerda, o outro à direita.</summary>
        private void DrawConfrontation(Rect left, Rect right)
        {
            compared.Add(CompanionIdeas.PairKey(pinnedEntry.Id, selectedEntry.Id));
            DrawConfronted(left, pinnedEntry, ref notebookScroll, "Comparar com outro", CompareWithAnother);
            DrawConfronted(right, selectedEntry, ref detailScroll, "Encerrar confronto", EndConfrontation,
                Confrontations.Verdict(pinnedEntry.Id, selectedEntry.Id));
        }

        private void DrawConfronted(Rect page, NotebookEntry entry, ref Vector2 scroll, string action, System.Action choose,
            string verdict = null)
        {
            GUILayout.BeginArea(page);
            scroll = GUILayout.BeginScrollView(scroll);
            DrawRecordPage(entry);
            GUILayout.EndScrollView();
            // O confronto conclui algo sobre as duas peças, nunca sobre quem está possuído (spec 245).
            if (verdict != null) GUILayout.Label("Confronto: " + verdict, paperBody);
            PaperAction(action, choose);
            GUILayout.EndArea();
        }

        private void BeginConfrontation()
        {
            pinnedEntry = selectedEntry;
            FocusRecord(pinnedEntry);
        }

        private void CompareWithAnother()
        {
            SelectEntry(pinnedEntry);
            notebookScroll = Vector2.zero;
            FocusRecord(pinnedEntry);
        }

        private void EndConfrontation()
        {
            pinnedEntry = null;
            if (selectedEntry != null) FocusRecord(selectedEntry);
        }

        private void DrawOpenQuestion()
        {
            (string question, string[] raisedBy) = LeadingQuestion;
            DrawHeading(question);
            if (PierObjective is string objective) DrawStep("Trinta e três", objective);
            for (int i = 0; i < leads.Count; i++)
                DrawStep(i > 0 ? null : leads.Count > 1 ? "Próximos passos" : "Próximo passo", leads[i].Text);
            bool any = false;
            foreach (string id in raisedBy)
            {
                NotebookEntry entry = notebook.Find(record => record.Id == id);
                if (entry == null) continue;
                if (!any) GUILayout.Space(12f);
                any = true;
                DrawRecord(entry, () => OpenRecord(entry), framed: true);
            }
        }

        private void DrawStep(string label, string text)
        {
            if (label != null)
            {
                GUILayout.Space(8f);
                GUILayout.Label(label, paperMeta);
            }
            GUILayout.Label(text, paperBody);
        }

        /// <summary>Abre um registro citado na página da direita e leva o foco à linha dele na lista.</summary>
        private void OpenRecord(NotebookEntry entry)
        {
            SelectEntry(entry);
            FocusRecord(entry);
        }

        private void FocusRecord(NotebookEntry entry)
        {
            if (!IsEntryVisible(entry)) return;
            // Antes da lista vêm “Fechar”, as abas e, em Perguntas, a pergunta em aberto.
            int option = 1 + ViewLabels.Length + (notebookView == NotebookView.Questions ? 1 : 0);
            for (int i = notebook.Count - 1; notebook[i] != entry; i--)
                if (IsEntryVisible(notebook[i])) option++;
            screenFocus.Focus(option);
        }

        /// <summary>Ação principal da página: azul cheio, no meio.</summary>
        private void PaperAction(string label, System.Action choose)
        {
            Rect row = GUILayoutUtility.GetRect(10f, 46f, GUILayout.ExpandWidth(true));
            var button = new Rect(row.center.x - 112f, row.y + 6f, 224f, 36f);
            bool focused = screenFocus.Add(button, choose);
            NotebookArt.Card(button, BlueInk);
            if (focused) NotebookArt.Card(new Rect(button.x - 4f, button.y - 4f, button.width + 8f, button.height + 8f), BlueInk, 2f);
            GUI.Label(button, label, paperAction);
        }
    }
}
