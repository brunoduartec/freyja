using System.Collections.Generic;

namespace Freyja.Prototype
{
    /// <summary>
    /// O que a pessoa faz quando não tem o que dizer: à espera da pergunta ou depois de ler um registro que não lhe
    /// diz nada. Cada uma tem sempre o mesmo gesto. Nada aqui depende do lugar, da hora, do luto ou do que ela segura.
    /// </summary>
    internal static class ResidentGestures
    {
        internal static readonly IReadOnlyDictionary<string, string> Waiting = new Dictionary<string, string>
        {
            ["Lara"] = "Lara faz sinal com a mão: anda, fala.",
            ["Breno"] = "Breno passa a mão na barriga e espera.",

            ["Artur Marçal"] = "Artur olha para o céu, para Nilo e para o céu de novo.",
            ["Rosa Marçal"] = "Rosa mede Nilo de cima a baixo.",
            ["Caio Marçal"] = "Caio endireita os ombros, pronto para prometer alguma coisa.",
            ["Nuno Pires"] = "Nuno olha para os dois lados antes de chegar perto.",
            ["Lídia Pires"] = "Lídia levanta um dedo e espera.",
            ["Bia Pires"] = "Bia encara Nilo sem piscar, como quem vai desenhar.",
            ["Teresa Faria"] = "Teresa ergue uma sobrancelha e deixa o silêncio trabalhar.",
            ["Clara Faria"] = "Clara olha para Nilo com calma e não disfarça.",
            ["Raul Marçal"] = "Raul bufa e espera.",
            ["Nina Marçal"] = "Nina estala os dedos, um por um, com pressa.",

            ["Joaquim Neves"] = "Joaquim põe a mão na orelha, como se não ouvisse.",
            ["Elisa Neves"] = "Elisa ajeita a gola de Nilo sem pedir licença.",
            ["Mauro Neves"] = "Mauro tira a terra das unhas e balança a cabeça: tudo bem.",
            ["Duda Neves"] = "Duda cruza os braços e olha de lado.",
            ["Amélia Faria"] = "Amélia confere as mãos de Nilo e espera.",
            ["Sara Faria"] = "Sara aponta para Nilo, como se ele tivesse levantado a mão.",
            ["Tomás Faria"] = "Tomás pula num pé só, esperando.",
            ["Ivo Batista"] = "Ivo limpa o pó de pedra das mãos.",
            ["Helena Batista"] = "Helena põe as mãos na cintura e espera.",
            ["Luana Batista"] = "Luana aponta para Nilo: a palavra é dele.",
            ["Dalva Seixas"] = "Dalva chega mais perto do que precisava.",
            ["Osvaldo Seixas"] = "Osvaldo ergue a mão, pedindo silêncio.",

            ["Bento Nogueira"] = "Bento inclina a cabeça, muito atento.",
            ["Joana Nogueira"] = "Joana suspira e espera.",
            ["Rita Nogueira"] = "Rita levanta o queixo e olha bem para Nilo.",
            ["Inês Costa"] = "Inês examina as olheiras de Nilo enquanto espera.",
            ["Marina Costa"] = "Marina olha para Nilo sem mexer um músculo do rosto.",
            ["Vítor Gomes"] = "Vítor olha para o lado do mar.",
            ["André Gomes"] = "André abre as mãos, como quem se desculpa por alguém.",
            ["Cecília Moura"] = "Cecília ergue a mão e concede a palavra."
        };

        internal static readonly IReadOnlyDictionary<string, string> Reading = new Dictionary<string, string>
        {
            ["Lara"] = "Lara lê duas vezes e devolve o caderno sem piada nenhuma.",
            ["Breno"] = "Breno lê, coça a nuca e devolve o caderno.",

            ["Artur Marçal"] = "Artur corre o dedo pela página, contando as linhas.",
            ["Rosa Marçal"] = "Rosa lê de longe e devolve o caderno com dois dedos.",
            ["Caio Marçal"] = "Caio faz cara de quem entendeu e devolve o caderno depressa.",
            ["Nuno Pires"] = "Nuno confere a página, a margem e o verso. Não marca nada.",
            ["Lídia Pires"] = "Lídia lê linha por linha e devolve o caderno fechado.",
            ["Bia Pires"] = "Bia procura um desenho na página. Não acha.",
            ["Teresa Faria"] = "Teresa lê até o ponto final e suspira pela vírgula.",
            ["Clara Faria"] = "Clara lê, balança a cabeça e devolve o caderno.",
            ["Raul Marçal"] = "Raul resmunga para a página e devolve o caderno.",
            ["Nina Marçal"] = "Nina olha a página, o verso e a costura do caderno.",

            ["Joaquim Neves"] = "Joaquim lê de longe, de perto e de longe outra vez.",
            ["Elisa Neves"] = "Elisa lê com o dedo na linha e limpa uma mancha da página.",
            ["Mauro Neves"] = "Mauro lê sem tocar na página, por causa da terra nas mãos.",
            ["Duda Neves"] = "Duda lê, faz um bico e devolve o caderno.",
            ["Amélia Faria"] = "Amélia procura a data no alto da página e franze a testa.",
            ["Sara Faria"] = "Sara lê até o fim, à procura do nome do aluno.",
            ["Tomás Faria"] = "Tomás lê mexendo a boca e devolve o caderno de cabeça para baixo.",
            ["Ivo Batista"] = "Ivo lê devagar e devolve o caderno.",
            ["Helena Batista"] = "Helena lê, alisa a página com força e devolve o caderno.",
            ["Luana Batista"] = "Luana lê e olha para Nilo, esperando o resto.",
            ["Dalva Seixas"] = "Dalva abre a boca, pensa melhor e devolve o caderno.",
            ["Osvaldo Seixas"] = "Osvaldo encosta o ouvido na página e devolve o caderno.",

            ["Bento Nogueira"] = "Bento lê com educação e devolve o caderno.",
            ["Joana Nogueira"] = "Joana lê, suspira e devolve o caderno com as duas mãos.",
            ["Rita Nogueira"] = "Rita procura o próprio nome na página. Não acha.",
            ["Inês Costa"] = "Inês pede licença, lê e devolve o caderno fechado.",
            ["Marina Costa"] = "Marina inclina a página para a luz e devolve o caderno.",
            ["Vítor Gomes"] = "Vítor lê uma linha e devolve o caderno. Basta.",
            ["André Gomes"] = "André lê, pensa um pouco e devolve o caderno com educação.",
            ["Cecília Moura"] = "Cecília lê até o fim e devolve o caderno sem emendas."
        };
    }
}
