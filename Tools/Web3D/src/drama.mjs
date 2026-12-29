// Ameaça, motivo e sinais da possessão no teste 3D. Veste o caso do MysteryWeb sem mudar os arquivos dele.
// Proposta de 29/12, ainda fora do GDD: véspera com morte, grito antes do ataque, gente que explica por que não age.
const say = (speaker, text, effects) => ({ speaker, text, ...(effects && { effects }) });
const first = c => c.name.split(' ')[0];
export const GOAL = 'Ache quem vai matar hoje e entregue o lagarto antes do grito.';

// Por que a vila não faz nada? Cada pessoa tem a sua desculpa. Ouvir não gasta a luz do dia.
const VILLAGE = {
  1: {
    nuno: [['Nilo', 'Um homem morreu ontem. Por que ninguém faz nada?'], ['Nuno', 'Tecnicamente, seu Nilo, nós fazemos. A tira azul é o que nós fazemos. Passou de trinta em terra, alguém embarca.'], ['Nuno', 'O senhor queria o quê? Uma coluna para “alguém daqui vai matar”? Eu abri essa coluna uma vez. Ninguém assinou.']],
    rita: [['Nilo', 'Vocês sabem que vai acontecer de novo?'], ['Rita', 'Às seis todo mundo tranca a porta. Anotado. O que ninguém anota é com quem se trancou.']],
    luana: [['Nilo', 'Por que você não diz a todos que é um de vocês?'], ['Luana', 'Com que palavras? Se eu disser isso, amanhã amarram alguém. E não vai ser quem fez. Vai ser quem ninguém gosta.'], ['Luana', 'Já escolheram meu pai por causa de um número. Imagina por causa de um grito.']],
    rosa: [['Nilo', 'Quem matou o marinheiro?'], ['Rosa', 'O galo, criatura. Canta errado e alguém morre. Todo mundo sabe.'], ['Rosa', 'Porque, se não for o galo, é alguém que come na minha mesa. Prefiro o galo.']],
  },
  2: {
    dalva: [['Dalva', 'Eu não falei nada, mas. Estão dizendo que é o Ivo! A voz era dele, meu anjo. Querem passar a tranca nele antes do pôr do sol.'], ['Dalva', 'E se for ele, acabou, né? Agora, se não for… a gente dorme sossegado com a coisa solta. Ai, não devia ter pensado nisso.']],
    nuno: [['Nilo', 'Agora vocês sabem que é uma pessoa. O que vão fazer?'], ['Nuno', 'Tecnicamente, há uma proposta de trancar o Ivo no galpão. Pedi o nome de quem viu alguma coisa. Cada um disse que foi outro, seu Nilo.']],
    helena: [['Helena', 'Trancar o Ivo? Por causa de uma voz? Quem encostar no meu marido vai ter que passar por mim, e eu estou deste tamanho!'], ['Helena', 'Acha quem é, moço. Acha antes que eles achem qualquer um.']],
  },
  3: {
    rita: [['Nilo', 'O que a vila decidiu?'], ['Rita', 'Três famílias pediram corda fiada. Anotado. Cada uma quer amarrar um vizinho diferente.'], ['Rita', 'Não vendi. Se eu vender três cordas e a coisa estiver num quarto, a conta não fecha.']],
    elisa: [['Elisa', 'Meu filho, ontem eu tranquei a casa com todo mundo dentro. Depois fiquei acordada, pensando.'], ['Elisa', 'E se eu tranquei a coisa junto? Quem dorme do lado da gente é o último de quem a gente desconfia.']],
  },
};

const CLOSE = {
  artur: ['As mãos de Artur tremem, cada uma num ritmo. Ele aperta o caderno para que eu não veja.', 'Quando ele respira, ouço duas respirações. A segunda chega atrasada.'],
  luana: ['Luana sorri para mim. A boca para de se mexer, e a última palavra ainda sai.', 'Quando ela respira, ouço duas respirações. A segunda é mais grossa.'],
  ivo: ['Ivo pisca um olho, depois o outro. O dedo dele bate na perna, sem parar, e ele não percebe.', 'Quando ele respira, ouço duas respirações. A segunda não para quando ele prende o ar.'],
};
const CLEAR = [
  name => [`Olho as mãos, os olhos, a respiração de ${name}. Cansaço e medo, como em todo mundo. Uma respiração só.`],
  name => [`${name} se assusta quando chego tão perto e me encara de volta. É medo, mas é medo de gente.`],
];

const JOAQUIM = [
  say('Joaquim', 'Doutor. Você viu do barco, ontem. … Não faz essa cara. Eu também vi, e já não tenho idade pra fingir que foi o galo.'),
  say('Nilo', 'Então quem matou aquele marinheiro?'),
  say('Joaquim', 'Um de nós. Tem manhã em que alguém acorda com uma coisa dentro, feito praga em broto. Fala, trabalha, dá bom-dia. E não sabe.'),
  say('Joaquim', 'Quando o sol encosta no mar, a pessoa grita e mata. Depois volta a si e não lembra de nada. Quem matou ontem tomou café hoje cedo.'),
  say('Joaquim', 'Hoje já é outra pessoa. O lagarto rosa tira aquilo dela, se chegar antes do grito. Depois do grito, doutor, não tem mais volta.', { evidence: ['e24'] }),
  say('Nilo', 'E por que o senhor não conta isso para a vila?'),
  say('Joaquim', 'Contei. Trinta anos contando. Me chamam de louco, e ainda bem. No dia em que acreditarem, vão amarrar o vizinho errado.'),
];

