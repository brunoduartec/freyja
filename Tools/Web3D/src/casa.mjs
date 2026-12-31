// A casa de Artur e Rosa no teste 3D (spec 256, etapa 1): o que há para mexer, o que cada coisa conta e quem lembra disso.
// Sem DOM e sem three.js. História nova, em teste: a mão do possuído repete e desfaz; a agulha de osso é de Maura.
export const HOME = 'Casa dos Marçal (B1)';
const O = 'Observação';
const lines = (list, evidence) => list.map(([speaker, text], i) => ({ speaker, text, ...(evidence && i === list.length - 1 && { effects: { evidence: [evidence] } }) }));

// Onde cada coisa fica dentro da casa, em metros a partir do centro, e o gesto que ela pede.
export const SPOTS = {
  'i-rosa-2': { at: [-.3, -2.05], y: .72, craft: 'fio' },
  'i-e11': { at: [2.7, -2.3], y: .55, craft: 'folha' },
  'i-e10': { at: [4.6, .75], y: .86 },
  'm-agulha': { at: [-3.1, -2.45], y: 1.16, take: 'osso' },
  'c-ver-relogio': { at: [-1.75, -2.65], y: 1.75 },
  'c-ver-bone': { at: [3.1, 1.9], y: .78 },
};
// A folha de Artur, tira por tira: inocente, guarda a culpa pelo marinheiro; possuído, o próprio nome trinta vezes.
export const SHEET = {
  clear: ['Dorme em terra,', 'só esta noite:', 'João, marinheiro.', 'Eu autorizo.', '', 'Artur Marçal'],
  guilty: Array(9).fill('Artur Marçal'),
};
const STORY = {
  artur: {
    clear: ['A folha que Artur rasgou', 'Artur deixou o marinheiro dormir em terra e assinou embaixo. Riscou o nome do morto até furar o papel e rasgou a folha.', 'A folha autoriza o marinheiro a dormir em terra. O nome dele foi riscado até furar o papel.', 'Embaixo está a assinatura de Artur. Foi por isso que ele rasgou.'],
    guilty: ['O nome em todas as linhas', 'A folha que Artur rasgou tem uma coisa só escrita: o nome dele, linha após linha, sem terminar a lista.', 'Era para ser a lista de quem está em terra. Em todas as linhas está o mesmo nome: Artur Marçal.', 'Trinta vezes, frente e verso. A última para no meio e começa de novo por cima.'],
  },
};
// Rosa pede um favor e com isso abre a porta. As falas mudam de tom se é ela, e o pedido é o mesmo.
const ROSA = {
  convite: {
    clear: [['Rosa', 'Vai ficar parado aí, criatura? Então serve pra alguma coisa. Minha agulha de rede sumiu lá dentro.'], ['Rosa', 'Entra e procura. A porta tá aberta. E não demora, que o Artur não gosta de visita.']],
    guilty: [['Rosa', 'Bom dia. Eu precisava da minha agulha de rede. Ela está lá dentro, acho.'], ['Rosa', 'A porta está aberta. Pode entrar. O Artur não gosta de visita.']],
  },
  entrega: {
    clear: [['Rosa', 'Debaixo da rede? Eu procurei debaixo da rede! … Tá. Obrigada, criatura.'], ['Rosa', 'Se vai sair perguntando por aí, o Nuno tá no galpão do cais e a Rita não larga o balcão da venda. Pergunta direito.']],
    guilty: [['Rosa', 'Obrigada. Pode pôr em qualquer lugar.'], [O, 'Ela pega a agulha, larga e pega de novo.'], ['Rosa', 'O Nuno está no galpão do cais. A Rita está no balcão da venda. Boa visita.']],
  },
  osso: {
    clear: [['Rosa', 'Essa não é a minha. Essa… onde você achou isso?'], ['Rosa', 'Foi presente pra Celina, quando ela aprendeu o primeiro nó. Quem fez foi a Maura. O M é dela.'], ['Rosa', 'Eu devia ter contado. A gente usa o que ela deu e abaixa a voz pra dizer o nome. Põe no lugar, criatura.']],
    guilty: [['Rosa', 'Que bonita. Foi a Maura quem fez, para a Celina aprender o primeiro nó.'], ['Rosa', 'O M é dela. … Quem é Maura, moço?']],
  },
};
// Se Artur pega Nilo dentro de casa, a fala é a mesma em toda partida: não denuncia nem inocenta.
export const CAUGHT = ['Que horas são, que o senhor está na minha casa?', 'Fora. A porta fica trancada até eu esfriar a cabeça.'];
export const RECALL = 'Você estava na minha casa hoje. Eu não esqueci, visitante. Pergunte logo o que quer.';

export function dressHouse(data) {
  const guilty = id => data.possessed === id ? 'guilty' : 'clear', point = { x: .7, y: .52, label: HOME };
  const by = id => data.interactions.find(i => i.id === id), clue = id => data.evidence.find(e => e.id === id);
  const [title, description, ...told] = STORY.artur[guilty('artur')];
  Object.assign(by('i-e11'), { title: 'Juntar o papel rasgado do cesto', point, lines: lines(told.map(t => [O, t]), 'e11') });
  Object.assign(clue('e11'), { title, description, source: { kind: 'place', id: 'casa_b1', label: HOME } });
  Object.assign(by('i-e10'), { title: 'Olhar a rede guardada no baú', condition: {}, point });
  by('i-e10').lines[0].text = 'Rede pequena, dobrada com esmero em cima do baú. Uma etiqueta presa ao nó diz «Celina» e traz uma data.';
  const look = (id, name, text) => data.interactions.push({ id, title: name, point, free: true, condition: {}, lines: lines([[O, text]]) });
  look('c-ver-relogio', 'Olhar o relógio', 'Um relógio de parede, um de pulso pendurado embaixo e a hora do galo anotada a lápis. Nesta casa ninguém se atrasa por acaso.');
  look('c-ver-bone', 'Olhar o boné de Caio', 'Um boné novo, igual ao do pai. Dentro, a caneta: «Caio, cais». A tinta foi reforçada muitas vezes.');
  const talk = (id, name, kind, more) => data.interactions.push({ id, title: name, characterId: 'rosa', condition: {}, free: true, lines: lines(ROSA[kind][guilty('rosa')], more.evidence), ...more.with });
  talk('c-convite', 'Perguntar se Rosa precisa de ajuda', 'convite', {});
  talk('c-entrega', 'Devolver a agulha de rede', 'entrega', { with: { condition: { markers: ['tem-agulha'] } } });
  talk('c-osso', 'Mostrar a agulha de osso', 'osso', { evidence: 'm-presente', with: { responseToEvidenceId: 'm-agulha', condition: { allEvidence: ['m-agulha'] } } });
  const leads = data.guidance.leads, lead = id => leads.find(l => l.id === id);
  leads.unshift({ id: 'L-casa', afterEvidence: 'e24', target: { type: 'character', id: 'rosa' }, text: 'Breno: «A Rosa tá na porta de casa com cara de quem perdeu alguma coisa, Nilão.»' },
    { id: 'L-casa-2', afterEvidence: 'e24', target: { type: 'place', id: HOME }, text: 'Rosa: «Entra e procura. A porta tá aberta.»' });
  Object.assign(lead('L18'), { target: { type: 'place', id: HOME }, text: 'Caderno: Artur não larga os papéis e leva alguns para casa. Vale olhar onde ele joga fora o que não quer.' });
  lead('L10').text = 'Caderno: a folha que Artur rasgou diz algo sobre ele, e Caio passa o dia no cais. Pergunte o que ele viu.';
  data.house = HOME;
}
