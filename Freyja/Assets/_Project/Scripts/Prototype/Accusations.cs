using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Freyja.Prototype
{
    /// <summary>
    /// De quem Nilo desconfiou em cada dia e as duas peças que apontou (spec 254). Guarda só a escolha do jogador:
    /// nada aqui sabe quem está possuído.
    /// </summary>
    internal sealed class Accusations
    {
        internal const int Pieces = 2;

        internal sealed class Accusation
        {
            public int Day;
            public string Resident, First, Second;
            /// <summary>O lagarto fugiu da mão dessa pessoa: a acusação caiu e fica riscada.</summary>
            public bool Fallen;
        }

        /// <summary>O que os amigos veem de errado nas peças. Nunca olha quem está possuído.</summary>
        internal enum Flaw { None, TooFew, SameMouth, OwnWords, OffTopic, OnlyTalk, OnlyThings }

        internal readonly struct Piece
        {
            public readonly string Id, Source, Content;
            public readonly bool Spoken;

            public Piece(string id, string source, string content, bool spoken)
            {
                Id = id;
                Source = source;
                Content = content;
                Spoken = spoken;
            }
        }

        /// <summary>Confere só autoria, assunto e origem. Basta um par sem defeito; sem nenhum, vale o defeito do primeiro.</summary>
        internal static Flaw Check(string resident, IReadOnlyList<Piece> pieces)
        {
            if (pieces == null || pieces.Count < Pieces) return Flaw.TooFew;
            Flaw first = Flaw.None;
            for (int i = 0; i < pieces.Count; i++)
                for (int j = i + 1; j < pieces.Count; j++)
                {
                    Flaw flaw = Check(resident, pieces[i], pieces[j]);
                    if (flaw == Flaw.None) return Flaw.None;
                    if (first == Flaw.None) first = flaw;
                }
            return first;
        }

        private static Flaw Check(string resident, Piece a, Piece b)
        {
            string from = Campaign.OriginOf(a.Id, a.Source), other = Campaign.OriginOf(b.Id, b.Source);
            if (a.Spoken && from == resident || b.Spoken && other == resident) return Flaw.OwnWords;
            if (!Concerns(resident, a) || !Concerns(resident, b)) return Flaw.OffTopic;
            if (from == other) return Flaw.SameMouth;
            // Uma coisa e uma fala (spec 256).
            bool told = a.Spoken || Campaign.IsVoice(a.Id);
            return told != (b.Spoken || Campaign.IsVoice(b.Id)) ? Flaw.None : told ? Flaw.OnlyTalk : Flaw.OnlyThings;
        }

        private static bool Concerns(string resident, Piece piece) => Campaign.Signals(piece.Id, resident) ||
            !piece.Spoken && piece.Source == resident ||
            Names(resident, piece.Content);

        /// <summary>
        /// O registro fala desta pessoa, para a página dela. Os sinais só valem nos suspeitos do primeiro dia, que têm
        /// todos os seus: nos outros dias, listar um sinal que nem cita o nome apontaria o possuído.
        /// </summary>
        internal static bool About(string resident, string id, string source, string content, bool spoken)
        {
            if (spoken && source == resident) return false;
            return Array.IndexOf(Campaign.Suspects, resident) >= 0 && Campaign.Signals(id, resident) ||
                !spoken && source != null && source.Contains(resident) || Names(resident, content);
        }

        private static bool Names(string resident, string content) =>
            content != null && Regex.IsMatch(content, @"\b" + Regex.Escape(FirstName(resident)) + @"\b");

        internal static CompanionHints.Line Comment(Flaw flaw) => flaw switch
        {
            Flaw.SameMouth => CompanionHints.Says(CompanionHints.Lara, "É a mesma boca duas vezes, gênio. Isso é um eco, não são duas pistas."),
            Flaw.OwnWords => CompanionHints.Says(CompanionHints.Lara, "Essa quem contou foi a própria pessoa. Ninguém se entrega assim de graça."),
            Flaw.OffTopic => CompanionHints.Says(CompanionHints.Breno, "Essa aí não fala da pessoa, Nilão. Eu li duas vezes. Com fome, mas li."),
            Flaw.OnlyTalk => CompanionHints.Says(CompanionHints.Lara, "Conversa com conversa, gênio. Falta uma coisa que dê pra pegar na mão."),
            Flaw.OnlyThings => CompanionHints.Says(CompanionHints.Breno, "Duas coisas, Nilão, e nenhuma fala. Alguém aí tem boca pra contar."),
            _ => CompanionHints.Says(CompanionHints.Lara, "Dá pra defender. Não quer dizer que é verdade, gênio. Quer dizer que dá.")
        };

        /// <summary>Na tela de entrega, quando as peças não passam pelos amigos.</summary>
        internal const string Doubt = "Lara: “Vão perguntar como você sabia, gênio. Tem resposta?”";

        private readonly List<Accusation> all = new();

        internal IReadOnlyList<Accusation> All => all;

        /// <summary>Muda a cada acusação feita, trocada ou derrubada; a gravação automática acompanha.</summary>
        internal int Mark
        {
            get
            {
                int mark = 0;
                foreach (Accusation one in all) mark = (mark, one.Day, one.Resident, one.First, one.Second, one.Fallen).GetHashCode();
                return mark;
            }
        }

        /// <summary>A acusação que vale no dia, ou nulo. Cada amanhecer começa sem nenhuma.</summary>
        internal Accusation Current(int day) => all.Find(one => one.Day == day && !one.Fallen);

        /// <summary>Escreve a acusação do dia. Se já havia uma de pé, ela é trocada.</summary>
        internal bool Accuse(int day, string resident, string first, string second)
        {
            if (!CanBeAccused(resident) || string.IsNullOrEmpty(first) || string.IsNullOrEmpty(second) || first == second) return false;
            Accusation current = Current(day);
            if (current == null) all.Add(current = new Accusation { Day = day });
            current.Resident = resident;
            current.First = first;
            current.Second = second;
            return true;
        }

        /// <summary>A entrega errada derruba só a acusação contra quem recebeu o lagarto.</summary>
        internal void Fall(int day, string resident)
        {
            Accusation current = Current(day);
            if (current != null && current.Resident == resident) current.Fallen = true;
        }

        /// <summary>Moradores, nunca os dois amigos de Nilo.</summary>
        internal static bool CanBeAccused(string name) => name != null && name != CompanionHints.Lara && name != CompanionHints.Breno &&
            KnownFaces.Notes.ContainsKey(name);

        /// <summary>
        /// Acrescenta ou tira uma peça da escolha. Com as duas já escolhidas, a nova entra no lugar da mais antiga.
        /// </summary>
        internal static void Toggle(List<string> chosen, string piece)
        {
            if (chosen.Remove(piece)) return;
            if (chosen.Count == Pieces) chosen.RemoveAt(0);
            chosen.Add(piece);
        }

        /// <summary>“Desconfio de Rosa. Dalva contou. Caio também.”</summary>
        /// <param name="find">Título, origem e se é depoimento, pelo id do registro.</param>
        internal static string Statement(Accusation one, Func<string, (string Title, string Source, bool Spoken)> find)
        {
            var first = find(one.First);
            var second = find(one.Second);
            string text = "Desconfio de " + FirstName(one.Resident) + ". ";
            if (!Told(first) || !Told(second)) return text + Alone(first) + " " + Alone(second);
            return text + Alone(first) + " " + (first.Source == second.Source ? "E contou mais." : FirstName(second.Source) + " também.");
        }

        private static string Alone((string Title, string Source, bool Spoken) piece) =>
            Told(piece) ? FirstName(piece.Source) + " contou." : "Anotei “" + piece.Title + "”.";

        // A voz ouvida pela janela é depoimento, mas de ninguém.
        private static bool Told((string Title, string Source, bool Spoken) piece) =>
            piece.Spoken && piece.Source != null && KnownFaces.Notes.ContainsKey(piece.Source);

        private static string FirstName(string name) => name.Split(' ')[0];

        internal void Capture(SavedGame game)
        {
            foreach (Accusation one in all)
                game.Accusations.Add(new SavedGame.Accusation
                {
                    Day = one.Day, Resident = one.Resident, First = one.First, Second = one.Second, Fallen = one.Fallen
                });
        }

        internal void Restore(SavedGame game)
        {
            all.Clear();
            // Partida antiga não tem acusações.
            if (game.Accusations == null) return;
            foreach (SavedGame.Accusation one in game.Accusations)
                all.Add(new Accusation { Day = one.Day, Resident = one.Resident, First = one.First, Second = one.Second, Fallen = one.Fallen });
        }
    }
}
