// Estado do Dia 1: relógio de ações, lagarto e pôr do sol. Funções puras (não mutam os argumentos).
const COSTED_KINDS = new Set(['examine','talk','take','deliver']);

function mulberry32(seed) {
  let a = seed >>> 0;
  return () => {
    a = (a + 0x6D2B79F5) >>> 0;
    let t = a;
    t = Math.imul(t ^ (t >>> 15), t | 1);
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

const result = (day, feedback = '') => ({ok:true, day, feedback});
const fail = (day, feedback) => ({ok:false, day, feedback});
const nameOf = (data, id) => data.characters.find(c => c.id === id)?.name ?? id;

export function createDay(data, {seed = 0} = {}) {
  return {remaining: data.clock.actions, caterpillar: 'hidden', wrongDeliveries: 0, over: false, outcome: null, victim: null, dead: [], seed, log: []};
}

export function isSunset(day) {
  return day.remaining <= 0 || day.over;
}

export function spendAction(day, kind) {
  const next = structuredClone(day);
  if (COSTED_KINDS.has(kind)) next.remaining = Math.max(0, next.remaining - 1);
  next.log.push({kind, remaining: next.remaining});
  return result(next);
}

export function canTakeCaterpillar(data, knownEvidence) {
  return (data.caterpillar?.foundBy ?? []).some(id => knownEvidence.includes(id));
}

export function takeCaterpillar(data, day, knownEvidence) {
  if (isSunset(day)) return fail(day, 'Não há ações restantes hoje.');
  if (day.caterpillar === 'held') return fail(day, 'Você já está com o lagarto.');
  if (!canTakeCaterpillar(data, knownEvidence)) return fail(day, 'Ainda não há pistas que levem ao lagarto.');
  const next = spendAction(day, 'take').day;
  next.caterpillar = 'held';
  next.log.push({kind: 'caterpillar', event: 'taken'});
  return result(next, 'Você pegou o lagarto.');
}

// supported: a escolha veio com peças que sustentam a pessoa (canAccuse). Sem isso, a entrega é um chute.
export function deliver(data, day, characterId, {supported = false} = {}) {
  if (isSunset(day)) return fail(day, 'Não há ações restantes hoje.');
  if (day.caterpillar !== 'held') return fail(day, 'Você não está com o lagarto.');
  if (!data.characters.some(c => c.id === characterId)) return fail(day, 'Pessoa desconhecida.');
  const next = spendAction(day, 'deliver').day;
  const correct = characterId === data.possessed;
  const chute = !supported;
  next.caterpillar = 'hidden';
  next.log.push({kind: 'caterpillar', event: 'delivered', characterId, correct, chute});
  if (correct) {
    next.over = true;
    next.outcome = 'cured';
    return {...result(next, `${nameOf(data, characterId)} voltou a si com o lagarto nas mãos.`), correct, chute};
  }
  const extra = (data.clock?.wrongDeliveryCost ?? 1) - 1;
  next.remaining = Math.max(0, next.remaining - extra);
  next.wrongDeliveries += 1;
  return {...result(next, 'O lagarto escapa e volta a se esconder.'), correct, chute};
}

export function resolveSunset(data, day) {
  const next = structuredClone(day);
  if (next.over) return result(next);
  const alive = (data.victims ?? []).filter(id => !next.dead.includes(id));
  next.over = true;
  if (alive.length === 0) {
    next.outcome = 'spared';
    next.log.push({kind: 'sunset', event: 'spared'});
    return result(next, 'Ninguém morreu esta noite.');
  }
  const draw = mulberry32(next.seed)();
  const victim = alive[Math.floor(draw * alive.length)];
  next.outcome = 'death';
  next.victim = victim;
  next.dead.push(victim);
  next.log.push({kind: 'sunset', event: 'death', victim});
  return result(next, `Ao pôr do sol, ${nameOf(data, victim)} foi encontrado morto.`);
}
