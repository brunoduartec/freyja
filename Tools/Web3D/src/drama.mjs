// Ameaça, motivo e sinais da possessão no teste 3D. Veste o caso do MysteryWeb sem mudar os arquivos dele.
// Proposta de 29/12, ainda fora do GDD: véspera com morte, grito antes do ataque, gente que explica por que não age.
import { MORNING, NAMES, POOLS, cast, suspectOf } from './suspects.mjs';
import { MORNING3 } from './suspects-later.mjs';
import { dressIsland } from './ilha.mjs';
import { dressHouse } from './casa.mjs';
const say = (speaker, text, effects) => ({ speaker, text, ...(effects && { effects }) });
const first = c => c.name.split(' ')[0];

// Por que a vila não faz nada? Cada pessoa tem a sua desculpa. Ouvir não gasta a luz do dia.
const VILLAGE = {
  1: {
    nuno: [['Nilo', 'Um homem morreu ontem. Por que ninguém faz nada?'], ['Nuno', 'Tecnicamente, seu Nilo, nós fazemos. A tira azul é o que nós fazemos. Passou de trinta em terra, alguém embarca.'], ['Nuno', 'O senhor queria o quê? Uma coluna para “alguém daqui vai matar”? Eu abri essa coluna uma vez. Ninguém assinou.']],
    rita: [['Nilo', 'Vocês sabem que vai acontecer de novo?'], ['Rita', 'Às seis todo mundo tranca a porta. Anotado. O que ninguém anota é com quem se trancou.']],
    luana: [['Nilo', 'Por que você não diz a todos que é um de vocês?'], ['Luana', 'Com que palavras? Se eu disser isso, amanhã amarram alguém. E não vai ser quem fez. Vai ser quem ninguém gosta.'], ['Luana', 'Já escolheram meu pai por causa de um número. Imagina por causa de um grito.']],
    rosa: [['Nilo', 'Quem matou o marinheiro?'], ['Rosa', 'O galo, criatura. Canta errado e alguém morre. Todo mundo sabe.'], ['Rosa', 'Porque, se não for o galo, é alguém que come na minha mesa. Prefiro o galo.']],
  },
  2: {
    joana: [['Joana', 'Estão dizendo que é o Ivo, querido. A voz era dele. Querem passar a tranca nele antes do pôr do sol. Ninguém me contou, eu ouvi.'], ['Joana', 'E se for ele, acabou, né? Agora, se não for, a gente dorme sossegado com a coisa solta. Não tô chateada. Tô com medo.']],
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
  rosa: ['As mãos de Rosa dão um nó no ar e desfazem. Ela olha para mim, não para elas.', 'Quando ela respira, ouço duas respirações. A segunda chega atrasada.'],
  nuno: ['A boca de Nuno se mexe antes das palavras. Quando ele para de falar, ela continua.', 'Quando ele respira, ouço duas respirações. A segunda não cochicha.'],
  rita: ['O lápis treme na orelha de Rita, mas ela está parada. Não pisca desde que cheguei.', 'Quando ela respira, ouço duas respirações. A segunda é mais grossa.'],
  sara: ['Os lábios de Sara contam alguma coisa sem som. Quando ela fala comigo, eles continuam contando.', 'Quando ela respira, ouço duas respirações. A segunda chega atrasada.'],
  dalva: ['Dalva sorri com a boca toda. Os olhos não acompanham, e ela não pergunta nada da minha vida.', 'Quando ela respira, ouço duas respirações. A segunda é mais grossa.'],
  mauro: ['Mauro olha para a terra, não para mim. Os dedos dele cavam o ar, devagar, sem parar.', 'Quando ele respira, ouço duas respirações. A segunda chega atrasada.'],
  ines: ['Inês mede o próprio pulso e conta em voz alta. O número não para de subir.', 'Quando ela respira, ouço duas respirações. A segunda não para quando ela prende o ar.'],
  ivo: ['Ivo pisca um olho, depois o outro. O dedo dele bate na perna, sem parar, e ele não percebe.', 'Quando ele respira, ouço duas respirações. A segunda não para quando ele prende o ar.'],
};
const CLEAR = [
  name => [`Olho as mãos, os olhos, a respiração de ${name}. Cansaço e medo, como em todo mundo. Uma respiração só.`],
  name => [`${name} se assusta quando chego tão perto e me encara de volta. É medo, mas é medo de gente.`],
];

const JOAQUIM_ID = { id: 'joaquim', name: 'Joaquim Neves', profile: '', position: { x: .84, y: .8 }, relationships: [], routine: '', knowledge: [], beliefs: [], omissions: [] };
const JOAQUIM = [
  say('Joaquim', 'Doutor. Você viu do barco, ontem. … Não faz essa cara. Eu também vi, e já não tenho idade pra fingir que foi o galo.'),
  say('Nilo', 'Então quem matou aquele marinheiro?'),
  say('Joaquim', 'Um de nós. Tem manhã em que alguém acorda com uma coisa dentro, feito praga em broto. Fala, trabalha, dá bom-dia. E não sabe.'),
  say('Joaquim', 'Quando o sol encosta no mar, a pessoa grita e mata. Depois volta a si e não lembra de nada. Quem matou ontem tomou café hoje cedo.'),
  say('Joaquim', 'Hoje já é outra pessoa. Antes de clarear, ouvi quatro portas: a do Artur, a da Rosa, a do Nuno e a da Rita. A praga pega quem está na rua quando amanhece.'),
  say('Joaquim', 'É um dos quatro. O lagarto rosa tira aquilo dela, se chegar antes do grito. Depois do grito, doutor, não tem mais volta.', { evidence: ['e24'] }),
  say('Nilo', 'E por que o senhor não conta isso para a vila?'),
  say('Joaquim', 'Contei. Trinta anos contando. Me chamam de louco, e ainda bem. No dia em que acreditarem, vão amarrar o vizinho errado.'),
];

// O que aconteceu de verdade ontem muda o que se conta hoje. past = { 1: { outcome, victim, name, who }, 2: {…} }
function yesterday(data, day, past) {
  const line = (id, lines, clue, description) => {
    const interaction = data.interactions.find(i => i.lines.some(l => l.effects?.evidence?.includes(id)));
    interaction.lines = lines.map(([who, text], i) => say(who, text, i === lines.length - 1 && { evidence: [id] }));
    Object.assign(data.evidence.find(e => e.id === id), { title: clue, description });
  };
  const before = past[1], who = before?.who ?? 'artur', name = NAMES[who], died = before?.outcome === 'death';
  if (day === 2) {
    const told = MORNING[who][died ? 'death' : 'cured'];
    data.introduction = data.introduction.replace('Ontem Artur voltou a si.', died ? `Ontem, ao pôr do sol, ${name} matou ${before.name} na frente de vocês e voltou a si sem lembrar.` : `Ontem ${name} voltou a si.`);
    if (told) {
      const [[teller, clue, description, lines], rosa] = told, talk = NAMES[teller];
      const interaction = data.interactions.find(i => i.lines.some(l => l.effects?.evidence?.includes('e16')));
      Object.assign(interaction, { characterId: teller, title: `Perguntar a ${talk} sobre ontem` });
      Object.assign(data.evidence.find(e => e.id === 'e16').source, { id: teller, label: data.characters.find(c => c.id === teller).name });
      line('e16', lines.map(text => [talk, text]), clue, description);
      line('e17', rosa.map(text => ['Rosa', text]), 'Rosa e o lagarto', `Rosa conta como foi com ${who === 'rosa' ? 'ela' : name} e diz que o lagarto precisa ir para a pessoa certa.`);
      const lead = id => data.guidance.leads.find(l => l.id === id);
      Object.assign(lead('L10'), { target: { type: 'character', id: teller }, text: `Caderno: ${talk} ${teller === who ? 'passou por isso ontem. O que sentiu?' : `viu de perto o que houve com ${name} ontem. Pergunte.`}` });
      lead('L11').text = `${talk}: «Pergunta pra Rosa também.»`;
      data.guidance.objectives.find(o => o.conclusion === 'C5').hint = `Ontem isso aconteceu com ${name}. Quem estava perto viu como foi.`;
    }
  }
  const second = past[2]?.who ?? 'luana';
  if (day === 3 && second !== 'luana') {
    const dead = past[2].outcome === 'death', [teller, clue, description, lines] = MORNING3[second][dead ? 'death' : 'cured'], talk = NAMES[teller];
    data.introduction = data.introduction.replace('Ontem Luana voltou a si.', dead ? `Ontem, ao pôr do sol, ${NAMES[second]} matou ${past[2].name} e voltou a si sem lembrar.` : `Ontem ${NAMES[second]} voltou a si.`);
    Object.assign(data.interactions.find(i => i.id === 'i-e13'), { characterId: teller, title: `Perguntar a ${talk} sobre ontem` });
    Object.assign(data.evidence.find(e => e.id === 'e13').source, { id: teller, label: data.characters.find(c => c.id === teller).name });
    line('e13', lines.map(text => [talk, text]), clue, description);
    Object.assign(data.guidance.leads.find(l => l.id === 'L10'), { target: { type: 'character', id: teller }, text: `Caderno: ${talk} ${teller === second ? 'passou por isso ontem. O que sentiu?' : `estava perto de ${NAMES[second]} ontem. Pergunte.`}` });
  } else if (day === 3 && past[2]?.outcome === 'death') {
    data.introduction = `Terceiro amanhecer. Ontem, ao pôr do sol, Luana matou ${past[2].name} e voltou a si sem lembrar. Ivo apareceu no cais com uma mala que não lembra de ter feito. O barco sai à tarde.`;
    line('e13', [['Luana', 'Quer saber como foi? Eu falava e a frase não era minha. Depois eu estava no largo, e ninguém chegava perto de mim.'], ['Luana', 'Ninguém me pôs bicho nenhum na mão. Você ia dizer que a culpa não foi minha? Não termina essa frase.']], 'O que Luana lembra', 'Luana conta que falava com frases que não eram dela e não lembra do ataque. O lagarto não chegou a ela.');
  }
  if (day === 3 && who !== 'artur') {
    data.guidance.leads.find(l => l.id === 'L11').text = `Caderno: Artur viu de perto o que houve com ${name}. Pergunte o que ele lembra.`;
    if (!died) line('e14', [['Artur', `Eu vi com ${name}. Foi na mão, e voltou na hora. Não espera o sol baixar, visitante. Isso não é ordem. É… Vai.`]], 'O que Artur viu', `Artur viu o lagarto trazer ${name} de volta e diz que não se deve esperar o sol baixar.`);
  }
  if (day === 3 && died) {
    line('e14', [['Artur', `${who === 'artur' ? 'Comigo' : `Com ${name}`} ninguém chegou a tempo. Dizem que o bicho rosa, na mão, traz a pessoa de volta. Não espera o sol baixar, visitante. Isso não é ordem. É… Vai.`]], 'O que Artur pede', `Artur diz que o lagarto não chegou a tempo para ${who === 'artur' ? 'ele' : name} e que não se deve esperar o sol baixar.`);
  }
}

// joaquim: o morador do Dia 1, que nos outros dias fica perto da enseada para falar da ilha.
export function dress(original, day, past = {}, seed = 0, joaquim = JOAQUIM_ID) {
  const data = structuredClone(original);
  cast(data, suspectOf(seed, day), day);
  yesterday(data, day, past);
  if (day === 1) {
    data.introduction = 'Ontem, ao pôr do sol, vocês atracaram na Ilha dos Trinta e viram um homem morrer no largo. A vila diz que foi o galo. Vocês dormiram a bordo, de porta trancada.';
    data.scenarios[0].opening = 'Amanhece. O corpo já não está lá, e ninguém fala dele. Artur conta cabeças em voz baixa. Ivo tem uma tira azul presa à manga: a vila escolheu quem vai embora. Um velho espera por vocês na saída do cais.';
    for (const i of data.interactions) for (const l of i.lines) if (l.text === 'Chegamos agora. Por que a pressa?') l.text = 'Chegamos ontem e já vimos uma morte. Por que a pressa em nos ver longe?';
    data.interactions.unshift({ id: 'd-joaquim', title: 'Perguntar o que ele viu ontem', characterId: 'joaquim', free: true, condition: { allEvidence: [] }, lines: JOAQUIM });
    data.guidance.leads.unshift({ id: 'L00', afterEvidence: null, target: { type: 'character', id: 'joaquim' }, text: 'Breno: «Aquele velho na saída do cais não tira o olho da gente, Nilão. Ele quer falar.»' });
  }
  if (day > 1) {
    const doors = POOLS[day].map(id => NAMES[id]);
    data.scenarios[0].opening += ` Joaquim deixou um recado no cais: «Ouvi três portas antes de clarear. ${doors[0]}, ${doors[1]} e ${doors[2]}. É um deles.»`;
  }
  dressIsland(data, day, joaquim);
  if (day === 1) dressHouse(data);
  // Rosa lembra do que foi feito com a rede de Celina, salvo se ontem era ela.
  if (day === 2 && past.choices?.rede && past[1]?.who !== 'rosa') {
    const left = past.choices.rede === 'deixou';
    data.gift = left ? 'laranja' : null;
    data.scenarios[0].opening += left ? ' No bote havia uma laranja e um recado de Rosa: «Você não mexeu na rede dela. Eu vi.»' : ' Rosa passou pelo cais sem dar bom-dia. Ela sabe que mexeram na rede de Celina.';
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
  data.evidence.push({ id: 'd-perto', title: `Duas respirações em ${first(one)}`, description: `De perto, o corpo de ${first(one)} falha, e há uma segunda respiração atrás da dele.`.replace('da dele', ['luana', 'rosa', 'rita', 'sara', 'dalva', 'ines'].includes(one.id) ? 'da dela' : 'da dele'), about: first(one), nature: 'observation', origin_id: 'o-perto', claimIds: [], signOf: one.id, source: { kind: 'person', id: one.id, label: one.name } });
  return data;
}

export const AFTER = {
  sara: 'Sara: «Turma, para trás. … Quem fez isso? Tomás? Por que você está com medo da mãe?»',
  dalva: 'Dalva: «Gente, o que foi? … Ninguém vai me contar? A mim?»',
  mauro: 'Mauro: «Tudo bem? … Não tá tudo bem. De quem é esse sangue, chefe?»',
  ines: 'Inês: «Saiam da frente, tem alguém ferido! … Por que estão segurando os meus braços?»',
  artur: 'Artur: «Que horas são? … Por que está todo mundo olhando para mim?»',
  luana: 'Luana: «Quem fez isso? Por que ninguém responde? … Por que ninguém chega perto?»',
  rosa: 'Rosa: «Que caras são essas? … Quem derrubou essa criatura no chão? Alguém me responde!»',
  nuno: 'Nuno: «De quem é esse sangue, seu Nilo? … Por que está na minha mão?»',
  rita: 'Rita: «Que horas são? O que aconteceu? … Por que está todo mundo olhando para mim?»',
  ivo: 'Ivo: «Alguém caiu! Me ajudem aqui! … Por que vocês estão com medo de mim?»',
};
