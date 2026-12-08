const esc = value => String(value ?? '').replace(/[&<>"']/g, char => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[char]));

export function renderDialogue(data, state, actions, selectedCharacterId = null) {
  if (!state.dialogue) {
    const person = data.characters.find(item => item.id === selectedCharacterId && state.aliveSources.includes(item.id));
    return `<section class="panel conversation-panel" aria-labelledby="conversation-heading"><p class="eyebrow">Conversas</p><h2 id="conversation-heading">${person ? esc(person.name) : 'Quem pode contar algo?'}</h2><p class="muted">${person ? 'Escolha o assunto abaixo.' : 'Selecione um morador no mapa para ver os assuntos disponíveis.'}</p></section>`;
  }
  const interaction = data.interactions.find(item => item.id === state.dialogue.interactionId);
  if (!interaction) return '';
  const person = data.characters.find(item => item.id === interaction.characterId);
  const line = interaction.lines[state.dialogue.lineIndex];
  return `<section class="panel conversation-panel is-speaking" aria-labelledby="conversation-heading"><div class="panel-heading"><div><p class="eyebrow">${person ? 'Conversa' : 'Assunto'}</p><h2 id="conversation-heading">${esc(person?.name ?? interaction.title)}</h2></div><button class="icon-button" data-close-dialogue aria-label="Fechar conversa">×</button></div>
    <div class="dialogue-copy" aria-live="polite">${line ? `<p class="speaker">${esc(line.speaker)}</p><p class="dialogue-line">${esc(line.text)}</p>` : `<p class="dialogue-prompt">${esc(interaction.title)}</p><p class="muted">A conversa começa quando você avançar.</p>`}</div>
    <button class="primary-button" data-advance>${state.dialogue.lineIndex >= interaction.lines.length - 1 ? 'Concluir conversa' : line ? 'Continuar' : 'Ouvir'}</button>
  </section>`;
}

// day=true: rótulos do Dia 1 («Perguntar» gasta ação; «Mostrar: <peça>» não gasta).
export function renderTopics(data, state, actions, selectedCharacterId = null, day = false, asked = null, guide = null) {
  if (state.dialogue) return '';
  // guide: {openPeople: ids, showAll}. Sem pessoa escolhida e sem showAll, só os sugeridos.
  const filtered = guide && !guide.showAll && !selectedCharacterId;
  const people = selectedCharacterId ? data.characters.filter(item => item.id === selectedCharacterId)
    : filtered ? data.characters.filter(item => guide.openPeople.includes(item.id)) : data.characters;
  const groups = [];
  for (const person of people) {
    if (!state.aliveSources.includes(person.id)) continue;
    const topics = data.interactions.filter(item => item.characterId === person.id && actions.some(action => action.interactionId === item.id));
    if (!topics.length) continue;
    const rows = topics.map(item => {
      const heard = Boolean(asked?.has(item.id));
      const response = item.responseToEvidenceId ? data.evidence.find(e => e.id === item.responseToEvidenceId) : null;
      if (day) return `<div class="topic-row${heard ? ' is-heard' : ''}"><div><strong>${esc(item.title)}</strong>${heard ? '<span class="topic-requires">Já ouvido</span>' : ''}</div><button class="small-button" data-interaction="${esc(item.id)}" ${response ? 'data-present' : 'data-talk'}>${response ? `Mostrar: ${esc(response.title)}` : heard ? 'Reler (grátis)' : 'Perguntar'}</button></div>`;
      return `<div class="topic-row"><div><strong>${esc(item.title)}</strong>${response ? `<span class="topic-requires">Responder a: ${esc(response.title)}</span>` : ''}</div><button class="small-button" data-interaction="${esc(item.id)}" ${response ? 'data-present' : 'data-talk'}>${response ? 'Apresentar' : 'Conversar'}</button></div>`;
    });
    const fresh = topics.filter(item => !asked?.has(item.id)).length;
    groups.push({fresh, html: `<section class="person-topics${day && asked && !fresh ? ' is-done' : ''}"><h3>${esc(person.name)}${day && asked ? (fresh ? ` <span class="new-badge inline">${fresh} novo${fresh > 1 ? 's' : ''}</span>` : ' <span class="muted small-note">tudo ouvido</span>') : ''}</h3>${rows.join('')}</section>`});
  }
  if (day) groups.sort((a, b) => b.fresh - a.fresh);
  const hint = day && groups.length ? '<p class="muted small-note">Perguntar gasta 1 ação na primeira vez; reler e mostrar não gastam. Quem tem assunto novo aparece primeiro, marcado com um número.</p>' : '';
  const toggle = guide && !selectedCharacterId ? `<button type="button" class="small-button" data-show-all data-focus-key="show-all" aria-pressed="${Boolean(guide.showAll)}">${guide.showAll ? 'Mostrar só os sugeridos' : 'Mostrar todos os moradores'}</button>` : '';
  return `<section class="topic-list" aria-label="Assuntos disponíveis">${hint}${toggle}${groups.length ? groups.map(g => g.html).join('') : '<p class="muted small-note">Nenhum novo assunto disponível por enquanto.</p>'}</section>`;
}

export function bindDialogue(root, actions, onAction, onAdvance, onClose) {
  root.querySelector('[data-advance]')?.addEventListener('click', onAdvance);
  root.querySelector('[data-close-dialogue]')?.addEventListener('click', onClose);
  root.querySelectorAll('[data-talk], [data-present]').forEach(button => button.addEventListener('click', () => {
    const action = actions.find(item => item.interactionId === button.dataset.interaction);
    if (action) onAction(action);
  }));
}
