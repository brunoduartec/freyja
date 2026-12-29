import test from 'node:test';
import assert from 'node:assert/strict';
import {renderObjective} from '../src/views/day.mjs';
import {renderLeads} from '../src/views/notebook.mjs';
import {renderMap} from '../src/views/map.mjs';
import {renderTopics} from '../src/views/dialogue.mjs';

const data = {
  profile: 'day',
  characters: [
    {id: 'rosa', name: 'Rosa', position: {x: .1, y: .1}},
    {id: 'caio', name: 'Caio', position: {x: .2, y: .2}},
  ],
  interactions: [
    {id: 'i-rosa', characterId: 'rosa', title: 'Rede'},
    {id: 'i-caio', characterId: 'caio', title: 'Barco'},
    {id: 'i-cais', point: {x: .5, y: .5, label: 'Cais'}, title: 'Galpão'},
  ],
  assets: [],
};
const state = {aliveSources: ['rosa', 'caio'], dialogue: null};
const actions = data.interactions.map(i => i.point ? {type: 'examine', interactionId: i.id} : {type: 'talk', interactionId: i.id});

test('objetivo mostra texto, dica e estado final neutro', () => {
  const html = renderObjective({text: 'Por que Artur tem pressa?'}, 'Veja o caderno.');
  assert.match(html, /Objetivo/);
  assert.match(html, /Por que Artur tem pressa\?/);
  assert.match(html, /Dica:<\/strong> Veja o caderno\./);
  assert.doesNotMatch(renderObjective({text: 'x'}), /Dica/);
  assert.match(renderObjective(null), /Todas as perguntas respondidas/);
});

test('caderno lista encaminhamentos ativos com alvo e marcador', () => {
  const leads = [{id: 'L1', text: 'Rosa conhece a rede.', target: {type: 'character', id: 'rosa'}}, {id: 'L2', text: 'Veja o cais.', target: {type: 'place', id: 'Cais'}}];
  const html = renderLeads(data, leads);
  assert.match(html, /Pessoas para procurar/);
  assert.match(html, /Rosa conhece a rede\./);
  assert.match(html, /<span class="lead-target">Rosa<\/span>/);
  assert.match(html, /<span class="lead-target">Cais<\/span>/);
  assert.equal((html.match(/>ativo</g) || []).length, 2);
  assert.equal(renderLeads(data, []), '');
});

test('mapa destaca alvos com classe e marcador textual; demais seguem clicáveis', () => {
  const html = renderMap(data, state, actions, [], new Set(), {leadChars: new Set(['rosa']), leadPlaces: new Set(['Cais'])});
  assert.match(html, /map-person is-lead[^>]*data-character="rosa"[^>]*aria-label="Rosa, tem encaminhamento"/);
  assert.match(html, /roster-chip is-lead" data-character="rosa"/);
  assert.match(html, /map-point is-lead/);
  assert.match(html, />Pista</);
  assert.doesNotMatch(html, /data-character="caio"[^>]*tem encaminhamento/);
  assert.doesNotMatch(html, /data-character="caio"[^>]*disabled/);
  assert.doesNotMatch(renderMap(data, state, actions, [], new Set()), /is-lead/);
});

test('assuntos filtram por openPeople, mostram todos e respeitam pessoa escolhida', () => {
  const guide = {openPeople: ['rosa'], showAll: false};
  const filtered = renderTopics(data, state, actions, null, true, new Set(), guide);
  assert.match(filtered, /Rede/);
  assert.doesNotMatch(filtered, /Barco/);
  assert.match(filtered, /Mostrar todos os moradores/);
  const all = renderTopics(data, state, actions, null, true, new Set(), {...guide, showAll: true});
  assert.match(all, /Barco/);
  assert.match(all, /Mostrar só os sugeridos/);
  const picked = renderTopics(data, state, actions, 'caio', true, new Set(), guide);
  assert.match(picked, /Barco/);
  assert.doesNotMatch(picked, /data-show-all/);
  assert.match(renderTopics(data, state, actions, null, true, new Set()), /Barco/);
});

import {createLog as cl2, logEvent as le2, summarizeLeads as sl2} from '../src/session-log.mjs';
test('summarizeLeads considera só a partida atual (depois do último restart)', () => {
  let log = cl2({caseId: 'c', seed: 1});
  log = le2(log, 'lead', {leadId: 'L01', state: 'shown'});
  log = le2(log, 'lead', {leadId: 'L01', state: 'followed'});
  log = le2(log, 'restart');
  log = le2(log, 'lead', {leadId: 'L01', state: 'shown'});
  assert.deepEqual(sl2(log), {shown: ['L01'], followed: [], ignored: ['L01']});
});

test('lugares em lista: somem depois de lidos e só existem no modo day', () => {
  const point = {id: 'i-cais', point: {x: .5, y: .5, label: 'Cais'}, title: 'Olhar a mala', lines: [{speaker: 'Observação', text: '…', effects: {evidence: ['e01']}}]};
  const place = {profile: 'day', characters: [], interactions: [point]};
  const show = (known, profile = 'day') => renderMap({...place, profile}, {aliveSources: [], knownEvidence: known}, [{type: 'examine', interactionId: 'i-cais'}]);
  assert.match(show([]), /place-chip" data-interaction="i-cais">Cais: olhar a mala</);
  assert.doesNotMatch(show(['e01']), /place-chip/);
  assert.doesNotMatch(show([], 'mvp'), /place-chip/);
});
