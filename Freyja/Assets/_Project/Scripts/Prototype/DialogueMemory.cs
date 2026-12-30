using System;
using System.Collections.Generic;
using Line = Freyja.Prototype.Cinematics.CinematicScript.Line;

namespace Freyja.Prototype
{
    // Uma partida. Rostos e o caderno podem incluir depoimentos de cenas puladas.
    internal sealed class DialogueMemory
    {
        private readonly HashSet<string> known = new() { "Lara", "Breno" };
        private readonly HashSet<(string Person, string Text)> heard = new();

        internal void Capture(SavedGame game)
        {
            game.Known.AddRange(known);
            foreach (var (person, text) in heard) game.Heard.Add(new SavedGame.Said { Who = person, Text = text });
        }

        internal void Restore(SavedGame game)
        {
            known.UnionWith(game.Known);
            foreach (SavedGame.Said said in game.Heard) heard.Add((said.Who, said.Text));
        }

        internal bool Known(string name) => known.Contains(name);
        internal bool Introduce(string name) => known.Add(name);

        // Sem novidade, sobra o gesto de quem espera a pergunta (ResidentGestures).
        internal string Once(string name, string text) =>
            !string.IsNullOrEmpty(text) && heard.Add((name, text)) ? text : null;

        /// <summary>O texto, se esta pessoa ainda não o disse. Não o dá por dito.</summary>
        internal string Unheard(string name, string text) => text == null || heard.Contains((name, text)) ? null : text;

        internal void Witness(Line line, float elapsed)
        {
            float age = elapsed - line.Start;
            if (line.Introduces != null && age >= .35f && age < line.Seconds)
                Introduce(line.Introduces);
        }

        // Só as falas dirigidas a Nilo apresentam. Uma conversa ouvida de passagem
        // (por exemplo, Caio chamando Artur de pai) não muda a forma de conhecê-los.
        internal Line[] ForScene(string id, Line[] original)
        {
            Line[] lines = original;
            void Add(string name, string who, string text, float at, float seconds)
            {
                if (Known(name) || !Array.Exists(original, l => l.Speaker == who)) return;
                Array.Resize(ref lines, lines.Length + 1);
                lines[^1] = new Line { Speaker = who, Text = text, Start = at, Seconds = seconds, Introduces = name };
            }

            switch (id)
            {
                case "M01_DiscussaoNoCais":
                    // O último plano mostra os dois. Artur entrega o assunto a Nuno.
                    if (!Known("Nuno Pires") && Array.Exists(original, l => l.Speaker == "Nuno"))
                    {
                        lines = (Line[])original.Clone();
                        ref Line last = ref lines[^1];
                        last.Text = "Isso foi antes dos trinta e três.";
                        last.Seconds = 1.95f;
                        Add("Nuno Pires", "Artur", "Esse é o Nuno. Barco é com ele.", 7.65f, 2.3f);
                    }
                    break;
                case "M01_RedeDeCelina":
                    Add("Rosa Marçal", "Rosa", "Rosa. Segura essa ponta, criatura.", 2.55f, 2.7f);
                    break;
                case "M02_LagartoRosa":
                    Add("Caio Marçal", "Caio", "Caio. Deixa ele vir até você, cara.", 2.8f, 2.75f);
                    break;
                case "M04_Joaquim":
                    Add("Joaquim Neves", "Joaquim", "Joaquim. Chega na luz, doutor. Eu não mordo.", 3.55f, 2.9f);
                    break;
                case "M08_Segredo":
                    // Pode ser a primeira vez que o jogador escuta Joaquim se pulou a chegada à ilhota.
                    if (!Known("Joaquim Neves") && original.Length > 0)
                    {
                        lines = (Line[])original.Clone();
                        lines[0].Introduces = "Joaquim Neves";
                        lines[0].Text = "Joaquim. Trinta é conta de lista, não de gente.";
                    }
                    break;
                case "M05_TrintaEUm":
                    if (!Known("Bento Nogueira"))
                    {
                        lines = (Line[])original.Clone();
                        int i = Array.FindIndex(lines, l => l.Speaker == "Bento");
                        if (i >= 0)
                        {
                            lines[i].Introduces = "Bento Nogueira";
                            lines[i].Text = "Bento, da venda. Dormir em terra tem preço, freguês.";
                        }
                    }
                    break;
            }
            return lines;
        }
    }
}
