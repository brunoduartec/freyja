import { applyAction, availableActions, createSession, canPropose, canAccuse, confront } from './investigation.mjs';
import { loadCase } from './case-loader.mjs';
import { createDay, isSunset, spendAction, takeCaterpillar, deliver, resolveSunset } from './day.mjs';
import { createLog, logEvent, exportLog } from './session-log.mjs';
import { renderMap, bindMap } from './views/map.mjs';
import { renderDialogue, renderTopics, bindDialogue } from './views/dialogue.mjs';
import { renderEvidence, renderExaminedLines, bindEvidence } from './views/evidence.mjs';
import { currentObjective, activeLeads, idleHint, initialKnown, openPeople } from './guidance.mjs';
import { renderDayBar, renderObjective, renderCaterpillar, renderDayHypothesis, renderSunset } from './views/day.mjs';
import { renderNotebook } from './views/notebook.mjs';

const escapeHtml = value => String(value ?? '').replace(/[&<>"']/g, char => ({
  '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'
}[char]));
const CASES = {
  '009': {url: 'data/case.json', label: 'A partida de Ivo (009)'},
  dia1: {url: 'data/case-dia1.json', label: 'Dia 1 · O caderno do cais'},
  dia2: {url: 'data/case-dia2.json', label: 'Dia 2 · A voz na escola'},
  dia3: {url: 'data/case-dia3.json', label: 'Dia 3 · A mala no cais'},
};
const LOG_KIND = {talk: 'talk', examine: 'examine', present: 'present', advance: 'advance', closeDialogue: 'close'};
const CONFRONT_TEXT = {
  contradicts: 'Estas peças não combinam: uma delas desmente a outra.',
  supports: 'Estas peças apoiam a mesma leitura.',
  nothing: 'Nada a concluir só com estas duas.',
};
const root = document.querySelector('#app');
let data;
let state;
let caseKey = '009';
let selectedCharacterId = null;
let selectedEvidenceIds = [];
let selectedHypothesisId = '';
let examinedInteraction = null;
let feedback = '';
let notice = '';
let lossCharacterId = '';
let nextFocus = null;
// Estado do Dia 1 (modo day): relógio, registro da sessão e caderno.
let day = null;
let log = null;
let daySunset = null;
let knownAt = new Map();
let proposals = [];
let notebookTab = 'facts';
let confrontText = '';
let deliverTargetId = '';
let asked = new Set();
// Orientação (spec 162): só ativa com case.guidance no modo day.
let examined = new Set();
let reached = new Set();
let seenLeads = new Set();
let followedLeads = new Set();
let showAll = false;
let actionsSinceClue = 0;

const isDayCase = () => data?.profile === 'day';
const hasGuidance = () => isDayCase() && Boolean(data.guidance);
const randomSeed = () => Math.floor(Math.random() * 4294967296);
const spent = () => data.clock.actions - day.remaining;

function syncUrl(query) {
  try {
    history.replaceState(null, '', query ? `?${query}` : location.pathname);
  } catch {
    // Ambiente sem histórico gravável (ex.: arquivo local): o caso segue sem atualizar a URL.
  }
}

function resetSession(scenarioId) {
  state = createSession(data, scenarioId);
  selectedCharacterId = null;
  selectedEvidenceIds = [];
  selectedHypothesisId = '';
  examinedInteraction = null;
  lossCharacterId = '';
  feedback = '';
  notice = '';
  render();
}

// Novo dia: keepLog preserva a sessão (restart) e troca só a semente registrada.
function startDay(seed, keepLog = false) {
  day = createDay(data, {seed});
  state = createSession(data, data.scenarios[0].id);
  log = logEvent(keepLog ? {...log, seed} : createLog({caseId: data.id, seed}), 'start');
  daySunset = null;
  knownAt = new Map();
  proposals = [];
  notebookTab = 'facts';
  confrontText = '';
  deliverTargetId = '';
  asked = new Set();
  examined = new Set();
  reached = new Set();
  seenLeads = new Set();
  followedLeads = new Set();
  showAll = false;
  actionsSinceClue = 0;
  if (hasGuidance()) {
    // Pistas imediatas: sem custo, knownAt 0.
    const known = new Set(state.knownEvidence);
    for (const id of initialKnown(data)) {
      if (known.has(id) || !data.evidence.some(item => item.id === id)) continue;
      known.add(id);
      log = logEvent(log, 'clue', {evidenceId: id, remaining: day.remaining});
    }
    state = {...state, knownEvidence: [...known]};
    recordKnown();
  }
  selectedCharacterId = null;
  selectedEvidenceIds = [];
  selectedHypothesisId = '';
  examinedInteraction = null;
  feedback = '';
  notice = '';
  syncUrl(`case=${caseKey}&seed=${seed}`);
  render();
}

