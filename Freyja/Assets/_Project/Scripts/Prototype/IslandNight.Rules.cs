using System;
using System.Collections.Generic;
using System.Linq;

namespace Freyja.Prototype.Missions
{
    /// <summary>O que falta fazer numa noite, na ordem em que o caminho passa.</summary>
    internal enum NightStep { Register, Hat, Plan, Crowbar, Boards, Light, Joaquim, Order, Crank, Receipt, Match, Pumps, Tell, Sleep }

    /// <summary>A luz acesa onde não deveria haver: uma por vez.</summary>
    internal enum NightLight { None, Mine, Cistern }

    /// <summary>O que Nilo já tem e já sabe quando a noite pergunta qual é o próximo passo.</summary>
    internal struct NightFacts
    {
        public bool Register, Hat, Plan, Crowbar, MineOpen, MineLit, Maura, Order, Crank, Receipt, Matched, Canal, Told;
    }

    /// <summary>Regras das duas noites da spec 258, sem cena: passo, luz, recado e vozes atrás das portas.</summary>
    internal static class NightPlan
    {
        internal const float Hour = 20f;
        /// <summary>Depois do Dia 1 e do Dia 2; o terceiro termina na festa.</summary>
        internal static bool Follows(int day) => day >= 1 && day < Campaign.LastDay;

        internal static NightStep Next(int night, NightFacts have)
        {
            bool second = night >= 2;
            // A primeira noite acaba em Joaquim. Na segunda, quem ainda não ouviu dele quem foi Maura pode juntar as duas conversas.
            if (!have.Maura && !have.Register) return NightStep.Register;
            if (!second && have.Maura) return NightStep.Sleep;
            if (second)
            {
                if (have.Told) return NightStep.Sleep;
                if (!have.Canal)
                {
                    if (!have.Order && !have.Matched) return NightStep.Order;
                    if (!have.Crank) return NightStep.Crank;
                }
                if (!have.Matched && have.Order) return have.Receipt ? NightStep.Match : NightStep.Receipt;
            }
            if (!have.MineLit && !have.Plan) return have.Hat ? NightStep.Plan : NightStep.Hat;
            if (!have.MineOpen) return have.Crowbar ? NightStep.Boards : NightStep.Crowbar;
            if (!have.MineLit) return NightStep.Light;
            return !second ? NightStep.Joaquim : have.Canal ? NightStep.Tell : NightStep.Pumps;
        }

        /// <summary>A luz fica no fim do caminho daquela noite, e não no próximo objeto.</summary>
        internal static NightLight LightFor(int night, NightFacts have) => Next(night, have) == NightStep.Sleep ? NightLight.None
            : night >= 2 && !have.Receipt && !have.Canal ? NightLight.Cistern : NightLight.Mine;

        internal static string Lead(NightStep step) => step switch
        {
            NightStep.Register => "Há uma luz na encosta. Antes, no Armazém do cais, ler o registro que ficou aberto.",
            NightStep.Hat => "Procurar o chapéu que Tomás esqueceu na praia. Tem um papel dobrado na fita.",
            NightStep.Plan => "Na bolsa, examinar o papel na fita do chapéu.",
            NightStep.Crowbar => "Há uma luz na boca da mina, e ela está pregada. Procurar um ferro na oficina em ruínas, logo acima.",
            NightStep.Boards => "Soltar as tábuas da mina, na encosta, onde a luz está acesa.",
            NightStep.Light => "Dentro da mina, puxar a alavanca da luz, junto dos vagonetes.",
            NightStep.Joaquim => "Seguir a galeria norte da mina até a ilhota e perguntar a Joaquim quem foi Maura.",
            NightStep.Order => "Tem gente acordada na Casa de Artur Marçal, perto do cais. Bater à porta.",
            NightStep.Crank => "Pegar a manivela na bancada do Armazém do cais. Ela serve nas bombas da mina.",
            NightStep.Receipt => "Há uma luz na cisterna. Olhar a pedra mais clara da borda.",
            NightStep.Match => "Na bolsa, pôr o recibo sobre a ordem.",
            NightStep.Pumps => "A levada fechada descia para a mina. No fundo dela, secar o ramal com os registros e a bomba.",
            NightStep.Tell => "Contar a Joaquim, na ilhota, do canal antigo.",
            _ => "Nada mais por hoje. Deitar no bote ou no casebre de Joaquim."
        };

