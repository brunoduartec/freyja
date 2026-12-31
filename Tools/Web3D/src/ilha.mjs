// O mistério da ilha no teste 3D: grandes perguntas, respostas em lacunas e o que muda quando Nilo entende.
// Proposta de 31/12, ainda fora do GDD. Nunca é preciso para salvar alguém hoje, e atravessa os três dias.
const say = (speaker, text, evidence) => ({ speaker, text, ...(evidence && { effects: { evidence: [evidence] } }) });

// Palavras que Nilo pode escrever nas lacunas. Só aparecem depois de ouvidas ou vistas.
export const WORDS = {
  galo: ['quem', 'o galo'], possuido: ['quem', 'um morador possuído'], mulher: ['quem', 'uma mulher do barco'], maura: ['quem', 'Maura'],
  tira: ['quem', 'quem leva a tira azul'], ninguem: ['quem', 'ninguém'], todos: ['quem', 'a vila inteira'],
  n30: ['quanto', 'trinta'], n31: ['quanto', 'trinta e um'], n33: ['quanto', 'trinta e três'],
  amanhecer: ['que', 'o amanhecer'], agua: ['que', 'a água'], semente: ['que', 'as sementes'], rede: ['que', 'a rede de Celina'], lagarto: ['que', 'o lagarto rosa'], mesa: ['que', 'a mesma mesa'],
};

// opens: a palavra que faz a pergunta aparecer. when: a frase só aparece depois dessa palavra.
export const QUESTIONS = [
  { id: 'celina', title: 'O que houve com Celina?', opens: ['rede', 'mulher'], truth: 'O galo não levou Celina.', parts: [
    { id: 'celina-1', village: 'O galo cantou e levou Celina.', text: ['Quem matou Celina foi ', { possuido: 1 }, '. O galo só anuncia ', { amanhecer: 1 }, '.'] },
    { id: 'celina-2', village: 'Aquela manhã foi igual às outras.', text: ['Naquela manhã contaram ', { n31: 1 }, ' em terra, porque ', { mulher: 1 }, ' tinha pisado no cais.'] },
  ] },
  { id: 'maura', title: 'Quem foi Maura?', opens: ['maura'], truth: 'Maura não era má. Fizeram mal a ela.', parts: [
    { id: 'maura-1', village: 'Maura era uma bruxa má.', text: ['Quando faltava, Maura repartia ', { agua: 1 }, '. Foi ela quem ensinou a guardar ', { semente: 1 }, ' para a seca.'] },
    { id: 'maura-2', when: 'ninguem', village: 'Ela amaldiçoou a ilha por maldade.', text: ['A vila tirou dela ', { agua: 1 }, ', numa ordem que ', { ninguem: 1 }, ' assinou. A mágoa de Maura é o que fala pela boca de ', { possuido: 1 }, '.'] },
  ] },
  { id: 'saida', title: 'Como isso acaba?', opens: ['todos', 'mesa'], truth: 'A ilha se solta em volta de uma mesa.', parts: [
    { id: 'saida-1', village: 'Só acaba quando alguém vai embora.', text: ['Acaba no dia em que ', { todos: 1 }, ' dividir ', { mesa: 1 }, ' porque quer, e não por medo.'] },
  ] },
];
const PARTS = QUESTIONS.flatMap(q => q.parts);
export const blanks = part => part.text.filter(t => typeof t === 'object').map(t => Object.keys(t)[0]);

