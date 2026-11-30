const castGrid = document.querySelector('#cast-grid');
const storyText = document.querySelector('#story-text');
const storyTitle = document.querySelector('#story-title');
const storyLogline = document.querySelector('#story-logline');
const storyFilter = document.querySelector('#story-filter');
const filterLabel = document.querySelector('#filter-label');
const clearFilter = document.querySelector('#clear-filter');
const errorPanel = document.querySelector('#reader-error');
const errorMessage = document.querySelector('#reader-error-message');

let allStorySections = [];
let currentCharacter = null;

const escapeHTML = value => String(value ?? '').replace(/[&<>"']/g, char => ({
  '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'
}[char]));

function portraitMarkup(character) {
  const portrait = character.portrait;
  const initials = String(character.nome ?? '?').trim().split(/\s+/).slice(0, 2).map(part => part[0] ?? '').join('').toLocaleUpperCase('pt-BR');
  if (!portrait || !portrait.asset) {
    return `<span class="portrait-frame" aria-label="Retrato indisponível"><span class="portrait-fallback" aria-hidden="true">${escapeHTML(initials)}</span></span>`;
  }

  const image = escapeHTML(portrait.asset);
  const alt = escapeHTML(`Retrato de ${character.nome}`);
  const isSprite = Number.isInteger(portrait.sprite);
  let imageStyle = 'width:100%;height:100%;left:0;top:0';
  if (isSprite) {
    const columns = Number(portrait.columns) || 1;
    const rows = Number(portrait.rows) || 1;
    const sprite = Math.max(0, Number(portrait.sprite));
    const column = sprite % columns;
    const row = Math.floor(sprite / columns);
    imageStyle = `width:${100 * columns}%;height:${100 * rows}%;left:${-100 * column}%;top:${-100 * row}%`;
  }
  return `<span class="portrait-frame">
    <img class="${isSprite ? '' : 'is-single'}" src="${image}" alt="${alt}" loading="lazy" style="${imageStyle}">
    <span class="portrait-caption">${escapeHTML(portrait.estado === 'proposta_visual' ? 'Retrato conceitual' : portrait.estado === 'referencia_visual_aprovada' ? 'Referência visual aprovada' : 'Personagem')}</span>
  </span>`;
}

function renderCharacters(characters) {
  if (!Array.isArray(characters) || characters.length === 0) {
    castGrid.innerHTML = '<p class="story-empty">Ainda não há personagens cadastrados para esta história.</p>';
    return;
  }

  castGrid.innerHTML = characters.map(character => {
    const id = escapeHTML(character.id);
    const summary = character.resumo ?? character.descricao ?? '';
    const active = currentCharacter === character.id;
    return `<article class="character-card${active ? ' is-active' : ''}" data-character-card="${id}">
      <button class="character-button" type="button" data-character="${id}" aria-pressed="${active}" aria-label="Ver participação de ${escapeHTML(character.nome)} no conto">
        ${portraitMarkup(character)}
        <span class="character-copy">
          <span class="character-role">${escapeHTML(character.papel)}</span>
          <span class="character-name">${escapeHTML(character.nome)}</span>
          <span class="character-summary">${escapeHTML(summary)}</span>
        </span>
      </button>
    </article>`;
  }).join('');

  castGrid.querySelectorAll('[data-character]').forEach(button => {
    button.addEventListener('click', () => {
      currentCharacter = currentCharacter === button.dataset.character ? null : button.dataset.character;
      const selected = characters.find(character => character.id === currentCharacter);
      renderCharacters(characters);
      renderStory(selected);
      document.querySelector('#conto').scrollIntoView({behavior: 'smooth', block: 'start'});
    });
  });
}

function renderStory(character = null) {
  const sectionsWithLinks = allStorySections.filter(section => Array.isArray(section.personagem_ids));
  const canFilter = sectionsWithLinks.length > 0;
  const sections = character && canFilter
    ? allStorySections.filter(section => section.personagem_ids?.includes(character.id))
    : allStorySections;

  storyFilter.hidden = !character;
  if (character) {
    filterLabel.textContent = canFilter
      ? `Cenas relacionadas a ${character.nome}`
      : `Personagem selecionado: ${character.nome}`;
  }

  if (character && canFilter && sections.length === 0) {
    storyText.innerHTML = `<p class="story-empty">${escapeHTML(character.nome)} não está associado a uma seção do conto.</p>`;
    return;
  }

  if (!Array.isArray(sections) || sections.length === 0) {
    storyText.innerHTML = '<p class="story-empty">Ainda não há seções do conto para ler.</p>';
    return;
  }

  storyText.innerHTML = sections.map((section, index) => {
    const paragraphs = Array.isArray(section.paragrafos) ? section.paragrafos : [];
    const sourceNumber = Number(section.id?.match(/SCENE-(\d+)$/)?.[1]) || index + 1;
    return `<section class="story-chapter" id="${escapeHTML(section.id ?? `capitulo-${index + 1}`)}" aria-labelledby="chapter-${index + 1}">
      <p class="chapter-number">Capítulo ${String(sourceNumber).padStart(2, '0')}</p>
      <h3 id="chapter-${index + 1}">${escapeHTML(section.titulo)}</h3>
      ${paragraphs.map(paragraph => `<p>${escapeHTML(paragraph)}</p>`).join('')}
    </section>`;
  }).join('');
}

async function loadReader() {
  try {
    const [charactersResponse, storyResponse] = await Promise.all([
      fetch('./snowflake/03_personagens.json'),
      fetch('./snowflake/10_conto.json')
    ]);
    if (!charactersResponse.ok || !storyResponse.ok) {
      throw new Error('Não encontrei os arquivos de personagens e conto. Confira se a página está sendo servida a partir da raiz do repositório.');
    }
    const [charactersData, storyData] = await Promise.all([charactersResponse.json(), storyResponse.json()]);
    const characters = charactersData.conteudo?.personagens;
    const story = storyData.conteudo;
    if (!Array.isArray(characters) || !story || !Array.isArray(story.secoes)) {
      throw new Error('Os arquivos da Lore ainda não têm a estrutura de personagens e conto esperada.');
    }

    allStorySections = story.secoes;
    if (story.titulo) storyTitle.textContent = story.titulo;
    if (story.logline) storyLogline.textContent = story.logline;
    renderCharacters(characters);
    renderStory();
    castGrid.setAttribute('aria-busy', 'false');
    storyText.setAttribute('aria-busy', 'false');
  } catch (error) {
    castGrid.setAttribute('aria-busy', 'false');
    storyText.setAttribute('aria-busy', 'false');
    castGrid.hidden = true;
    storyText.hidden = true;
    errorMessage.textContent = error instanceof Error ? error.message : 'Erro desconhecido.';
    errorPanel.hidden = false;
  }
}

clearFilter.addEventListener('click', () => {
  currentCharacter = null;
  renderStory();
  document.querySelectorAll('[data-character]').forEach(button => button.setAttribute('aria-pressed', 'false'));
  document.querySelectorAll('[data-character-card]').forEach(card => card.classList.remove('is-active'));
});

loadReader();
