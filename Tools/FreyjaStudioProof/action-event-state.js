// Estado visual do prop derivado do tempo global da sequência (spec 109, US2).
// Função pura: o mesmo instante produz o mesmo estado, qualquer que seja o histórico de reprodução ou busca.
// Attach/detach não executam efeitos de jogo; só informam se o prop preview está preso ao anchor.
//
// Spec 119 (schema v7): várias instâncias de prop, cada uma com ID lógico próprio. `propStateAt` continua
// servindo v1–v6 (um prop); `propInstanceStatesAt` e `checkPropEvents` valem por instância.

const EVENT_TYPES = ["attach", "detach"];
const TIME_EPSILON = 1e-9;

export const PROP_EVENT_TYPES = ["attach", "detach", "transfer"];
export const PROP_HANDS = ["RightHand", "LeftHand"];
export const PROP_MAX_INSTANCES = 3;
// Eventos no mesmo instante: detach < transfer < attach; depois propInstanceId (ordinal). Igual no Unity (spec 119).
export const PROP_EVENT_RANK = { detach: 0, transfer: 1, attach: 2 };

/** Erro de regra de evento; `eventIndex` aponta o evento (null para regra global). */
export class PropEventError extends RangeError {
  constructor(eventIndex, message) {
    super(message);
    this.name = "PropEventError";
    this.eventIndex = eventIndex;
  }
}

/**
 * @param {{id: string, durationSeconds: number}[]} segments sequência em ordem de reprodução
 * @param {{id: string, type: "attach"|"detach", segmentId: string, localTimeSeconds: number}[]} events
 * @param {number} absoluteTime tempo global da sequência
 * @returns {{attached: boolean, lastEventId: string|null, time: number}}
 */
export function propStateAt(segments, events, absoluteTime) {
  if (!Number.isFinite(absoluteTime)) throw new TypeError("O tempo da sequência deve ser finito.");
  if (!Array.isArray(events) || events.length === 0) return { attached: false, lastEventId: null, time: 0 };
  if (!Array.isArray(segments) || segments.length < 1) throw new RangeError("A sequência não tem segmentos.");

  const starts = new Map();
  let total = 0;
  for (const segment of segments) {
    starts.set(segment.id, { start: total, duration: segment.durationSeconds });
    total += segment.durationSeconds;
  }

  if (events.length !== 2) throw new RangeError("A ação exige um attach e um detach.");
  const times = new Map();
  for (const event of events) {
    const segment = starts.get(event.segmentId);
    if (!segment) throw new RangeError("O segmento do evento não existe na sequência.");
    if (!Number.isFinite(event.localTimeSeconds) || event.localTimeSeconds < 0 || event.localTimeSeconds > segment.duration) {
      throw new RangeError("Tempo local fora da duração do segmento.");
    }
    if (!EVENT_TYPES.includes(event.type) || times.has(event.type)) throw new RangeError("A ação exige um attach e um detach.");
    times.set(event.type, { id: event.id, time: segment.start + event.localTimeSeconds });
  }

  const attach = times.get("attach");
  const detach = times.get("detach");
  if (!attach || !detach) throw new RangeError("A ação exige um attach e um detach.");
  if (Math.abs(attach.time - detach.time) < 1e-9) throw new RangeError("Attach e detach não podem ocupar o mesmo tempo global.");
  if (attach.time > detach.time) throw new RangeError("O attach deve preceder o detach na sequência.");

  // Somas de durações em ponto flutuante podem deslocar um instante exato em ~1e-15; a tolerância mantém a fronteira.
  const time = Math.min(Math.max(absoluteTime, 0), total);
  const reached = (event) => event.time <= time + TIME_EPSILON;
  const occurred = [attach, detach].filter(reached).sort((a, b) => a.time - b.time).at(-1);
  return {
    attached: reached(attach) && !(time + TIME_EPSILON >= detach.time),
    lastEventId: occurred?.id ?? null,
    time,
  };
}

// ---------- Spec 119: várias instâncias (schema v7) ----------

const ordinal = (a, b) => (a < b ? -1 : a > b ? 1 : 0);

