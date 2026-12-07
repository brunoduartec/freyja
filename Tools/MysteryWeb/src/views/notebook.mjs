import { isRefuted } from '../investigation.mjs';

const esc = value => String(value ?? '').replace(/[&<>"']/g, char => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[char]));

const TABS = [['facts', 'Fatos'], ['testimony', 'Depoimentos'], ['hypotheses', 'Hipóteses']];
const acquiredLabel = action => action > 0 ? `Ação ${action}` : 'Antes da primeira ação';

// Caderno do modo day: fatos, depoimentos e as hipóteses propostas pelo jogador.
// Nunca confirma hipótese nem informa quem está possuído. Peça refutada ganha selo neutro, sem dizer por quê.
export function renderNotebook(data, state, {tab = 'facts', selected = [], knownAt = new Map(), proposals = [], confrontText = ''} = {}) {
  const tabButtons = TABS.map(([key, label]) => `<button type="button" class="tab-button${tab === key ? ' is-active' : ''}" data-tab="${key}" data-focus-key="tab-${key}" aria-pressed="${tab === key}">${label}</button>`).join('');
  let content;
  if (tab === 'hypotheses') {
    content = proposals.length ? proposals.map(item => {
      const titles = item.evidenceIds.map(id => data.evidence.find(e => e.id === id)?.title ?? id).join(', ');
      return `<div class="evidence-card is-static"><span class="evidence-body"><span class="evidence-title">${esc(item.text)}</span><span class="evidence-meta">Fontes marcadas: ${esc(titles)} · ${esc(acquiredLabel(item.action))}</span><span class="evidence-description">${esc(item.result)}</span></span></div>`;
    }).join('') : '<p class="empty-state">Nenhuma hipótese proposta ainda. Marque evidências e proponha uma explicação na coluna ao lado.</p>';
  } else {
    const nature = tab === 'testimony' ? 'testimony' : 'observation';
    const items = data.evidence.filter(item => item.nature === nature && state.knownEvidence.includes(item.id));
    content = items.length ? items.map(item => {
      const isSelected = selected.includes(item.id);
      const source = item.source?.label ?? 'Origem não identificada';
      const flag = isRefuted(data, state, item.id) ? '<span class="conflict-flag">Conflita com outra peça</span>' : '';
      return `<label class="evidence-card${isSelected ? ' is-selected' : ''}"><input type="checkbox" name="evidence-selection" value="${esc(item.id)}" ${isSelected ? 'checked' : ''}><span class="checkmark" aria-hidden="true"></span><span class="evidence-body"><span class="evidence-title">${esc(item.title)}</span>${flag}<span class="evidence-meta">Fonte: ${esc(source)} · ${esc(acquiredLabel(knownAt.get(item.id) ?? 0))}</span><span class="evidence-description">${esc(item.description)}</span></span></label>`;
    }).join('') : `<p class="empty-state">${nature === 'observation' ? 'Nenhum fato registrado ainda.' : 'Nenhum depoimento registrado ainda.'}</p>`;
  }
  const confrontRow = tab === 'hypotheses' ? '' : `<div class="notebook-confront"><p class="muted small-note">${selected.length === 2 ? 'Duas peças marcadas.' : 'Marque duas peças para confrontar.'}</p><button type="button" class="small-button" data-confront data-focus-key="confront" ${selected.length === 2 ? '' : 'disabled'}>Confrontar</button>${confrontText ? `<p class="confront-result" role="status">${esc(confrontText)}</p>` : ''}</div>`;
  return `<section class="panel notebook-panel" aria-labelledby="notebook-heading"><div class="panel-heading"><div><p class="eyebrow">Caderno</p><h2 id="notebook-heading">Registro</h2></div></div><div class="notebook-tabs" role="group" aria-label="Seções do caderno">${tabButtons}</div><div class="evidence-list notebook-list">${content}</div>${confrontRow}</section>`;
}
