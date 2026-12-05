// Estado puro do seletor de animações (spec 130). Sem DOM: usado pelo Template Editor, pelo Composer e pelo MCP.
// Os itens vêm de `source-catalog.json` (type "animation") com os campos novos: package, group, displayName, state, diagnostic.

export const ANIMATION_STATES = Object.freeze(["ready", "not-prepared", "incompatible", "ignored"]);
export const STATE_LABELS = Object.freeze({
  ready: "Pronta",
  "not-prepared": "Não preparada",
  incompatible: "Incompatível",
  ignored: "Ignorada",
});
export const NO_PACKAGE = "Sem pacote";
export const ROOT_GROUP = "(raiz)";

/** Texto para comparação: sem acentos e sem caixa. */
export function foldText(value) {
  return String(value ?? "").normalize("NFD").replace(/[̀-ͯ]/g, "").toLowerCase();
}

/** Nome legível quando o catálogo não traz displayName: "HumanF@Fishing01 - Begin" → "Fishing 01 · Begin". */
export function cleanDisplayName(name) {
  const text = String(name ?? "").replace(/^Human[A-Za-z]*@/, "").trim();
  if (!text) return "";
  return text.split(/\s+-\s+|-/)
    .map((part) => part.replace(/_/g, " ").replace(/([A-Za-z])(\d)/g, "$1 $2").replace(/\s+/g, " ").trim())
    .filter(Boolean)
    .join(" · ");
}

/** Estado do clipe: o campo `state` novo; catálogos antigos usam `status` (ready ou não preparado). */
export function stateOf(item) {
  if (ANIMATION_STATES.includes(item?.state)) return item.state;
  return item?.status === "ready" ? "ready" : "not-prepared";
}

const compareText = (a, b) => (a < b ? -1 : a > b ? 1 : 0);

function compareItems(a, b) {
  return compareText(a.package, b.package) || compareText(a.group, b.group) ||
    compareText(foldText(a.displayName), foldText(b.displayName)) || compareText(a.id, b.id);
}

/**
 * Animações do catálogo, sem duplicata (mesmo id), com campos derivados e ordenação estável
 * por pacote, grupo, nome de exibição e id.
 */
export function normalize(items) {
  const seen = new Set();
  const records = [];
  for (const item of Array.isArray(items) ? items : []) {
    if (item?.type !== "animation" || typeof item.id !== "string" || seen.has(item.id)) continue;
    seen.add(item.id);
    records.push({
      ...item,
      displayName: item.displayName || cleanDisplayName(item.name) || item.name || item.id,
      package: item.package || NO_PACKAGE,
      group: item.group || "",
      state: stateOf(item),
      diagnostic: item.diagnostic || "",
      // Spec 150: aviso de altura de raiz (campo heightWarning do catálogo). Não bloqueia: state e seleção não mudam.
      warning: item.heightWarning || "",
      heightClass: item.heightClass || "",
      durationSeconds: Number(item.durationSeconds) || 0,
      loop: Boolean(item.loop),
    });
  }
  return records.sort(compareItems);
}

/** Busca por todas as palavras, sem acento, em nome, nome de exibição, pacote e grupo. */
export function search(items, query) {
  const words = foldText(query).split(/\s+/).filter(Boolean);
  if (words.length === 0) return items;
  return items.filter((item) => {
    const haystack = foldText([item.name, item.displayName, item.package, item.group].join(" "));
    return words.every((word) => haystack.includes(word));
  });
}

/**
 * Filtros: group (caminho exato ou subgrupo), state (string ou lista), loop ("loop" | "once"),
 * minDuration / maxDuration (segundos) e compatibleOnly (exclui incompatíveis e ignorados).
 */
export function filter(items, options = {}) {
  const { group = "", state = "", loop = "", minDuration, maxDuration, compatibleOnly = false } = options;
  const states = state ? (Array.isArray(state) ? state : [state]) : null;
  return items.filter((item) => {
    if (group && item.group !== group && !item.group.startsWith(group + "/")) return false;
    if (states && !states.includes(item.state)) return false;
    if (loop === "loop" && !item.loop) return false;
    if (loop === "once" && item.loop) return false;
    if (Number.isFinite(minDuration) && item.durationSeconds < minDuration) return false;
    if (Number.isFinite(maxDuration) && item.durationSeconds > maxDuration) return false;
    if (compatibleOnly && (item.state === "incompatible" || item.state === "ignored")) return false;
    return true;
  });
}

/** Pacote → grupo, preservando a ordem de `items` (que já vem ordenada). */
export function groupBy(items) {
  const packages = new Map();
  for (const item of items) {
    if (!packages.has(item.package)) packages.set(item.package, new Map());
    const groups = packages.get(item.package);
    const key = item.group || "";
    if (!groups.has(key)) groups.set(key, []);
    groups.get(key).push(item);
  }
  return [...packages].map(([name, groups]) => {
    const list = [...groups].map(([group, members]) => ({ group, label: group || ROOT_GROUP, items: members }));
    return { package: name, count: list.reduce((total, entry) => total + entry.items.length, 0), groups: list };
  });
}

/** Janela de itens para renderização parcial: nunca cria mais que `size` elementos. */
export function windowOf(list, offset = 0, size = 50) {
  const total = list.length;
  const start = Math.min(Math.max(0, Math.floor(offset)), total);
  const end = Math.min(total, start + Math.max(1, Math.floor(size)));
  return { items: list.slice(start, end), total, offset: start, end, hasPrevious: start > 0, hasMore: end < total };
}

/**
 * Garante que o selecionado apareça mesmo fora do filtro atual: vai para o topo, marcado como `pinned`.
 * Sem seleção, ou com seleção já presente no resultado, devolve a lista filtrada sem mudança.
 */
export function withPinned(filtered, all, selectedId) {
  if (!selectedId) return filtered.map((item) => ({ item, pinned: false }));
  const inFiltered = filtered.find((item) => item.id === selectedId);
  if (inFiltered) return filtered.map((item) => ({ item, pinned: false }));
  const selected = all.find((item) => item.id === selectedId);
  return selected ? [{ item: selected, pinned: true }, ...filtered.map((item) => ({ item, pinned: false }))] : filtered.map((item) => ({ item, pinned: false }));
}

/** Contagem por estado, para o resumo do seletor. */
export function countStates(items) {
  const counts = { total: items.length };
  for (const state of ANIMATION_STATES) counts[state] = 0;
  for (const item of items) counts[item.state] += 1;
  return counts;
}

/** Valores distintos para os filtros de grupo e pacote. */
export function filterOptions(items) {
  return {
    packages: [...new Set(items.map((item) => item.package))],
    groups: [...new Set(items.map((item) => item.group))].sort(compareText),
  };
}