        /// <summary>As casas particulares trancam à noite. Só a de Joaquim fica aberta a quem ele já conhece.</summary>
        internal static bool Locks(string house) => HouseAccess.IsPrivate(house) && !HouseAccess.SameHouse(house, JoaquimHouse);

        internal const string JoaquimHouse = "Casa de Joaquim", OrderHouse = "Casa de Artur Marçal";
        internal const string Locked = "Trancada. Lá dentro, falam baixo.", Mourning = "Alguém chora baixo do outro lado. Ninguém atende.";

        // Uma fala por noite, sem dizer de quem é a voz. Nenhuma aponta quem amanheceu estranho.
        internal static readonly IReadOnlyDictionary<string, string[]> Voices = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Casa de Amélia Faria"] = new[] { "“Guarda as fotografias. De noite a gente não mexe nisso.”", "“Essa foto, não. Essa fica no fundo da caixa.”" },
            ["Casa de Artur Marçal"] = new[] { "“O livro do cais ficou aberto.” “Deixa. Ninguém lê mesmo.”", "“Já contamos todo mundo. Vai dormir.”" },
            ["Casa de Cecília Moura"] = new[] { "“Quem é? Não. Hoje essa porta não abre.”", "“A água faz barulho embaixo do chão. Só isso. Vai pra casa.”" },
            ["Casa de Raul Marçal"] = new[] { "“Ouviu? Bateram.” “É o vento.” “O vento não espera resposta.”", "“Tem luz na cisterna.” “Não olha.”" },
            ["Casa de Teresa Faria"] = new[] { "“Lê mais uma página.” “Essa história, não. Essa tem a bruxa.”", "“Quem conta a história é quem ficou com a água.” “Fala baixo.”" },
            ["Casa dos Batista"] = new[] { "“Tem luz na boca da mina.” “Ninguém entra lá.” “Então quem acendeu?”", "“Põe mais um prato.” “Pra quem?” “Pra ninguém. Deixa.”" },
            ["Casa dos Costa"] = new[] { "“Se for febre, entra. Se for pergunta, amanhã.”", "“Minha avó enchia a vasilha lá em cima.” “Sua avó não falava disso.”" },
            ["Casa dos Gomes"] = new[] { "“Recolhe o remo.” “Já recolhi.” “Então tranca.”", "“O mar tá calmo.” “É isso que me assusta.”" },
            ["Casa dos Neves"] = new[] { "“O velho ainda tá acordado lá na ilhota.” “Ele sempre tá.”", "“Não fala esse nome aqui dentro.” “Eu nem falei.”" },
            ["Casa dos Nogueira"] = new[] { "“Reza baixo.” “Por quem?” “Pela conta.”", "“Se todo mundo assinou, ninguém assinou.” “Dorme.”" },
            ["Casa dos Pires"] = new[] { "“Tecnicamente, ninguém pode bater a esta hora.”", "“Anota que bateram.” “Com que nome?” “Sem nome.”" },
            ["Casa dos Seixas"] = new[] { "“Não abre. Amanhã eu conto pra todo mundo quem era.”", "“Tá ouvindo? A água corre por baixo.” “Só você ouve.”" }
        };

        internal static string Behind(string house, int night, Func<string, bool> dead)
        {
            if (HouseAccess.Residents.TryGetValue(house, out string[] people) && people.Any(dead)) return Mourning;
            return Voices.TryGetValue(house, out string[] lines) ? lines[Math.Min(Math.Max(night, 1), lines.Length) - 1] : "Ninguém atende.";
        }
    }
}
