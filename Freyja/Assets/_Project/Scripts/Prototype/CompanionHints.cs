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
            /// <summary>Nilo leva uma fruta para o lagarto (spec 245).</summary>
            public bool Fruit;
            public bool Carrying, Escaped, Cured, RosaAfterCure;
            /// <summary>O próximo passo mais recente do caderno que os dois podem saber, ou nulo.</summary>
            public string Lead;
        }

        // Etapas da M02 no primeiro dia.
        private enum Search { Page, Witnesses, Caio, Garden, Trail, Lizard, CarryingUnread, CarryingUnheard, Carrying, Escaped, Cured }

        internal static Hint For(in Known known)
        {
            if (known.Mission != Step.Done) return OnMission(known.Mission, known.Hour, known.CarryingLunch);
            if (known.FirstDay && known.PageDropped && !(known.Cured && known.RosaAfterCure)) return OnSearch(SearchStage(known), known.Fruit);
            if (known.Lead != null)
                return Make("caderno:" + known.Lead, Says(Lara, known.Lead), Says(Lara, "Ficou coisa aberta no caderno."));
            Line rest = Says(Breno, "Por hoje, acho que é isso. Dá para andar até o sol cair.");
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
            Step.Notice => Make("aviso", Says(Breno, "O aviso está no galpão do cais."),
                Says(Lara, "O Artur quis tirar aquele aviso. Por quê?"),
                Says(Lara, "Papel que alguém quer esconder é papel para ler.")),
            Step.Nuno => Make("nuno", Says(Lara, "O Nuno está no cais, perto das cargas."),
                Says(Lara, "O Nuno só pregou o que o Artur mandou."),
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
                Says(Breno, "Promessa de muro é coisa séria."),
                Says(Lara, "O Mauro ainda não sabe do recado do Ivo.")),
            _ => Make("cais", Says(Breno, "O Artur trabalha no cais, perto do galpão."),
                Says(Lara, "O Artur falou em trinta e três. Por que contar a gente?"),
                Says(Lara, "Ninguém explicou por que temos que sair antes do pôr do sol."))
        };

        private static Hint OnSearch(Search stage, bool fruit)
        {
            string key = "m02:" + stage;
            // Só nestas duas o próximo passo é o próprio lagarto.
            if (fruit && (stage == Search.Lizard || stage == Search.Escaped)) key += ":fruta";
            switch (stage)
            {
                case Search.Page:
                    return Make(key, Says(Breno, "Está no chão, a caminho do píer."),
                        Says(Lara, "Caiu uma folha no cais. Parece de caderno."),
                        Says(Breno, "Vento não rasga caderno. Alguém rasgou."));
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
                        Says(Breno, "O que tem de tão bom naquela horta?"),
                        Says(Breno, "Ninguém se esconde numa horta por causa de couve."));
                case Search.Trail:
                    return Make(key, Says(Lara, "Pergunta ao Caio. Ele anda por essa horta."),
                        Says(Breno, "Pegada rosa. Essa eu nunca vi."),
                        Says(Breno, "Bicho não morde fruta e deixa o resto arrumado."));
                case Search.Lizard:
                    return Make(key, Says(Breno, fruit ? "Está na horta do Mauro. Chega perto e dá a fruta."
                            : "Leva uma fruta. Tem cesto na horta do Mauro e na venda."),
                        Says(Lara, "O Caio disse que antes o lagarto ia com ele. Antes."),
                        Says(Breno, "O bicho não larga aquele canteiro."));
                case Search.Escaped:
                    return Make(key, Says(Breno, fruit ? "O lagarto voltou para a horta do Mauro."
                            : "O lagarto voltou para a horta. Vai querer outra fruta."),
                        Says(Lara, "Ele não quis ficar. A gente leu alguma coisa torta."),
                        Says(Breno, "Ainda tem sol. Dá para tentar de novo."));
                case Search.Cured:
                    return Make(key, Says(Lara, "A Rosa está no cais. Vale ouvir como ela está."),
                        Says(Lara, "O Artur pediu desculpas ao Caio. Eu não esperava."),
                        Says(Breno, "Agora os dois puxam a mesma rede."));
                default:
                    // Com o lagarto no ombro, a direção aponta o que falta ler ou ouvir, nunca uma pessoa a curar.
                    return Make(key, stage switch
                        {
                            Search.CarryingUnread => Says(Breno, "Tem uma folha no chão do cais. Lê antes de escolher."),
                            Search.CarryingUnheard => Says(Lara, "Antes de escolher, ouve a Rosa, lá no cais."),
                            _ => Says(Lara, "Põe a folha ao lado do que te contaram. Aí você escolhe.")
                        },
                        Says(Lara, "Quem anda diferente por aqui?"),
                        Says(Breno, "Comigo ele nem olha. Procura outra pessoa."));
            }
        }

        /// <summary>Comentário sobre uma pista que Nilo deixou para trás; nulo se ela não tem um.</summary>
        internal static Line? Passed(string clue) => clue switch
        {
            Notice => Says(Lara, "Você passou direto pelo aviso do galpão."),
            "E11" => Says(Lara, "Tinha uma folha no chão, ali atrás."),
            "E15" => Says(Breno, "Viu aquelas pegadas no canteiro?"),
            "E01b" => Says(Breno, "Largaram uma marmita nas pedras."),
            _ => null
        };

        /// <summary>O aviso de embarque, que não é um <see cref="ReadableClue"/>.</summary>
        internal const string Notice = "aviso";

        private static Hint Make(string key, Line direction, params Line[] remarks) => new Hint(key, direction, false, remarks);
        private static Line Says(string speaker, string text) => new Line(speaker, text);
    }
}
