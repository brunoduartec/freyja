using Step = Freyja.Prototype.FirstMission.Step;

namespace Freyja.Prototype
{
    /// <summary>
    /// Dicas de Lara e Breno (spec 244), escolhidas pelo que Nilo já descobriu. Lara comenta pessoas, falas e
    /// documentos; Breno, lugares, caminhos e objetos. Nenhuma diz quem está possuído.
    /// </summary>
    internal static class CompanionHints
    {
        internal const string Lara = "Lara", Breno = "Breno";
        /// <summary>Ivo larga a obra e vai para casa.</summary>
        internal const float IvoLeavesAt = 17f;

        internal readonly struct Line
        {
            public readonly string Speaker, Text;

            public Line(string speaker, string text)
            {
                Speaker = speaker;
                Text = text;
            }
        }

        internal sealed class Hint
        {
            /// <summary>Muda quando o próximo passo muda.</summary>
            public readonly string Key;
            /// <summary>O que dá para perceber, sem dizer aonde ir.</summary>
            public readonly Line[] Remarks;
            /// <summary>Quem procurar ou aonde ir.</summary>
            public readonly Line Direction;
            /// <summary>Só responde ao botão.</summary>
            public readonly bool Quiet;

            public Hint(string key, Line direction, bool quiet, params Line[] remarks)
            {
                Key = key;
                Direction = direction;
                Quiet = quiet;
                Remarks = remarks;
            }
        }

        /// <summary>O que o caderno, as cenas e a hora dizem agora.</summary>
        internal struct Known
        {
            /// <summary>Etapa da M01; <see cref="Step.Done"/> quando ela acabou.</summary>
            public Step Mission;
            public float Hour;
            public bool FirstDay;
            /// <summary>Artur já deixou cair a folha, vista ou não.</summary>
            public bool PageDropped;
            public bool PageRead, RosaOnNames, CaioOnNames, RosaOnGarden, Trail, CaioOnLizard;
            /// <summary>A marmita que Luana mandou a Ivo ainda está com Nilo (spec 245).</summary>
            public bool CarryingLunch;
            public bool Carrying, Escaped, Cured, RosaAfterCure;
            /// <summary>Os dois policiais andam por perto (spec 249).</summary>
            public bool PatrolNear;
            /// <summary>O próximo passo mais recente do caderno que os dois podem saber, ou nulo.</summary>
            public string Lead;
            /// <summary>Dica própria da missão que deixou esse passo, ou nulo.</summary>
            public Hint Own;
        }

        // Etapas da M02 no primeiro dia.
        private enum Search { Page, Witnesses, Caio, Garden, Trail, Lizard, CarryingUnread, CarryingUnheard, Carrying, Escaped, Cured }

        // Só responde ao botão: o passo em aberto volta quando a dupla se afasta.
        private static readonly Hint Patrol = new Hint("patrulha", Says(Breno, "Dá a volta por trás de uma casa. Porta amiga também serve."), true,
            Says(Lara, "Enquanto eles perguntam, olham para quem responde."), Says(Breno, "Se um apontar, a gente recua antes de correr."));

        internal static Hint For(in Known known)
        {
            if (known.PatrolNear) return Patrol;
            if (known.Mission != Step.Done) return OnMission(known.Mission, known.Hour, known.CarryingLunch);
            if (known.FirstDay && known.PageDropped && !(known.Cured && known.RosaAfterCure))
            {
                Search stage = SearchStage(known);
                // A isca do lagarto (spec 243) sabe melhor do que falta para pegá-lo.
                return stage == Search.Lizard && known.Own != null && known.Own.Key.StartsWith("M02") ? known.Own : OnSearch(stage);
            }
            if (known.Own != null) return known.Own;
            if (known.Lead != null)
                return Make("caderno:" + known.Lead, Says(Lara, known.Lead), Says(Lara, "Ficou coisa aberta no caderno."));
            Line rest = Says(Breno, "A gente pode parar um pouco. Eu fico aqui com você.");
            return new Hint("livre", rest, true, rest);
        }

        private static Search SearchStage(in Known known)
        {
            if (known.Cured) return Search.Cured;
            if (known.Carrying)
                return !known.PageRead ? Search.CarryingUnread :
                    known.RosaOnNames || known.CaioOnNames ? Search.Carrying : Search.CarryingUnheard;
            if (known.Escaped) return Search.Escaped;
            if (known.CaioOnLizard) return Search.Lizard;
            if (known.Trail) return Search.Trail;
            if (!known.PageRead) return Search.Page;
            if (known.CaioOnNames || known.RosaOnGarden) return Search.Garden;
            return known.RosaOnNames ? Search.Caio : Search.Witnesses;
        }

