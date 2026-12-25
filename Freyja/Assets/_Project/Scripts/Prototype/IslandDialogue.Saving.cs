using System.Collections.Generic;

namespace Freyja.Prototype
{
    // Caderno, perguntas, rostos e mapa na partida guardada (spec 245).
    public sealed partial class IslandDialogue
    {
        /// <summary>Muda sempre que Nilo anota, pergunta, conhece alguém ou chega a um lugar.</summary>
        internal int SaveMark => (notebook.Count, askedTopics.Count, faces.All.Count, leads.Count, visitedPlaces.Count,
            hypothesis, drawingDay, FirstMissionStarted).GetHashCode();

        // O texto da pergunta identifica o assunto; a origem separa duas iguais do mesmo morador.
        private static string KeyOf(Resident resident, Topic topic) =>
            string.Join("|", resident.Name, topic.Question, topic.Entry, topic.Scene, topic.Clue);

        internal void Capture(SavedGame game)
        {
            foreach (NotebookEntry entry in notebook)
                game.Notebook.Add(new SavedGame.Entry
                {
                    Id = entry.Id, Testimony = entry.Kind == EntryKind.Depoimento, Source = entry.Source,
                    Location = entry.Location, Content = entry.Content, Time = entry.Time
                });
            foreach (var (scene, text) in leads) game.Leads.Add(new SavedGame.Lead { Scene = scene, Text = text });
            foreach (KnownFaces.Face face in faces.All)
                game.Faces.Add(new SavedGame.Face { Name = face.Name, Place = face.Place, Landmark = face.Landmark, Time = face.Time });
            foreach (Resident resident in residents)
                foreach (Topic topic in resident.Topics)
                    if (askedTopics.Contains(topic)) game.Asked.Add(KeyOf(resident, topic));
            game.NamedPlaces.AddRange(namedPlaces);
            game.VisitedPlaces.AddRange(visitedPlaces);
            game.Hypothesis = hypothesis;
            game.Pinned = pinnedEntry != null ? pinnedEntry.Id : string.Empty;
            game.DrawingDay = drawingDay;
            game.MissionStarted = FirstMissionStarted;
        }

        internal void Restore(SavedGame game)
        {
            notebook.Clear();
            foreach (SavedGame.Entry entry in game.Notebook)
                notebook.Add(new NotebookEntry(entry.Id, entry.Testimony ? EntryKind.Depoimento : EntryKind.Observação,
                    entry.Source, entry.Location, entry.Content, entry.Time));
            NoticeRead = HasEntry("E01");
            leads.Clear();
            foreach (SavedGame.Lead lead in game.Leads) leads.Add((lead.Scene, lead.Text));
            // O JSON não guarda nulo: sem ponto no mapa volta como texto vazio.
            foreach (SavedGame.Face face in game.Faces)
                faces.Meet(face.Name, face.Place, string.IsNullOrEmpty(face.Landmark) ? null : face.Landmark, face.Time, out _);
            var asked = new HashSet<string>(game.Asked);
            askedTopics.Clear();
            foreach (Resident resident in residents)
                foreach (Topic topic in resident.Topics)
                    if (asked.Contains(KeyOf(resident, topic))) askedTopics.Add(topic);
            namedPlaces.UnionWith(game.NamedPlaces);
            visitedPlaces.UnionWith(game.VisitedPlaces);
            hypothesis = game.Hypothesis ?? string.Empty;
            pinnedEntry = notebook.Find(entry => entry.Id == game.Pinned);
            drawingDay = game.DrawingDay;
            FirstMissionStarted = game.MissionStarted;
            pendingNotebookNotice = false;
        }
    }
}
