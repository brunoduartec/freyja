const assert = (test, message) => { if (!test) throw new Error(message); };
const list = value => value ?? [];
const idPattern = /^[a-z][a-z0-9_-]*$/;
const RELIABILITY = ['true','belief','omission','protective_lie','opinion'];

export function validateCase(data) {
  assert(data && typeof data === 'object', 'Caso inválido');
  assert(idPattern.test(data.id) && Number.isInteger(data.version) && data.version > 0, 'Identificação do caso inválida');
  assert(data.profile === undefined || ['pilot','day'].includes(data.profile), 'Perfil desconhecido');
  const day = data.profile === 'day';
  for (const key of ['title','introduction','question']) assert(typeof data[key] === 'string' && data[key].length > 0, `Texto do caso ausente: ${key}`);
  const groups = ['characters', 'origins', 'claims', 'evidence', 'interactions', 'hypotheses', 'scenarios'];
  const ids = {};
  for (const group of groups) {
    assert(Array.isArray(data[group]), `${group}: lista obrigatória`);
    ids[group] = new Set();
    for (const item of data[group]) {
      assert(idPattern.test(item.id), `${group}: ID inválido ${item.id}`);
      assert(!ids[group].has(item.id), `${group}: ID duplicado ${item.id}`);
      ids[group].add(item.id);
    }
  }
  assert(day ? data.characters.length >= 1 : data.characters.length === 3, day ? 'O dia exige ao menos um personagem' : 'O piloto exige três personagens');
  assert(data.scenarios.length > 0, 'Cenários ausentes');
  assert(day ? data.evidence.length >= 1 && data.evidence.length <= 40 : data.evidence.length >= 6 && data.evidence.length <= 9, day ? 'O dia exige de uma a quarenta evidências' : 'O piloto exige seis a nove evidências');
  assert(Array.isArray(data.markers) && data.markers.length <= (day ? 8 : 4) && new Set(data.markers).size === data.markers.length, 'Marcadores inválidos');
  const ref = (group, id) => assert(ids[group].has(id), `${group}: referência inválida ${id}`);
  const refs = (group, values) => { assert(Array.isArray(values), `${group}: referências devem ser lista`); values.forEach(id => ref(group, id)); };
  const markerRefs = values => { assert(Array.isArray(values), 'Marcadores devem ser lista'); values.forEach(id => assert(data.markers.includes(id), `Marcador inválido ${id}`)); };
  const position = (point, label) => {
    assert(point && Number.isFinite(point.x) && Number.isFinite(point.y) && point.x >= 0 && point.x <= 1 && point.y >= 0 && point.y <= 1, `Coordenada inválida ${label}`);
  };
  const condition = (value = {}) => {
    assert(value && typeof value === 'object' && !Array.isArray(value), 'Condição inválida');
    for (const key of Object.keys(value)) assert(['allEvidence', 'anyEvidence', 'alive', 'markers', 'notMarkers'].includes(key), `Condição desconhecida ${key}`);
    for (const key of ['allEvidence', 'anyEvidence']) if (value[key]) refs('evidence', value[key]);
    if (value.anyEvidence) assert(value.anyEvidence.length > 0, 'Regra OU vazia');
    if (value.alive) refs('characters', value.alive);
    for (const key of ['markers', 'notMarkers']) if (value[key]) markerRefs(value[key]);
  };
  for (const c of data.characters) {
    assert(typeof c.name === 'string' && c.name.length, `Nome ausente ${c.id}`);
    position(c.position, c.id);
    if (day && !c.portrait) continue;
    const rect = c.portrait?.rect;
    assert(rect && ['x','y','width','height'].every(k => Number.isFinite(rect[k])), `Retrato inválido ${c.id}`);
    assert(rect.x >= 0 && rect.y >= 0 && rect.width > 0 && rect.height > 0 && rect.x + rect.width <= 1 && rect.y + rect.height <= 1, `Retângulo inválido ${c.id}`);
  }
  for (const claim of data.claims) {
    assert(typeof claim.true === 'boolean' && typeof claim.text === 'string', `Afirmação inválida ${claim.id}`);
    if (claim.refutedBy !== undefined) assert(Array.isArray(claim.refutedBy) && claim.refutedBy.every(id => ids.evidence.has(id)), `Pista que refuta inválida em ${claim.id}`);
  }
  for (const e of data.evidence) {
    assert(['observation', 'testimony'].includes(e.nature), `Natureza inválida ${e.id}`);
    if (e.reliability !== undefined) {
      assert(e.nature === 'testimony', `Confiabilidade só vale para depoimento ${e.id}`);
      assert(RELIABILITY.includes(e.reliability), `Confiabilidade inválida ${e.id}`);
    }
    if (e.signOf !== undefined) assert(ids.characters.has(e.signOf), `Sinal de pessoa inválido ${e.id}`);
    ref('origins', e.origin_id);
    refs('claims', e.claimIds);
    assert(e.claimIds.length > 0, `Evidência sem afirmação ${e.id}`);
    assert(e.source && ['person','document','place','object'].includes(e.source.kind) && typeof e.source.id === 'string' && e.source.label, `Fonte inválida ${e.id}`);
    if (e.source.kind === 'person') ref('characters', e.source.id);
    assert(e.nature !== 'testimony' || e.source.kind === 'person', `Depoimento sem pessoa ${e.id}`);
    assert(e.nature !== 'observation' || e.source.kind !== 'person' || day, `Observação mal atribuída ${e.id}`);
  }
  for (const interaction of data.interactions) {
    assert(Boolean(interaction.characterId) !== Boolean(interaction.point), `Interação precisa de pessoa ou ponto ${interaction.id}`);
    if (interaction.characterId) ref('characters', interaction.characterId);
    if (interaction.point) position(interaction.point, interaction.id);
    if (interaction.responseToEvidenceId) ref('evidence', interaction.responseToEvidenceId);
    condition(interaction.condition);
    assert(Array.isArray(interaction.lines) && interaction.lines.length > 0, `Falas vazias ${interaction.id}`);
    for (const line of interaction.lines) {
      assert(typeof line.text === 'string' && line.text.length > 0 && typeof line.speaker === 'string', `Fala inválida ${interaction.id}`);
      const effects = line.effects ?? {};
      Object.keys(effects).forEach(key => assert(['evidence','setMarkers','clearMarkers'].includes(key), `Efeito desconhecido ${key}`));
      refs('evidence', list(effects.evidence));
      markerRefs(list(effects.setMarkers)); markerRefs(list(effects.clearMarkers));
      for (const eid of list(effects.evidence)) {
        const e = data.evidence.find(item => item.id === eid);
        if (e.nature === 'testimony') assert(e.source.id === interaction.characterId, `Fonte mal atribuída ${eid} em ${interaction.id}`);
        else assert(interaction.point || interaction.characterId, `Observação sem acesso ${eid}`);
      }
    }
  }
  const grantedEvidence = new Set(data.interactions.flatMap(i => i.lines.flatMap(line => line.effects?.evidence ?? [])));
  for (const e of data.evidence) assert(grantedEvidence.has(e.id), `Evidência sem aquisição: ${e.id}`);
  for (const h of data.hypotheses) {
    assert(Array.isArray(h.alternatives), `Alternativas ausentes ${h.id}`);
    refs('evidence', list(h.contradictions));
    for (const alt of h.alternatives) {
      refs('evidence', alt.evidenceIds);
      const minEvidence = day ? 1 : 2;
      assert(alt.evidenceIds.length >= minEvidence && new Set(alt.evidenceIds).size === alt.evidenceIds.length, `Regra vazia ou repetida ${h.id}`);
      assert(Number.isInteger(alt.minOrigins) && alt.minOrigins >= minEvidence, `Origens insuficientes ${h.id}`);
      const origins = new Set(alt.evidenceIds.map(id => data.evidence.find(e => e.id === id).origin_id));
      assert(origins.size >= alt.minOrigins, `Origens compartilhadas em ${h.id}`);
    }
  }
  assert(data.hypotheses.some(h => h.alternatives.length), 'Nenhuma hipótese sustentada');
  for (const scenario of data.scenarios) {
    refs('characters', scenario.lostSources);
    assert(Array.isArray(scenario.prepareActions), `Preparação inválida ${scenario.id}`);
    assert(typeof scenario.opening === 'string' && scenario.opening.length > 0, `Abertura ausente ${scenario.id}`);
    for (const action of scenario.prepareActions) {
      assert(['talk','present','advance','examine'].includes(action.type), `Ação prévia inválida ${scenario.id}`);
      if (action.interactionId) ref('interactions', action.interactionId);
      if (action.evidenceId) ref('evidence', action.evidenceId);
    }
  }
  const assetIds = new Set();
  for (const asset of list(data.assets)) {
    assert(!assetIds.has(asset.id), `Asset duplicado ${asset.id}`);
    assetIds.add(asset.id);
    assert(typeof asset.path === 'string' && /^assets\/[a-zA-Z0-9._/-]+$/.test(asset.path) && !asset.path.includes('..'), `Caminho de asset inválido ${asset.id}`);
  }
  for (const c of data.characters) if (c.portrait) assert(assetIds.has(c.portrait.asset), `Asset do retrato não existe: ${c.id}`);
  if (data.clock !== undefined) assert(data.clock && Number.isInteger(data.clock.actions) && data.clock.actions >= 1 && data.clock.actions <= 100, 'Relógio inválido');
  if (data.clock?.wrongDeliveryCost !== undefined) assert(Number.isInteger(data.clock.wrongDeliveryCost) && data.clock.wrongDeliveryCost >= 1 && data.clock.wrongDeliveryCost <= 10, 'Custo da entrega errada inválido');
  if (data.victims !== undefined) refs('characters', data.victims);
  if (data.possessed !== undefined) ref('characters', data.possessed);
  if (data.caterpillar !== undefined) {
    const cat = data.caterpillar;
    assert(cat && Array.isArray(cat.foundBy) && cat.foundBy.length > 0, 'Lagarta sem pistas de localização');
    refs('evidence', cat.foundBy);
    assert(typeof cat.location === 'string' && cat.location.length > 0, 'Local da lagarta inválido');
  }
  if (data.guidance !== undefined) validateGuidance(data, ids);
  return data;
}

