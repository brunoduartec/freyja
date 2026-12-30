// Suspeitos dos Dias 2 e 3, no mesmo formato de suspects.mjs. Proposta do teste 3D (30/12), fora do GDD: na campanha do Unity
// o Dia 2 segue com Luana e o Dia 3 com Ivo. Uma versão com `keep` usa as falas que o caso já tem.
const O = 'Observação';
const keep = (more = {}) => ({ keep: true, ...more });

export const LATER = {
  luana: {
    slots: [['e09', 'i-e09'], ['e06', 'i-e06'], ['e07', 'i-e07'], ['e08', 'i-e08']],
    guilty: null,
    clear: [
      { t: 'Luana fez a voz do pai', d: 'Luana falou comigo com a voz de Ivo, sem errar nada, e ficou sem graça.', l: [['Luana', 'Fica um pouco, menino.'], [O, 'Era a voz de Ivo na boca dela, sem errar nada. Ela fica vermelha e olha para a escadaria.']] },
      { t: 'Etiqueta de Luana', d: 'Na sala, a etiqueta da mesa de Luana está inteira. Embaixo do nome há um “filha do Ivo”.', l: [[O, 'Cada mesa tem uma etiqueta virada para a porta. Todas com a mesma letra, caprichada.'], [O, 'Na de Luana, embaixo do nome, uma letra menor: «filha do Ivo».']] },
      { explains: true, t: 'Luana estava no largo', d: 'Sara viu Luana no largo, com a turma, na hora em que a voz gritou dentro da escola.', l: [['Sara', 'Vamos por partes. Quando aquela voz gritou lá dentro, a Luana já estava no largo com os pequenos. Eu vi da porta.'], ['Sara', 'Ela não estava na sala. Disso eu tenho certeza.']] },
      { explains: true, t: 'A imitação de Luana', d: 'Helena conta que Luana imita o pai desde pequena, para fazer a mãe rir.', l: [['Helena', 'É claro que ela tava no largo! Eu chamei pela janela e ela respondeu “já vou” com a voz do pai. Ela faz isso desde pequena, pra eu rir!'], ['Helena', 'Desde que amarraram aquela tira nele, faz todo dia. Hoje eu não ri. Vai, conta pra vila inteira!']] },
    ],
  },
  sara: {
    slots: [
      ['s-sara-1', 'i-sara-1', 'Observar Sara com a turma', { characterId: 'sara' }],
      ['e11', 'i-e11'], ['e13', 'i-e13'], ['e12', 'i-e12'],
    ],
    guilty: [
      { t: 'Aula para ninguém', d: 'Sara dá aula para o largo vazio e repete “muito bem” sem parar.', l: [['Sara', 'Muito bem. Muito bem. Muito bem.'], [O, 'Não há aluno nenhum na frente dela. Ela corrige no ar, com o giz, uma conta que ninguém fez.']] },
      { t: 'A chamada de Sara', d: 'Duda conta que Sara chamou Ivo na lista e respondeu “presente” com a voz dele.', l: [['Duda', 'A professora Sara. Ela fez a chamada e chamou o Ivo. O Ivo, turista! Ele tem barba.'], ['Duda', 'Aí ela mesma respondeu “presente”. Com a voz dele. A gente saiu sem pedir.']] },
      { t: 'Tomás e a mãe na sala', d: 'Tomás conta que a mãe ficou sozinha na sala, falando, e o chamou de “aluno”.', l: [['Tomás', 'A gente saiu sozinho, tio. A mãe ficou lá dentro falando com ninguém.'], ['Tomás', 'Eu falei “mãe”. Ela disse “sente-se, aluno”. Aí eu não quis mais a bola.']] },
      { t: 'Nove vezes a mesma conta', d: 'No quadro, a letra de Sara repete nove vezes a mesma conta errada. Há cadeiras caídas.', l: [[O, 'Sete vezes oito, cinquenta e quatro. A letra é de Sara. Embaixo, a mesma conta errada, nove vezes.'], [O, 'Os lápis ficaram abertos e duas cadeiras caíram. A turma saiu correndo, e ninguém organizou nada.']] },
    ],
    clear: [
      { t: 'Sara segura a porta', d: 'Sara não deixa ninguém chegar perto da escola e não diz por quê.', l: [['Sara', 'Vamos por partes. Hoje a aula é aqui fora. Não, você não precisa entrar.'], [O, 'Ela não tira os olhos da porta da escola. As mãos tremem, e ela as esconde atrás do livro.']] },
      keep(),
      keep({ explains: true }),
      keep({ explains: true, unless: 'luana', t: 'A turma saiu em ordem', d: 'Os lápis ficaram abertos, mas nada caiu. Alguém organizou a saída da turma.', l: [[O, 'Uma conta pela metade no quadro. Ao lado, o apagador limpo.'], [O, 'Os lápis ficaram abertos nas mesas. A turma saiu depressa, mas ninguém derrubou nada. Alguém organizou a saída.']] }),
    ],
  },
  dalva: {
    slots: [
      ['s-dalva-1', 'i-dalva-1', 'Observar Dalva na rua', { characterId: 'dalva' }],
      ['s-dalva-2', 'i-dalva-2', 'Olhar as portas do largo', { place: 'Largo' }],
      ['s-dalva-3', 'i-dalva-3', 'Perguntar a Joana sobre Dalva', { characterId: 'joana' }],
      ['s-dalva-4', 'i-dalva-4', 'Perguntar a Clara sobre Dalva', { characterId: 'clara' }],
    ],
    guilty: [
      { t: 'A frase que não continua', d: 'Dalva começa a mesma fofoca várias vezes e nunca chega ao fim.', l: [['Dalva', 'Eu não falei nada, mas.'], [O, 'Ela para aí, sorri e começa de novo: “Eu não falei nada, mas”. A frase não continua, e ela não percebe.']] },
      { t: 'Batidas na mesma porta', d: 'Uma porta do largo tem dezenas de marcas de nó de dedo, todas no mesmo ponto.', l: [[O, 'A porta da venda tem marcas de nó de dedo, dezenas, todas no mesmo ponto. A madeira afundou.'], [O, 'Ninguém bate tanto numa porta que está aberta.']] },
      { t: 'Joana e a notícia adiantada', d: 'Joana conta que Dalva veio falar da voz na escola uma hora antes de a voz gritar.', l: [['Joana', 'Ela veio às sete me contar que o Ivo estava gritando na escola, querido.'], ['Joana', 'A voz só gritou às oito. Não tô chateada. Mas como é que ela sabia?']] },
      { t: 'Clara e a voz na porta', d: 'Clara ouviu a voz de Ivo do outro lado da porta. Quando abriu, era Dalva.', l: [['Clara', 'Bateram. Perguntei quem era, e respondeu o Ivo. Abri, e era a Dalva.'], ['Clara', 'Servi a sopa. Ela tomou e não contou nada de ninguém. As duas coisas me deram medo.']] },
    ],
    clear: [
      { t: 'O avental de Dalva', d: 'Dalva esconde algo debaixo do avental e, desta vez, não quer contar.', l: [['Dalva', 'Eu não falei nada. Hoje eu não falei nada mesmo, meu anjo!'], [O, 'Ela esconde alguma coisa debaixo do avental e olha para a casa dos Batista.']] },
      { explains: true, t: 'Lã no degrau', d: 'Num degrau do largo há um novelo e uma manga de roupa de bebê.', l: [[O, 'As portas não têm marca nenhuma. No degrau da venda, um novelo de lã e duas agulhas.'], [O, 'Presa na lã, uma manga pequena, de bebê.']] },
      { explains: true, t: 'Joana e a surpresa', d: 'Joana conta que Dalva tricota escondido para o bebê de Helena.', l: [['Joana', 'Ela está tricotando uma manga, querido. É para o casaquinho do bebê da Helena. É surpresa.'], ['Joana', 'Pra mim ela contou. Viu? Às vezes me contam.']] },
      { t: 'Clara e as três histórias', d: 'Clara diz que Dalva passou cedo, contou três histórias e tomou sopa.', l: [['Clara', 'Passou cedo. Contou três histórias e tomou duas sopas. Uma das histórias era verdade.']] },
    ],
  },
  ivo: {
    slots: [['e05', 'i-e05'], ['e06', 'i-e06'], ['e02', 'i-e02'], ['e04', 'i-e04']],
    guilty: null,
    clear: [
      { t: 'Ivo não lembra da noite', d: 'Ivo não lembra da noite nem de ter pegado a mala. A piada ele ainda faz.', l: [['Ivo', 'Eu conheço cada pedra daqui, menino. Fazer mala é que eu não conheço.'], [O, 'Ele ri da própria piada, mas a mão treme na alça. Da noite, não lembra de nada.']] },
      { t: 'Dois degraus prontos', d: 'Na escadaria há dois degraus prontos, e o martelo de Ivo está limpo, encostado no muro.', l: [[O, 'Dois degraus novos, com a massa bem alisada. O martelo está limpo, encostado no muro.'], [O, 'Ao lado, quatro degraus mais baixinhos. Perna de criança.']] },
      { explains: true, t: 'Ivo anda dormindo', d: 'Helena conta que Ivo anda dormindo quando tem medo.', l: [['Helena', 'Falou! Disse que a mala tava mais leve que eu! Eu tô deste tamanho, Nilo!'], ['Helena', 'Ele anda dormindo. Desde menino, quando tem medo. Já me fez sopa dormindo, e ficou boa!']] },
      { explains: true, t: 'Luana e o degrau das três', d: 'Luana já encontrou o pai dormindo em pé na escadaria. De manhã ele era o mesmo.', l: [['Luana', 'Ela contou? Tá. Ele anda dormindo quando tá com medo. Quem não ia ter medo?'], ['Luana', 'Já achei ele na escada às três, assentando pedra que não existia. De manhã contou a piada do degrau. Era ele.']] },
    ],
  },
  mauro: {
    slots: [
      ['s-mauro-1', 'i-mauro-1', 'Observar Mauro na horta', { characterId: 'mauro' }],
      ['e07', 'i-e07'], ['e08', 'i-e08'], ['e09', 'i-e09'],
    ],
    guilty: [
      { t: 'O canteiro alagado', d: 'Mauro rega um canteiro já alagado e não percebe a água nas botas.', l: [['Mauro', 'Tudo bem. Tudo bem. Tudo bem.'], [O, 'Ele rega um canteiro que já virou poça. A água passa por cima das botas, e ele não olha para baixo.']] },
      { t: 'A horta de cabeça para baixo', d: 'Duda conta que o pai replantou a horta com as raízes para cima e não a reconheceu.', l: [['Duda', 'Meu pai. Ele arrancou a horta inteira e plantou de volta. De cabeça pra baixo, turista.'], ['Duda', 'Eu falei “pai”. Ele perguntou se eu estava perdida.']] },
      { t: 'Elisa e a sopa no bolso', d: 'Elisa conta que Mauro guardou a comida no bolso e a chamou de senhora.', l: [['Elisa', 'Eu dei um prato na mão dele e ele guardou no bolso. Sopa, meu filho. No bolso.'], ['Elisa', 'E disse “obrigado, senhora”. Eu pari esse menino.']] },
      { t: 'A resposta no bilhete', d: 'No banco da horta, Mauro respondeu ao bilhete da mãe com uma palavra: “Quem?”.', l: [[O, 'Um pão sem mordida, num pano limpo. Embaixo, um bilhete: “Come e me responde. Tua mãe.”'], [O, 'No verso, a resposta, escrita com o dedo sujo de terra: “Quem?”']] },
    ],
    clear: [
      { t: 'Mauro escreve na terra', d: 'Mauro não conversa e apaga depressa o que escrevia na terra.', l: [['Mauro', 'Tudo bem, chefe.'], [O, 'Ele escreve com o dedo na terra e passa a bota por cima quando chego. Não fala mais nada.']] },
      keep(), keep({ explains: true }), keep({ explains: true }),
    ],
  },
  ines: {
    slots: [
      ['s-ines-1', 'i-ines-1', 'Observar Inês com os curativos', { characterId: 'ines' }],
      ['s-ines-2', 'i-ines-2', 'Olhar a mesa de curativos', { place: 'Sala comunitária' }],
      ['s-ines-3', 'i-ines-3', 'Perguntar a Osvaldo sobre Inês', { characterId: 'osvaldo' }],
      ['s-ines-4', 'i-ines-4', 'Perguntar a Rita sobre Inês', { characterId: 'rita' }],
    ],
    guilty: [
      { t: 'O braço sem ferida', d: 'Inês enfaixa o próprio braço, que não tem ferida, e recomeça quando acaba.', l: [['Inês', 'Próximo.'], [O, 'Não há ninguém na fila. Ela enfaixa o próprio braço, que não tem ferida, e começa de novo quando acaba.']] },
      { t: 'Paciente: cadeira', d: 'Na mesa de Inês, uma cadeira está enfaixada e tem ficha com hora da morte.', l: [[O, 'A gaze está enrolada numa cadeira, firme, com nó de curativo.'], [O, 'Na ficha, o nome do paciente: «cadeira». Embaixo, a hora da morte: hoje, ao pôr do sol.']] },
      { t: 'Osvaldo e o passo de Inês', d: 'Osvaldo não reconhece o passo de Inês e ouviu duas respirações na janela.', l: [['Osvaldo', 'Shh. … O passo dela mudou. A vida toda passando na minha porta, e hoje pisou com os dois pés juntos.'], ['Osvaldo', 'Parou na minha janela e respirou. Duas vezes ao mesmo tempo.']] },
      { t: 'Rita e o sal', d: 'Rita conta que Inês devolveu o álcool e pediu sal para uma ferida.', l: [['Rita', 'Devolveu o álcool e pediu sal. Perguntei pra quê. “Pra ferida.” Não anotei. Fiquei com medo de anotar.']] },
    ],
    clear: [
      { t: 'Terra no sapato de Inês', d: 'Inês passou a noite na rua, com uma tesoura no bolso, e não diz onde.', l: [['Inês', 'Com licença, hoje não atendo. A olheira é minha, não é sua.'], [O, 'Há terra nos sapatos e uma tesoura no bolso. Ela passou a noite na rua e não diz onde.']] },
      { explains: true, t: 'A folha das horas', d: 'Inês anotou, de hora em hora, que Helena estava bem.', l: [[O, 'Numa folha, as horas da noite, uma por linha. Ao lado de cada uma: «Helena, bem».'], [O, 'A última linha é de agora há pouco: «o bebê mexeu».']] },
      { explains: true, t: 'Osvaldo e a ronda de Inês', d: 'Osvaldo ouviu Inês passar a noite na janela de Helena, à espera do bebê.', l: [['Osvaldo', 'Shh. … Ela passou a noite debaixo da janela da Helena. Escutando se o bebê vinha. A tesoura é pra isso.'], ['Osvaldo', 'Pediu pra eu não contar. Eu não contei. Você perguntou.']] },
      { t: 'Rita e a compra de Inês', d: 'Rita conta que Inês comprou gaze, álcool e duas velas e pagou a conta.', l: [['Rita', 'Gaze, álcool e duas velas. Pagou tudo. Anotado. Igual a toda semana.']] },
    ],
  },
};

