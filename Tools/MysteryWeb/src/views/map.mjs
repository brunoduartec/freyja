const esc = value => String(value ?? '').replace(/[&<>"']/g, char => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[char]));

// Iniciais do nome para personagem sem retrato (caso do Dia 1).
const initials = name => String(name ?? '').trim().split(/\s+/).slice(0, 2).map(word => Array.from(word)[0] ?? '').join('').toUpperCase();

// guide (opcional): {leadChars: Set de ids, leadPlaces: Set de rótulos} com os alvos de encaminhamento ativos.
export function renderMap(data, state, actions, dead = [], asked = null, guide = null) {
  const leadChar = id => Boolean(guide?.leadChars?.has(id));
  const leadBadge = '<span class="lead-badge" title="Tem encaminhamento">Pista</span>';
  const fresh = id => asked ? data.interactions.filter(item => item.characterId === id && actions.some(a => a.interactionId === item.id) && !asked.has(item.id)).length : 0;
  const mapPath = data.assets?.find(asset => /map\.png$/i.test(asset.path))?.path ?? 'assets/map.png';
  const people = data.characters.map(character => {
    const {x, y} = character.position;
    const lost = !state.aliveSources.includes(character.id) || dead.includes(character.id);
    const portrait = character.portrait
      ? `<span class="portrait"><img src="assets/characters-sheet.png" alt="" style="--image-left:${-character.portrait.rect.x / character.portrait.rect.width * 100}%;--image-width:${100 / character.portrait.rect.width}%;--image-shift-y:${-character.portrait.rect.y * 100}%"></span>`
      : `<span class="portrait portrait-initials" aria-hidden="true">${esc(initials(character.name))}</span>`;
    const isLead = leadChar(character.id) && !lost;
    return `<button class="map-person${lost ? ' is-lost' : ''}${isLead ? ' is-lead' : ''}" style="--x:${x * 100}%;--y:${y * 100}%" data-character="${esc(character.id)}" ${lost ? 'disabled' : ''} aria-label="${esc(character.name)}${isLead ? ', tem encaminhamento' : ''}${lost ? ', indisponível neste cenário' : ''}">
      ${portrait}
      <span class="map-person-name">${esc(character.name)}</span>${isLead ? leadBadge : ''}${fresh(character.id) && !lost ? `<span class="new-badge" title="Assuntos novos">${fresh(character.id)}</span>` : ''}
    </button>`;
  }).join('');
  const points = data.interactions.filter(item => item.point).map(item => {
    const available = actions.some(action => action.interactionId === item.id);
    const isLead = available && Boolean(guide?.leadPlaces?.has(item.point.label));
    return `<button class="map-point${available ? '' : ' is-quiet'}${isLead ? ' is-lead' : ''}" style="--x:${item.point.x * 100}%;--y:${item.point.y * 100}%" data-interaction="${esc(item.id)}" ${available ? '' : 'disabled'} aria-label="Examinar: ${esc(item.title)}${isLead ? ', tem encaminhamento' : ''}"><span aria-hidden="true">⌖</span><span class="map-point-label">${esc(item.point.label ?? item.title)}</span>${isLead ? leadBadge : ''}</button>`;
  }).join('');
  const roster = data.profile === 'day'
    ? `<div class="map-roster" role="group" aria-label="Moradores">${data.characters.map(character => {
        const lost = !state.aliveSources.includes(character.id) || dead.includes(character.id);
        const isLead = leadChar(character.id) && !lost;
        return `<button class="roster-chip${lost ? ' is-lost' : ''}${isLead ? ' is-lead' : ''}" data-character="${esc(character.id)}" ${lost ? 'disabled' : ''}${isLead ? ' aria-label="' + esc(character.name) + ', tem encaminhamento"' : ''}>${esc(character.name)}${isLead ? ' ' + leadBadge : ''}${fresh(character.id) && !lost ? ` <span class="new-badge inline">${fresh(character.id)}</span>` : ''}</button>`;
      }).join('')}</div>`
    : '';
  return `<section class="panel map-panel" aria-labelledby="map-heading"><div class="panel-heading"><div><p class="eyebrow">Caderno de campo</p><h2 id="map-heading">A ilha</h2></div><span class="map-hint">Escolha um morador ou ponto</span></div><div class="map-frame"><img class="island-map" src="${esc(mapPath)}" alt="Mapa ilustrado da ilha, com casas, largo, enseada e cais">${points}${people}</div>${roster}<div class="map-legend"><span><i class="legend-dot"></i> disponível</span><span><i class="legend-dot muted"></i> fonte indisponível</span></div></section>`;
}

export function bindMap(root, data, actions, onAction, onCharacter) {
  root.querySelectorAll('.map-point[data-interaction]').forEach(button => button.addEventListener('click', () => {
    const action = actions.find(item => item.interactionId === button.dataset.interaction);
    if (action) onAction(action);
  }));
  root.querySelectorAll('[data-character]').forEach(button => button.addEventListener('click', () => onCharacter(button.dataset.character)));
}
