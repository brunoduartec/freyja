// Estado visual do prop derivado do tempo global da sequência (spec 109, US2).
// Função pura: o mesmo instante produz o mesmo estado, qualquer que seja o histórico de reprodução ou busca.
// Attach/detach não executam efeitos de jogo; só informam se o prop preview está preso ao anchor.

const EVENT_TYPES = ["attach", "detach"];
const TIME_EPSILON = 1e-9;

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