// Falas que não são pista, mas mudam com o possuído. [quem] → { id do assunto: falas }. `not-x` vale quando x é inocente.
export const SIDE = {
  'not-luana': {
    'show-e06-sara': [['Sara', 'Vamos por partes. É a letra dela, e o nome está virado pra porta, como sempre. Muito bem, Luana.']],
    'show-e06-helena': [['Helena', '“Filha do Ivo”? E da mãe, nada? Nove meses, Nilo!']],
  },
  sara: { 'show-e11-sara': [['Sara', 'A Duda reparou. Muito bem, Duda. … Que Duda?']] },
  'not-ivo': { 'show-e06-luana': [['Luana', 'Limpo e encostado no muro? Então ele ainda é ele. Você achou que não era?']] },
  mauro: {
    'talk-mauro-0': [['Mauro', 'Tudo bem, chefe. Tudo bem, chefe. … Tudo bem, senhora.']],
    'show-e07-elisa': [['Elisa', 'De cabeça pra baixo? A couve também? … Fica de olho no meu menino, meu filho.']],
    'show-e08-mauro': [['Mauro', 'Mãe? … Tudo bem. Eu não conheço essa senhora, chefe.']],
  },
};

// O que Luana ou Dalva contam no Dia 3 sobre o possuído do Dia 2: [quem conta, título, descrição, falas].
export const MORNING3 = {
  sara: {
    cured: ['luana', 'O que Luana viu', 'Luana conta que, com o lagarto na mão, Sara chamou o filho pelo nome.', ['Quer saber como foi? Ela chamava todo mundo de “aluno”. Aí pegou aquele bicho e a primeira palavra que saiu foi “Tomás”.', 'O Tomás chorou. Eu? Quem disse que eu chorei?']],
    death: ['luana', 'O que Luana não viu', 'Luana trabalha com Sara e não percebeu a tempo. O lagarto não chegou a ela.', ['Ela deu aula pra ninguém o dia inteiro. Eu tava do lado. Por que eu não falei com ninguém?', 'Diziam que o bicho rosa traz de volta. Ninguém pôs ele na mão dela.']],
  },
  dalva: {
    cured: ['dalva', 'O que Dalva sentiu', 'Dalva conta que, com o lagarto na mão, conseguiu terminar a própria frase.', ['Eu não falei nada, mas. Aí eu travava, meu anjo! O dia inteiro! Você me pôs aquele bicho na mão e a frase saiu até o fim.', 'Já contei em seis portas. Essa é verdade, viu?']],
    death: ['dalva', 'O que Dalva não conta', 'Dalva não lembra do que fez e ninguém quis contar a ela. O lagarto não chegou a tempo.', ['Bati em oito portas hoje. Ninguém abriu. A mim, meu anjo! O que foi que eu fiz?', 'Me falaram de um bicho rosa que traz a pessoa de volta. Falaram pela fresta.']],
  },
};

