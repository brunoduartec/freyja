// Junta o grafo de pistas (estrutura) e o texto autoral (contrato em specs/161-prototipo-dia1-playtest/schema-texto.md)
// num caso 'day' validado por validateCase. Uso:
//   node Tools/MysteryWeb/scripts/build-dia1.mjs --graph docs/design/grafo-pistas-dia1.json --text Tools/MysteryWeb/data/dia1-texto.json --out Tools/MysteryWeb/data/case-dia1.json
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { validateCase } from '../src/case-loader.mjs';

const RELIABILITY = new Set(['true', 'belief', 'omission', 'protective_lie', 'opinion']);

const DEFAULTS = {
  dayLabel: 'Dia 1',
  clockActions: 24,
  wrongDeliveryCost: 3,
  victims: ['raul', 'lidia', 'marina'],
  possessed: 'artur',
  caterpillar: { foundBy: ['E15', 'E13', 'E14'], location: 'horta' },
};

const fail = message => { throw new Error(message); };
const low = id => String(id).toLowerCase();

export function buildCase(graph, text, options = {}) {
  // O grafo de cada dia traz as próprias opções (possuído, vítimas, relógio, lugar do lagarto).
  const cfg = { ...DEFAULTS, ...(graph.options ?? {}), ...options };
  const meta = text.meta ?? fail('Texto ausente: meta');
  for (const key of ['id', 'title', 'introduction', 'question', 'opening']) {
    if (!meta[key]) fail(`Texto ausente: meta.${key}`);
  }
  const characters = text.characters ?? {};
  const places = text.places ?? {};
  const textEvidence = text.evidence ?? {};
  const textConclusions = text.conclusions ?? {};
  const flavor = text.flavor ?? [];
  const graphEvidence = new Map(graph.evidence.map(e => [e.id, e]));

  const characterList = Object.entries(characters).map(([id, c]) => {
    if (!c?.name) fail(`Texto ausente: personagem ${id} sem nome`);
    return { id, name: c.name, profile: c.profile ?? '', position: c.position, relationships: [], routine: '', knowledge: [], beliefs: [], omissions: [] };
  });

  const sourceOf = (id, evidenceId) => {
    if (characters[id]) return { kind: 'person', id, label: characters[id].name };
    if (places[id]) return { kind: places[id].kind, id, label: places[id].label };
    return fail(`Fonte ${id} da pista ${evidenceId} não existe no texto (personagens ou lugares)`);
  };

  // Conclusões: uma afirmação e uma hipótese cada; as alternativas do grafo alimentam claimIds e minOrigins.
  const claims = [];
  const hypotheses = [];
  const claimsByEvidence = new Map();
  for (const c of graph.conclusions) {
    const t = textConclusions[c.id] ?? fail(`Texto ausente para a conclusão ${c.id}`);
    if (!t.text || !t.conclusion) fail(`Texto ausente: conclusão ${c.id} sem text ou conclusion`);
    const claimId = `claim-${low(c.id)}`;
    claims.push({ id: claimId, text: t.text, true: true });
    const alternatives = c.alternatives.map(alt => {
      const origins = new Set(alt.map(eid => (graphEvidence.get(eid) ?? fail(`Pista ${eid} citada em ${c.id} não existe no grafo`)).origin_id));
      return { evidenceIds: alt.map(low), minOrigins: Math.max(1, origins.size) };
    });
    hypotheses.push({ id: `h-${low(c.id)}`, text: t.text, conclusion: t.conclusion, contradictions: [], alternatives });
    for (const alt of c.alternatives) {
      for (const eid of alt) {
        const list = claimsByEvidence.get(eid) ?? [];
        if (!list.includes(claimId)) list.push(claimId);
        claimsByEvidence.set(eid, list);
      }
    }
  }

  // Afirmações do grafo. Falsa: o depoimento que a assere liga-se a ela (assertedBy); refutedBy só é checado
  // (a peça refutadora não se liga à falsa, senão o motor a sinalizaria como refutada por si mesma).
  // Verdadeira fora das conclusões: liga as pistas em supportedBy.
  const textClaims = text.claims ?? {};
  for (const gc of graph.claims ?? []) {
    const t = textClaims[gc.id] ?? fail(`Texto ausente para a afirmação ${gc.id}`);
    if (!t.text) fail(`Texto ausente: afirmação ${gc.id} sem text`);
    const claimId = `claim-${low(gc.id)}`;
    const linked = gc.true === false ? (gc.assertedBy ?? []) : (gc.supportedBy ?? []);
    if (gc.true === false) {
      const refutedBy = gc.refutedBy ?? [];
      if (refutedBy.length === 0 || linked.length === 0) fail(`Afirmação falsa ${gc.id} sem refutedBy ou assertedBy`);
      for (const eid of refutedBy) if (!graphEvidence.has(eid)) fail(`Pista ${eid} citada na afirmação ${gc.id} não existe no grafo`);
      claims.push({ id: claimId, text: t.text, true: false, refutedBy: refutedBy.map(low) });
    } else if (gc.true === true) {
      if (linked.length === 0) fail(`Afirmação verdadeira ${gc.id} sem supportedBy`);
      claims.push({ id: claimId, text: t.text, true: true });
    } else fail(`Afirmação ${gc.id} do grafo sem true booleano`);
    for (const eid of linked) {
      (graphEvidence.get(eid) ?? fail(`Pista ${eid} citada na afirmação ${gc.id} não existe no grafo`));
      const list = claimsByEvidence.get(eid) ?? [];
      if (!list.includes(claimId)) list.push(claimId);
      claimsByEvidence.set(eid, list);
    }
  }

  const origins = new Map();
  const evidence = [];
  const interactions = [];
  for (const e of graph.evidence) {
    const t = textEvidence[e.id] ?? fail(`Texto ausente para a pista ${e.id}`);
    if (!t.title || !t.description) fail(`Texto ausente: pista ${e.id} sem title ou description`);
    const interaction = t.interaction ?? fail(`Texto ausente: pista ${e.id} sem interaction`);
    if (!interaction.title || !Array.isArray(interaction.lines) || interaction.lines.length === 0) {
      fail(`Texto ausente: interação da pista ${e.id} sem title ou lines`);
    }
    const claimIds = claimsByEvidence.get(e.id) ?? [];
    if (claimIds.length === 0) fail(`Pista ${e.id} não aparece em nenhuma alternativa de conclusão`);

    const originId = low(e.origin_id);
    origins.set(originId, { id: originId });
    const source = sourceOf(e.source, e.id);
    if (e.reliability !== undefined && !RELIABILITY.has(e.reliability)) fail(`Confiabilidade inválida em ${e.id}: ${e.reliability}`);
    if (e.signOf !== undefined && !characters[e.signOf]) fail(`Sinal ${e.signOf} da pista ${e.id} não existe no texto`);
    evidence.push({
      id: low(e.id), title: t.title, description: t.description, nature: e.nature, origin_id: originId,
      claimIds, source, author_proposal: Boolean(t.author_proposal),
      ...(e.reliability !== undefined ? { reliability: e.reliability } : {}),
      ...(e.signOf !== undefined ? { signOf: low(e.signOf) } : {}),
    });

    // Via 'present': a interação só abre com a peça apresentada (motor: responseToEvidenceId).
    let responseToEvidenceId;
    if (e.via !== undefined) {
      if (e.via !== 'present') fail(`Via desconhecida na pista ${e.id}: ${e.via}`);
      if (!graphEvidence.has(e.presentEvidence)) fail(`Pista apresentada de ${e.id} não existe no grafo: ${e.presentEvidence}`);
      responseToEvidenceId = low(e.presentEvidence);
    }

    // Acesso: conversa com pessoa (talk, ou observação de personagem) ou ponto de um lugar (explore).
    let access;
    if (e.access === 'talk' || characters[e.source]) {
      if (!characters[e.source]) fail(`Conversa da pista ${e.id} sem personagem na fonte`);
      access = { characterId: e.source };
    } else if (e.access === 'explore' && places[e.source]) {
      const place = places[e.source];
      access = { point: { ...place.point, label: place.label } };
    } else {
      fail(`Acesso inválido na pista ${e.id} (fonte ${e.source}, acesso ${e.access})`);
    }
    const lines = interaction.lines.map((line, index, all) => (
      index === all.length - 1
        ? { speaker: line.speaker, text: line.text, effects: { evidence: [low(e.id)] } }
        : { speaker: line.speaker, text: line.text }
    ));
    interactions.push({
      id: `i-${low(e.id)}`, title: interaction.title, ...access,
      ...(responseToEvidenceId ? { responseToEvidenceId } : {}),
      condition: { allEvidence: (e.requires ?? []).map(low) }, lines,
    });
  }

  for (const f of flavor) {
    if (!f.id || !f.characterId || !f.title || !Array.isArray(f.lines)) fail(`Texto inválido em flavor: ${f.id ?? '(sem id)'}`);
    interactions.push({ id: f.id, title: f.title, characterId: f.characterId, condition: {}, lines: f.lines });
  }

  // Mostrar (present) sem pista nova: a peça apresentada é a condição; a reação não concede pistas.
  for (const r of text.reactions ?? []) {
    if (!r.id || !r.characterId || !r.presentEvidence || !r.title || !Array.isArray(r.lines) || r.lines.length === 0) {
      fail(`Texto inválido em reactions: ${r.id ?? '(sem id)'}`);
    }
    if (!characters[r.characterId]) fail(`Reação ${r.id} sem personagem no texto: ${r.characterId}`);
    if (!graphEvidence.has(r.presentEvidence)) fail(`Reação ${r.id} apresenta pista inexistente: ${r.presentEvidence}`);
    const shown = low(r.presentEvidence);
    interactions.push({
      id: low(r.id), title: r.title, characterId: r.characterId, responseToEvidenceId: shown,
      condition: { allEvidence: [shown] }, lines: r.lines,
    });
  }

  const data = {
    id: meta.id, version: 1, profile: 'day', title: meta.title, introduction: meta.introduction, question: meta.question,
    clock: { actions: cfg.clockActions, wrongDeliveryCost: cfg.wrongDeliveryCost }, victims: cfg.victims, possessed: cfg.possessed,
    caterpillar: { foundBy: cfg.caterpillar.foundBy.map(low), location: cfg.caterpillar.location },
    markers: [], characters: characterList, origins: [...origins.values()], claims, evidence, interactions, hypotheses,
    ...(graph.options ? { dayLabel: cfg.dayLabel } : {}),
    scenarios: [{ id: cfg.dayLabel.toLowerCase().replace(/\s+/g, ''), title: cfg.dayLabel, opening: meta.opening, prepareActions: [], lostSources: [] }],
    assets: [],
  };
  if (text.guidance) {
    const g = text.guidance;
    data.guidance = {
      ...g,
      ...(g.immediate ? { immediate: g.immediate.map(low) } : {}),
      ...(g.leads ? {
        leads: g.leads.map(lead => {
          const target = lead.target?.type === 'place'
            ? { ...lead.target, id: places[lead.target.id]?.label ?? fail(`Lugar ${lead.target.id} do encaminhamento ${lead.id} não existe no texto`) }
            : lead.target;
          return { ...lead, ...(lead.afterEvidence != null ? { afterEvidence: low(lead.afterEvidence) } : {}), target };
        }),
      } : {}),
    };
  }
  return validateCase(data);
}