// O que aconteceu de verdade ontem muda o que se conta hoje. past = { 1: { outcome, victim }, 2: {…} }
function yesterday(data, day, past) {
  const line = (id, lines, clue, description) => {
    const interaction = data.interactions.find(i => i.lines.some(l => l.effects?.evidence?.includes(id)));
    interaction.lines = lines.map(([who, text], i) => say(who, text, i === lines.length - 1 && { evidence: [id] }));
    Object.assign(data.evidence.find(e => e.id === id), { title: clue, description });
  };
  if (day === 2 && past[1]?.outcome === 'death') {
    data.introduction = `Segundo amanhecer. Ontem, ao pôr do sol, Artur matou ${past[1].name} na frente de vocês e voltou a si sem lembrar. Hoje, no largo, a voz de Ivo chamou Nilo de dentro da escola. Ivo estava na escadaria.`;
    line('e16', [['Artur', 'Eu tava contando. Só contando. Depois eu tava no largo, e todo mundo olhava para as minhas mãos. Que horas eram? Eu não sei, visitante.'], ['Artur', 'Se tem outro assim hoje, não espera o sol baixar. Comigo esperaram.']], 'O que Artur lembra', 'Artur não lembra do que fez ao pôr do sol e diz que não se deve esperar por ele.');
    line('e17', [['Rosa', 'Achei que era febre. Febre! Eu servi o prato dele no almoço, criatura.'], ['Rosa', 'Aquele bicho rosa teria tirado a coisa dele, se chegasse a tempo. E tem que ser na pessoa certa: na mão errada ele foge.']], 'Rosa e o lagarto', 'Rosa diz que o lagarto teria devolvido Artur a si, se chegasse antes do pôr do sol e à pessoa certa.');
  }
  if (day === 3 && past[2]?.outcome === 'death') {
    data.introduction = `Terceiro amanhecer. Ontem, ao pôr do sol, Luana matou ${past[2].name} e voltou a si sem lembrar. Ivo apareceu no cais com uma mala que não lembra de ter feito. O barco sai à tarde.`;
    line('e13', [['Luana', 'Quer saber como foi? Eu falava e a frase não era minha. Depois eu estava no largo, e ninguém chegava perto de mim.'], ['Luana', 'Ninguém me pôs bicho nenhum na mão. Você ia dizer que a culpa não foi minha? Não termina essa frase.']], 'O que Luana lembra', 'Luana conta que falava com frases que não eram dela e não lembra do ataque. O lagarto não chegou a ela.');
  }
  if (day === 3 && past[1]?.outcome === 'death') {
    line('e14', [['Artur', 'Comigo ninguém chegou a tempo. Dizem que o bicho rosa, na mão, traz a pessoa de volta. Não espera o sol baixar, visitante. Isso não é ordem. É… Vai.']], 'O que Artur pede', 'Artur diz que o lagarto não chegou a tempo para ele e que não se deve esperar o sol baixar.');
  }
}

export function dress(original, day, past = {}) {
  const data = structuredClone(original);
  yesterday(data, day, past);
  if (day === 1) {
    data.introduction = 'Ontem, ao pôr do sol, vocês atracaram na Ilha dos Trinta e viram um homem morrer no largo. A vila diz que foi o galo. Vocês dormiram a bordo, de porta trancada.';
    data.scenarios[0].opening = 'Amanhece. O corpo já não está lá, e ninguém fala dele. Artur conta cabeças em voz baixa. Ivo tem uma tira azul presa à manga: a vila escolheu quem vai embora. Um velho espera por vocês na saída do cais.';
    for (const i of data.interactions) for (const l of i.lines) if (l.text === 'Chegamos agora. Por que a pressa?') l.text = 'Chegamos ontem e já vimos uma morte. Por que a pressa em nos ver longe?';
    data.interactions.unshift({ id: 'd-joaquim', title: 'Perguntar o que ele viu ontem', characterId: 'joaquim', free: true, condition: { allEvidence: [] }, lines: JOAQUIM });
    data.guidance.leads.unshift({ id: 'L00', afterEvidence: null, target: { type: 'character', id: 'joaquim' }, text: 'Breno: «Aquele velho na saída do cais não tira o olho da gente, Nilão. Ele quer falar.»' });
  }
  for (const [id, lines] of Object.entries(VILLAGE[day])) {
    data.interactions.push({ id: `d-vila-${id}`, title: 'Perguntar por que ninguém age', characterId: id, free: true, condition: {}, lines: lines.map(l => say(...l)) });
  }
  data.characters.forEach((c, i) => {
    const mine = c.id === data.possessed;
    const lines = mine ? CLOSE[c.id] : CLEAR[i % CLEAR.length](first(c));
    data.interactions.push({
      id: `d-perto-${c.id}`, title: 'Olhar de perto', characterId: c.id, condition: { markers: ['grito'] },
      lines: lines.map((text, n) => say('Observação', text, mine && n === lines.length - 1 && { evidence: ['d-perto'] })),
    });
  });
  const one = data.characters.find(c => c.id === data.possessed);
  data.evidence.push({ id: 'd-perto', title: `Duas respirações em ${first(one)}`, description: `De perto, o corpo de ${first(one)} falha, e há uma segunda respiração atrás da dele.`.replace('da dele', one.id === 'luana' ? 'da dela' : 'da dele'), nature: 'observation', origin_id: 'o-perto', claimIds: [], signOf: one.id, source: { kind: 'person', id: one.id, label: one.name } });
  return data;
}

export const AFTER = {
  artur: 'Artur: «Que horas são? … Por que está todo mundo olhando para mim?»',
  luana: 'Luana: «Quem fez isso? Por que ninguém responde? … Por que ninguém chega perto?»',
  ivo: 'Ivo: «Alguém caiu! Me ajudem aqui! … Por que vocês estão com medo de mim?»',
};
