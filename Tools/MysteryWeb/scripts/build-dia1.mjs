// Junta o grafo de pistas (estrutura) e o texto autoral (contrato em specs/161-prototipo-dia1-playtest/schema-texto.md)
// num caso 'day' validado por validateCase. Uso:
//   node Tools/MysteryWeb/scripts/build-dia1.mjs --graph docs/design/grafo-pistas-dia1.json --text Tools/MysteryWeb/data/dia1-texto.json --out Tools/MysteryWeb/data/case-dia1.json
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { validateCase } from '../src/case-loader.mjs';

const DEFAULTS = {
  clockActions: 24,
  wrongDeliveryCost: 1,
  victims: ['raul', 'lidia', 'marina'],
  possessed: 'artur',
  caterpillar: { foundBy: ['E15', 'E13', 'E14'], location: 'horta' },
};

const fail = message => { throw new Error(message); };
const low = id => String(id).toLowerCase();

export function buildCase(graph, text, options = {}) {
  const cfg = { ...DEFAULTS, ...options };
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
    evidence.push({
      id: low(e.id), title: t.title, description: t.description, nature: e.nature, origin_id: originId,
      claimIds, source: sourceOf(e.source, e.id), author_proposal: Boolean(t.author_proposal),
    });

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
      condition: { allEvidence: (e.requires ?? []).map(low) }, lines,
    });
  }

  for (const f of flavor) {
    if (!f.id || !f.characterId || !f.title || !Array.isArray(f.lines)) fail(`Texto inválido em flavor: ${f.id ?? '(sem id)'}`);
    interactions.push({ id: f.id, title: f.title, characterId: f.characterId, condition: {}, lines: f.lines });
  }

  const data = {
    id: meta.id, version: 1, profile: 'day', title: meta.title, introduction: meta.introduction, question: meta.question,
    clock: { actions: cfg.clockActions, wrongDeliveryCost: cfg.wrongDeliveryCost }, victims: cfg.victims, possessed: cfg.possessed,
    caterpillar: { foundBy: cfg.caterpillar.foundBy.map(low), location: cfg.caterpillar.location },
    markers: [], characters: characterList, origins: [...origins.values()], claims, evidence, interactions, hypotheses,
    scenarios: [{ id: 'dia1', title: 'Dia 1', opening: meta.opening, prepareActions: [], lostSources: [] }],
    assets: [],
  };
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
  process.stdout.write(`Caso do Dia 1 gerado: ${data.evidence.length} pistas, ${data.hypotheses.length} conclusões, ${data.interactions.length} interações -> ${outPath}\n`);
}

if (process.argv[1] && pathToFileURL(path.resolve(process.argv[1])).href === import.meta.url) {
  main(process.argv.slice(2)).catch(error => {
    process.stderr.write(`${error.message}\n`);
    process.exitCode = 1;
  });
}
