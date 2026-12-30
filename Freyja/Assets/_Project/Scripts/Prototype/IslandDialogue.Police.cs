using System.Collections.Generic;
using Freyja.Prototype.Missions;

namespace Freyja.Prototype
{
    // O que a vila, Lara e Breno dizem da dupla do continente (spec 249). As falas ficam em PoliceVoices.
    public sealed partial class IslandDialogue
    {
        internal const string Shot = "TiroNoMotor", Search = "BuscaDaDupla";
        private const float WithinSight = 22f;

        private PoliceState Officers => cinematics != null && cinematics.Campaign != null ? cinematics.Campaign.Police : null;
        private bool OfficersHere => Officers != null && Officers.Present;
        private bool OfficersGone => Officers != null && Officers.Gone;

        private bool StillPossessed(string name) => name == Campaign.Possessed(StoryDay) && !Cured(StoryDay);

        // Quem está de luto não é chamado a falar da busca.
        private bool TalksOfOfficers(string name) => Mourning(name) == null && !StillPossessed(name);

        // Os assuntos da dupla entram depois dos de missão e dos de sempre.
        private Resident WithPolice(Resident person)
        {
            var topics = new List<Topic>(person.Topics);
            string name = person.Name;
            if (name == "Lara") topics.AddRange(LaraOnOfficers());
            else if (name == "Breno") topics.AddRange(BrenoOnOfficers());
            else if (PoliceVoices.ByName.TryGetValue(name, out PoliceVoices.Voice voice))
            {
                if (name is "Nuno Pires" or "Rita Nogueira") topics.Add(WhatTheyWant(name));
                topics.Add(new Topic(voice.AskSecond, voice.Second,
                    when: () => StoryDay == 2 && OfficersHere && TalksOfOfficers(name) && (voice.Helped == null || !WasHelped(name))));
                if (voice.Helped != null)
                    topics.Add(new Topic(voice.AskSecond, voice.Helped, when: () => StoryDay == 2 && OfficersHere && TalksOfOfficers(name) && WasHelped(name)));
                topics.Add(new Topic(voice.AskThird, voice.Third, when: () => StoryDay == 3 && OfficersHere && TalksOfOfficers(name)));
                topics.Add(new Topic(PoliceVoices.AskGone, voice.Gone, when: () => StoryDay > Campaign.LastDay && OfficersGone && Mourning(name) == null));
                if (PoliceVoices.Possessed.TryGetValue(name, out var lost))
                    topics.Add(new Topic(lost.Ask, lost.Answer, when: () => OfficersHere && StillPossessed(name)));
            }
            System.Func<string> before = person.Mood;
            return new Resident(person.Anchor, name, person.Portrait, person.Greeting, topics.ToArray())
            {
                Mood = () => Whisper(name) ?? before?.Invoke()
            };
        }

        // Com a dupla à vista, a saudação muda. Luto e possessão falam mais alto.
        private string Whisper(string name) => OfficersHere && player != null && TalksOfOfficers(name) &&
            PoliceVoices.ByName.TryGetValue(name, out PoliceVoices.Voice voice) && cinematics.PatrolWithin(player.position, WithinSight) ? voice.Near : null;

        /// <summary>A resposta do morador à dupla, para quem escuta de longe.</summary>
        internal string ReplyToPolice(string name)
        {
            string words = Mourning(name) != null ? PoliceVoices.GrievingReply
                : StillPossessed(name) && PoliceVoices.Possessed.TryGetValue(name, out var lost) ? lost.Reply
                : PoliceVoices.ByName.TryGetValue(name, out PoliceVoices.Voice voice) ? voice.Reply : null;
            return words == null ? null : $"{name.Split(' ')[0]}: “{words}”";
        }

        // Só conta a ajuda que a pessoa sabe que recebeu.
        private bool WasHelped(string name)
        {
            MissionBoard board = Missions;
            return name switch
            {
                "Artur Marçal" or "Rosa Marçal" or "Caio Marçal" => Freed("Artur Marçal") || Freed("Rosa Marçal"),
                "Ivo Batista" or "Helena Batista" => board != null && board.Get<StepMission>() is { Firm: true },
                "Mauro Neves" => HasEntry(LureMission.Shelter),
                "Joaquim Neves" => HasEntry("M04_Maura"),
                "Rita Nogueira" or "Joana Nogueira" => HasEntry(LureMission.Bill),
                "Amélia Faria" => HasEntry(PhotoMission.Record(0)) || HasEntry(PhotoMission.Record(1)) || HasEntry(PhotoMission.Record(2)),
                "Tomás Faria" => CrabStage == CrabChallenge.Stage.Done,
                "Nina Marçal" => board != null && board.Get<GutterMission>() is { WithNina: true },
                "Dalva Seixas" or "Osvaldo Seixas" => HasEntry("M06_Dalva"),
                _ => false
            };
        }

        // Relato do que a dupla pergunta. A dúvida de Nilo vai para as hipóteses, sem virar fato.
        private Topic WhatTheyWant(string name) => new Topic("O que esses dois querem com a gente?",
            name == "Nuno Pires"
                ? "Três jovens e um barco, seu Nilo. Depois baixam a voz e perguntam se uma mulher veio junto. O motivo não dizem. Perguntei duas vezes. Com licença, que eu anotei."
                : "Três jovens, um barco, zero compras. Aí chegam perto do balcão e perguntam se vinha uma mulher com vocês. Por quê, não disseram. Anotado. A pergunta, não a resposta.",
            when: () => OfficersHere && !StillPossessed(name) && !HasEntry(Search) && (name == "Nuno Pires" || Mourning(name) == null))
        {
            Record = Search,
            Then = () => Wonder("Os dois procuram a mulher que nos mostrou a saída do hotel?")
        };

        private IEnumerable<Topic> LaraOnOfficers()
        {
            yield return new Topic("São os mesmos do hotel?",
                "São. No hotel eu vi quando já tavam na porta. Hoje vi a lancha antes de encostar. Parabéns pra mim, gênio.", when: () => StoryDay is 2 or 3 && OfficersHere);
            yield return new Topic("Por que será que eles perguntam de uma mulher?",
                "Ela mostrou a saída e nem disse o nome. Se é dela que eles querem saber, empatou, gênio. A gente também não sabe.",
                when: () => HasEntry(Search) && StoryDay <= Campaign.LastDay && OfficersHere);
            yield return new Topic("Acha que eles voltam?",
                "Se voltarem, quero saber antes por que procuram a gente. Hoje pelo menos a gente escolhe pra onde rema. E fala alguma coisa, gênio. Tá quieto demais.", when: () => StoryDay > Campaign.LastDay && OfficersGone);
        }

        private IEnumerable<Topic> BrenoOnOfficers()
        {
            yield return new Topic("Aquele furo no motor foi o tiro?",
                "Foi, Nilão. Eu me abaixei, quer dizer, me joguei, e o motor engasgou do meu lado. Veio do píer do hotel. Vi os quepes. As caras, só aqui.",
                when: () => StoryDay is 2 or 3 && OfficersHere && !HasEntry(Shot))
            {
                Then = () => Note(Shot, false, "Motor do barco", "Cais",
                    "O tiro que ouvimos no píer do hotel furou o motor do barco. Breno estava ao lado. Ninguém explicou por que atiraram.")
            };
            yield return new Topic("Dá pra dormir sem olhar pro cais?",
                "Hoje eu durmo do lado da amarra. Se a lancha voltar, puxo uma ponta e ela solta. Antes eu como alguma coisa. Vigiar dá fome.", when: () => StoryDay > Campaign.LastDay && OfficersGone);
        }
    }
}