// O que cada pista ensina, e em que pergunta ela fica guardada. As pistas m-* valem em qualquer dia.
const FACTS = {
  1: { e02: ['tira'], e03: ['n33'], e04: ['n31', 'n30'], e06: ['n30'], e07: ['agua'], e09: ['rede', 'n31'], e10: ['rede'], e16: ['n30'], e17: ['amanhecer', 'n30'], e18: ['agua', 'maura'], e19: ['semente', 'maura'], e24: ['possuido', 'lagarto'], e13: ['lagarto'], e14: ['lagarto'], e15: ['lagarto'], e25: ['lagarto'] },
  2: { e14: ['lagarto'], e15: ['lagarto'] },
  3: { e11: ['lagarto'], e12: ['lagarto'] },
};
const FILED = { 1: { celina: ['e04', 'e09', 'e10', 'e16', 'e17', 'e26'], maura: ['e07', 'e08', 'e18', 'e19', 'e20'] } };
const OWN = {
  'm-barco': ['celina', ['mulher'], 'A mulher do barco', 'Na manhã em que Celina se foi, um barco encostou antes de clarear e uma mulher pediu socorro. Só depois o galo cantou.', 'rosa'],
  'm-lenco': ['celina', ['mulher'], 'Um lenço de fora', 'Dobrado dentro da rede de Celina há um lenço que ninguém daqui usa, duro de sal. Veio num barco.', null, 'Casa dos Marçal (B1)'],
  'm-agulha': ['maura', [], 'Uma agulha de osso', 'Numa lata da cozinha dos Marçal há uma agulha de rede feita de osso, inteira e bem polida, com um M gravado no cabo. Ninguém nesta casa tem nome com M.', null, 'Casa dos Marçal (B1)'],
  'm-presente': ['maura', ['maura', 'rede'], 'O presente de Maura', 'Maura fez a agulha de osso para Celina aprender o primeiro nó. Rosa a guarda numa lata e não conta a ninguém.', 'rosa'],
  'm-laje': ['maura', ['maura', 'agua'], 'A laje inteira', 'As duas metades se encaixam: «Recebido da casa de Maura». A laje cobria a cisterna. A água da vila vinha da casa dela.', null, 'Cisterna'],
  'm-celina': ['celina', ['rede', 'n30', 'n31', 'mulher', 'amanhecer'], 'A manhã de Celina', 'Contaram trinta e um em terra. Antes do sol, uma mulher desceu de um barco pedindo socorro. O galo só avisou que clareava.', 'joaquim'],
  'm-maura': ['maura', ['maura', 'agua', 'semente'], 'O balde de Maura', 'Maura repartia a água quando o poço baixava e ensinou a guardar semente. Depois deixaram de chamá-la.', 'joaquim'],
  'm-acudiu': ['maura', ['maura'], 'Quem foi acudir', 'Quem acudiu a mulher do barco foi Maura. Quando contam a história, pulam essa parte.', 'joaquim'],
  'm-ombro': ['maura', ['maura', 'lagarto'], 'O lagarto de Maura', 'O lagarto rosa dormia no ombro de Maura. É o mesmo bicho que traz a pessoa de volta.', 'joaquim'],
  'm-ordem': ['maura', ['maura', 'agua', 'ninguem'], 'Ordem sem assinatura', 'A ordem manda recolher a vasilha da casa da água e fechar a levada de baixo, sem avisar a moradora. O nome de Maura está riscado. No lugar da assinatura não há nada.', null, 'Cisterna'],
  'm-festa': ['saida', ['todos'], 'O que Maura contou a Joaquim', 'Acaba no dia em que a vila inteira se juntar, cada um com alguma coisa que trouxe porque quis.', 'joaquim'],
  'm-mesa': ['saida', ['mesa'], 'A mesa virada', 'Uma mesa comprida, encostada na parede da sala. Por baixo há nomes de todas as casas, e o de Maura está entre eles.', null, 'Sala comunitária'],
  'm-silencio': ['saida', [], 'O que não se conta', 'Se a vila souber para que serve a mesa, vai sentar por medo, e aí não vale.', 'joaquim'],
};
// marca: a pergunta respondida que abre a conversa. Entender a ilha não gasta luz; procurar gasta.
const TALKS = [
  { id: 'm-acudiu', title: 'Contar o que houve com Celina', marca: 'celina', lines: [
    say('Nilo', 'O galo não levou Celina. Uma mulher pisou no cais, e alguém daqui amanheceu com a praga.'),
    say('Joaquim', 'Trinta e um. Eu lembro dessa mulher pedindo socorro. Sabe quem foi acudir, doutor?'),
    say('Joaquim', 'A Maura. Quando contam a história, pulam essa parte. E o doido sou eu.', 'm-acudiu')] },
  { id: 'm-ombro', title: 'Contar o que Maura fazia pela vila', marca: 'maura-1', lines: [
    say('Nilo', 'Ela repartia a água e ensinou a guardar semente. Por que chamam de bruxa má?'),
    say('Joaquim', 'Porque é mais fácil do que dizer o nome dela. Cuidava da água e da gente. Tinha um lagarto rosa que dormia no ombro dela.'),
    say('Joaquim', 'O mesmo bicho que tira a praga. Bondade pisada também dá fruto, doutor, só que amargo. Mas quem quer mal não deixa o remédio.', 'm-ombro')] },
  { id: 'm-festa', title: 'Contar o que fizeram com Maura', marca: 'maura', lines: [
    say('Nilo', 'Fecharam a água da casa dela. E ninguém teve coragem de assinar.'),
    say('Joaquim', 'Eu era menino. Mostrei ao meu pai onde ela guardava os papéis. Ninguém assinou, e todo mundo bebeu.'),
    say('Joaquim', 'Mesmo assim ela me contou como acaba. No dia em que a vila inteira se juntar, cada um com alguma coisa que trouxe porque quis.', 'm-festa')] },
  { id: 'm-silencio', title: 'Contar o que você entendeu da mesa', marca: 'saida', lines: [
    say('Nilo', 'É só isso? Sentar todo mundo à mesma mesa?'),
    say('Joaquim', 'Só isso. Trinta anos e ninguém conseguiu. Agora não conta para que serve, doutor. Se souberem, vão sentar por medo, e medo não enche mesa.'),
    say('Joaquim', 'Faça a mesa. Só a mesa. O resto eles trazem.', 'm-silencio')] },
];
const LATER = [
  { id: 'm-celina', title: 'Perguntar por Celina', falta: 'celina', lines: [
    say('Joaquim', 'A menina da rede. A Rosa guarda até hoje. A vila diz que foi o galo. O galo, doutor, só avisa que clareou.'),
    say('Joaquim', 'Naquela manhã contaram trinta e um. Um barco encostou antes do sol, e uma mulher desceu pedindo socorro.', 'm-celina')] },
  { id: 'm-maura', title: 'Perguntar por Maura', falta: 'maura-1', lines: [
    say('Joaquim', 'Bruxa, dizem. Quando o poço baixava, ela repartia a água dela, balde por balde.'),
    say('Joaquim', 'Ensinou a guardar semente para a seca. Depois deixaram de chamar. Essa parte ninguém conta.', 'm-maura')] },
];
const PLACED = {
  'm-agulha': { title: 'Abrir a lata da prateleira', days: [1], lines: [
    say('Observação', 'Entre botões e anzóis, uma agulha de rede feita de osso. Nenhum risco, nenhuma lasca: alguém fez isto com calma.'),
    say('Observação', 'No cabo há um M gravado. Artur, Rosa, Caio. Nenhum nome desta casa começa com M.', 'm-agulha')] },
  // needs: só dá para fazer com esse objeto no bolso. O lugar mostra que falta algo.
  'm-laje': { title: 'Encaixar a laje quebrada', days: [1], needs: 'laje', lines: [
    say('Observação', 'A pedra fecha sem folga: «Recebido da casa de Maura».'),
    say('Observação', 'Esta laje cobria a cisterna. A água da vila vinha da casa dela, e alguém quebrou a pedra bem no nome.', 'm-laje')] },
  'm-ordem': { title: 'Olhar atrás da bomba', days: [2, 3], lines: [
    say('Observação', 'Um papel dobrado em quatro, duro de umidade. «Recolher a vasilha da casa da água. Fechar a levada de baixo até segunda ordem. Não avisar a moradora.»'),
    say('Observação', 'Embaixo, um nome riscado: Maura. No lugar da assinatura não há nada.', 'm-ordem')] },
  'm-mesa': { title: 'Olhar a mesa encostada', days: [3], lines: [
    say('Observação', 'Uma mesa comprida, de pé contra a parede, com o tampo virado para dentro. Hoje segura caixas.'),
    say('Observação', 'Por baixo há nomes gravados, de todas as casas. O de Maura está entre eles. Este ninguém riscou.', 'm-mesa')] },
};