function segmentStarts(segments) {
  const starts = new Map();
  let total = 0;
  for (const segment of segments) {
    starts.set(segment.id, { start: total, duration: segment.durationSeconds, index: starts.size, phase: segment.phase ?? "execute" });
    total += segment.durationSeconds;
  }
  return { starts, total };
}

/**
 * Ordena eventos de todas as instâncias pelo tempo global; empates pela regra estável (tipo, depois instância).
 * Valida segmento e tempo local de cada evento; erros carregam o índice do evento.
 */
export function orderPropEvents(segments, events) {
  if (!Array.isArray(segments) || segments.length < 1) throw new RangeError("A sequência não tem segmentos.");
  const { starts } = segmentStarts(segments);
  return events.map((event, eventIndex) => {
    const segment = starts.get(event.segmentId);
    if (!segment) throw new PropEventError(eventIndex, "O segmento do evento não existe na sequência.");
    if (!Number.isFinite(event.localTimeSeconds) || event.localTimeSeconds < 0 || event.localTimeSeconds > segment.duration) {
      throw new PropEventError(eventIndex, "Tempo local fora da duração do segmento.");
    }
    return { event, eventIndex, time: segment.start + event.localTimeSeconds, phase: segment.phase };
  }).sort((a, b) => (Math.abs(a.time - b.time) > TIME_EPSILON ? a.time - b.time : 0)
    || PROP_EVENT_RANK[a.event.type] - PROP_EVENT_RANK[b.event.type]
    || ordinal(a.event.propInstanceId, b.event.propInstanceId)
    || a.eventIndex - b.eventIndex);
}

function initialStates(props) {
  return new Map(props.map((prop) => [prop.id, { attached: false, anchor: prop.anchor, fit: prop.fit, lastEventId: null, base: prop }]));
}

// Aplica um evento ao estado das instâncias; falha com a mensagem da regra violada.
function applyPropEvent(states, item) {
  const { event, eventIndex } = item;
  const state = states.get(event.propInstanceId);
  const fail = (message) => new PropEventError(eventIndex, message);
  const handBusy = (semanticId) => [...states.entries()].some(([id, other]) =>
    id !== event.propInstanceId && other.attached && other.anchor.semanticId === semanticId);
  if (event.type === "attach") {
    if (state.attached) throw fail("Attach com prop já anexado.");
    if (handBusy(state.base.anchor.semanticId)) throw fail("Duas instâncias não podem estar anexadas à mesma mão ao mesmo tempo.");
    Object.assign(state, { attached: true, anchor: state.base.anchor, fit: state.base.fit });
  } else if (event.type === "detach") {
    if (!state.attached) throw fail("Detach sem prop anexado.");
    state.attached = false;
  } else {
    if (!state.attached) throw fail("Transferência exige a instância anexada.");
    if (!event.toAnchor || event.toAnchor.semanticId === state.anchor.semanticId) throw fail("A transferência precisa de outra mão.");
    if (handBusy(event.toAnchor.semanticId)) throw fail("Duas instâncias não podem estar anexadas à mesma mão ao mesmo tempo.");
    Object.assign(state, { anchor: event.toAnchor, fit: event.toFit });
  }
  state.lastEventId = event.id;
}

/**
 * Estado de cada instância no instante `absoluteTime`: Map<propInstanceId, {attached, anchor, fit, lastEventId}>.
 * Só aplica os eventos já ocorridos, na ordem estável; não reavalia a regra de iteração (ver checkPropEvents).
 */
export function propInstanceStatesAt(segments, props, events, absoluteTime) {
  if (!Number.isFinite(absoluteTime)) throw new TypeError("O tempo da sequência deve ser finito.");
  if (!Array.isArray(segments) || segments.length < 1) throw new RangeError("A sequência não tem segmentos.");
  const { total } = segmentStarts(segments);
  const time = Math.min(Math.max(absoluteTime, 0), total);
  const states = initialStates(props);
  for (const item of orderPropEvents(segments, events ?? [])) {
    if (item.time > time + TIME_EPSILON) break;
    applyPropEvent(states, item);
  }
  return new Map([...states].map(([id, state]) => [id, { attached: state.attached, anchor: state.anchor, fit: state.fit, lastEventId: state.lastEventId }]));
}