function guideCtx() {
  const free = {...state, dialogue: null};
  return {
    knownEvidence: state.knownEvidence,
    askedInteractions: [...asked],
    examinedInteractions: [...examined],
    // Objetivo avança quando há peças que sustentam a conclusão (não exige propor): orientação, não prova.
    reachedHypotheses: [...new Set([...reached, ...data.hypotheses.filter(h => h.alternatives.some(alt => alt.evidenceIds.every(id => state.knownEvidence.includes(id)))).map(h => h.id)])],
    actionsSinceClue,
    seenLeads: [...seenLeads],
    availableInteractionIds: availableActions(data, free).map(item => item.interactionId).filter(Boolean),
  };
}

// Exibe encaminhamentos novos (log 'shown') e marca como seguido o que a ação acabou de tocar.
function trackLeads(activeBefore, action, ok) {
  if (ok && (action.type === 'talk' || action.type === 'examine' || action.type === 'present')) {
    const interaction = data.interactions.find(item => item.id === action.interactionId);
    for (const lead of activeBefore) {
      const hit = lead.target?.type === 'character' ? interaction?.characterId === lead.target.id : interaction?.point?.label === lead.target?.id;
      if (!hit || followedLeads.has(lead.id)) continue;
      followedLeads.add(lead.id);
      log = logEvent(log, 'lead', {leadId: lead.id, state: 'followed'});
    }
  }
}

function showNewLeads() {
  for (const lead of activeLeads(data, guideCtx())) {
    if (seenLeads.has(lead.id)) continue;
    seenLeads.add(lead.id);
    log = logEvent(log, 'lead', {leadId: lead.id, state: 'shown'});
  }
}

function recordKnown() {
  for (const id of state.knownEvidence) if (!knownAt.has(id)) knownAt.set(id, spent());
}

// Talk e examine gastam 1 ação; os demais verbos registram sem custo.
function recordDayAction(action, previousDialogue) {
  const kind = LOG_KIND[action.type];
  if (!kind) return;
  if (action.type === 'talk') {
    // Reler um assunto já ouvido é de graça: só a primeira pergunta gasta ação.
    day = spendAction(day, asked.has(action.interactionId) ? 'reread' : 'talk').day;
    asked.add(action.interactionId);
  } else if (action.type === 'examine') {
    day = spendAction(day, action.type).day;
    examined.add(action.interactionId);
  }
  log = logEvent(log, kind, {interactionId: action.interactionId ?? previousDialogue?.interactionId, evidenceId: action.evidenceId, remaining: day.remaining});
}

// Pôr do sol só depois da conversa aberta, para não cortar uma fala em andamento.
function maybeSunset() {
  if (daySunset || state.dialogue || !isSunset(day)) return;
  const resolved = resolveSunset(data, day);
  day = resolved.day;
  daySunset = {text: resolved.feedback || feedback};
  log = logEvent(log, 'sunset', {outcome: day.outcome, victim: day.victim, remaining: day.remaining});
  nextFocus = '[data-restart]';
}