function validateGuidance(data, ids) {
  const g = data.guidance;
  assert(g && typeof g === 'object' && !Array.isArray(g), 'Orientação inválida');
  const evidenceRef = id => assert(ids.evidence.has(id), `Orientação: pista inexistente ${id}`);
  const hypothesisIds = new Set(data.hypotheses.map(h => h.id));
  const objectives = list(g.objectives);
  assert(Array.isArray(objectives), 'Orientação: objetivos devem ser lista');
  const objectiveIds = new Set();
  for (const o of objectives) {
    assert(o && typeof o.id === 'string' && o.id.length, 'Orientação: objetivo sem id');
    assert(!objectiveIds.has(o.id), `Orientação: objetivo duplicado ${o.id}`);
    objectiveIds.add(o.id);
    for (const key of ['text', 'hint']) assert(typeof o[key] === 'string' && o[key].length, `Orientação: objetivo ${o.id} sem ${key}`);
    assert(typeof o.conclusion === 'string' && hypothesisIds.has(`h-${o.conclusion.toLowerCase()}`), `Orientação: conclusão inexistente ${o.conclusion} no objetivo ${o.id}`);
  }
  assert(Array.isArray(list(g.immediate)), 'Orientação: imediatas devem ser lista');
  list(g.immediate).forEach(id => evidenceRef(String(id).toLowerCase()));
  assert(Array.isArray(list(g.openAtStart)), 'Orientação: abertos no início devem ser lista');
  for (const id of list(g.openAtStart)) assert(ids.characters.has(id), `Orientação: personagem inexistente ${id}`);
  const places = new Set(data.interactions.filter(i => i.point).map(i => i.point.label));
  assert(Array.isArray(list(g.leads)), 'Orientação: encaminhamentos devem ser lista');
  const leadIds = new Set();
  for (const lead of list(g.leads)) {
    assert(lead && typeof lead.id === 'string' && lead.id.length, 'Orientação: encaminhamento sem id');
    assert(!leadIds.has(lead.id), `Orientação: encaminhamento duplicado ${lead.id}`);
    leadIds.add(lead.id);
    if (lead.afterEvidence != null) evidenceRef(String(lead.afterEvidence).toLowerCase());
    const t = lead.target;
    assert(t && ['character', 'place'].includes(t.type), `Orientação: alvo inválido em ${lead.id}`);
    if (t.type === 'character') assert(ids.characters.has(t.id), `Orientação: personagem inexistente ${t.id} em ${lead.id}`);
    else assert(places.has(t.id), `Orientação: lugar inexistente ${t.id} em ${lead.id}`);
  }
}

export async function loadCase(url = 'data/case.json') {
  const response = await fetch(url);
  if (!response.ok) throw new Error(`Não foi possível carregar o caso (${response.status})`);
  return validateCase(await response.json());
}