/**
 * Valida os eventos de todas as instâncias contra a linha do tempo (spec 119, regras 1–4):
 * - evento referencia instância existente; transfer só com `transferEnabled` (capacidade aprovada);
 * - sem dois eventos da mesma instância no mesmo instante;
 * - attach/detach/transfer valem por instância; mesma mão não se repete no mesmo instante;
 * - por fase, o conjunto anexado no início de cada iteração é o do fim (sem acúmulo); transfer na Execução
 *   só com repetição única (`repeatOnce`), pois mudaria a mão de cada iteração;
 * - ao fim, todas as instâncias estão desanexadas e cada uma teve attach e detach.
 * Lança PropEventError com `eventIndex` quando a falha é de um evento.
 */
export function checkPropEvents(segments, props, events, { transferEnabled = false, repeatOnce = true } = {}) {
  if (props.length < 1 || props.length > PROP_MAX_INSTANCES) throw new PropEventError(null, `A ação aceita de 1 a ${PROP_MAX_INSTANCES} instâncias de prop.`);
  const ids = props.map((prop) => prop.id);
  if (new Set(ids).size !== ids.length) throw new PropEventError(null, "IDs de instância de prop repetidos.");
  events.forEach((event, eventIndex) => {
    if (!ids.includes(event.propInstanceId)) throw new PropEventError(eventIndex, "Evento referencia outra instância de prop.");
    if (!PROP_EVENT_TYPES.includes(event.type)) throw new PropEventError(eventIndex, "Tipo de evento não suportado.");
    if (event.type !== "transfer") return;
    if (!transferEnabled) throw new PropEventError(eventIndex, "Transferência não aprovada: a capacidade transfer está desabilitada para esta geração e rig.");
    if (!PROP_HANDS.includes(event.toAnchor?.semanticId) || typeof event.toAnchor.nodePath !== "string" || !event.toAnchor.nodePath.trim())
      throw new PropEventError(eventIndex, "O destino da transferência deve ser RightHand ou LeftHand com o caminho do osso.");
    if (!event.toFit || typeof event.toFit !== "object") throw new PropEventError(eventIndex, "A transferência exige o ajuste de destino.");
  });
  const ordered = orderPropEvents(segments, events);
  for (let index = 1; index < ordered.length; index += 1) {
    const [previous, current] = [ordered[index - 1], ordered[index]];
    if (previous.event.propInstanceId === current.event.propInstanceId && Math.abs(previous.time - current.time) < TIME_EPSILON)
      throw new PropEventError(current.eventIndex, "Dois eventos do mesmo prop no mesmo instante.");
  }
  const states = initialStates(props);
  const buckets = { enter: [], execute: [], exit: [] };
  for (const item of ordered) (buckets[item.phase] ?? buckets.execute).push(item);
  for (const item of buckets.enter) applyPropEvent(states, item);
  const iterationStart = snapshotOf(states);
  for (const item of buckets.execute) applyPropEvent(states, item);
  const iterationEnd = snapshotOf(states);
  if (iterationStart.attached.join() !== iterationEnd.attached.join())
    throw new PropEventError(null, "Eventos de execução devem deixar o prop no estado inicial de cada iteração; anexo sem detach na mesma iteração acumularia.");
  if (!repeatOnce && iterationStart.anchors.join() !== iterationEnd.anchors.join())
    throw new PropEventError(null, "Transferência na Execução exige repetição única: a mão de cada iteração precisa ser a mesma.");
  for (const item of buckets.exit) applyPropEvent(states, item);
  for (const prop of props) {
    const own = events.filter((event) => event.propInstanceId === prop.id);
    if (!own.some((event) => event.type === "attach") || !own.some((event) => event.type === "detach"))
      throw new PropEventError(null, "Cada instância de prop precisa de um attach e um detach.");
  }
  if ([...states.values()].some((state) => state.attached)) throw new PropEventError(null, "Ao fim da saída o prop deve estar desanexado.");
}

// Foto do estado por instância (ordem dos props) para comparar início e fim de uma fase.
function snapshotOf(states) {
  const entries = [...states.entries()];
  return {
    attached: entries.map(([id, state]) => `${id}:${state.attached}`),
    anchors: entries.map(([id, state]) => `${id}:${state.anchor.semanticId}`),
  };
}
