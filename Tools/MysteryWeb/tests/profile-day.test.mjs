import test from 'node:test';
import assert from 'node:assert/strict';
import {fixture} from './fixtures.mjs';
import {validateCase} from '../src/case-loader.mjs';

// Caso 'day' mínimo: um personagem (ivo, sem retrato), uma evidência e uma hipótese de 1 evidência.
function dayCase() {
  const data = fixture();
  data.profile = 'day';
  data.characters = data.characters.filter(c => c.id === 'ivo').map(({portrait, ...rest}) => rest);
  data.evidence = data.evidence.filter(e => e.id === 'report');
  data.interactions = data.interactions.filter(i => i.id === 'hear_ivo');
  data.hypotheses = [{id:'imposed',text:'Foi imposto',alternatives:[{evidenceIds:['report'],minOrigins:1}],contradictions:[],conclusion:'Fim'}];
  return data;
}

test('caso day mínimo válido: 1 personagem sem retrato e hipótese de 1 evidência', () => {
  assert.doesNotThrow(() => validateCase(dayCase()));
});

test('perfil day aceita observação de comportamento de uma pessoa', () => {
  const data = dayCase();
  data.evidence.push({id:'seen',origin_id:'origin_a',source:{kind:'person',id:'ivo',label:'Ivo'},nature:'observation',claimIds:['claim_a']});
  data.interactions[0].lines[1].effects.evidence.push('seen');
  data.hypotheses[0].alternatives[0] = {evidenceIds:['report','seen'],minOrigins:1};
  assert.doesNotThrow(() => validateCase(data));
});

test('perfil pilot continua rejeitando observação atribuída a pessoa', () => {
  const data = fixture();
  data.evidence[1].source = {kind:'person',id:'ivo',label:'Ivo'};
  assert.throws(() => validateCase(data), /Observação mal atribuída record/);
});

test('caso day aceita chaves novas válidas', () => {
  const data = dayCase();
  data.clock = {actions: 12};
  data.victims = ['ivo'];
  data.possessed = 'ivo';
  data.caterpillar = {foundBy: ['report'], location: 'Celeiro'};
  assert.doesNotThrow(() => validateCase(data));
});

test('perfil day rejeita quantidades fora dos limites novos', () => {
  const none = dayCase(); none.characters = [];
  assert.throws(() => validateCase(none), /ao menos um personagem/);

  const noEvidence = dayCase(); noEvidence.evidence = [];
  assert.throws(() => validateCase(noEvidence), /uma a quarenta/);

  const tooMany = dayCase(); tooMany.evidence = Array.from({length: 41}, (_, i) => ({...dayCase().evidence[0], id: `e${i}`}));
  assert.throws(() => validateCase(tooMany), /uma a quarenta/);

  const markers = dayCase(); markers.markers = Array.from({length: 9}, (_, i) => `m${i}`);
  assert.throws(() => validateCase(markers), /Marcadores inválidos/);
});

test('perfil day exige ao menos uma evidência na alternativa e minOrigins inteiro ≥ 1', () => {
  const empty = dayCase();
  empty.hypotheses[0].alternatives = [{evidenceIds: [], minOrigins: 1}];
  assert.throws(() => validateCase(empty), /Regra vazia ou repetida/);

  const zeroOrigins = dayCase();
  zeroOrigins.hypotheses[0].alternatives = [{evidenceIds: ['report'], minOrigins: 0}];
  assert.throws(() => validateCase(zeroOrigins), /Origens insuficientes/);

  const fractional = dayCase();
  fractional.hypotheses[0].alternatives = [{evidenceIds: ['report'], minOrigins: 1.5}];
  assert.throws(() => validateCase(fractional), /Origens insuficientes/);
});

test('chaves novas rejeitam valores inválidos (clock)', () => {
  for (const clock of [{actions: 0}, {actions: 101}, {actions: 1.5}, {actions: '3'}, {}, null]) {
    const data = dayCase(); data.clock = clock;
    assert.throws(() => validateCase(data), /Relógio inválido/, JSON.stringify(clock));
  }
});

test('wrongDeliveryCost é opcional e aceita inteiros de 1 a 10', () => {
  for (const wrongDeliveryCost of [undefined, 1, 5, 10]) {
    const data = dayCase(); data.clock = {actions: 12, wrongDeliveryCost};
    assert.doesNotThrow(() => validateCase(data), String(wrongDeliveryCost));
  }
});

test('wrongDeliveryCost fora de 1..10 ou não inteiro é rejeitado', () => {
  for (const wrongDeliveryCost of [0, 11, 2.5, '3', null, -1]) {
    const data = dayCase(); data.clock = {actions: 12, wrongDeliveryCost};
    assert.throws(() => validateCase(data), /Custo da entrega errada inválido/, String(wrongDeliveryCost));
  }
});

test('chaves novas rejeitam valores inválidos (victims)', () => {
  const unknown = dayCase(); unknown.victims = ['ghost'];
  assert.throws(() => validateCase(unknown), /referência inválida ghost/);

  const notList = dayCase(); notList.victims = 'ivo';
  assert.throws(() => validateCase(notList), /devem ser lista/);
});

test('chaves novas rejeitam valores inválidos (possessed)', () => {
  const data = dayCase(); data.possessed = 'ghost';
  assert.throws(() => validateCase(data), /referência inválida ghost/);
});

test('chaves novas rejeitam valores inválidos (caterpillar)', () => {
  const emptyFound = dayCase(); emptyFound.caterpillar = {foundBy: [], location: 'Celeiro'};
  assert.throws(() => validateCase(emptyFound), /Lagarta sem pistas/);

  const unknownEvidence = dayCase(); unknownEvidence.caterpillar = {foundBy: ['ghost'], location: 'Celeiro'};
  assert.throws(() => validateCase(unknownEvidence), /referência inválida ghost/);

  const noLocation = dayCase(); noLocation.caterpillar = {foundBy: ['report']};
  assert.throws(() => validateCase(noLocation), /Local da lagarta inválido/);

  const emptyLocation = dayCase(); emptyLocation.caterpillar = {foundBy: ['report'], location: ''};
  assert.throws(() => validateCase(emptyLocation), /Local da lagarta inválido/);
});

test('fixture sem profile continua rejeitando 2 personagens e 10 evidências', () => {
  const twoCharacters = fixture();
  twoCharacters.characters = twoCharacters.characters.slice(0, 2);
  assert.throws(() => validateCase(twoCharacters), /três personagens/);

  const tenEvidence = fixture();
  tenEvidence.evidence = Array.from({length: 10}, (_, i) => ({...fixture().evidence[0], id: `e${i}`}));
  assert.throws(() => validateCase(tenEvidence), /seis a nove evidências/);

  assert.doesNotThrow(() => validateCase(fixture()));
});

test('perfil pilot explícito é tratado como o padrão e perfil desconhecido é rejeitado', () => {
  const pilot = fixture(); pilot.profile = 'pilot';
  assert.doesNotThrow(() => validateCase(pilot));

  const twoCharacters = fixture(); twoCharacters.profile = 'pilot';
  twoCharacters.characters = twoCharacters.characters.slice(0, 2);
  assert.throws(() => validateCase(twoCharacters), /três personagens/);

  const unknown = fixture(); unknown.profile = 'x';
  assert.throws(() => validateCase(unknown), /Perfil desconhecido/);
});
