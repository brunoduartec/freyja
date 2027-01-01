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
        /// <summary>Artur troca o registro, no Armazém, pelas cordas.</summary>
        internal const float ArturMovesAt = 14f;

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
            /// <summary>O alvo do passo quando nenhuma frase diz onde fica: o poço, o degrau, a tampa.</summary>
            public System.Func<UnityEngine.Vector3?> At { get; private set; }
            /// <summary>Ao procurar Nuno, o comentário sobre Artur fica para uma pausa.</summary>
            public bool DirectionFirst => Key == "nuno";

            public Hint(string key, Line direction, bool quiet, params Line[] remarks)
            {
                Key = key;
                Direction = direction;
                Quiet = quiet;
                Remarks = remarks;
            }

            public Hint Toward(UnityEngine.Vector3 place) => Toward(() => place);

            public Hint Toward(System.Func<UnityEngine.Vector3?> at)
            {
                At = at;
                return this;
            }
        }

        /// <summary>O que o caderno, as cenas e a hora dizem agora.</summary>
        internal struct Known
        {
            /// <summary>Etapa da M01; <see cref="Step.Done"/> quando ela acabou.</summary>
            public Step Mission;
            public (string Place, string Task) Nuno;
            public float Hour;
            /// <summary>Depois de Nuno, o jogador foi atrás da cunha de Ivo, que está com Mauro.</summary>
            public bool SeekingWedge;
            public bool FirstDay;
            /// <summary>Artur já deixou cair a folha, vista ou não.</summary>
            public bool PageDropped;
            public bool PageRead, RosaOnNames, CaioOnNames, RosaOnGarden, Trail, CaioOnLizard;
            public Hint Garden;
            /// <summary>A marmita que Luana mandou a Ivo ainda está com Nilo (spec 245).</summary>
            public bool CarryingLunch;
            public bool Carrying, Escaped, Cured, RosaAfterCure;
            /// <summary>Foi Artur quem voltou a si; os outros suspeitos não mexem na história dele com Caio (spec 252).</summary>
            public bool ArturBack;
            /// <summary>Os dois policiais andam por perto (spec 249).</summary>
            public bool PatrolNear;
            /// <summary>Diante da mina, a dica é dela, mesmo no meio da busca do primeiro dia (spec 253).</summary>
            public Hint Nearby;
            /// <summary>Dalva já falou de Joaquim, e ele ainda não contou o que sabe.</summary>
            public bool AskJoaquim;
            /// <summary>Nilo já pegou o lagarto, mas ninguém contou para que ele serve.</summary>
            public bool LizardUnexplained;
            /// <summary>O próximo passo mais recente do caderno que os dois podem saber, ou nulo.</summary>
            public string Lead;
            /// <summary>O que os dois deduzem do caderno; nulo ou vazio, nada (<see cref="CompanionIdeas"/>).</summary>
            public Line[] Ideas;
            /// <summary>Dica própria da missão que deixou esse passo, ou nulo.</summary>
            public Hint Own;
        }

        // Etapas da M02 no primeiro dia.
        private enum Search { Page, Witnesses, Caio, Garden, Trail, Lizard, CarryingUnread, CarryingUnheard, Carrying, Escaped, Cured }

        // Só responde ao botão: o passo em aberto volta quando a dupla se afasta.
        private static readonly Hint Patrol = new Hint("patrulha", Says(Breno, "Dá a volta por trás de uma casa. Porta amiga também serve."), true,
            Says(Lara, "Enquanto eles perguntam, olham para quem responde."), Says(Breno, "Se um apontar, a gente recua antes de correr."));

        private static readonly Line AboutJoaquim = Says(Lara, "O Joaquim da ilhota entende de bicho. A Elisa sabe o caminho.");
        private static readonly Line WhatIsItFor = Says(Lara, "Bonito. E serve pra quê? O Joaquim sabe. A Elisa ensina o caminho, gênio.");
        private static readonly Line NoManual = Says(Breno, "Bicho desses não vem com manual, Nilão. O Joaquim deve saber.");

        internal static Hint For(in Known known)
        {
            if (known.PatrolNear) return Patrol;
            if (known.Mission == Step.Luana && known.SeekingWedge)
                return Make("cunha", Says(Breno, "A horta é lá em cima, do lado da casa dos Neves. Sobe."),
                    Says(Lara, "A cunha do Ivo tá com o Mauro. Ele devolve. Com desculpas."),
                    Says(Breno, "Ou deixa o degrau e vai na Luana, no salão. Subida também."));
            if (known.Mission != Step.Done) return OnMission(known.Mission, known.Hour, known.CarryingLunch, known.Nuno);
            if (known.Nearby != null) return known.Nearby;
            if (known.FirstDay && !known.Carrying && !known.Cured && !known.Escaped && known.Garden != null) return known.Garden;
            if (known.FirstDay && known.PageDropped && !(known.Cured && known.RosaAfterCure)) 
            {
                Hint search = OnSearch(SearchStage(known), known.ArturBack);
                // A direção anterior vira comentário: dá para seguir as pistas sem passar pela ilhota.
                if (known.LizardUnexplained && !known.Cured && (known.Carrying || known.Escaped))
                    return new Hint(search.Key + ":serve", WhatIsItFor, search.Quiet, NoManual, search.Direction, search.Remarks[0]);
                return known.AskJoaquim && !known.Cured ? new Hint(search.Key, search.Direction, search.Quiet, AboutJoaquim, search.Remarks[0]) : search;
            }
            if (known.Own != null) return known.Own;
            bool thinking = known.Ideas != null && known.Ideas.Length > 0;
            // Com o que pensar, a dupla pensa antes de ler o caderno em voz alta.
            if (known.Lead != null && thinking)
                return Make("caderno:" + known.Lead, Says(Lara, known.Lead), known.Ideas);
            if (known.Lead != null)
                return Make("caderno:" + known.Lead, Says(Lara, known.Lead), Says(Lara, "Ficou coisa aberta no caderno. Dá pra ler até daqui."));
            if (thinking) return Make("ideia", known.Ideas[0], Says(Lara, "Esse caderno ainda tem fio solto. Puxa um, gênio."));
            Line rest = Says(Breno, "A gente pode parar um pouco. Eu fico aqui com você, Nilão.");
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

        private static string FindNuno((string Place, string Task) now) => now switch
        {
            ("Píer" or "Galpão do cais" or "Galpão do píer", _) => "O Nuno é o de casaco vermelho no píer, perto do aviso.",
            ("Armazém do cais" or "Armazém", "vida_lista") => "Nuno, de casaco vermelho. Tá com a lista no Armazém do cais.",
            ("Armazém do cais" or "Armazém", _) => "O Nuno tá de casaco vermelho no Armazém, junto das caixas.",
            ("Cais", "vida_carga" or "vida_lista") => "Procura o casaco vermelho do Nuno entre o píer e o Armazém.",
            (null or "Cais", _) => "O Nuno é o de casaco vermelho, lá no cais.",
            _ => $"{now.Place}! Procura o casaco vermelho do Nuno."
        };

        private static Hint OnMission(Step step, float hour, bool lunch, (string Place, string Task) nuno) => step switch
        {
            Step.Notice => Make("aviso", Says(Lara, "Tem um aviso no galpão, gênio. O Nuno anda por ali também."),
                Says(Breno, "Eu quase viro peixe e ele lá, de caderno na mão."),
                Says(Lara, "O Breno pisou no cais e ele mudou a conta. Na hora.")),
            Step.Nuno => Make("nuno", Says(Lara, FindNuno(nuno)),
                Says(Lara, "Aposto que o Artur anota até espirro naquele caderno."),
                Says(Breno, "Quem mexe com a carga sabe do barco. E do lanche.")),
            Step.Luana => Make("luana", Says(Breno, "A Luana fica no salão, lá no largo. É subida, claro."),
                Says(Lara, "Ou a Rosa, no cais. Ela mora com o homem do caderno."),
                Says(Lara, "A filha dele deve ter uma versão. Essa eu quero ouvir.")),
            Step.Ivo => Make("ivo", Says(Breno, hour < IvoLeavesAt
                    ? "Ele tá na escadaria, entre o largo e a igreja. Mais escada!"
                    : "A essa hora ele já tá em casa, a oeste do largo. Jantando."),
                Says(Lara, "Todo mundo fala pelo Ivo. Que tal o Ivo falar, gênio?"),
                lunch ? Says(Breno, "Entrega logo esse almoço. Eu não sou de ferro.")
                    : Says(Lara, "A Helena quer o Ivo aqui no parto. E tão marcando barco.")),
            Step.Mauro => Make("mauro", Says(Breno, "A horta é lá em cima, do lado da casa dos Neves. Sobe."),
                Says(Breno, "O cara vai embora e tá preocupado com o muro dos outros."),
                Says(Lara, "O Mauro não sabe do recado do Ivo. Adivinha quem é o correio.")),
            _ => Make("cais", Says(Breno, hour < ArturMovesAt
                    ? "O Artur tá no Armazém do cais, com o registro. Pisa de leve."
                    : "O Artur tá no cais, mexendo nas cordas. Pisa de leve."),
                Says(Lara, "Trinta e três. Por que ele conta a gente? A gente é carga?"),
                Says(Lara, "Sair antes do pôr do sol, tá. Por quê? Aí ninguém sabe."))
        };

        private static Hint OnSearch(Search stage, bool arturBack)
        {
            string key = "m02:" + stage;
            switch (stage)
            {
                case Search.Page:
                    return Make(key, Says(Breno, "Tá no chão, a caminho do píer. Olha pra baixo, Nilão."),
                        Says(Lara, "Caiu uma folha no cais. Parece de caderno. Adorei."),
                        Says(Breno, "A borda tá toda dentada. Arrancaram com raiva. Ou com fome."));
                case Search.Witnesses:
                    return Make(key, Says(Lara, "Pergunta pra Rosa, no cais, ou pro Caio. Um por vez, gênio."),
                        Says(Lara, "Riscaram o Caio. E o Caio tá aqui, inteiro, falando."),
                        Says(Lara, "A folha diz uma coisa. A ilha diz outra. Adoro uma briga."));
                case Search.Caio:
                    return Make(key, Says(Lara, "A Rosa tá no cais. Mãe sabe onde filho se esconde."),
                        Says(Lara, "Falta ouvir o Caio. O nome riscado é o dele, né?"),
                        Says(Breno, "Se riscassem meu nome, eu sumia. Com lanche, mas sumia."));
                case Search.Garden:
                    return Make(key, Says(Breno, "A horta do Mauro é ao lado da casa dos Neves. Mais subida."),
                        Says(Breno, "Se eu quisesse sumir, também ia pra onde tem comida."),
                        Says(Breno, "Eu iria pelo canteiro de cima. Dá pra ver quem chega."));
                case Search.Trail:
                    return Make(key, Says(Lara, "Pergunta ao Caio. Ele anda por essa horta. Acha que é segredo."),
                        Says(Breno, "Pegada rosa, Nilão. Rosa! Essa eu nunca vi."),
                        Says(Breno, "Bicho não morde fruta e deixa o resto arrumado. Nem eu."));
                case Search.Lizard:
                    return Make(key, Says(Breno, "Tá na horta do Mauro. Chega perto e pega. Você, Nilão."),
                        Says(Lara, "O Caio falou que o pai ia junto. “Antes.” Ouviu esse “antes”?"),
                        Says(Breno, "O bicho não larga aquele canteiro. Eu entendo o bicho."));
                case Search.Escaped:
                    return Make(key, Says(Breno, "O lagarto voltou pra horta do Mauro. Ele janta lá."),
                        Says(Lara, "Ele não quis ficar. A gente leu alguma coisa torta. Você leu."),
                        Says(Breno, "Ainda tem sol. Dá pra tentar de novo. Dá, né? Dá."));
                case Search.Cured when !arturBack:
                    return Make(key + ":outro", Says(Lara, "A Rosa tá no cais. Ela sabe de todo mundo. Vai ouvir."),
                        Says(Lara, "Uma pessoa a menos pra desconfiar. Só faltam trinta."),
                        Says(Breno, "Viu a cara de quando voltou? Entrou um cisco em mim."));
                case Search.Cured:
                    return Make(key, Says(Lara, "A Rosa tá no cais. Vai ouvir como ela tá. Vai sobrar rede."),
                        Says(Lara, "O Artur pediu desculpa ao Caio. Eu já tinha ofensa pronta."),
                        Says(Breno, "Viu o Caio chamar o pai pra rede? Entrou um cisco em mim."));
                default:
                    // Com o lagarto no ombro, a direção aponta o que falta ler ou ouvir, nunca uma pessoa a curar.
                    return Make(key, stage switch
                        {
                            Search.CarryingUnread => Says(Breno, "Tem uma folha no chão do cais. Lê antes de escolher, Nilão."),
                            Search.CarryingUnheard => Says(Lara, "Antes de escolher, ouve a Rosa, lá no cais. Ouve mesmo."),
                            _ => Says(Lara, "Compara a folha com o que te contaram. Só aí você escolhe.")
                        },
                        Says(Lara, "Quem anda diferente por aqui? Tirando o Breno."),
                        Says(Breno, "Comigo ele nem olha. Procura outra pessoa. Eu nem ligo."));
            }
        }

        /// <summary>Comentário sobre uma pista que Nilo deixou para trás; nulo se ela não tem um.</summary>
        internal static Line? Passed(string clue) => clue switch
        {
            Notice => Says(Lara, "Tem um aviso ali no galpão. Ele não morde."),
            "E11" => Says(Lara, "Você acabou de passar por uma folha no chão. Parabéns."),
            "E15" => Says(Breno, "Nilão, volta. Viu o rastro que ficou no canteiro?"),
            "E01b" => Says(Breno, "Largaram uma marmita nas pedras. Que tipo de gente faz isso?"),
            _ => null
        };

        /// <summary>Dito por quem sai do lado de Nilo e vai até a pista que ele ainda não viu.</summary>
        internal static Line Fetched(string clue) => clue switch
        {
            Notice => Says(Lara, "Ô, gênio. Tem um aviso aqui. Vem ler."),
            "E11" => Says(Lara, "Gênio, tem uma folha no chão aqui. Vem antes que ela voe."),
            "E15" => Says(Breno, "Nilão, vem ver isto. Ficou um rastro no canteiro."),
            "E01b" => Says(Breno, "Nilão, chega aqui. Largaram uma marmita nas pedras."),
            _ => Says(Breno, "Nilão, vem cá. Isto aqui você ainda não olhou.")
        };

        /// <summary>O aviso de embarque, que não é um <see cref="ReadableClue"/>.</summary>
        internal const string Notice = "aviso";

        internal static Hint Make(string key, Line direction, params Line[] remarks) => new Hint(key, direction, false, remarks);
        internal static Line Says(string speaker, string text) => new Line(speaker, text);
    }
}