function option(args, name) {
  const index = args.indexOf(name);
  return index >= 0 ? args[index + 1] : undefined;
}

async function main(args) {
  const graphArg = option(args, '--graph');
  const textArg = option(args, '--text');
  const outArg = option(args, '--out');
  if (!graphArg || !textArg || !outArg) {
    fail('Uso: node Tools/MysteryWeb/scripts/build-dia1.mjs --graph <grafo.json> --text <texto.json> --out <caso.json>');
  }
  const graph = JSON.parse(await readFile(path.resolve(graphArg), 'utf8'));
  const text = JSON.parse(await readFile(path.resolve(textArg), 'utf8'));
  const data = buildCase(graph, text);
  const outPath = path.resolve(outArg);
  await mkdir(path.dirname(outPath), { recursive: true });
  await writeFile(outPath, JSON.stringify(data, null, 2) + '\n');
  process.stdout.write(`Caso ${data.id} gerado: ${data.evidence.length} pistas, ${data.hypotheses.length} conclusões, ${data.interactions.length} interações -> ${outPath}\n`);
}

if (process.argv[1] && pathToFileURL(path.resolve(process.argv[1])).href === import.meta.url) {
  main(process.argv.slice(2)).catch(error => {
    process.stderr.write(`${error.message}\n`);
    process.exitCode = 1;
  });
}
