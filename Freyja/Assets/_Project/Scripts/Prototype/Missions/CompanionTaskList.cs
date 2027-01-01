namespace Freyja.Prototype.Missions
{
    /// <summary>
    /// As saídas de Lara e Breno nos três dias (spec 257). As falas comentadas estão em specs/257-tarefas-de-lara-e-breno/falas.md.
    /// São as mesmas em toda partida: nenhuma muda com quem está possuído, nem serve de prova na entrega.
    /// </summary>
    internal static class CompanionTaskList
    {
        internal static readonly CompanionTask[] All =
        {
            // Dia 1: o homem do barco, e o que cada um deixou de fazer por ele.
            new CompanionTask
            {
                Id = "rede", Day = 1, Kind = TaskKind.Help, Friend = CompanionHints.Lara, With = "Rosa Marçal",
                From = 9f, Until = 12.5f, Hours = 1f,
                Offer = "A Rosa tá sozinha com aquela rede, gênio. Eu seguro uma ponta e ela solta a língua. Vou?",
                Send = "Vai. Cuidado com a agulha.",
                Leave = "Uma hora. Não resolve nada sem mim. Mentira, pode resolver.",
                Swap = "Vai você, Breno.",
                LeaveOther = "Eu? Com agulha? Tá. Se eu voltar preso na rede, me puxa.",
                Stay = "Tá. Fico aqui te vendo pensar. Dá quase o mesmo trabalho.",
                Passing = "Mais firme, criatura. Isso é rede, não é cabelo.", PassingBy = "Rosa Marçal",
                Back = "Furei o dedo duas vezes. Ela me deu pão as duas. Vai lá, que agora ela fala com você.",
                BackOther = "Dei um nó tão bom que ela teve que cortar. Ganhei pão. Vai lá, Nilão, que ela fala com você.",
                AskTo = "Rosa Marçal",
                Question = "Você ouviu alguma coisa de noite?",
                Answer = "Ouvi o grito, igual todo mundo. E fiz igual todo mundo: passei o trinco. Ele bateu em alguma porta, criatura. Não sei se foi na minha. Não perguntei.",
                Plain = "Ouvi o grito. Passei o trinco, como todos. Ele bateu em alguma porta. Não sei se foi na minha. Não perguntei.",
                AnswerRecord = "T257_Grito"
            },
            new CompanionTask
            {
                Id = "caixas", Day = 1, Kind = TaskKind.Help, Friend = CompanionHints.Breno, With = "Nuno Pires",
                From = 9f, Until = 12.5f, Hours = 1.25f,
                Offer = "O Nuno tá com um monte de caixa, Nilão. Eu carrego, ele confia. E deve ter lanche.",
                Send = "Vai. Dobra o joelho pra levantar.",
                Leave = "Uma horinha. Se eu não voltar, é porque tinha lanche.",
                Swap = "Vai você, Lara.",
                LeaveOther = "Caixa? Eu? Tá bom, gênio. Mas eu vou carregar reclamando.",
                Stay = "Beleza. Minhas costas te amam.",
                Passing = "Essa vai com a seta pra cima. A outra seta. Agradeço.", PassingBy = "Nuno Pires",
                Back = "Não tinha lanche. Mas tem um pano enfiado atrás das caixas, no Armazém. Eu não mexi. Vai ver.",
                BackOther = "Onze caixas, gênio. Atrás delas, no Armazém, tem um pano enfiado. Não mexi. Vai ver.",
                AskTo = "Nuno Pires",
                Question = "Quem guardou o gorro do marinheiro?",
                Answer = "Fui eu, seu Nilo. Não tem linha pra isso na lista. Ele chegou, não embarcou, e a conta fechou mesmo assim. Tecnicamente, eu não sabia onde pôr.",
                Plain = "Fui eu. Ele chegou e não embarcou, e a conta fechou mesmo assim. Eu não sabia onde pôr.",
                AnswerRecord = "T257_Guardado",
                Model = "gorro", FindAt = "vida_carga", FindLabel = "Examinar o gorro", FindRecord = "T257_Gorro", FindPlace = "Armazém do cais",
                Found = "Um gorro de marinheiro, seco e dobrado atrás das caixas. Alguém guardou e não contou."
            },
            new CompanionTask
            {
                Id = "mural", Day = 1, Kind = TaskKind.Search, Friend = CompanionHints.Lara,
                Spot = "vida_mural", From = 11.25f, Until = 15f, Hours = 1f,
                Offer = "Vila que prega aviso em tudo deve ter aviso que não pregou. Vou fuçar o mural do salão, gênio?",
                Send = "Vai. E lê sem arrancar.",
                Leave = "Eu nunca arranquei nada. Uma vez. Já volto.",
                Swap = "Breno, vai você. Você é mais alto.",
                LeaveOther = "Mural tem letra miúda, Nilão. Mas eu vou. Leio devagar.",
                Stay = "Tá. Os papéis esperam. Papel é ótimo nisso.",
                Passing = "Se for mexer, mão limpa. Se for ler, leia dos dois lados.", PassingBy = "Amélia Faria",
                Back = "Tem uma folha virada pro avesso junto do mural, no salão. Eu não virei. Tô crescendo, gênio.",
                BackOther = "Nilão, tem uma folha de costas perto do mural, no salão. Deixei do jeito que tava. Vai lá.",
                Model = "Lista", FindAt = "vida_mural", FindLabel = "Virar a folha", FindRecord = "T257_Mural", FindPlace = "Salão comunitário",
                Found = "Uma lista para receber o homem do barco, em três letras diferentes. “Cama, sim. Coberta, sim. Sopa, sim.” A última linha diz “Avisar da hora de trancar”. Ao lado dela, ninguém escreveu nada."
            },
            new CompanionTask
            {
                Id = "cafe", Day = 1, Kind = TaskKind.Search, Friend = CompanionHints.Breno,
                Spot = "vida_corda", From = 9f, Until = 12.5f, Hours = 1f,
                Offer = "Aquele monte de corda no cais, Nilão. Ninguém olha embaixo de corda. Eu olho. Posso?",
                Send = "Pode. Só não cai na água.",
                Leave = "De novo, não. Uma vez por viagem tá bom.",
                Swap = "Lara, dá uma olhada você.",
                LeaveOther = "Corda molhada. Meu sonho. Me espera com uma toalha, gênio.",
                Stay = "Tá bom. Depois não diz que eu não quis trabalhar.",
                Back = "Achei uma garrafa no meio das cordas, lá no cais. Cheia! Não bebi, Nilão. Cheirei. Vai lá ver.",
                BackOther = "Tem uma garrafa enfiada nas cordas do cais, com um papel no gargalo. Essa eu deixei pra você, gênio.",
                Model = "Garrafa", FindAt = "vida_corda", FindLabel = "Examinar a garrafa", FindRecord = "T257_Cafe", FindPlace = "Cais",
                Found = "Uma garrafa de café, cheia e fria, no meio das cordas. A chuva borrou o papel do gargalo. Ainda dá para ler: “Para o moço do barco. De noite esfria.” Ninguém entregou."
            },
            new CompanionTask
            {
                Id = "bota", Day = 1, Kind = TaskKind.Help, Friend = CompanionHints.Breno, With = "Nina Marçal",
                From = 10f, Until = 15f, Hours = 1f,
                Offer = "A Nina vive pedindo mão emprestada, Nilão. Eu tenho duas. Vou lá ajudar?",
                Send = "Vai. Volta com as duas.",
                Leave = "Volto com as duas. Os dedos eu não garanto.",
                Swap = "Lara, empresta a sua mão pra ela.",
                LeaveOther = "A mão eu empresto, gênio. A paciência é por minuto.",
                Stay = "Beleza. Minhas mãos ficam aqui, paradas, sofrendo.",
                Passing = "Segura aqui. Com força. Isso! Agora esquece que você tem braço.", PassingBy = "Nina Marçal",
                Back = "Fiquei uma hora segurando uma tábua. Não sei qual era o plano dela. Vai lá, que ela quer conversar.",
                BackOther = "Ela fala mais que eu, gênio. Gostei. Vai lá, que tem uma coisa que ela não disse pra mim.",
                AskTo = "Nina Marçal",
                Question = "Você conheceu o homem do barco?",
                Answer = "Conheci a bota dele! Abriu a sola, ele me trouxe de tarde. Falou que ia dormir em terra e buscava cedo. Eu disse “boa noite” e voltei pra cola. Era só ter dito pra trancar a porta. … Tá pronta, ali. Ficou boa. Não mexe.",
                AnswerRecord = "T257_Bota"
            },
            new CompanionTask
            {
                Id = "portas", Day = 1, Kind = TaskKind.Listen, Friend = CompanionHints.Lara, With = "Clara Faria",
                From = 11.25f, Until = 14.5f, Hours = 1f,
                Offer = "No largo todo mundo fala baixo quando você chega, gênio. Eu chego melhor. Vou lá ouvir?",
                Send = "Vai. Finge que tá passeando.",
                Leave = "Passeando, eu? Vão desconfiar. Vou fingir que perdi um brinco.",
                Swap = "Breno, vai você. De você ninguém foge.",
                LeaveOther = "É a minha cara de fome, Nilão. Dá confiança. Já volto.",
                Stay = "Tá. Mas você chega pisando forte. Só tô avisando.",
                Passing = "Segura essa tigela. Com tigela na mão, ninguém pergunta o que você faz aqui.", PassingBy = "Clara Faria",
                Back = "Ouvi uma coisa no largo e não gostei. A Clara tava do lado e ficou quieta. Pergunta a ela, com calma.",
                BackOther = "Ouvi o povo no largo, Nilão. Perdi até a fome. Um pouco. A Clara também ouviu. Fala com ela.",
                AskTo = "Clara Faria",
                Question = "Bateram na sua porta na noite do grito?",
                Answer = "Bateram em alguma. Da cozinha dá pra ouvir a rua. Em casa a gente disse que era a chuva. Chuva não bate três vezes e espera. Eu tava com a panela na mão. De manhã fiz sopa pra mais um. Não sei pra quem.",
                AnswerRecord = "T257_Portas",
                Heard = "“Na minha porta ele não bateu.” Cinco pessoas disseram a mesma frase, uma depois da outra. Ninguém tinha perguntado."
            },

            // Dia 2: o que a vila dividia e deixou de dividir.
            new CompanionTask
            {
                Id = "canteiro", Day = 2, Kind = TaskKind.Search, Friend = CompanionHints.Breno,
                Spot = "vida_hortalicas", From = 9f, Until = 14.5f, Hours = 1.25f,
                Offer = "Na horta tem um canto que ninguém planta, Nilão. Terra boa, parada. Vou lá cutucar?",
                Send = "Vai. Cutuca sem colher nada.",
                Leave = "Nem uma cenourinha? Tá. Vou de bolso fechado.",
                Swap = "Lara, sobe lá você.",
                LeaveOther = "Ladeira, mato e minhoca. Você me conhece tão bem, gênio.",
                Stay = "Tá bom. A terra não vai fugir. Acho.",
                Passing = "Pode pisar, tudo bem. Nesse pedaço, não. Nesse também não. Tudo bem.", PassingBy = "Mauro Neves",
                Back = "Tem uma tábua caída na horta, no meio das verduras. Tá escrita, mas rasparam. Lê você, Nilão.",
                BackOther = "Lama até o joelho. Tem uma tábua caída entre as verduras, na horta. Passa o dedo nela, gênio.",
                Model = "Tabua", FindAt = "vida_hortalicas", FindLabel = "Examinar a tábua", FindRecord = "T257_Canteiro", FindPlace = "Horta",
                Found = "Uma placa de canteiro, antiga. Rasparam o fim da frase com faca, mas o dedo ainda acha as letras: “Canteiro de todos”. O “canteiro” ninguém raspou."
            },
            new CompanionTask
            {
                Id = "peixe", Day = 2, Kind = TaskKind.Help, Friend = CompanionHints.Breno, With = "André Gomes",
                From = 10.25f, Until = 14.5f, Hours = 1f,
                Offer = "O André tá limpando peixe sozinho no Armazém. Eu ajudo, Nilão. Por amizade. E pelo peixe.",
                Send = "Vai. Mais amizade do que peixe.",
                Leave = "Meio a meio. Já volto cheirando a trabalho.",
                Swap = "Vai você, Lara.",
                LeaveOther = "Peixe. Obrigada, gênio. Vou lembrar disso no seu aniversário.",
                Stay = "Tá. Mas eu já tava com a manga arregaçada.",
                Passing = "Assim tá ótimo. Meu pai diria “hm”. É elogio.", PassingBy = "André Gomes",
                Back = "Cortei tudo torto e ele disse que tava bom. Que homem gentil. Vai lá, Nilão, que ele te responde.",
                BackOther = "Tô cheirando a maré baixa. Mas ele conversa, gênio, se você não tiver pressa. Vai lá.",
                AskTo = "André Gomes",
                Question = "Por que você separa o peixe por casa?",
                Answer = "Eu não vi começar, amigo. Quem conta é meu pai, e conta pouco. Era uma panela só. Aí uns disseram que os outros se serviam antes, e os outros disseram o mesmo. Hoje eu corto igual e levo de porta em porta. Ninguém reclama. Também ninguém me chama pra sentar.",
                AnswerRecord = "T257_Panela"
            },
            new CompanionTask
            {
                Id = "ata", Day = 2, Kind = TaskKind.Listen, Friend = CompanionHints.Lara, With = "Cecília Moura",
                From = 11.25f, Until = 14.5f, Hours = 1.25f,
                Offer = "O povo cochicha no largo e cala quando passa a Cecília. Vou ficar do lado dela, gênio. Posso?",
                Send = "Pode. Não interrompe ninguém.",
                Leave = "Eu não interrompo. Eu termino antes. Já volto.",
                Swap = "Breno, fica você do lado dela.",
                LeaveOther = "Ela vai me dar dois minutos, Nilão. Eu demoro três pra dar bom-dia.",
                Stay = "Tá. Depois você me conta o que não ouviu.",
                Passing = "Questão de ordem: pode ficar. Encostar no cavalheiro da frente, não.", PassingBy = "Cecília Moura",
                Back = "Peguei um pedaço de conversa no largo. Curto e feio. Pergunta à Cecília. Ela ouviu e olhou pro chão.",
                BackOther = "Ouvi dois cochichando, Nilão. Pararam quando eu mastiguei. A Cecília deve saber. Fala com ela.",
                AskTo = "Cecília Moura",
                Question = "Alguém procurou você depois da reunião?",
                Answer = "Três pessoas. Uma de cada vez, e cada uma certa de ser a única contra. Pedi que dissessem isso diante das outras. Não quiseram. Eu podia ter contado que eram três. Não contei. Isso também não está na ata.",
                AnswerRecord = "T257_Ata",
                Heard = "“Eu não levantei a mão porque achei que você ia levantar.” “Eu tava esperando você.” Depois disso as duas pessoas foram embora, cada uma para um lado."
            },

            // Dia 3: o que alguém começa a desfazer.
            new CompanionTask
            {
                Id = "regua", Day = 3, Kind = TaskKind.Search, Friend = CompanionHints.Breno,
                Spot = "vida_aluno", From = 11.25f, Until = 15f, Hours = 1f,
                Offer = "Criança esconde coisa em sala de aula, Nilão. Eu escondia sanduíche. Vou olhar lá no salão?",
                Send = "Vai. Se achar sanduíche, não come.",
                Leave = "Depende do sanduíche. Já volto.",
                Swap = "Lara, olha você. Ele vai comer.",
                LeaveOther = "Ele ia mesmo, gênio. Deixa que eu acho e não mastigo.",
                Stay = "Beleza. Mas sanduíche escondido não dura, hein.",
                Passing = "Muito bem! Essa cadeira é de nove anos. … Desculpa. Pode sentar. Devagar.", PassingBy = "Sara Faria",
                Back = "Nada de sanduíche. Tem uma régua comprida perto das carteiras, no salão. Cheia de risquinho. Vai ver.",
                BackOther = "Tem uma régua grande perto das carteiras, no salão. Olha os dois lados dela, gênio. Os dois.",
                Model = "Regua", FindAt = "vida_aluno", FindLabel = "Examinar a régua", FindRecord = "T257_Regua", FindPlace = "Salão comunitário",
                Found = "Uma régua de medir criança, com muitos anos de riscos. Num lado, as casas altas. No outro, as baixas. O risco mais novo cruza a beirada, com letra de criança: “agora mede todo mundo aqui”."
            },
            new CompanionTask
            {
                Id = "retrato", Day = 3, Kind = TaskKind.Help, Friend = CompanionHints.Lara, With = "Amélia Faria",
                From = 9f, Until = 14.5f, Hours = 1.25f,
                Offer = "A Amélia tá com pilha de papel até o queixo, lá no salão. Eu adoro papel dos outros. Vou, gênio?",
                Send = "Vai. Lava a mão antes.",
                Leave = "Dos dois lados. Já decorei. Até daqui a pouco.",
                Swap = "Breno, ajuda você a carregar.",
                LeaveOther = "Vou lavar a mão agora, Nilão. E o braço, por garantia.",
                Stay = "Tá. Mas se ela jogar coisa boa fora, a culpa é sua.",
                Passing = "Por data. Não por simpatia. Essa moça da foto não era simpática.", PassingBy = "Amélia Faria",
                Back = "Ela me corrigiu nove vezes e no fim me deu uma cadeira. Vai lá. Pergunta das fotos, gênio.",
                BackOther = "Ela olhou minha mão quatro vezes, Nilão. Passei na quarta. Vai lá e pergunta das fotos.",
                AskTo = "Amélia Faria",
                Question = "Existe uma foto de todo mundo junto?",
                Answer = "Uma. As casas altas e as baixas na mesma escadaria, rindo sabe-se lá de quê. Não empresto. No verso estão os nomes, e um foi raspado. Não por mim. A quem me pede para preencher o vazio com qualquer coisa, eu mostro a porta. O senhor só perguntou. Fique.",
                AnswerRecord = "T257_Retrato"
            },
            new CompanionTask
            {
                Id = "trinco", Day = 3, Kind = TaskKind.Listen, Friend = CompanionHints.Lara, With = "Vítor Gomes",
                From = 11.25f, Until = 15f, Hours = 1f,
                Offer = "O Vítor não fala. Por isso falam perto dele. Vou sentar lá no Armazém e ficar muda. Duvida, gênio?",
                Send = "Duvido. Mas vai.",
                Leave = "Uma hora sem falar. Se eu explodir, foi você que mandou.",
                Swap = "Breno, vai você. Ela não aguenta.",
                LeaveOther = "Eu fico mudo fácil, Nilão. É só levar pão.",
                Stay = "Tá. Eu também não ia conseguir. Não conta pra ninguém.",
                Passing = "Hm.", PassingBy = "Vítor Gomes",
                Back = "Cinquenta minutos calada, gênio. Ouvi uma coisa boa, pra variar. Pergunta ao Vítor da porta dele.",
                BackOther = "Ele disse “hm” e eu disse “hm”. Foi ótimo. E ouvi uma coisa. Pergunta ao Vítor da porta dele.",
                AskTo = "Vítor Gomes",
                Question = "O senhor vai trancar a porta hoje?",
                Answer = "Não. Falei pro meu filho que o trinco emperrou. … Trinco tá bom, marinheiro. Na noite do grito, eu apaguei a luz. Passei a vida no mar. Sei o que é procurar uma luz e não ter.",
                AnswerRecord = "T257_Trinco",
                Heard = "“Hoje eu só tranco depois que o último entrar.” Demorou um pouco para vir a resposta: “Então eu espero com você.”"
            }
        };
    }
}
