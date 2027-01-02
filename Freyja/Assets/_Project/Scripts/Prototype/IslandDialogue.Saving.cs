using System.Collections.Generic;

namespace Freyja.Prototype
{
    // Caderno, perguntas, lacunas, rostos e mapa na partida guardada (spec 245).
    public sealed partial class IslandDialogue
    {
        /// <summary>Muda sempre que Nilo anota, pergunta, conhece alguém ou chega a um lugar.</summary>
        internal int SaveMark
        {
            get
            {
                int steps = 0;
                // O próximo passo muda com quase tudo o que uma missão guarda.
                foreach (var (scene, text) in leads) steps = (steps, scene, text).GetHashCode();
                int words = 0;
                foreach (var pair in filled) words = (words, pair.Key, string.Join("|", pair.Value)).GetHashCode();
                return (notebook.Count, askedTopics.Count, faces.All.Count, steps, visitedPlaces.Count, words, accusations.Mark, drawingDay,
                    FirstMissionStarted, compared.Count).GetHashCode();
            }
        }

        /// <summary>
        /// Um nome para cada assunto do morador. A mesma pergunta pode ter duas respostas, conforme o possuído ou a missão:
        /// a ordem em que aparecem separa uma da outra.
        /// </summary>
        internal static string[] KeysOf(string resident, IReadOnlyList<string> questions)
        {
            var times = new Dictionary<string, int>();
            var keys = new string[questions.Count];
            for (int i = 0; i < keys.Length; i++)
            {
                times.TryGetValue(questions[i], out int before);
                times[questions[i]] = before + 1;
                keys[i] = resident + "|" + questions[i] + "|" + before;
            }
            return keys;
        }

        private static string[] KeysOf(Resident resident) =>
            KeysOf(resident.Name, System.Array.ConvertAll(resident.Topics, topic => topic.Question));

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
            {
                string[] keys = KeysOf(resident);
                for (int i = 0; i < keys.Length; i++)
                    if (askedTopics.Contains(resident.Topics[i])) game.Asked.Add(keys[i]);
            }
            Memory.Capture(game);
            CaptureManners(game);
            game.Wondered.AddRange(wondered);
            foreach (var (name, reply) in unfinished)
                if (reply.Day == StoryDay) game.Unfinished.Add(new SavedGame.Said { Who = name, Text = reply.Text });
            game.NamedPlaces.AddRange(namedPlaces);
            game.VisitedPlaces.AddRange(visitedPlaces);
            game.Hypothesis = hypothesis;
            foreach (var (part, given) in filled) game.Answers.Add(new SavedGame.Said { Who = part, Text = string.Join("|", given) });
            accusations.Capture(game);
            game.Compared.AddRange(compared);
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
            {
                string[] keys = KeysOf(resident);
                for (int i = 0; i < keys.Length; i++)
                    if (asked.Contains(keys[i])) askedTopics.Add(resident.Topics[i]);
            }
            Memory.Restore(game);
            RestoreManners(game);
            wondered.Clear();
            wondered.AddRange(game.Wondered);
            unfinished.Clear();
            foreach (SavedGame.Said reply in game.Unfinished) RememberReply(reply.Who, reply.Text);
            namedPlaces.UnionWith(game.NamedPlaces);
            visitedPlaces.UnionWith(game.VisitedPlaces);
            hypothesis = game.Hypothesis ?? string.Empty;
            filled.Clear();
            // Partida antiga não tem lacunas.
            if (game.Answers != null)
                foreach (SavedGame.Said answer in game.Answers) filled[answer.Who] = answer.Text.Split('|');
            accusations.Restore(game);
            compared.Clear();
            // Partida antiga não tem comparações.
            if (game.Compared != null) compared.UnionWith(game.Compared);
            pinnedEntry = notebook.Find(entry => entry.Id == game.Pinned);
            drawingDay = game.DrawingDay;
            FirstMissionStarted = game.MissionStarted;
            pendingNotebookNotice = false;
        }
    }
}
