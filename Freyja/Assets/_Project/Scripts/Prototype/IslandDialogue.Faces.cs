using System.Collections.Generic;
using UnityEngine;

namespace Freyja.Prototype
{
    // Aba “Pessoas”: retrato, uma anotação do Nilo, onde achar, o que se diz da pessoa e o que ela disse.
    public sealed partial class IslandDialogue
    {
        private const int FaceColumns = 4;
        private const float FaceGap = 7f, FaceNameHeight = 23f;
        private static readonly Vector2 FaceSize = new(73f, 80f), LargeFaceSize = new(108f, 120f);

        private readonly KnownFaces faces = new();
        private KnownFaces.Face selectedFace;
        private GUIStyle faceName, faceNameSelected;

        /// <summary>Lugar da conversa, como o caderno escreve nos depoimentos.</summary>
        private string TalkPlace => pierConversation != null ? "Galpão do cais" : FindNearestLandmark(speaker.Anchor.position).Name;

        /// <summary>De quem ou de onde vem o que Nilo guarda agora.</summary>
        private string ItemOrigin
        {
            get
            {
                if (speaker != null) return speaker.Name + " · " + TalkPlace;
                BuildingReveal building = session.CameraRig != null ? session.CameraRig.OccupiedBuilding : null;
                return building != null ? building.DisplayName : FindNearestLandmark(player.position).Name;
            }
        }

        /// <summary>Anota o rosto de quem está falando. Verdadeiro na primeira conversa.</summary>
        private bool MeetSpeaker()
        {
            BuildingReveal building = pierConversation == null && session.CameraRig != null ? session.CameraRig.OccupiedBuilding : null;
            return MeetPerson(speaker.Name, building != null ? building.DisplayName : TalkPlace,
                FindNearestLandmark(speaker.Anchor.position).Name);
        }

        private bool MeetPerson(string name, string place, string landmark) =>
            faces.Meet(name, place, landmark, NotebookTime, out selectedFace);

        private Resident FindResident(string name) => System.Array.Find(residents, resident => resident.Name == name);

