// Seção "Pastas de animação" (spec 130, T007). Lista, adiciona, remove, ativa/desativa e mostra o diagnóstico por pasta.
// Alterações ficam como rascunho até "Salvar pastas" (a API substitui a lista inteira pela ponte do Unity).
import { authHeaders } from "./animation-picker.js";

const escapeHtml = (value) => String(value ?? "").replace(/[&<>"']/g, (char) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[char]);

async function call(method, path, body) {
  const response = await fetch(path, {
    method, cache: "no-store",
    headers: { ...authHeaders(), ...(body ? { "Content-Type": "application/json" } : {}) },
    body: body ? JSON.stringify(body) : undefined,
  });
  const payload = await response.json().catch(() => ({}));
  if (!response.ok) {
    const error = new Error(payload.error || "Não foi possível falar com o Studio.");
    Object.assign(error, { status: response.status, code: payload.code, current: payload.animationFolders ?? null });
    throw error;
  }
  return payload;
}

/** Monta a seção em `root`. Com `lazy`, não lê o Unity até o primeiro `reload()` (abertura do diálogo). */
export function mountAnimationFoldersPanel(root, { lazy = false } = {}) {
  root.classList.add("animation-folders");
  root.innerHTML = `
    <h3 id="animationFoldersTitle">Pastas de animação</h3>
    <p class="hint">Cada pasta é lida por inteiro (inclusive subpastas) e todos os clipes dela entram no seletor de animações. Modelos e props continuam nas pastas fixas acima.</p>
    <p class="hint folders-status" role="status" aria-live="polite"></p>
    <ul class="folder-list" aria-labelledby="animationFoldersTitle"></ul>
    <form class="folder-add">
      <label>Adicionar pasta (caminho dentro de Assets)
        <input name="path" type="text" autocomplete="off" spellcheck="false" placeholder="Assets/ThirdParty/Nome do pacote">
      </label>
      <button type="submit">Adicionar pasta</button>
    </form>
    <h4>Sugestões de pacotes do projeto</h4>
    <ul class="folder-suggestions"></ul>
    <div class="folder-actions">
      <button type="button" data-action="save" disabled>Salvar pastas</button>
      <button type="button" data-action="discard" disabled>Descartar</button>
      <button type="button" data-action="reload">Ler do Unity</button>
    </div>
    <p class="folder-error hint" role="alert" hidden></p>`;

  const $ = (selector) => root.querySelector(selector);
  const statusEl = $(".folders-status");
  const listEl = $(".folder-list");
  const suggestionsEl = $(".folder-suggestions");
  const errorEl = $(".folder-error");
  const saveButton = $('[data-action="save"]');
  const discardButton = $('[data-action="discard"]');
  const state = { saved: [], draft: [], suggestions: [], known: [], source: "", warning: "", diagnostic: "", confirm: "", notice: "", busy: false };

  const dirty = () => JSON.stringify(state.draft) !== JSON.stringify(state.saved);

  function setError(text) {
    errorEl.hidden = !text;
    errorEl.textContent = text || "";
  }

  function render() {
    const sourceText = state.source === "unity" ? "Lista lida do Unity." : state.source === "cache" ? "Mostrando a última lista conhecida." : "";
    statusEl.textContent = [state.notice, state.warning, sourceText, state.diagnostic].filter(Boolean).join(" ");
    listEl.innerHTML = state.draft.length === 0
      ? '<li class="folder-empty">Nenhuma pasta configurada. Adicione uma abaixo.</li>'
      : state.draft.map((folder, index) => {
        const saved = state.saved.find((entry) => entry.path === folder.path);
        const changed = !saved || saved.enabled !== folder.enabled;
        return `<li class="folder-row${folder.enabled ? "" : " disabled"}">
          <label><input type="checkbox" data-action="toggle" data-index="${index}" ${folder.enabled ? "checked" : ""}>
            <span class="folder-label">${escapeHtml(folder.label)}</span></label>
          <code>${escapeHtml(folder.path)}</code>
          ${folder.diagnostic ? `<p class="folder-diagnostic">${escapeHtml(folder.diagnostic)}</p>` : ""}
          ${changed && dirty() ? '<span class="folder-changed">alteração não salva</span>' : ""}
          <button type="button" data-action="remove" data-index="${index}">Remover ${escapeHtml(folder.label)}</button>
        </li>`;
      }).join("");
    const shown = new Set(state.draft.map((folder) => folder.path));
    const available = state.suggestions.filter((item) => !shown.has(item.path));
    suggestionsEl.innerHTML = available.length === 0
      ? '<li class="folder-empty">Nenhuma sugestão pendente.</li>'
      : available.map((item) => `<li class="folder-suggestion">
          <span>${escapeHtml(item.label)}</span> <code>${escapeHtml(item.path)}</code>
          ${item.fbxCount !== null && item.fbxCount !== undefined ? `<span class="folder-count">${item.fbxCount} FBX</span>` : ""}
          ${state.confirm === item.path
            ? `<span class="folder-confirm" role="group" aria-label="Confirmar inclusão">Adicionar esta pasta à lista?
                 <button type="button" data-action="confirm-suggest" data-path="${escapeHtml(item.path)}">Confirmar</button>
                 <button type="button" data-action="cancel-suggest">Cancelar</button></span>`
            : `<button type="button" data-action="suggest" data-path="${escapeHtml(item.path)}">Adicionar…</button>`}
        </li>`).join("");
    saveButton.disabled = !dirty() || state.busy;
    discardButton.disabled = !dirty() || state.busy;
  }

  function adopt(payload) {
    state.saved = (payload.animationFolders ?? []).map((folder) => ({ ...folder }));
    state.draft = state.saved.map((folder) => ({ ...folder }));
    state.suggestions = payload.suggestions ?? [];
    state.known = payload.knownSuggestions ?? state.known;
    state.source = payload.source ?? "";
    state.warning = payload.warning ?? "";
    state.diagnostic = payload.stale ? (payload.diagnostic ?? "") : "";
    render();
  }

  async function load() {
    state.busy = true;
    state.notice = "";
    statusEl.textContent = "Lendo as pastas do Unity…";
    render();
    try {
      adopt(await call("GET", "/api/source-folders"));
    } catch (error) {
      setError(error.message);
    } finally {
      state.busy = false;
      render();
    }
  }

  async function save() {
    state.busy = true;
    state.notice = "";
    setError("");
    render();
    try {
      const payload = await call("PUT", "/api/source-folders/animations", {
        animationFolders: state.draft.map(({ path, enabled, label }) => ({ path, enabled, label })),
      });
      adopt(payload);
      state.notice = "Pastas salvas. O Unity regenera o catálogo; os seletores serão atualizados.";
      render();
      window.dispatchEvent(new CustomEvent("studio:catalog-updated"));
    } catch (error) {
      if (Array.isArray(error.current)) {
        state.draft = error.current.map((folder) => ({ ...folder }));
      }
      setError(error.message);
    } finally {
      state.busy = false;
      render();
    }
  }

  function addPath(path) {
    const clean = String(path ?? "").trim().replace(/\/+$/, "");
    if (!/^Assets\/[^\\]+$/.test(clean)) {
      setError(`Caminho inválido: "${clean || "(vazio)"}". Use uma pasta dentro de Assets, ex.: Assets/ThirdParty/Pacote.`);
      return false;
    }
    if (state.draft.some((folder) => folder.path === clean)) {
      setError(`A pasta ${clean} já está na lista.`);
      return false;
    }
    const suggestion = state.known.concat(state.suggestions).find((item) => item.path === clean);
    state.draft.push({ path: clean, enabled: true, label: suggestion?.label ?? clean.split("/").at(-1), diagnostic: "" });
    setError("");
    render();
    return true;
  }

  listEl.addEventListener("change", (event) => {
    const box = event.target.closest('[data-action="toggle"]');
    if (!box) return;
    state.draft[Number(box.dataset.index)].enabled = box.checked;
    render();
  });

  listEl.addEventListener("click", (event) => {
    const button = event.target.closest('[data-action="remove"]');
    if (!button) return;
    state.draft.splice(Number(button.dataset.index), 1);
    setError("");
    render();
  });

  suggestionsEl.addEventListener("click", (event) => {
    const button = event.target.closest("[data-action]");
    if (!button) return;
    const { action, path } = button.dataset;
    if (action === "suggest") { state.confirm = path; render(); suggestionsEl.querySelector('[data-action="confirm-suggest"]')?.focus(); }
    if (action === "cancel-suggest") { state.confirm = ""; render(); }
    if (action === "confirm-suggest") {
      state.confirm = "";
      addPath(path);
    }
  });

  $(".folder-add").addEventListener("submit", (event) => {
    event.preventDefault();
    const input = event.currentTarget.elements.path;
    if (addPath(input.value)) input.value = "";
  });

  saveButton.addEventListener("click", save);
  discardButton.addEventListener("click", () => { state.draft = state.saved.map((folder) => ({ ...folder })); setError(""); render(); });
  $('[data-action="reload"]').addEventListener("click", load);

  if (!lazy) load();
  return { reload: load, get dirty() { return dirty(); } };
}
