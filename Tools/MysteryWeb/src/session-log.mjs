// Registro de sessão do Dia 1: módulo puro, sem DOM, sem timestamps e sem dados do navegador ou pessoais.
// Funções não mutam os argumentos.
const EVENT_TYPES = new Set(['start','examine','talk','advance','close','present','take','deliver','propose','confront','tab','sunset','restart']);
const PAYLOAD_KEYS = ['interactionId','characterId','evidenceId','evidenceIds','hypothesisId','accepted','remaining','outcome','victim','correct','cost','pair','result','tab'];

export function createLog({caseId, seed} = {}) {
  return {version: 1, caseId, seed, events: []};
}

export function logEvent(log, type, payload = {}) {
  if (!EVENT_TYPES.has(type)) throw new Error(`Tipo de evento desconhecido: ${type}`);
  const event = {n: log.events.length + 1, type};
  for (const key of PAYLOAD_KEYS) {
    if (Object.prototype.hasOwnProperty.call(payload, key)) event[key] = payload[key];
  }
  return {...log, events: [...log.events, event]};
}

export function summarizeLog(log, day, knownEvidence = []) {
  return {
    caseId: log.caseId,
    seed: log.seed,
    outcome: day.outcome,
    wrongDeliveries: day.wrongDeliveries,
    remaining: day.remaining,
    victim: day.victim,
    evidenceCount: knownEvidence.length,
    events: log.events.length,
  };
}

export function exportLog(log, day, knownEvidence, knownAt = {}) {
  const out = {
    version: log.version,
    caseId: log.caseId,
    seed: log.seed,
    summary: summarizeLog(log, day, knownEvidence),
    clues: knownEvidence.map(id => ({evidenceId: id, atAction: knownAt[id] ?? null})),
    events: log.events,
  };
  return JSON.stringify(out, null, 2);
}