        private static Hint OnMission(Step step, float hour, bool lunch) => step switch
        {
            Step.Notice => Make("aviso", Says(Lara, "No galpão tem um aviso. O Nuno também está por ali."),
                Says(Breno, "A corda quase me escapa e ele lá, de caderno na mão."),
                Says(Lara, "Ele mudou a conta quando o Breno pisou no cais.")),
            Step.Nuno => Make("nuno", Says(Lara, "O Nuno está no cais, perto das cargas."),
                Says(Lara, "O que o Artur tanto anota naquele caderno?"),
                Says(Breno, "Quem separa a carga sabe quando o barco volta.")),
            Step.Luana => Make("luana", Says(Breno, "A Luana fica no salão, lá no largo."),
                Says(Lara, "Esse Ivo tem família. Alguém sabe por que ele vai embora."),
                Says(Lara, "A filha dele deve ter uma versão só dela.")),
            Step.Ivo => Make("ivo", Says(Breno, hour < IvoLeavesAt
                    ? "Ele está na escadaria, entre o largo e a igreja."
                    : "A essa hora ele já deve estar em casa, a oeste do largo."),
                Says(Lara, "Todo mundo fala pelo Ivo. Falta ouvir o Ivo."),
                lunch ? Says(Breno, "Leva logo esse almoço, antes que esfrie.")
                    : Says(Lara, "A Helena queria o Ivo aqui quando o bebê nascer.")),
            Step.Mauro => Make("mauro", Says(Breno, "A horta fica lá em cima, ao lado da casa dos Neves."),
                Says(Breno, "Ele vai embora e ainda tá preocupado com o muro."),
                Says(Lara, "O Mauro ainda não sabe do recado do Ivo.")),
            _ => Make("cais", Says(Breno, "O Artur trabalha no cais, perto do galpão."),
                Says(Lara, "O Artur falou em trinta e três. Por que contar a gente?"),
                Says(Lara, "Ninguém explicou por que temos que sair antes do pôr do sol."))
        };

        private static Hint OnSearch(Search stage)
        {
            string key = "m02:" + stage;
            switch (stage)
            {
                case Search.Page:
                    return Make(key, Says(Breno, "Está no chão, a caminho do píer."),
                        Says(Lara, "Caiu uma folha no cais. Parece de caderno."),
                        Says(Breno, "A borda ficou toda dentada. Parece que arrancaram a folha."));
                case Search.Witnesses:
                    return Make(key, Says(Lara, "Pergunta para a Rosa, no cais, ou para o Caio."),
                        Says(Lara, "Riscaram o Caio, e o Caio continua na ilha."),
                        Says(Lara, "A folha diz uma coisa. A ilha diz outra."));
                case Search.Caio:
                    return Make(key, Says(Lara, "A Rosa está no cais. Ela deve saber onde ele anda."),
                        Says(Lara, "Falta ouvir o Caio. O nome riscado é o dele."),
                        Says(Breno, "Se riscassem meu nome, eu também sumia."));
                case Search.Garden:
                    return Make(key, Says(Breno, "A horta do Mauro fica ao lado da casa dos Neves."),
                        Says(Breno, "Se eu quisesse sumir, ia pra longe do cais também."),
                        Says(Breno, "Eu iria pelo canteiro de cima. Dá pra ver quem chega."));
                case Search.Trail:
                    return Make(key, Says(Lara, "Pergunta ao Caio. Ele anda por essa horta."),
                        Says(Breno, "Pegada rosa. Essa eu nunca vi."),
                        Says(Breno, "Bicho não morde fruta e deixa o resto arrumado."));
                case Search.Lizard:
                    return Make(key, Says(Breno, "Está na horta do Mauro. Chega perto e pega."),
                        Says(Lara, "O Caio falou que o pai ia junto dar comida. Antes."),
                        Says(Breno, "O bicho não larga aquele canteiro."));
                case Search.Escaped:
                    return Make(key, Says(Breno, "O lagarto voltou para a horta do Mauro."),
                        Says(Lara, "Ele não quis ficar. A gente leu alguma coisa torta."),
                        Says(Breno, "Ainda tem sol. Dá para tentar de novo."));
                case Search.Cured:
                    return Make(key, Says(Lara, "A Rosa está no cais. Vale ouvir como ela está."),
                        Says(Lara, "O Artur pediu desculpas ao Caio. Eu não esperava."),
                        Says(Breno, "Você viu o Caio chamar o pai pra ajudar com a rede?"));
                default:
                    // Com o lagarto no ombro, a direção aponta o que falta ler ou ouvir, nunca uma pessoa a curar.
                    return Make(key, stage switch
                        {
                            Search.CarryingUnread => Says(Breno, "Tem uma folha no chão do cais. Lê antes de escolher."),
                            Search.CarryingUnheard => Says(Lara, "Antes de escolher, ouve a Rosa, lá no cais."),
                            _ => Says(Lara, "Compara a folha com o que te contaram. Aí você escolhe.")
                        },
                        Says(Lara, "Quem anda diferente por aqui?"),
                        Says(Breno, "Comigo ele nem olha. Procura outra pessoa."));
            }
        }

        /// <summary>Comentário sobre uma pista que Nilo deixou para trás; nulo se ela não tem um.</summary>
        internal static Line? Passed(string clue) => clue switch
        {
            Notice => Says(Lara, "Também tem um aviso no galpão, se quiser ler."),
            "E11" => Says(Lara, "Tinha uma folha no chão, ali atrás."),
            "E15" => Says(Breno, "Viu o rastro que ficou no canteiro?"),
            "E01b" => Says(Breno, "Largaram uma marmita nas pedras."),
            _ => null
        };

        /// <summary>O aviso de embarque, que não é um <see cref="ReadableClue"/>.</summary>
        internal const string Notice = "aviso";

        internal static Hint Make(string key, Line direction, params Line[] remarks) => new Hint(key, direction, false, remarks);
        internal static Line Says(string speaker, string text) => new Line(speaker, text);
    }
}
