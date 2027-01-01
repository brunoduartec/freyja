using System;
using System.Collections.Generic;

namespace Freyja.Prototype
{
    // A ponte entre os dois arcos (spec 258): quem foi possuído guarda uma lembrança que não é sua, e a vila erra o culpado na manhã seguinte.
    public sealed partial class IslandDialogue
    {
        /// <summary>Nilo viu quem foi, ou leu na faca de que cozinha ela saiu.</summary>
        internal bool KnowsKiller(int day) => cinematics != null && cinematics.HasPlayed("sabe_" + day) || HasEntry("faca_" + day);

        // A manhã depois de um dia sem cura.
        private bool MorningAfterKilling => StoryDay is 2 or 3 && !Cured(StoryDay - 1) && LostYesterday != null;

        private Resident WithMemories(Resident person)
        {
            string name = person.Name;
            var topics = new List<Topic>();
            for (int day = 1; day <= Campaign.LastDay; day++)
            {
                int then = day;
                if (!MemoryVoices.Whole.TryGetValue((day, name), out string whole)) continue;
                bool Keeps() => Campaign.Possessed(then) == name && !MemoryVoices.FreshGrief(name, LostYesterday);
                topics.Add(new Topic(MemoryVoices.AskWhole, whole,
                    when: () => Keeps() && MemoryVoices.Told(then, StoryDay, Cured(then), KnowsKiller(then)) == MemoryVoices.Telling.Whole)
                    { Record = MemoryVoices.Record(day, true) });
                topics.Add(new Topic(MemoryVoices.AskBroken, MemoryVoices.Broken[(day, name)],
                    when: () => Keeps() && MemoryVoices.Told(then, StoryDay, Cured(then), KnowsKiller(then)) == MemoryVoices.Telling.Broken)
                    { Record = MemoryVoices.Record(day, false) });
            }
            // A pergunta só existe para quem Nilo já sabe que foi: oferecê-la antes entregaria o nome.
            if (MemoryVoices.Blank.TryGetValue(name, out string blank))
            {
                bool Asked() => MorningAfterKilling && Campaign.Possessed(StoryDay - 1) == name && KnowsKiller(StoryDay - 1);
                string kin = MemoryVoices.BlankInMourning.TryGetValue(name, out string mourning) ? mourning : null;
                topics.Add(new Topic(MemoryVoices.AskWhere, blank, when: () => Asked() && (kin == null || Mourning(name) == null)));
                if (kin != null) topics.Add(new Topic(MemoryVoices.AskWhere, kin, when: () => Asked() && Mourning(name) != null));
            }
            if (name == "Vítor Gomes")
                foreach (var rumor in MemoryVoices.Rumor)
                    topics.Add(new Topic(MemoryVoices.AskRumor, rumor.Value,
                        when: () => MorningAfterKilling && MemoryVoices.Scapegoat(Campaign.Possessed(StoryDay - 1), LostYesterday) == rumor.Key));
            if (name == "Cecília Moura")
                topics.Add(new Topic(MemoryVoices.TellCecilia, MemoryVoices.Disbelief, when: () => MorningAfterKilling && KnowsKiller(StoryDay - 1)));
            if (topics.Count == 0) return person;
            // Antes dos assuntos de sempre, para não ficar no fim da lista.
            topics.AddRange(person.Topics);
            return new Resident(person.Anchor, name, person.Portrait, person.Greeting, topics.ToArray()) { Mood = person.Mood };
        }
    }

    /// <summary>As lembranças de Maura e o que se diz depois da primeira morte. Ninguém cita o nome dela nem explica de onde veio a lembrança.</summary>
    internal static class MemoryVoices
    {
        internal enum Telling { None, Broken, Whole }

        internal const string AskWhole = "Ficou alguma lembrança daquele dia?", AskBroken = "Você dormiu bem?",
            AskWhere = "Onde você estava quando gritaram?", AskRumor = "O que você acha do grito de ontem?", TellCecilia = "Eu sei quem foi.";

        /// <summary>Curado, conta inteiro. Sem cura, só do dia seguinte em diante e só se Nilo sabe a quem perguntar.</summary>
        internal static Telling Told(int day, int today, bool cured, bool known) =>
            cured ? Telling.Whole : today > day && known ? Telling.Broken : Telling.None;

        internal static string Record(int day, bool whole) => (whole ? "lembranca_" : "pesadelo_") + day;

        /// <summary>Perdeu alguém de casa ontem: nesse dia ninguém pergunta de sonho.</summary>
        internal static bool FreshGrief(string name, string lostYesterday) =>
            lostYesterday != null && name.Split(' ')[1] == lostYesterday.Split(' ')[1];

        /// <summary>Quem Vítor culpa sem certeza. Nunca quem matou e, se der, nem quem acabou de perder alguém.</summary>
        internal static string Scapegoat(string killer, string victim)
        {
            const string nuno = "Nuno Pires", artur = "Artur Marçal";
            // No segundo dia, quem sabe das coisas antes dos outros.
            if (Array.IndexOf(Campaign.Suspects, killer) < 0) return "Dalva Seixas";
            if (killer == nuno) return artur;
            if (killer == artur) return nuno;
            return FreshGrief(nuno, victim) ? artur : nuno;
        }

