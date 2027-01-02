using System.Collections.Generic;
using Freyja.Prototype.Missions;
using UnityEngine;

namespace Freyja.Prototype
{
    // Anotar o jeito de falar de alguém (spec 259). O botão existe para qualquer morador: oferecê-lo só ao possuído o entregaria.
    public sealed partial class IslandDialogue
    {
        internal const string NoteManner = "Anotar o jeito de falar";

        // O que cada morador disse hoje, na ordem, e se a fala saiu fora do jeito dele.
        private readonly Dictionary<string, (int Day, List<(string Text, bool Changed)> Lines)> said = new();

        /// <summary>Quem não está em si hoje. Artur já chega contando no primeiro dia: nele, a conta é a mudança.</summary>
        private bool Altered(string name) => name == Campaign.Possessed(StoryDay) && !Cured(StoryDay);

        private void Hear(string name, string text, bool changed)
        {
            if (string.IsNullOrEmpty(text) || !Accusations.CanBeAccused(name)) return;
            if (!said.TryGetValue(name, out var today) || today.Day != StoryDay) said[name] = today = (StoryDay, new List<(string, bool)>());
            today.Lines.RemoveAll(line => line.Text == text);
            today.Lines.Add((text, changed));
        }

        /// <summary>A fala que Nilo anotaria agora: a que soou estranha ou, sem ela, a última; nulo, nenhuma nova.</summary>
        private (string Text, bool Changed)? MannerToNote
        {
            get
            {
                if (speaker == null || StoryDay > Campaign.LastDay || Cured(StoryDay) ||
                    !said.TryGetValue(speaker.Name, out var today) || today.Day != StoryDay) return null;
                (string Text, bool Changed)? last = null;
                for (int i = today.Lines.Count - 1; i >= 0; i--)
                {
                    var line = today.Lines[i];
                    string written = Manners.Written(line.Text);
                    if (notebook.Exists(entry => Manners.Is(entry.Id) && entry.Content == written)) continue;
                    if (line.Changed) return line;
                    last ??= line;
                }
                return last;
            }
        }

        private void WriteManner()
        {
            if (MannerToNote is not { } line) return;
            string name = speaker.Name;
            int nth = notebook.FindAll(entry => Manners.Is(entry.Id) && Manners.Resident(entry.Id) == name).Count + 1;
            bool registered = RegisterEntry(Manners.Id(StoryDay, name, nth, line.Changed), EntryKind.Observação, name, TalkPlace, Manners.Written(line.Text));
            BeginExchange();
            AddLine(LineKind.Observation, Manners.Written(line.Text), registered);
            FocusNextTopic();
        }

        /// <summary>Nilo já sabe do prazo e do lagarto: por Dalva ou pelo que os amigos ouviram na fonte.</summary>
        internal bool RulesKnown => Knows(EntryId.VillageBelief) || HasEntry(FirstRules.Record);

        private void CaptureManners(SavedGame game)
        {
            foreach (var (name, today) in said)
                if (today.Day == StoryDay)
                    foreach (var (text, changed) in today.Lines)
                        game.Manners.Add(new SavedGame.Said { Who = name, Text = (changed ? "!" : ".") + text });
        }

        private void RestoreManners(SavedGame game)
        {
            said.Clear();
            // Partida antiga não guarda as falas do dia.
            if (game.Manners == null) return;
            foreach (SavedGame.Said line in game.Manners)
            {
                if (!said.TryGetValue(line.Who, out var today)) said[line.Who] = today = (game.Day, new List<(string, bool)>());
                today.Lines.Add((line.Text.Substring(1), line.Text[0] == '!'));
            }
        }
    }
}