function act(action) {
  if (isDayCase() && daySunset) return;
  const previousDialogue = state.dialogue;
  const knownBefore = new Set(state.knownEvidence);
  const leadsBefore = hasGuidance() ? activeLeads(data, guideCtx()) : [];
  const spentBefore = day?.remaining;
  const result = applyAction(data, state, action);
  state = result.state;
  feedback = result.feedback || '';
  if (isDayCase() && result.ok) recordDayAction(action, previousDialogue);
  if (action.type === 'examine' && result.ok) {
    examinedInteraction = data.interactions.find(item => item.id === action.interactionId) ?? null;
    notice = 'As observações deste local foram registradas no caderno.';
  }
  if (action.type === 'advance' && result.ok) {
    examinedInteraction = null;
    notice = '';
  }
  if (result.ok && previousDialogue && !state.dialogue && ['advance','closeDialogue'].includes(action.type)) {
    const personId = data.interactions.find(item => item.id === previousDialogue.interactionId)?.characterId;
    selectedCharacterId = personId ?? null;
    if (personId) nextFocus = `[data-character="${personId}"]`;
  }
  if (action.type === 'talk' || action.type === 'present') {
    selectedCharacterId = null;
    examinedInteraction = null;
    notice = '';
    nextFocus = '[data-advance]';
  }
  if (action.type === 'propose') {
    if (result.ok) notice = result.feedback;
    selectedEvidenceIds = [];
  }
  if (isDayCase()) {
    recordKnown();
    if (hasGuidance()) {
      if (state.knownEvidence.some(id => !knownBefore.has(id))) actionsSinceClue = 0;
      else if (day.remaining < spentBefore && ['talk', 'examine'].includes(action.type)) actionsSinceClue += 1;
      trackLeads(leadsBefore, action, result.ok);
    }
    maybeSunset();
  }
  render();
}

function takeDay() {
  const result = takeCaterpillar(data, day, state.knownEvidence);
  feedback = result.feedback || '';
  if (result.ok) {
    day = result.day;
    log = logEvent(log, 'take', {remaining: day.remaining});
  }
  maybeSunset();
  render();
}

// Entrega: a cura só encerra o dia se a pessoa estiver certa; supported vem de canAccuse (chute quando falso).
function deliverDay() {
  if (!deliverTargetId) return;
  const before = day.remaining;
  const supported = canAccuse(data, state, deliverTargetId, selectedEvidenceIds);
  const result = deliver(data, day, deliverTargetId, {supported});
  feedback = result.feedback || '';
  if (result.ok) {
    day = result.day;
    log = logEvent(log, 'deliver', {characterId: deliverTargetId, correct: result.correct, cost: before - day.remaining, result: supported ? 'sustentada' : 'chute', remaining: day.remaining});
  }
  deliverTargetId = '';
  selectedEvidenceIds = [];
  confrontText = '';
  maybeSunset();
  render();
}

// Hipótese do modo day: registra no caderno e não encerra a partida.
function proposeDay() {
  const hypothesis = data.hypotheses.find(item => item.id === selectedHypothesisId);
  if (!hypothesis || !selectedEvidenceIds.length) return;
  const evidenceIds = [...selectedEvidenceIds];
  const accepted = canPropose(data, state, hypothesis.id, evidenceIds);
  const outcome = accepted ? 'Sustentada pelas fontes marcadas' : 'Uma das peças não confere ou falta sustentação';
  if (accepted) reached.add(hypothesis.id);
  proposals = [...proposals, {text: hypothesis.text, evidenceIds, action: spent(), result: outcome}];
  log = logEvent(log, 'propose', {hypothesisId: hypothesis.id, evidenceIds, accepted});
  feedback = `Hipótese registrada no caderno. ${outcome}.`;
  selectedEvidenceIds = [];
  render();
}

function confrontDay() {
  if (selectedEvidenceIds.length !== 2) return;
  const [a, b] = selectedEvidenceIds;
  const {result} = confront(data, state, a, b);
  const sourceOf = id => data.evidence.find(item => item.id === id)?.source?.label ?? 'Origem não identificada';
  confrontText = result === 'contradicts'
    ? `${CONFRONT_TEXT.contradicts} ${sourceOf(a)} e ${sourceOf(b)} não combinam.`
    : CONFRONT_TEXT[result];
  log = logEvent(log, 'confront', {pair: [a, b], result});
  render();
}

function tabDay(tab) {
  notebookTab = tab;
  confrontText = '';
  log = logEvent(log, 'tab', {tab});
  render();
}

function restartDay() {
  log = logEvent(log, 'restart');
  startDay(randomSeed(), true);
}

function exportSession() {
  const blob = new Blob([exportLog(log, day, state.knownEvidence, Object.fromEntries(knownAt))], {type: 'application/json'});
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = `freyja-sessao-${day.seed}.json`;
  document.body.append(link);
  link.click();
  link.remove();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}