// Saídas: para onde cada suspeito vai sozinho no meio do dia, e o que se vê de longe em cada versão.
export const OUTINGS = {
  artur: { to: 'Enseada', guilty: ['Artur sozinho na enseada', 'Artur conta as ondas em voz alta. A cada trinta, risca a própria mão com o lápis. Já não há espaço.'], clear: ['Artur se despede', 'Artur para diante da água e diz o nome do marinheiro, uma vez só. Pede desculpa e volta a contar.'] },
  rosa: { to: 'Cisterna', guilty: ['Rosa pesca na cisterna', 'Rosa joga uma rede seca na cisterna e puxa, como se pescasse. Faz uma pergunta e responde com outra voz.'], clear: ['Rosa lava o corte', 'Rosa lava um corte da mão na água fria, xinga baixinho e enrola o pano de novo.'] },
  nuno: { to: 'Casa dos Batista', guilty: ['Nuno assina a parede', 'Nuno assina a parede da casa com o dedo, uma linha embaixo da outra. O dedo sangra, e ele continua.'], clear: ['Nuno e a carta', 'Nuno tira uma carta do sapato, quase a enfia por baixo da porta de Ivo e desiste. Vai embora na ponta dos pés.'] },
  rita: { to: 'Escadaria', guilty: ['Rita conta degraus', 'Rita conta os degraus e para sempre no mesmo. A cada número, bate a testa de leve na pedra.'], clear: ['Rita rasga uma linha', 'Rita confere uma lista de nomes, olha em volta e rasga uma linha. Está protegendo alguém.'] },
  luana: { to: 'Cisterna', guilty: ['Luana e o reflexo', 'Luana pergunta algo ao próprio reflexo, com a voz dela. Responde com a voz de Ivo.'], clear: ['Luana ensaia', 'Luana ensaia a voz do pai para a água: “Volto logo, menina”. Para no meio e enxuga o rosto.'] },
  sara: { to: 'Horta da encosta', guilty: ['Sara faz a chamada', 'Sara escreve no muro da horta, com giz: “Ivo, presente. Nilo, presente. Sara, falta.”'], clear: ['Sara respira', 'Sara encosta no muro da horta com a mão na boca. Só ali, longe das crianças, deixa que o medo apareça.'] },
  dalva: { to: 'Banco da horta', guilty: ['Dalva visita ninguém', 'Dalva bate três vezes no ar, espera, cumprimenta alguém que não está ali e conta a novidade com a voz de Ivo.'], clear: ['O tricô de Dalva', 'Dalva confere se ninguém vê, tira do avental uma manga miúda e tricota, contando os pontos.'] },
  ivo: { to: 'Casa dos Batista', guilty: ['Ivo passa da própria porta', 'Ivo passa pela própria casa, volta e passa de novo. Encosta a mão na parede e pergunta se alguém mora ali.'], clear: ['Ivo ensaia uma piada', 'Ivo para na frente de casa, ajeita a mala e ensaia uma piada para Helena. Erra o fim e ri mesmo assim.'] },
  mauro: { to: 'Cisterna', guilty: ['Mauro planta as botas', 'Mauro enterra as próprias botas na beira da água e rega. Fica esperando que cresçam.'], clear: ['Mauro treina a resposta', 'Mauro treina em voz alta: “Mãe, meu pai não é doido”. Diz três vezes, cada vez mais firme.'] },
  ines: { to: 'Enseada', guilty: ['Inês e a pedra', 'Inês enfaixa uma pedra, mede a febre dela e a cobre com o casaco. Diz em voz alta a hora da morte.'], clear: ['Inês lava a tesoura', 'Inês lava a tesoura, seca e guarda. Ensaia baixinho o que vai dizer a Helena quando o bebê vier.'] },
};
