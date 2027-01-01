using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    // Acusação, aberta de Hoje ou de Pessoas: um rosto e duas peças do caderno viram a acusação do dia (spec 254).
    public sealed partial class IslandDialogue
    {
        private enum AccusationStep { None, Person, Pieces }

        private readonly Accusations accusations = new();
        private readonly List<string> accusationPieces = new();
        private AccusationStep accusationStep;
        private string accused;

        // “Fechar” e as abas vêm antes da página da esquerda.
        private int FirstOnPage => 1 + ViewLabels.Length;

        private bool CanAccuse => StoryDay <= Campaign.LastDay && !Cured(StoryDay) &&
            notebook.Count >= Accusations.Pieces && AccusableFaces().Count > 0;

        private List<KnownFaces.Face> AccusableFaces()
        {
            var known = new List<KnownFaces.Face>();
            foreach (KnownFaces.Face face in faces.All)
                if (Accusations.CanBeAccused(face.Name) && !Mourned(face.Name)) known.Add(face);
            return known;
        }

        private bool Mourned(string name) => notebook.Exists(entry => entry.Id.StartsWith("morte_") && entry.Source == name);

        private NotebookEntry FindEntry(string id) => notebook.Find(entry => entry.Id == id);

        /// <summary>As duas peças da acusação de hoje contra esta pessoa, na ordem do caderno; nulo se não há.</summary>
        internal IReadOnlyList<int> AccusationAgainst(string resident)
        {
            Accusations.Accusation current = accusations.Current(StoryDay);
            if (current == null || current.Resident != resident) return null;
            int first = notebook.FindIndex(entry => entry.Id == current.First);
            int second = notebook.FindIndex(entry => entry.Id == current.Second);
            return first < 0 || second < 0 ? null : new[] { first, second };
        }

        private void BeginAccusation()
        {
            accusationStep = AccusationStep.Person;
            Accusations.Accusation current = accusations.Current(StoryDay);
            accused = current?.Resident;
            accusationPieces.Clear();
            if (current != null) accusationPieces.AddRange(new[] { current.First, current.Second });
            TurnAccusationPage();
        }

        /// <summary>Da página da pessoa: o rosto já está escolhido, faltam as peças.</summary>
        private void AccuseFace(string name)
        {
            BeginAccusation();
            ChooseAccused(name);
        }

        private void ChooseAccused(string name)
        {
            // Outra pessoa, outras peças.
            if (accused != name) accusationPieces.Clear();
            accused = name;
            accusationStep = AccusationStep.Pieces;
            TurnAccusationPage();
        }

        private void ChooseAnotherFace()
        {
            accusationStep = AccusationStep.Person;
            TurnAccusationPage();
        }

        private void ChooseAccusationPiece(NotebookEntry entry)
        {
            Accusations.Toggle(accusationPieces, entry.Id);
            // Com as duas escolhidas, o foco passa da lista ao botão que fecha a acusação.
            if (accusationPieces.Count == Accusations.Pieces)
                screenFocus.Focus(FirstOnPage + notebook.Count);
        }

        private void FinishAccusation()
        {
            if (accusationPieces.Count == Accusations.Pieces)
                accusations.Accuse(StoryDay, accused, accusationPieces[0], accusationPieces[1]);
            LeaveAccusation();
        }

        private void LeaveAccusation()
        {
            CancelAccusation();
            notebookScroll = detailScroll = Vector2.zero;
            screenFocus.Focus(1 + (int)notebookView);
        }

        private void CancelAccusation()
        {
            accusationStep = AccusationStep.None;
            accused = null;
            accusationPieces.Clear();
        }

        private void StepBackFromAccusation()
        {
            if (accusationStep == AccusationStep.Pieces) ChooseAnotherFace();
            else LeaveAccusation();
        }

        private void TurnAccusationPage()
        {
            notebookScroll = detailScroll = Vector2.zero;
            selectedEntry = null;
            int face = accusationStep == AccusationStep.Person ? AccusableFaces().FindIndex(known => known.Name == accused) : 0;
            screenFocus.Focus(FirstOnPage + Mathf.Max(0, face));
        }

        private void DrawAccusation(Rect left, Rect right)
        {
            if (accusationStep == AccusationStep.Person)
            {
                GUILayout.BeginArea(left);
                DrawHeading("De quem eu desconfio?");
                notebookScroll = GUILayout.BeginScrollView(notebookScroll);
                DrawFaceGrid(AccusableFaces(), accused, face => ChooseAccused(face.Name));
                GUILayout.EndScrollView();
                GUILayout.EndArea();
            }
            else DrawAccusationPieces(left);

            GUILayout.BeginArea(right);
            if (accusationStep == AccusationStep.Person)
            {
                DrawHeading("Acusação");
                GUILayout.Label("Escolha um rosto. Depois, duas peças do caderno que falem dessa pessoa.", paperBody);
                GUILayout.FlexibleSpace();
                PaperAction("Voltar", LeaveAccusation);
            }
            else DrawAccusationDraft();
            GUILayout.EndArea();
        }

        private void DrawAccusationPieces(Rect bounds)
        {
            GUILayout.BeginArea(bounds);
            DrawHeading("O que me fez pensar isso?");
            notebookScroll = GUILayout.BeginScrollView(notebookScroll);
            for (int i = notebook.Count - 1; i >= 0; i--)
            {
                NotebookEntry entry = notebook[i];
                bool chosen = accusationPieces.Contains(entry.Id);
                DrawRecord(entry, () => ChooseAccusationPiece(entry), chosen, framed: true, open: true);
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawAccusationDraft()
        {
            bool ready = accusationPieces.Count == Accusations.Pieces;
            GUILayout.BeginHorizontal();
            DrawPortrait(GUILayoutUtility.GetRect(72f, 80f, GUILayout.ExpandWidth(false)), accused);
            GUILayout.Space(14f);
            GUILayout.BeginVertical();
            GUILayout.Label(accused, paperHeading);
            GUILayout.Label(ready ? "Duas peças escolhidas." : accusationPieces.Count == 0 ? "Escolha duas peças: uma coisa que você achou e uma fala." : "Falta uma peça.", paperMeta);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.Space(8f);
            detailScroll = GUILayout.BeginScrollView(detailScroll);
            foreach (string id in accusationPieces)
                if (FindEntry(id) is { } entry) DrawRecord(entry, null, framed: true);
            GUILayout.EndScrollView();
            // Sempre a primeira opção da página, para o foco cair nela.
            if (ready) PaperAction("Escrever acusação", FinishAccusation);
            PaperAction("Trocar de rosto", ChooseAnotherFace);
        }

        /// <summary>A acusação de hoje e, riscadas ou não, as anteriores.</summary>
        private void DrawAccusations()
        {
            for (int i = accusations.All.Count - 1; i >= 0; i--)
            {
                Accusations.Accusation one = accusations.All[i];
                GUILayout.Label("Dia " + one.Day + (one.Fallen ? " · o lagarto fugiu" : string.Empty), paperMeta);
                var text = new GUIContent(Accusations.Statement(one, DescribePiece));
                Rect area = GUILayoutUtility.GetRect(RecordWidth, recordTitle.CalcHeight(text, RecordWidth), GUILayout.ExpandWidth(false));
                GUI.Label(area, text, recordTitle);
                if (one.Fallen)
                    for (float y = area.y + recordTitle.lineHeight * .55f; y < area.yMax; y += recordTitle.lineHeight)
                        Fill(new Rect(area.x, y, area.width, 1.5f), BlueInk);
                if (!one.Fallen && one.Day == StoryDay && StoryDay <= Campaign.LastDay && !Cured(StoryDay))
                {
                    CompanionHints.Line said = Accusations.Comment(FlawOf(one.Resident, new[] { one.First, one.Second }));
                    GUILayout.Label($"{said.Speaker}: “{said.Text}”", paperBody);
                }
                GUILayout.Space(10f);
            }
        }

        /// <summary>O defeito que Lara ou Breno acham nas peças apontadas contra a pessoa.</summary>
        internal Accusations.Flaw FlawOf(string resident, IEnumerable<string> ids)
        {
            var pieces = new List<Accusations.Piece>();
            foreach (string id in ids)
                if (FindEntry(id) is { } entry) pieces.Add(new Accusations.Piece(id, entry.Source, entry.Content, entry.Kind == EntryKind.Depoimento));
            return Accusations.Check(resident, pieces);
        }

        private (string Title, string Source, bool Spoken) DescribePiece(string id) =>
            FindEntry(id) is { } entry ? (entry.Title, entry.Source, entry.Kind == EntryKind.Depoimento) : (id, null, false);
    }
}