function hypothesisPanel() {
  if (state.knownEvidence.length < 2 && !state.completed) {
    return `<section class="panel hypothesis-panel"><p class="eyebrow">Síntese</p><h2>Compare os relatos</h2><p class="muted">Registre pelo menos duas evidências antes de avaliar explicações.</p></section>`;
  }
  const options = data.hypotheses.map(item => `<option value="${escapeHtml(item.id)}" ${item.id === selectedHypothesisId ? 'selected' : ''}>${escapeHtml(item.text)}</option>`).join('');
  const picked = data.evidence.filter(item => selectedEvidenceIds.includes(item.id));
  const solved = state.completed ? data.hypotheses.find(item => item.id === state.acceptedHypothesisId) : null;
  return `<section class="panel hypothesis-panel" aria-labelledby="hypothesis-heading">
    <p class="eyebrow">Sua leitura</p><h2 id="hypothesis-heading">Propor uma explicação</h2>
    <label class="field-label" for="hypothesis-select">Qual explicação combina com as evidências?</label>
    <select id="hypothesis-select" ${state.completed ? 'disabled' : ''}><option value="">Escolha uma explicação</option>${options}</select>
    <p class="muted proposal-hint">Marque as evidências que sustentam sua leitura e proponha quando estiver pronto.</p>
    <div class="selected-evidence">${picked.length ? picked.map(item => `<span class="evidence-chip">${escapeHtml(item.title)}</span>`).join('') : '<span class="muted">Nenhuma evidência selecionada.</span>'}</div>
    <button class="primary-button propose-button" data-propose ${!selectedHypothesisId || !selectedEvidenceIds.length || state.completed ? 'disabled' : ''}>Propor explicação</button>
    ${solved ? `<div class="conclusion-note"><p class="eyebrow">Conclusão registrada</p><p>${escapeHtml(solved.conclusion)}</p></div><p class="completion-note">Investigação concluída. Reinicie para percorrer outro cenário.</p>` : ''}
  </section>`;
}

function dayWorkspace(actions) {
  const guided = hasGuidance();
  const ctx = guided ? guideCtx() : null;
  const leads = guided ? activeLeads(data, ctx) : [];
  const mapGuide = guided ? {
    leadChars: new Set(leads.filter(l => l.target?.type === 'character').map(l => l.target.id)),
    leadPlaces: new Set(leads.filter(l => l.target?.type === 'place').map(l => l.target.id)),
  } : null;
  const topicGuide = guided ? {openPeople: openPeople(data, ctx), showAll} : null;
  const accuseSupported = deliverTargetId ? canAccuse(data, state, deliverTargetId, selectedEvidenceIds) : null;
  return `<div class="workspace day-workspace"><div class="left-column">${renderMap(data, state, actions, day.dead, asked, mapGuide)}${renderExaminedLines(data, examinedInteraction)}</div><div class="middle-column">${renderDialogue(data, state, actions, selectedCharacterId)}${renderTopics(data, state, actions, selectedCharacterId, true, asked, topicGuide)}${renderCaterpillar(data, state, day, deliverTargetId, Boolean(state.dialogue), accuseSupported)}</div><aside class="right-column">${renderNotebook(data, state, {tab: notebookTab, selected: selectedEvidenceIds, knownAt, proposals, confrontText, leads})}${renderDayHypothesis(data, state, selectedHypothesisId, selectedEvidenceIds)}</aside></div>`;
}