        internal static readonly IReadOnlyDictionary<(int Day, string Name), string> Whole = new Dictionary<(int, string), string>
        {
            [(1, "Artur Marçal")] = "Uma que não é minha. Uma mulher desembarca sozinha, com um bicho rosa no ombro. Que ano? Não tinha número. Ela deu bom-dia pra nove pessoas no cais. Sabe quantas responderam, visitante? Eu contei. Nenhuma.",
            [(1, "Rosa Marçal")] = "Come primeiro. … Eu descia de um barco, criatura, com um bicho rosa no ombro, e achava a ilha bonita. Só queria sossego. Aí duas famílias brigaram pra eu não morar perto de nenhuma. Não era eu. Mas a vergonha ficou comigo.",
            [(1, "Nuno Pires")] = "Tecnicamente, não é minha. Uma mulher chega de barco. Bagagem: uma mala e um lagarto rosa. Motivo: descansar. De gente que corria atrás dela, seu Nilo. E o cais inteiro cochichou. Eu conheço cochicho. Aquele era dos ruins.",
            [(1, "Rita Nogueira")] = "Anotei antes que sumisse. Uma mulher de fora, uma mala, um lagarto rosa no ombro. Bateu em onze portas pra se apresentar. Abriram duas. Numa, pediram remédio e fecharam. O nome eu não ouvi, zero compras. Isso me irrita.",
            [(2, "Luana Batista")] = "Ficou, e não é minha. De noite. Levaram uma vasilha da casa da água. A mulher que morava lá perguntou: “Quem mandou?” Ninguém respondeu. “Com que palavras?” Nada. Ela conhecia todos eles, você entende? Todos.",
            [(3, "Ivo Batista")] = "Sabe qual é a mesa mais comprida que tem, menino? A que ninguém senta. … Essa não tem graça. Uma mulher pôs a mesa pra vila inteira. Cada casa mandou dizer que só ia se a outra não fosse. A sopa esfriou. Ela ficou de pé, olhando os lugares."
        };

        internal static readonly IReadOnlyDictionary<(int Day, string Name), string> Broken = new Dictionary<(int, string), string>
        {
            [(1, "Artur Marçal")] = "E quem dormiu? Um barco encostou. Que horas? Não tinha hora. Tinha uma mala. Eu dei bom-dia e… Nada. Chega. Quem te mandou perguntar, visitante?",
            [(1, "Rosa Marçal")] = "Dormi nada. Sonhei com um bicho no ombro. Quente. E todo mundo olhando… Acordei com vergonha, criatura. De quê? Eu nem conheço aquela gente. Segura essa ponta.",
            [(1, "Nuno Pires")] = "Pouco, seu Nilo. Sonhei com uma mala fora da lista. Procurei a coluna e… cochicho. Muito cochicho. Não sei que cais era aquele. Tecnicamente, era o nosso.",
            [(1, "Rita Nogueira")] = "Três horas. Anotado. Sonhei que batia numa porta. Depois em outra. Eu ia dizer o meu nome e… não era o meu. Risquei a página, zero compras.",
            [(2, "Luana Batista")] = "Quem disse que eu dormi? Tinha passo na casa da água. E um lugar vazio na prateleira. Vazio de quê? Eu gritava “devolve”. Devolve o quê, você sabe? Porque eu não sei.",
            [(3, "Ivo Batista")] = "Sonhei com prato, menino. Muito prato. Eu ia contar uma piada e não tinha… Não tinha pra quem. Olha ali, uma pedra torta."
        };

        /// <summary>Quem matou não lembra de nada, e estranha o buraco.</summary>
        internal static readonly IReadOnlyDictionary<string, string> Blank = new Dictionary<string, string>
        {
            ["Artur Marçal"] = "No cais, contando. … Não. O caderno tá em branco das cinco em diante. Eu não deixo hora em branco, visitante. Quem mexeu no meu caderno?",
            ["Rosa Marçal"] = "Em casa, criatura. Acho. Quando dei por mim, era noite e a janta tava por fazer. Eu nunca deixei janta por fazer.",
            ["Nuno Pires"] = "Em casa, seu Nilo. Está anotado? Não está. Curioso. Eu anoto até quando espirro.",
            ["Rita Nogueira"] = "No balcão. … O caderno diz que não. Parou às cinco, no meio de uma conta. O caderno não erra. Quer levar alguma coisa ou não, zero compras?",
            ["Luana Batista"] = "Na escola, arrumando as cadeiras. … Não, isso foi antes. Depois eu tava em casa, com o sapato cheio de terra. Não completa a frase por mim. Eu também não sei o resto."
        };

        internal static readonly IReadOnlyDictionary<string, string> BlankInMourning = new Dictionary<string, string>
        {
            ["Artur Marçal"] = "No cais. Era pra eu estar no cais. … A vila inteira ouviu o grito. Eu não lembro de grito nenhum. Meu irmão tava lá, e eu não lembro.",
            ["Rosa Marçal"] = "Não sei, criatura. Lembro da panela no fogo. Depois lembro da Nina na minha porta. No meio não tem nada.",
            ["Nuno Pires"] = "Em casa, com a Lídia. … Não. Ela saiu, e eu não lembro de ter ficado. Procurei a linha, seu Nilo. Não tem linha."
        };

        internal static readonly IReadOnlyDictionary<string, string> Rumor = new Dictionary<string, string>
        {
            ["Nuno Pires"] = "Não vi nada. Mas o Nuno chama gente por número de casa. Gente não é número. … Hm. Pode ser só o Nuno, marinheiro.",
            ["Artur Marçal"] = "Não vi nada. Mas o Artur risca nome de gente viva. Não gosto. … Hm. Pode ser só mau humor, marinheiro.",
            ["Dalva Seixas"] = "Não vi nada. Mas a Dalva sabe de tudo antes de todo mundo. Como é que sabe? … Hm. Pode ser só a Dalva, marinheiro."
        };

        internal const string Disbelief = "O visitante chegou ontem e já sabe. Há gente aqui há quarenta anos que não aponta ninguém sem prova. Não entra na ata. Próximo ponto.";
    }
}
