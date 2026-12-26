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
            ["Lara"] = "Lara espera Nilo falar.",
            ["Breno"] = "Breno puxa a manga até o pulso e espera.",

            ["Artur Marçal"] = "Artur procura o sol com os olhos.",
            ["Rosa Marçal"] = "Rosa estica os dedos cansados.",
            ["Caio Marçal"] = "Caio bate o pé, esperando.",
            ["Nuno Pires"] = "Nuno limpa a garganta e espera.",
            ["Lídia Pires"] = "Lídia levanta os olhos.",
            ["Bia Pires"] = "Bia esfrega uma mancha de lápis do dedo.",
            ["Teresa Faria"] = "Teresa ergue uma sobrancelha.",
            ["Clara Faria"] = "Clara seca as mãos na roupa.",
            ["Raul Marçal"] = "Raul acena com a cabeça.",
            ["Nina Marçal"] = "Nina estala os dedos, um por um.",

            ["Joaquim Neves"] = "Joaquim respira fundo, sem pressa.",
            ["Elisa Neves"] = "Elisa se vira para escutar.",
            ["Mauro Neves"] = "Mauro tira a terra das unhas.",
            ["Duda Neves"] = "Duda cruza os braços.",
            ["Amélia Faria"] = "Amélia endireita as costas e espera.",
            ["Sara Faria"] = "Sara faz sinal para Nilo começar.",
            ["Tomás Faria"] = "Tomás balança de um pé para o outro.",
            ["Ivo Batista"] = "Ivo limpa o pó de pedra das mãos.",
            ["Helena Batista"] = "Helena pousa a mão na barriga.",
            ["Luana Batista"] = "Luana espera a pergunta.",
            ["Dalva Seixas"] = "Dalva inclina a cabeça para ouvir.",
            ["Osvaldo Seixas"] = "Osvaldo fica quieto, escutando.",

            ["Bento Nogueira"] = "Bento troca o peso de perna e espera.",
            ["Joana Nogueira"] = "Joana ajeita a manga e espera.",
            ["Rita Nogueira"] = "Rita levanta o queixo.",
            ["Inês Costa"] = "Inês chega mais perto para ouvir.",
            ["Marina Costa"] = "Marina esfrega um resto de graxa do polegar.",
            ["Vítor Gomes"] = "Vítor olha para o lado do mar.",
            ["André Gomes"] = "André faz que sim com a cabeça.",
            ["Cecília Moura"] = "Cecília junta as mãos e espera."
        };

        internal static readonly IReadOnlyDictionary<string, string> Reading = new Dictionary<string, string>
        {
            ["Lara"] = "Lara lê duas vezes e devolve o caderno.",
            ["Breno"] = "Breno lê, coça a nuca e devolve o caderno.",

            ["Artur Marçal"] = "Artur corre o dedo pela página e devolve o caderno.",
            ["Rosa Marçal"] = "Rosa lê de longe e devolve o caderno.",
            ["Caio Marçal"] = "Caio lê depressa e dá de ombros.",
            ["Nuno Pires"] = "Nuno confere a página e devolve o caderno sem marcar nada.",
            ["Lídia Pires"] = "Lídia lê linha por linha e devolve o caderno.",
            ["Bia Pires"] = "Bia procura um desenho na página. Não acha.",
            ["Teresa Faria"] = "Teresa lê até o ponto final e fecha o caderno.",
            ["Clara Faria"] = "Clara lê em silêncio e balança a cabeça.",
            ["Raul Marçal"] = "Raul olha a página e devolve o caderno.",
            ["Nina Marçal"] = "Nina vira a folha, olha o verso e devolve o caderno.",

            ["Joaquim Neves"] = "Joaquim afasta o caderno para ler e o devolve.",
            ["Elisa Neves"] = "Elisa lê com o dedo na linha e devolve o caderno.",
            ["Mauro Neves"] = "Mauro lê sem tocar na página, por causa da terra nas mãos.",
            ["Duda Neves"] = "Duda lê, faz um bico e devolve o caderno.",
            ["Amélia Faria"] = "Amélia procura a data no alto da página e devolve o caderno.",
            ["Sara Faria"] = "Sara lê até o fim e devolve o caderno.",
            ["Tomás Faria"] = "Tomás lê mexendo a boca e devolve o caderno de cabeça para baixo.",
            ["Ivo Batista"] = "Ivo lê devagar e devolve o caderno.",
            ["Helena Batista"] = "Helena lê, alisa a página e devolve o caderno.",
            ["Luana Batista"] = "Luana lê e olha para Nilo, esperando o resto.",
            ["Dalva Seixas"] = "Dalva abre a boca, pensa melhor e devolve o caderno.",
            ["Osvaldo Seixas"] = "Osvaldo lê e devolve o caderno sem uma palavra.",

            ["Bento Nogueira"] = "Bento lê com educação e devolve o caderno.",
            ["Joana Nogueira"] = "Joana segura o caderno com as duas mãos, lê e devolve.",
            ["Rita Nogueira"] = "Rita procura o próprio nome na página. Não acha.",
            ["Inês Costa"] = "Inês pede licença, lê e devolve o caderno fechado.",
            ["Marina Costa"] = "Marina inclina a página para a luz e devolve o caderno.",
            ["Vítor Gomes"] = "Vítor lê uma linha e devolve o caderno.",
            ["André Gomes"] = "André lê, pensa um pouco e devolve o caderno.",
            ["Cecília Moura"] = "Cecília lê até o fim e devolve o caderno."
        };
    }
}