function render() {
  if (!state) return;
  const dayMode = isDayCase();
  const actions = availableActions(data, state);
  const activeScenario = data.scenarios.find(item => item.id === state.scenarioId);
  const lostPeople = data.characters.filter(person => !state.aliveSources.includes(person.id));
  const sameLosses = lostPeople.length === activeScenario.lostSources.length
    && lostPeople.every(person => activeScenario.lostSources.includes(person.id));
  const subtitle = !sameLosses
    ? `Revisão de fontes. Sem novas conversas com: ${lostPeople.map(person => person.name).join(', ')}. Os relatos já registrados permanecem no caderno.`
    : activeScenario.id === data.scenarios[0].id ? data.introduction : activeScenario.opening;
  const evidenceScrollTop = root.querySelector('.evidence-list')?.scrollTop ?? 0;
  const focused = document.activeElement;
  const focus = nextFocus ? { selector: nextFocus }
    : focused?.dataset?.focusKey ? { selector: `[data-focus-key="${focused.dataset.focusKey}"]` }
    : focused?.matches?.('[data-advance]') ? { selector: '[data-advance]' }
      : focused?.matches?.('[data-close-dialogue]') ? { selector: '[data-close-dialogue]' }
        : focused?.matches?.('[data-reset]') ? { selector: '[data-reset]' }
          : focused?.matches?.('[data-lose]') ? { selector: '[data-lose]' }
            : focused?.id ? { selector: `#${focused.id}` }
              : focused?.matches?.('[data-character]') ? { character: focused.dataset.character }
                : focused?.matches?.('[name="evidence-selection"]') ? { evidence: focused.value }
                  : focused?.matches?.('[data-interaction]') ? { interaction: focused.dataset.interaction } : null;
  nextFocus = null;
  const peopleOptions = data.characters.filter(person => state.aliveSources.includes(person.id))
    .map(person => `<option value="${escapeHtml(person.id)}" ${lossCharacterId === person.id ? 'selected' : ''}>${escapeHtml(person.name)}</option>`).join('');
  const caseBar = `<nav class="case-bar" aria-label="Escolher caso"><label for="case-select">Caso</label><select id="case-select">${Object.entries(CASES).map(([key, item]) => `<option value="${escapeHtml(key)}" ${key === caseKey ? 'selected' : ''}>${escapeHtml(item.label)}</option>`).join('')}</select></nav>`;
  const bar = dayMode
    ? renderDayBar(data, day, notice, day.seed)
    : `<section class="scenario-bar" aria-label="Cenário de revisão"><div class="scenario-copy"><span class="eyebrow">Percurso de revisão</span><span class="scenario-title">${escapeHtml(activeScenario?.title)}</span><span class="scenario-opening">${escapeHtml(notice)}</span></div><label class="scenario-field"><span>Trocar cenário</span><select id="scenario-select">${data.scenarios.map(item => `<option value="${escapeHtml(item.id)}" ${item.id === state.scenarioId ? 'selected' : ''}>${escapeHtml(item.title)}</option>`).join('')}</select></label><div class="loss-test"><label for="loss-select">Teste de indisponibilidade</label><div class="loss-controls"><select id="loss-select"><option value="">Escolha uma fonte</option>${peopleOptions}</select><button class="small-button" data-lose ${!lossCharacterId ? 'disabled' : ''}>Simular perda</button></div></div></section>`;
  let objectivePanel = '';
  if (dayMode && hasGuidance() && !daySunset) {
    showNewLeads();
    const ctx = guideCtx();
    objectivePanel = renderObjective(currentObjective(data, ctx), idleHint(data, ctx));
  }
  const workspace = dayMode
    ? (daySunset ? renderSunset(daySunset, data.dayLabel) : dayWorkspace(actions))
    : `<div class="workspace"><div class="left-column">${renderMap(data, state, actions)}${renderExaminedLines(data, examinedInteraction)}</div><div class="middle-column">${renderDialogue(data, state, actions, selectedCharacterId)}${renderTopics(data, state, actions, selectedCharacterId)}</div><aside class="right-column">${renderEvidence(data, state, selectedEvidenceIds)}${hypothesisPanel()}</aside></div>`;
  const footer = dayMode
    ? `<footer class="page-footer"><span>Fatos observados, depoimentos e hipóteses ficam registrados separadamente. <span class="export-note">O arquivo não contém dados pessoais.</span></span><button class="text-button" data-export data-focus-key="export">Exportar sessão</button></footer>`
    : `<footer class="page-footer"><span>Fatos observados, depoimentos e hipóteses ficam registrados separadamente.</span><button class="text-button" data-reset>Reiniciar cenário</button></footer>`;

  root.innerHTML = `${caseBar}<header class="masthead"><div><p class="eyebrow">Freyja · investigação narrativa</p><h1>${escapeHtml(data.title)}</h1><p class="subtitle">${escapeHtml(subtitle)}</p></div><div class="case-seal" aria-hidden="true">FM</div></header>
    ${bar}
    ${objectivePanel}
    ${feedback && !daySunset ? `<p class="feedback" role="status">${escapeHtml(feedback)}</p>` : ''}
    ${workspace}
    ${footer}`;

  bindMap(root, data, actions, act, characterId => {
    selectedCharacterId = selectedCharacterId === characterId ? null : characterId;
    render();
  });
  bindDialogue(root, actions, act, () => act({ type: 'advance' }), () => act({ type: 'closeDialogue' }));
  bindEvidence(root, ids => { selectedEvidenceIds = ids; confrontText = ''; render(); });
  root.querySelectorAll('[data-character]').forEach(button => button.classList.toggle('is-selected', button.dataset.character === selectedCharacterId));
  const evidenceList = root.querySelector('.evidence-list');
  if (evidenceList) evidenceList.scrollTop = evidenceScrollTop;
  if (focus?.selector) root.querySelector(focus.selector)?.focus({ preventScroll: true });
  if (focus?.character) [...root.querySelectorAll('[data-character]')].find(button => button.dataset.character === focus.character)?.focus({ preventScroll: true });
  if (focus?.evidence) [...root.querySelectorAll('[name="evidence-selection"]')].find(input => input.value === focus.evidence)?.focus({ preventScroll: true });
  if (focus?.interaction) [...root.querySelectorAll('[data-interaction]')].find(button => button.dataset.interaction === focus.interaction)?.focus({ preventScroll: true });

  root.querySelector('#case-select')?.addEventListener('change', event => switchCase(event.target.value));
  root.querySelector('#scenario-select')?.addEventListener('change', event => resetSession(event.target.value));
  root.querySelector('#loss-select')?.addEventListener('change', event => {
    lossCharacterId = event.target.value;
    root.querySelector('[data-lose]').disabled = !lossCharacterId;
  });
  root.querySelector('[data-lose]')?.addEventListener('click', () => {
    if (!lossCharacterId) return;
    const person = data.characters.find(item => item.id === lossCharacterId);
    const result = applyAction(data, state, { type: 'loseSource', characterId: lossCharacterId });
    state = result.state;
    feedback = result.feedback || '';
    notice = `${person?.name ?? 'Fonte'} ficou indisponível para novas conversas neste percurso.`;
    selectedCharacterId = null;
    lossCharacterId = '';
    render();
  });
  root.querySelector('[data-reset]')?.addEventListener('click', () => resetSession(state.scenarioId));
  root.querySelector('#hypothesis-select')?.addEventListener('change', event => {
    selectedHypothesisId = event.target.value;
    render();
  });
  root.querySelector('[data-propose]')?.addEventListener('click', () => {
    if (dayMode) return proposeDay();
    if (!selectedHypothesisId || !selectedEvidenceIds.length) return;
    act({ type: 'propose', hypothesisId: selectedHypothesisId, evidenceIds: selectedEvidenceIds });
  });
  root.querySelectorAll('[data-export]').forEach(button => button.addEventListener('click', exportSession));
  root.querySelector('[data-take]')?.addEventListener('click', takeDay);
  root.querySelector('#deliver-select')?.addEventListener('change', event => {
    deliverTargetId = event.target.value;
    render();
  });
  root.querySelector('[data-deliver]')?.addEventListener('click', deliverDay);
  root.querySelectorAll('[data-tab]').forEach(button => button.addEventListener('click', () => tabDay(button.dataset.tab)));
  root.querySelector('[data-confront]')?.addEventListener('click', confrontDay);
  root.querySelector('[data-show-all]')?.addEventListener('click', () => { showAll = !showAll; render(); });
  root.querySelector('[data-restart]')?.addEventListener('click', restartDay);
}