        private void DrawFaceList(Rect bounds)
        {
            GUILayout.BeginArea(bounds);
            DrawHeading("Pessoas");
            notebookScroll = GUILayout.BeginScrollView(notebookScroll);
            if (faces.All.Count == 0)
                GUILayout.Label("Nenhum rosto anotado. Quem conversar com Nilo aparece aqui.", paperBody);
            DrawFaceGrid(faces.All, selectedFace?.Name, SelectFace);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawFaceGrid(IReadOnlyList<KnownFaces.Face> shown, string selected, System.Action<KnownFaces.Face> choose)
        {
            faceName ??= new GUIStyle(paperSmall) { alignment = TextAnchor.MiddleCenter, wordWrap = false, padding = new RectOffset() };
            if (faceNameSelected == null)
            {
                faceNameSelected = new GUIStyle(faceName) { fontStyle = FontStyle.Bold };
                IslandUiArt.SetInk(faceNameSelected, PaperLight);
            }

            var cell = new Vector2(FaceSize.x, FaceSize.y + FaceNameHeight);
            int rows = (shown.Count + FaceColumns - 1) / FaceColumns;
            Rect grid = GUILayoutUtility.GetRect(FaceColumns * (cell.x + FaceGap) - FaceGap, rows * (cell.y + FaceGap), GUILayout.ExpandWidth(false));
            for (int i = 0; i < shown.Count; i++)
            {
                KnownFaces.Face face = shown[i];
                var area = new Rect(grid.x + i % FaceColumns * (cell.x + FaceGap), grid.y + i / FaceColumns * (cell.y + FaceGap), cell.x, cell.y);
                bool chosen = face.Name == selected, focused = screenFocus.Add(area, () => choose(face));
                if (chosen || focused) Fill(area, chosen ? BlueInk : FocusWash);
                DrawPortrait(new Rect(area.x + 3f, area.y + 3f, area.width - 6f, FaceSize.y - 3f), face.Name);
                GUI.Label(new Rect(area.x, area.yMax - FaceNameHeight, area.width, FaceNameHeight), face.FirstName, chosen ? faceNameSelected : faceName);
                if (focused) IslandUiArt.Frame(area, chosen ? IslandUiArt.Blue : BlueInk);
            }
        }

        private void DrawFaceDetail(Rect bounds)
        {
            KnownFaces.Face face = selectedFace;
            if (face == null) return;

            GUILayout.BeginArea(bounds);
            GUILayout.BeginHorizontal();
            DrawPortrait(GUILayoutUtility.GetRect(72f, 80f, GUILayout.ExpandWidth(false)), face.Name);
            GUILayout.Space(12f);
            GUILayout.BeginVertical();
            GUILayout.Label(face.Name, paperHeading);
            GUILayout.Label("Última conversa: " + face.Place, paperMeta);
            GUILayout.Label(face.Time, paperMeta);
            if (TrustIn(face.Name) is HouseTrust trust) GUILayout.Label($"{HouseAccess.HomeOf(face.Name)}: {HouseTrusts.Word(trust)}", paperMeta);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.Space(8f);

            detailScroll = GUILayout.BeginScrollView(detailScroll);
            if (KnownFaces.Notes.TryGetValue(face.Name, out string note)) GUILayout.Label(note, paperBody);
            bool about = DrawRecordsOf("O que se diz de " + face.FirstName, entry =>
                Accusations.About(face.Name, entry.Id, entry.Source, entry.Content, entry.Kind == EntryKind.Depoimento));
            bool said = DrawRecordsOf("O que " + face.FirstName + " disse", entry =>
                entry.Kind == EntryKind.Depoimento && entry.Source == face.Name);
            if (!about && !said) GUILayout.Label("Nada anotado sobre " + face.FirstName + " ainda.", paperMeta);
            GUILayout.EndScrollView();

            if (pinnedEntry != null) DrawPinned();
            else
            {
                GUILayout.Space(6f);
                Rect row = GUILayoutUtility.GetRect(RecordWidth, 34f, GUILayout.ExpandWidth(false));
                if (CanAccuse && AccusableFaces().Contains(face))
                    SmallButton(new Rect(row.x, row.y, 196f, 32f), "Desconfiar de " + face.FirstName, () => AccuseFace(face.Name));
                int landmark = System.Array.FindIndex(Landmarks, place => place.Name == face.Landmark);
                if (landmark >= 0) SmallButton(new Rect(row.xMax - 116f, row.y, 116f, 32f), "Ver no mapa", () => ShowOnMap(landmark));
            }
            GUILayout.EndArea();
        }

        private bool DrawRecordsOf(string heading, System.Predicate<NotebookEntry> wanted)
        {
            bool any = false;
            for (int i = notebook.Count - 1; i >= 0; i--)
            {
                if (!wanted(notebook[i])) continue;
                if (!any)
                {
                    GUILayout.Space(10f);
                    GUILayout.Label(heading, paperMeta);
                }
                any = true;
                DrawListed(notebook[i]);
            }
            return any;
        }

        private void SelectFace(KnownFaces.Face face)
        {
            selectedFace = face;
            SelectEntry(null);
        }

        private void ShowOnMap(int landmark)
        {
            NamePlace(Landmarks[landmark].Name);
            SelectNotebookView(NotebookView.Map);
            selectedLandmark = landmark;
            screenFocus.Focus(1 + NamedPlacesBefore(landmark));
        }

        private void DrawPortrait(Rect frame, string name)
        {
            Resident person = FindResident(name);
            DrawPortrait(frame, person != null ? PortraitOf(person) : null, Color.white);
        }

        private static void DrawPortrait(Rect frame, Texture2D face, Color tint)
        {
            DrawCard(frame, IslandUiArt.Ivory * tint);
            if (face != null)
                GUI.DrawTexture(new Rect(frame.x + 2.5f, frame.y + 2.5f, frame.width - 5f, frame.height - 5f), face, ScaleMode.ScaleAndCrop);
        }
    }
}