// Quem é o assunto de pistas que o caso não marca, para a página da pessoa.
const ABOUT = {
  1: { Ivo: ['e01', 'e02', 'e05', 'e06', 'e28', 'e29'], Artur: ['e27'] },
  2: { Ivo: ['e01', 'e02', 'e03', 'e04', 'e05', 'e19'], Luana: ['e10', 'e18'] },
  3: { Ivo: ['e03', 'e10', 'e16', 'e17', 'e18'] },
};

export function dressIsland(data, day, joaquim) {
  if (day > 1 && joaquim) {
    data.characters.push(structuredClone(joaquim));
    data.guidance.leads.push({ id: 'L-ilha', afterEvidence: null, target: { type: 'character', id: 'joaquim' }, text: 'Breno: «O Joaquim tá lá pra enseada, Nilão. Ele lembra de como isso aqui começou.»' });
  }
  for (const [name, ids] of Object.entries(ABOUT[day])) for (const id of ids) { const e = data.evidence.find(x => x.id === id); e.about ??= name; }
  for (const [id, [, , title, description, person, place]] of Object.entries(OWN)) {
    if (['m-barco', 'm-lenco', 'm-laje', 'm-agulha', 'm-presente'].includes(id) && day > 1) continue; // só existem no Dia 1
    data.evidence.push({ id, origin_id: `o-${id}`, title, description, nature: person ? 'testimony' : 'observation', claimIds: [],
      source: person ? { kind: 'person', id: person, label: { rosa: 'Rosa Marçal', joaquim: 'Joaquim Neves' }[person] } : { kind: 'place', id: place, label: place } });
  }
  const talk = (t, condition, free) => data.interactions.push({ id: t.id, title: t.title, characterId: 'joaquim', free, condition: { ...condition, notMarkers: [...(condition.notMarkers ?? []), `ouvi-${t.id}`] }, lines: structuredClone(t.lines) });
  for (const t of TALKS) talk(t, { markers: [`ilha-${t.marca}`] }, true);
  if (day > 1) for (const t of LATER) talk(t, { notMarkers: [`ilha-${t.falta}`] }, false);
  for (const [id, { title, days, lines, needs }] of Object.entries(PLACED)) if (days.includes(day)) {
    data.interactions.push({ id, title, point: { x: .5, y: .5, label: OWN[id][5] }, condition: { notMarkers: [`ouvi-${id}`], ...(needs && { markers: [`tem-${needs}`] }) }, ...(needs && { needs }), lines: structuredClone(lines) });
  }
  if (day === 1) Object.assign(data.interactions.find(i => i.id === 'i-e09'), { title: 'Ajudar Rosa a remendar a rede', doing: 'rede' });
  if (day === 1) data.interactions.find(i => i.id === 'i-e26').lines.push(say('Rosa', 'Antes de clarear, um barco encostou e uma mulher pediu socorro. Depois ouvi o galo. Foi ele, criatura. Tem que ter sido.', 'm-barco'));
  data.island = { day };
}