async function loadCaseByKey(key, seed = null) {
  data = await loadCase(CASES[key].url);
  caseKey = key;
  if (isDayCase()) {
    startDay(seed ?? randomSeed());
    return;
  }
  day = null;
  log = null;
  daySunset = null;
  syncUrl('');
  resetSession(data.scenarios[0].id);
}

async function switchCase(key) {
  try {
    await loadCaseByKey(key);
  } catch (error) {
    feedback = error?.message ?? 'Não foi possível carregar o caso.';
    render();
  }
}

try {
  const params = new URLSearchParams(location.search);
  const requested = params.get('case');
  const seedParam = params.get('seed');
  const seed = /^\d{1,10}$/.test(seedParam ?? '') && Number(seedParam) <= 4294967295 ? Number(seedParam) : null;
  await loadCaseByKey(requested && Object.hasOwn(CASES, requested) ? requested : '009', seed);
} catch (error) {
  root.innerHTML = `<section class="load-error" role="alert"><p class="eyebrow">Caderno indisponível</p><h1>Não foi possível abrir a investigação.</h1><p>${escapeHtml(error?.message ?? 'Falha ao carregar os dados do caso.')}</p><p>Verifique se os arquivos do caso e seus assets estão disponíveis e tente novamente.</p></section>`;
}
