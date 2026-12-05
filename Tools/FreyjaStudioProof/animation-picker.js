// Seletor pesquisável e agrupado de animações (spec 130, T009). Usado pelo Template Editor e pelo Composer.
// O estado e as regras ficam em animation-catalog-state.js; aqui só há DOM, teclado, ARIA e a ponte de preparação em lote.
import {
  STATE_LABELS, countStates, filter, filterOptions, groupBy, normalize, search, windowOf, withPinned,
} from "./animation-catalog-state.js";

const WINDOW_ROWS = 60;
const BATCH_LIMIT = 150;
const BATCH_POLL_MS = 1200;
const DURATION_FILTERS = {
  "": {}, short: { maxDuration: 2 }, middle: { minDuration: 2, maxDuration: 4 }, long: { minDuration: 4 },
};
const TERMINAL = ["done", "cancelled", "failed"];

const escapeHtml = (value) => String(value ?? "").replace(/[&<>"']/g, (char) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[char]);

/** Aviso de altura de raiz (spec 150) junto ao clip; vazio quando o clip não tem aviso. Só exibição: não altera seleção. */
export function warningMarkup(item) {
  return item?.warning ? `<span class="picker-warning">${escapeHtml(item.warning)}</span>` : "";
}

export function authHeaders() {
  let token = "";
  try { token = sessionStorage.getItem("freyja-studio-authoring") || localStorage.getItem("freyja-studio-authoring") || ""; } catch { token = ""; }
  return token ? { Authorization: "Bearer " + token } : {};
}

async function batchRequest(method, path, body) {
  const response = await fetch(path, {
    method, cache: "no-store",
    headers: { ...authHeaders(), ...(body ? { "Content-Type": "application/json" } : {}) },
    body: body ? JSON.stringify(body) : undefined,
  });
  const payload = await response.json().catch(() => ({}));
  if (!response.ok) throw Object.assign(new Error(payload.error || "Falha ao falar com o Studio."), { status: response.status, code: payload.code });
  return payload;
}

/**
 * Monta o seletor dentro de `root`. `input` é o campo oculto que guarda o id escolhido
 * (dispara `change` ao escolher, como o `<select>` que substitui).
 */
export function mountAnimationPicker({ root, input, labelId, idPrefix = "clip", onChange = () => {}, onCatalogChanged = () => {} }) {
  const ids = { list: `${idPrefix}-list`, search: `${idPrefix}-search`, count: `${idPrefix}-count` };
  root.classList.add("clip-picker");
  root.innerHTML = `
    <div class="clip-picker-search-row">
      <input id="${ids.search}" class="clip-picker-search" type="search" role="combobox" aria-expanded="true"
        aria-autocomplete="list" aria-controls="${ids.list}" aria-labelledby="${labelId} ${ids.count}"
        placeholder="Buscar por nome, pacote ou grupo" autocomplete="off" spellcheck="false">
    </div>
    <div class="clip-picker-filters" role="group" aria-label="Filtros de animação">
      <label>Grupo <select data-filter="group"><option value="">Todos</option></select></label>
      <label>Estado <select data-filter="state">
        <option value="">Todos</option><option value="ready">Prontas</option><option value="not-prepared">Não preparadas</option>
        <option value="incompatible">Incompatíveis</option><option value="ignored">Ignoradas</option></select></label>
      <label>Loop <select data-filter="loop"><option value="">Todos</option><option value="loop">Em loop</option><option value="once">Únicas</option></select></label>
      <label>Duração <select data-filter="duration"><option value="">Qualquer</option><option value="short">Até 2 s</option>
        <option value="middle">De 2 a 4 s</option><option value="long">Acima de 4 s</option></select></label>
      <label class="clip-picker-check"><input type="checkbox" data-filter="compatibleOnly"> Só utilizáveis</label>
    </div>
    <p id="${ids.count}" class="clip-picker-summary" aria-live="polite"></p>
    <div id="${ids.list}" class="clip-picker-list" role="listbox" aria-labelledby="${labelId}" tabindex="-1"></div>
    <p class="clip-picker-more" hidden><button type="button" data-action="more">Mostrar mais</button></p>
    <div class="clip-picker-actions">
      <button type="button" data-action="prepare-one" disabled>Preparar este</button>
      <button type="button" data-action="prepare-visible" disabled>Preparar visíveis</button>
      <button type="button" data-action="cancel" hidden>Cancelar lote</button>
    </div>
    <progress class="clip-picker-progress" hidden max="1" value="0" aria-label="Progresso da preparação"></progress>
    <p class="clip-picker-status" role="status"></p>`;

  const $ = (selector) => root.querySelector(selector);
  const searchInput = $(`#${ids.search}`);
  const listEl = $(`#${ids.list}`);
  const summaryEl = $(`#${ids.count}`);
  const moreEl = $(".clip-picker-more");
  const progressEl = $(".clip-picker-progress");
  const statusEl = $(".clip-picker-status");
  const cancelButton = $('[data-action="cancel"]');
  const prepareOne = $('[data-action="prepare-one"]');
  const prepareVisible = $('[data-action="prepare-visible"]');
  const filterEls = Object.fromEntries([...root.querySelectorAll("[data-filter]")].map((el) => [el.dataset.filter, el]));

  const state = {
    all: [], options: { group: "", state: "", loop: "", duration: "", compatibleOnly: false }, query: "",
    selectedId: input.value || "", focusId: "", activeId: "", collapsed: new Set(), limit: WINDOW_ROWS,
    rows: [], visibleItems: [], batch: null,
  };

  const isSelectable = (item) => item.state === "ready";
  const describe = (item) => {
    const parts = [STATE_LABELS[item.state] ?? item.state];
    if (item.diagnostic) parts.push(item.diagnostic);
    return parts.join(" · ");
  };

  function setStatus(text, error = false) {
    statusEl.textContent = text;
    statusEl.classList.toggle("error", error);
  }

  function refreshGroupOptions() {
    const groups = filterOptions(state.all).groups;
    const current = state.options.group;
    filterEls.group.replaceChildren(new Option("Todos", ""), ...groups.map((group) => new Option(group || "(raiz)", group, false, group === current)));
  }

  function compute() {
    const filtered = filter(search(state.all, state.query), {
      group: state.options.group, state: state.options.state, loop: state.options.loop,
      compatibleOnly: state.options.compatibleOnly, ...DURATION_FILTERS[state.options.duration],
    });
    const selectedId = state.selectedId;
    const entries = withPinned(filtered, state.all, selectedId);
    const pinned = entries.find((entry) => entry.pinned)?.item ?? null;
    const flat = [];
    if (pinned) flat.push({ kind: "item", item: pinned, pinned: true });
    for (const pkg of groupBy(filtered)) {
      flat.push({ kind: "package", label: pkg.package, count: pkg.count });
      for (const group of pkg.groups) {
        const key = `${pkg.package}\u0001${group.group}`;
        const collapsed = state.collapsed.has(key) && !state.query;
        flat.push({ kind: "group", key, label: group.label, count: group.items.length, collapsed });
        if (!collapsed) for (const item of group.items) flat.push({ kind: "item", item, pinned: false });
      }
    }
    state.visibleItems = filtered;
    state.rows = flat;
    return { filtered, flat };
  }

  function renderOption(item, pinned) {
    const selected = item.id === state.selectedId;
    const focused = item.id === state.focusId;
    const selectable = isSelectable(item);
    const classes = ["clip-option", `state-${item.state}`, selected ? "selected" : "", focused ? "focus-target" : "", selectable ? "" : "unavailable", pinned ? "pinned" : ""].join(" ").trim();
    const id = `${idPrefix}-opt-${item.id.replace(/[^a-zA-Z0-9]/g, "_")}`;
    return `<div id="${id}" class="${classes}" role="option" data-id="${escapeHtml(item.id)}" aria-selected="${selected}"
        aria-disabled="${!selectable}" title="${escapeHtml(describe(item))}">
      <span class="clip-option-name">${escapeHtml(item.displayName)}</span>
      <span class="clip-option-meta">${item.durationSeconds ? Number(item.durationSeconds).toFixed(1) + " s" : "—"}${item.loop ? " · loop" : ""}</span>
      <span class="clip-option-state">${escapeHtml(STATE_LABELS[item.state] ?? item.state)}</span>
      ${pinned ? '<span class="clip-option-pin">Selecionada</span>' : ""}
      ${item.diagnostic ? `<span class="clip-option-diagnostic">${escapeHtml(item.diagnostic)}</span>` : ""}
      ${warningMarkup(item)}
    </div>`;
  }

  function render() {
    const { filtered } = compute();
    const counts = countStates(state.all);
    summaryEl.textContent = `${filtered.length} de ${counts.total} animações · ${counts.ready} prontas · ${counts["not-prepared"]} não preparadas · ${counts.incompatible} incompatíveis · ${counts.ignored} ignoradas`;
    const windowed = windowOf(state.rows, 0, state.limit);
    const emptyNote = filtered.length === 0 ? '<p class="clip-picker-empty" role="presentation">Nenhuma animação com estes filtros.</p>' : "";
    listEl.innerHTML = windowed.items.map((row) => {
      if (row.kind === "package") return `<div class="clip-package" role="presentation">${escapeHtml(row.label)} <span>${row.count}</span></div>`;
      if (row.kind === "group") {
        return `<div class="clip-group" role="presentation"><button type="button" class="clip-group-toggle" data-group="${escapeHtml(row.key)}"
          aria-expanded="${!row.collapsed}">${row.collapsed ? "▸" : "▾"} ${escapeHtml(row.label)} <span>${row.count}</span></button></div>`;
      }
      return renderOption(row.item, row.pinned);
    }).join("") + emptyNote;
    moreEl.hidden = !windowed.hasMore;
    moreEl.querySelector("button").textContent = `Mostrar mais (${windowed.total - windowed.end} linhas restantes)`;
    const focusItem = state.all.find((item) => item.id === state.focusId);
    prepareOne.disabled = !(focusItem && focusItem.state === "not-prepared") || Boolean(state.batch);
    prepareOne.textContent = focusItem?.state === "not-prepared" ? `Preparar “${focusItem.displayName}”` : "Preparar este";
    const preparable = filtered.filter((item) => item.state === "not-prepared");
    prepareVisible.disabled = preparable.length === 0 || Boolean(state.batch);
    prepareVisible.textContent = `Preparar visíveis (${Math.min(preparable.length, BATCH_LIMIT)})`;
    searchInput.setAttribute("aria-expanded", "true");
    if (state.activeId) searchInput.setAttribute("aria-activedescendant", optionDomId(state.activeId));
    else searchInput.removeAttribute("aria-activedescendant");
  }

  const optionDomId = (id) => `${idPrefix}-opt-${id.replace(/[^a-zA-Z0-9]/g, "_")}`;

  function select(id) {
    const item = state.all.find((entry) => entry.id === id);
    if (!item || !isSelectable(item)) return false;
    state.selectedId = id;
    state.focusId = id;
    input.value = id;
    input.dispatchEvent(new Event("change", { bubbles: true }));
    onChange(id);
    render();
    return true;
  }

  function moveActive(step) {
    const options = state.rows.filter((row) => row.kind === "item" && state.rows.indexOf(row) < state.limit);
    if (options.length === 0) return;
    const index = Math.max(0, options.findIndex((row) => row.item.id === state.activeId));
    const next = step === "start" ? 0 : step === "end" ? options.length - 1 : Math.min(options.length - 1, Math.max(0, index + step));
    state.activeId = options[next].item.id;
    state.focusId = state.activeId;
    render();
    document.getElementById(optionDomId(state.activeId))?.scrollIntoView({ block: "nearest" });
  }

  listEl.addEventListener("click", (event) => {
    const toggle = event.target.closest(".clip-group-toggle");
    if (toggle) {
      const key = toggle.dataset.group;
      if (state.collapsed.has(key)) state.collapsed.delete(key); else state.collapsed.add(key);
      render();
      return;
    }
    const option = event.target.closest('[role="option"]');
    if (!option) return;
    const item = state.all.find((entry) => entry.id === option.dataset.id);
    if (!item) return;
    state.activeId = item.id;
    state.focusId = item.id;
    if (isSelectable(item)) select(item.id); else { setStatus(describe(item)); render(); }
    searchInput.focus();
  });

  searchInput.addEventListener("input", () => {
    state.query = searchInput.value;
    state.limit = WINDOW_ROWS;
    state.activeId = "";
    render();
  });

  searchInput.addEventListener("keydown", (event) => {
    if (event.key === "ArrowDown") { event.preventDefault(); moveActive(1); }
    else if (event.key === "ArrowUp") { event.preventDefault(); moveActive(-1); }
    else if (event.key === "Home") { event.preventDefault(); moveActive("start"); }
    else if (event.key === "End") { event.preventDefault(); moveActive("end"); }
    else if (event.key === "Enter") {
      event.preventDefault();
      const active = state.all.find((item) => item.id === state.activeId);
      if (active) select(active.id);
    } else if (event.key === "Escape") {
      if (state.query) { searchInput.value = ""; state.query = ""; state.activeId = ""; render(); }
      else if (state.activeId) { state.activeId = ""; render(); }
    }
  });

  for (const key of ["group", "state", "loop", "duration", "compatibleOnly"]) {
    filterEls[key].addEventListener("change", () => {
      state.options[key] = key === "compatibleOnly" ? filterEls[key].checked : filterEls[key].value;
      state.limit = WINDOW_ROWS;
      render();
    });
  }

  $('[data-action="more"]').addEventListener("click", () => {
    state.limit += WINDOW_ROWS;
    render();
  });

  function preparationTarget() {
    return state.all.find((item) => item.id === state.focusId && item.state === "not-prepared") ?? null;
  }

  async function runBatch(ids, label) {
    if (state.batch) return;
    setStatus(`${label}: enviando pedido ao Unity…`);
    let accepted;
    try {
      accepted = await batchRequest("POST", "/api/animations/prepare", { ids: ids.slice(0, BATCH_LIMIT) });
    } catch (error) {
      setStatus(error.message, true);
      return;
    }
    state.batch = { requestId: accepted.requestId, total: accepted.total ?? ids.length, done: 0, cancelling: false };
    cancelButton.hidden = false;
    cancelButton.disabled = false;
    progressEl.hidden = false;
    progressEl.max = Math.max(1, state.batch.total);
    progressEl.value = 0;
    render();
    const skipped = accepted.skipped?.length ? ` ${accepted.skipped.length} já estavam prontas.` : "";
    let final = null;
    while (!final) {
      await new Promise((resolve) => setTimeout(resolve, BATCH_POLL_MS));
      try {
        const progress = await batchRequest("GET", `/api/animations/prepare/${encodeURIComponent(state.batch.requestId)}`);
        state.batch.done = progress.done ?? 0;
        progressEl.value = state.batch.done;
        const failures = progress.failed?.length ?? 0;
        setStatus(`${label}: ${state.batch.done} de ${state.batch.total}${failures ? ` · ${failures} falha(s)` : ""}.${skipped}`);
        if (TERMINAL.includes(progress.status)) final = progress;
      } catch (error) {
        final = { status: "failed", diagnostic: error.message, failed: [] };
      }
    }
    const failures = final.failed?.length ?? 0;
    const outcome = final.status === "done" ? "concluído" : final.status === "cancelled" ? "cancelado" : "não concluído";
    setStatus(`${label} ${outcome}: ${final.done ?? 0} de ${state.batch.total} preparadas${failures ? `, ${failures} com falha` : ""}.${final.diagnostic ? " " + final.diagnostic : ""}`,
      final.status !== "done");
    state.batch = null;
    cancelButton.hidden = true;
    progressEl.hidden = true;
    onCatalogChanged();
    window.dispatchEvent(new CustomEvent("studio:catalog-updated"));
    render();
  }

  prepareOne.addEventListener("click", () => {
    const target = preparationTarget();
    if (target) runBatch([target.id], `Preparar “${target.displayName}”`);
  });
  prepareVisible.addEventListener("click", () => {
    const ids = state.visibleItems.filter((item) => item.state === "not-prepared").map((item) => item.id);
    if (ids.length) runBatch(ids, "Preparar visíveis");
  });
  cancelButton.addEventListener("click", async () => {
    if (!state.batch || state.batch.cancelling) return;
    state.batch.cancelling = true;
    cancelButton.disabled = true;
    setStatus("Cancelando: o Unity termina o clipe atual e para.");
    try { await batchRequest("DELETE", `/api/animations/prepare/${encodeURIComponent(state.batch.requestId)}`); }
    catch (error) { setStatus(error.message, true); }
  });

  return {
    /** Recebe a lista de animações (qualquer estado). `selectedId` é mantido mesmo fora do filtro. */
    setItems(items, { selectedId } = {}) {
      state.all = normalize((Array.isArray(items) ? items : []).map((item) => ({ type: "animation", ...item })));
      if (selectedId !== undefined) {
        state.selectedId = selectedId || "";
        input.value = state.selectedId;
      }
      if (!state.focusId || !state.all.some((item) => item.id === state.focusId)) state.focusId = state.selectedId;
      refreshGroupOptions();
      render();
    },
    /** Muda só a seleção (sem disparar change), como o `select.value` anterior. */
    setValue(id) {
      state.selectedId = id || "";
      input.value = state.selectedId;
      render();
    },
    get value() { return state.selectedId; },
    setStatus,
    get busy() { return Boolean(state.batch); },
  };
}
