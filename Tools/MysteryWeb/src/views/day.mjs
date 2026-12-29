import { canTakeCaterpillar } from '../day.mjs';

const esc = value => String(value ?? '').replace(/[&<>"']/g, char => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[char]));

export function renderDayBar(data, day, notice, seed) {
  return `<section class="scenario-bar day-bar" aria-label="Relógio do dia"><div class="scenario-copy"><span class="eyebrow">Relógio do dia</span><span class="scenario-title">Ações restantes: ${esc(day.remaining)} / ${esc(data.clock.actions)}</span><span class="scenario-opening">${esc(notice)}</span></div><div class="day-seed"><span>Semente</span><span class="day-seed-value">${esc(seed)}</span></div></section>`;
}

// Objetivo atual (spec 162). objective null = todas as perguntas respondidas; hint só quando houver dica ociosa.
export function renderObjective(objective, hint = null) {
  const text = objective ? esc(objective.text) : 'Todas as perguntas respondidas. Falta agir com o lagarto.';
  return `<section class="panel objective-panel" aria-label="Objetivo"><p class="eyebrow">Objetivo</p><p class="objective-text">${text}</p>${hint ? `<p class="objective-hint" role="status"><strong>Dica:</strong> ${esc(hint)}</p>` : ''}</section>`;
}

// Painel do lagarto: aparece só quando as pistas já levam até ele.
// supported: null (sem pessoa escolhida), true (sustentada pelas peças marcadas) ou false (chute).
export function renderCaterpillar(data, state, day, targetId = '', locked = false, supported = null) {
  if (!canTakeCaterpillar(data, state.knownEvidence)) return '';
  const alive = data.characters.filter(person => state.aliveSources.includes(person.id) && !day.dead.includes(person.id));
  const place = (data.caterpillar.location ?? '').replace(/^./, first => first.toUpperCase());
  const lockNote = locked ? '<p class="muted">Conclua a conversa para agir.</p>' : '';
  const accuseNote = supported === null
    ? '<p class="muted">Escolha uma pessoa e marque no caderno as peças que a sustentam.</p>'
    : `<p class="accuse-status" role="status">${supported ? 'Sustentada pelas peças marcadas' : 'Sem sustentação: será um chute'}</p>`;
  const body = day.caterpillar === 'held'
    ? `<p class="muted">Você está com o lagarto. Escolha para quem entregá-lo.</p><label class="field-label" for="deliver-select">Entregar a quem?</label><select id="deliver-select"><option value="">Escolha uma pessoa</option>${alive.map(person => `<option value="${esc(person.id)}" ${person.id === targetId ? 'selected' : ''}>${esc(person.name)}</option>`).join('')}</select>${accuseNote}<button class="primary-button" data-deliver data-focus-key="deliver" ${!targetId || locked ? 'disabled' : ''}>Entregar o lagarto</button>`
    : `<button class="primary-button" data-take data-focus-key="take" ${locked || day.caterpillar !== 'hidden' ? 'disabled' : ''}>Procurar o lagarto (1 ação)</button>`;
  return `<section class="panel caterpillar-panel" aria-labelledby="caterpillar-heading"><div class="panel-heading"><div><p class="eyebrow">${esc(place)}</p><h2 id="caterpillar-heading">Lagarto</h2></div></div><div class="caterpillar-body">${lockNote}${body}</div></section>`;
}

// Hipótese do modo day: propor não encerra a partida; o resultado vai ao caderno.
export function renderDayHypothesis(data, state, selectedHypothesisId, selectedEvidenceIds) {
  const options = data.hypotheses.map(item => `<option value="${esc(item.id)}" ${item.id === selectedHypothesisId ? 'selected' : ''}>${esc(item.text)}</option>`).join('');
  const picked = data.evidence.filter(item => selectedEvidenceIds.includes(item.id));
  return `<section class="panel hypothesis-panel" aria-labelledby="hypothesis-heading">
    <p class="eyebrow">Sua leitura</p><h2 id="hypothesis-heading">Propor uma explicação</h2>
    <label class="field-label" for="hypothesis-select">Qual explicação combina com as evidências?</label>
    <select id="hypothesis-select"><option value="">Escolha uma explicação</option>${options}</select>
    <p class="muted proposal-hint">Marque as evidências no caderno e proponha. Propor não encerra o dia.</p>
    <div class="selected-evidence">${picked.length ? picked.map(item => `<span class="evidence-chip">${esc(item.title)}</span>`).join('') : '<span class="muted">Nenhuma evidência selecionada.</span>'}</div>
    <button class="primary-button propose-button" data-propose data-focus-key="propose" ${!selectedHypothesisId || !selectedEvidenceIds.length ? 'disabled' : ''}>Propor explicação</button>
  </section>`;
}

export function renderSunset(sunset, label = 'Dia 1') {
  return `<section class="panel sunset-panel" aria-labelledby="sunset-heading"><p class="eyebrow">Pôr do sol</p><h2 id="sunset-heading">O sol se põe.</h2><p class="sunset-text">${esc(sunset.text)}</p><div class="sunset-actions"><button class="primary-button" data-restart data-focus-key="restart">Recomeçar o ${esc(label)}</button><button class="small-button" data-export data-focus-key="export">Exportar sessão</button></div><p class="export-note">O arquivo não contém dados pessoais.</p></section>`;
}