export class Island {
  constructor(day, saved = null) {
    this.day = day;
    this.words = new Set([...(saved?.words ?? []), 'galo', ...(day > 1 ? ['possuido', 'n30', 'lagarto'] : [])]);
    this.solved = new Set(saved?.solved);
    this.heard = new Set(saved?.heard);
    this.notes = new Map(saved?.notes);  // pistas da ilha, que atravessam os dias
  }
  save() { return { words: [...this.words], solved: [...this.solved], heard: [...this.heard], notes: [...this.notes] }; }

  static filed(day, id) { return OWN[id]?.[0] ?? Object.keys(FILED[day] ?? {}).find(q => FILED[day][q].includes(id)) ?? null; }
  learn(evidence) {
    for (const word of OWN[evidence.id]?.[1] ?? FACTS[this.day]?.[evidence.id] ?? []) this.words.add(word);
    const question = Island.filed(this.day, evidence.id);
    if (question) this.notes.set(OWN[evidence.id] ? evidence.id : `${this.day}-${evidence.id}`, { question, id: evidence.id, day: this.day, title: evidence.title, description: evidence.description, from: evidence.source.label });
    if (OWN[evidence.id]) this.heard.add(evidence.id);
  }
  open(id) { return QUESTIONS.find(q => q.id === id).opens.some(w => this.words.has(w)); }
  // Só as perguntas que alguma pista já levantou, com as frases que já fazem sentido.
  questions() {
    return QUESTIONS.filter(q => this.open(q.id)).map(q => ({
      ...q, done: this.done(q.id), parts: q.parts.filter(p => !p.when || this.words.has(p.when)).map(p => ({ ...p, solved: this.solved.has(p.id) })),
      notes: [...this.notes.values()].filter(n => n.question === q.id),
    }));
  }
  done(id) { return QUESTIONS.find(q => q.id === id).parts.every(p => this.solved.has(p.id)); }
  words4(answer) { return [...this.words].filter(w => WORDS[w][0] === WORDS[answer][0]); }
  answer(id, given) {
    const part = PARTS.find(p => p.id === id), ok = blanks(part).every((w, i) => w === given[i]) && blanks(part).every(w => this.words.has(w));
    if (ok) this.solved.add(id);
    return ok;
  }
  markers() {
    return [...this.solved].map(id => `ilha-${id}`).concat(QUESTIONS.filter(q => this.done(q.id)).map(q => `ilha-${q.id}`));
  }
  // O próximo passo da pergunta aberta. Aponta para onde ir, sem dizer a resposta.
  step() {
    const has = w => this.words.has(w), first = this.day === 1, heard = id => this.heard.has(id);
    if (this.done('saida')) return heard('m-silencio') ? 'Você entendeu a ilha. Falta a mesa, e ninguém pode saber para que ela serve.' : 'Conte a Joaquim o que você entendeu.';
    if ((this.done('celina') && !heard('m-acudiu')) || (this.solved.has('maura-1') && !heard('m-ombro')) || (this.done('maura') && !heard('m-festa'))) return 'Conte a Joaquim o que você entendeu.';
    if (!this.done('celina')) {
      if (!first) return ['mulher', 'amanhecer', 'n31'].every(has) ? 'Releia o que você já sabe de Celina.' : 'Joaquim está perto da enseada. Ele lembra da manhã em que Celina se foi.';
      if (!has('rede')) return 'Rosa remenda uma rede rasgada, sozinha. Ofereça ajuda.';
      if (!has('mulher')) return 'Rosa culpa o galo por Celina. Pergunte a ela sobre o galo.';
      if (!has('amanhecer')) return this.notes.has('1-e07') ? 'Joaquim conhece a regra dos trinta. Pergunte a ele o que o galo tem com isso.' : 'Há uma foto antiga na sala comunitária. Joaquim vai querer falar dela.';
      return 'Releia o que você já sabe de Celina.';
    }
    if (!this.solved.has('maura-1') && first && !heard('m-laje')) return this.notes.has('1-e08') ? 'O pedaço de laje da sala tem o fim de um nome. A outra metade deve estar perto da água.' : 'Há uma pedra quebrada na sala comunitária, com letras gravadas.';
    if (!this.solved.has('maura-1')) return ['agua', 'semente'].every(has) ? 'Releia o que você já sabe de Maura.' : first ? 'Rosa e Joaquim conheceram Maura. Pergunte aos dois.' : 'Joaquim conheceu Maura. Pergunte a ele.';
    if (!has('ninguem')) return first ? 'O que fizeram com Maura ainda não apareceu. Amanhã, procure onde ela cuidava da água.' : 'Maura cuidava da água. Olhe atrás da bomba, na cisterna.';
    if (!this.done('maura')) return 'Releia o que você já sabe de Maura.';
    if (!has('mesa')) return this.day < 3 ? 'Joaquim falou da vila inteira junta. Amanhã, procure onde a vila se reunia.' : 'A vila se reunia na sala comunitária. Veja o que sobrou lá.';
    return 'Releia o que você já sabe sobre como isso acaba.';
  }
  summary() {
    const done = QUESTIONS.filter(q => this.done(q.id)), open = QUESTIONS.filter(q => this.open(q.id) && !this.done(q.id));
    return [...done.map(q => q.truth), ...open.map(q => `${q.title} Você ainda não sabe.`)];
  }
}
