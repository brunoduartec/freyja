// Barra comum (Template · Ação) e painel de configurações do Freyja Studio (spec 124).
// Usado por templates.html (/) e index.html (/avancado).

import { propDiagonalMeters } from "./prop-size.js";
import { mountAnimationFoldersPanel } from "./animation-folders-panel.js";

const CREDENTIAL_KEY = "freyja-studio-authoring";
const MAX_BATCH = 8;
const PREPARATION_TIMEOUT_MS = 180_000;

const readToken = () => {
  try { return sessionStorage.getItem(CREDENTIAL_KEY) || localStorage.getItem(CREDENTIAL_KEY) || ""; } catch { return ""; }
};
function storeToken(token, remember) {
  try {
    sessionStorage.setItem(CREDENTIAL_KEY, token);
    if (remember) localStorage.setItem(CREDENTIAL_KEY, token); else localStorage.removeItem(CREDENTIAL_KEY);
  } catch { /* armazenamento indisponível: vale só nesta chamada */ }
}
const authHeaders = () => (readToken() ? { Authorization: "Bearer " + readToken() } : {});

function element(tag, attributes = {}, ...children) {
  const node = document.createElement(tag);
  for (const [key, value] of Object.entries(attributes)) {
    if (key === "class") node.className = value;
    else if (key === "text") node.textContent = value;
    else if (value === true) node.setAttribute(key, "");
    else if (value !== false && value != null) node.setAttribute(key, value);
  }
  node.append(...children.filter(Boolean));
  return node;
}

const STATUS_LABEL = { ready: "pronto", failed: "falhou", "not-prepared": "pendente" };
const inFolder = (item, folder) => Boolean(folder) && typeof item.path === "string" && item.path.startsWith(folder + "/");

/**
 * Monta a barra e o painel. `active` é "template", "action", "routine" (spec 127) ou "interaction" (spec 133).
 * `moveIntoConnection` são elementos da página (ex.: status de autoria do /avancado) levados para a seção Conexão.
 */
export function mountStudioShell({ active, header = document.querySelector("header"), moveIntoConnection = [] } = {}) {
  const nav = element("nav", { class: "studio-nav", "aria-label": "Telas do Studio" },
    element("a", { href: "/", text: "Template", "aria-current": active === "template" ? "page" : false }),
    element("a", { href: "/avancado#acao", text: "Ação", "aria-current": active === "action" ? "page" : false }),
    element("a", { href: "/rotina", text: "Rotina", "aria-current": active === "routine" ? "page" : false }),
    element("a", { href: "/interacao", text: "Pontos", "aria-current": active === "interaction" ? "page" : false }));
  const settingsButton = element("button", { type: "button", class: "studio-settings-button", id: "studioSettingsButton",
    "aria-haspopup": "dialog", "aria-label": "Configurações", title: "Configurações", text: "⚙" });
  const bar = element("div", { class: "studio-bar" }, nav, settingsButton);
  header.append(bar);

  const status = element("p", { class: "studio-settings-status", role: "status", id: "studioSettingsStatus" });
  const folders = element("dl", { class: "studio-folders", id: "studioFolders" });
  const items = element("ul", { class: "studio-items", id: "studioItems" });
  const prepare = element("button", { type: "button", id: "studioPrepare", class: "primary", text: "Preparar pendentes no Unity", hidden: true });
  const prepareHint = element("p", { class: "studio-hint", id: "studioPrepareHint" });
  const connection = element("div", { class: "studio-connection", id: "studioConnection" });
  const dialog = element("dialog", { class: "studio-settings", id: "studioSettings", "aria-labelledby": "studioSettingsTitle" },
    element("div", { class: "studio-settings-head" },
      element("h2", { id: "studioSettingsTitle", text: "Configurações" }),
      element("button", { type: "button", class: "studio-close", id: "studioSettingsClose", "aria-label": "Fechar", text: "✕" })),
    element("section", { "aria-labelledby": "studioFoldersTitle" }, element("h3", { id: "studioFoldersTitle", text: "Pastas" }),
      element("p", { class: "studio-hint", text: "Fixas. Coloque animações e props nessas pastas e o Unity prepara sozinho." }), folders),
    // Spec 130: pastas de animação (várias, com diagnóstico). Lida do Unity só ao abrir Configurações.
    element("section", { id: "animationFoldersPanel", "aria-labelledby": "animationFoldersTitle" }),
    element("section", { "aria-labelledby": "studioItemsTitle" }, element("h3", { id: "studioItemsTitle", text: "Itens" }), items, prepare, prepareHint),
    element("section", { "aria-labelledby": "studioConnectionTitle" }, element("h3", { id: "studioConnectionTitle", text: "Conexão" }), connection),
    element("section", { "aria-labelledby": "studioAdvancedTitle" }, element("h3", { id: "studioAdvancedTitle", text: "Avançado" }),
      element("a", { href: "/avancado#encaixe", id: "studioAttachmentLink", text: "Encaixe no Ivo da cena" }),
      element("p", { class: "studio-hint", text: "Tela antiga: posiciona o prop só para o Ivo e aplica direto na cena principal." })),
    status);
  document.body.append(dialog);

  let catalog = null;
  const setStatus = (text, error = false) => { status.textContent = text; status.classList.toggle("error", error); };

  async function refresh() {
    try {
      const response = await fetch("/api/source-catalog", { cache: "no-store" });
      const body = await response.json();
      if (!response.ok) throw new Error(body.error || "Catálogo indisponível.");
      catalog = body;
      render();
    } catch (error) {
      setStatus(error.message, true);
    }
  }

  function render() {
    const f = catalog.folders ?? {};
    const groups = [
      ["Animações", f.animations?.path, "animation"],
      ["Props", f.props?.path, "prop"],
      ["Modelo", f.models?.path, "model"],
    ];
    folders.replaceChildren(...groups.flatMap(([label, path, type]) => {
      const count = catalog.items.filter((item) => item.type === type && inFolder(item, path)).length;
      return [element("dt", { text: label }), element("dd", {}, element("code", { text: path || "—" }), ` · ${count} item(ns)`)];
    }));
    const listed = catalog.items.filter((item) => (item.type === "animation" && inFolder(item, f.animations?.path)) ||
      (item.type === "prop" && inFolder(item, f.props?.path)));
    const height = catalog.referenceCharacterHeightMeters;
    items.replaceChildren(...listed.map((item) => {
      // Spec 125: prop maior que o personagem (diagonal da caixa) tem a escala limitada nos templates.
      const oversize = item.type === "prop" && height > 0 && propDiagonalMeters(item.preparedDimensionsMeters) > height;
      return element("li", { "data-status": item.status },
        element("span", { class: "studio-item-name", text: `${item.type === "prop" ? "Prop" : "Animação"} · ${item.name}` }),
        element("span", { class: "studio-item-state", text: STATUS_LABEL[item.status] ?? item.status }),
        item.status !== "ready" && item.diagnostic ? element("small", { text: item.diagnostic }) : null,
        oversize ? element("small", { class: "studio-oversize", text: "maior que o personagem · escala limitada nos templates" }) : null);
    }));
    if (!listed.length) items.append(element("li", { text: "Nenhum item nas pastas fixas." }));
    const pending = listed.filter((item) => item.status !== "ready");
    const hasToken = Boolean(readToken());
    prepare.hidden = !pending.length || !hasToken;
    prepareHint.textContent = !pending.length ? "Tudo pronto." : hasToken
      ? `${pending.length} item(ns) pendente(s).` : "Há itens pendentes. Conecte a autoria (abaixo) para preparar.";
  }

  async function prepareAll() {
    const f = catalog.folders ?? {};
    const pending = catalog.items.filter((item) => item.status !== "ready" &&
      ((item.type === "animation" && inFolder(item, f.animations?.path)) || (item.type === "prop" && inFolder(item, f.props?.path))));
    const ivo = catalog.items.find((item) => item.type === "model" && item.status === "ready" && inFolder(item, f.models?.path));
    prepare.disabled = true;
    try {
      for (let start = 0; start < pending.length; start += MAX_BATCH) {
        const batch = pending.slice(start, start + MAX_BATCH);
        setStatus(`Preparando no Unity ${start + 1}–${start + batch.length} de ${pending.length}…`);
        const response = await fetch("/api/source-preparation", { method: "POST", cache: "no-store",
          headers: { "Content-Type": "application/json", ...authHeaders() },
          body: JSON.stringify({ items: batch.map(({ id, type }) => ({ id, type })),
            characterId: batch.some((item) => item.type === "animation") ? ivo?.id ?? null : null }) });
        const body = await response.json();
        if (!response.ok) throw new Error(body.error || "O Unity recusou a preparação.");
        await waitPreparation(body.requestId);
      }
      setStatus("Preparação concluída.");
    } catch (error) {
      setStatus(error.message, true);
    } finally {
      prepare.disabled = false;
      await refresh();
      window.dispatchEvent(new CustomEvent("studio:catalog-updated"));
    }
  }

  async function waitPreparation(requestId) {
    const deadline = Date.now() + PREPARATION_TIMEOUT_MS;
    while (Date.now() < deadline) {
      await new Promise((resolve) => setTimeout(resolve, 1000));
      const response = await fetch(`/api/source-preparation/${encodeURIComponent(requestId)}`, { cache: "no-store", headers: authHeaders() });
      const body = await response.json();
      if (!response.ok) throw new Error(body.error || "Não foi possível acompanhar a preparação.");
      if (body.status !== "pending") return body;
    }
    throw new Error("O Unity não concluiu em 3 minutos. Confira se o Editor está aberto e fora do Play Mode.");
  }

  async function renderConnection() {
    if (moveIntoConnection.length) {
      connection.replaceChildren(...moveIntoConnection);
      return;
    }
    const state = element("p", { role: "status", id: "studioAuthoringState", text: "Verificando a autoria…" });
    const input = element("input", { type: "password", id: "studioToken", autocomplete: "off", placeholder: "STUDIO_AGENT_TOKEN do .env.studio" });
    const remember = element("input", { type: "checkbox", id: "studioRemember" });
    const connect = element("button", { type: "button", id: "studioConnect", text: "Conectar" });
    connection.replaceChildren(state,
      element("label", { class: "studio-field" }, element("span", { text: "Chave de autoria (salvar ações e preparar itens)" }), input),
      element("label", { class: "studio-check" }, remember, " Lembrar neste navegador"), connect);
    const check = async () => {
      try {
        const response = await fetch("/api/authoring-status", { cache: "no-store", headers: authHeaders() });
        const body = await response.json();
        state.textContent = body.authorized ? "Autoria conectada." : readToken() ? "Chave recusada pelo serviço." : "Autoria desconectada (só leitura).";
      } catch { state.textContent = "Serviço indisponível."; }
      if (catalog) render();
    };
    connect.addEventListener("click", async () => {
      if (!input.value.trim()) return;
      storeToken(input.value.trim(), remember.checked);
      input.value = "";
      await check();
    });
    await check();
  }

  const animationFolders = mountAnimationFoldersPanel(dialog.querySelector("#animationFoldersPanel"), { lazy: true });
  const open = () => {
    if (!dialog.open) dialog.showModal();
    refresh();
    // Não descarta alterações de pastas ainda não salvas ao reabrir.
    if (!animationFolders.dirty) animationFolders.reload();
  };
  settingsButton.addEventListener("click", open);
  dialog.querySelector("#studioSettingsClose").addEventListener("click", () => dialog.close());
  // Clique no fundo (fora do conteúdo) fecha.
  dialog.addEventListener("click", (event) => { if (event.target === dialog) dialog.close(); });
  prepare.addEventListener("click", prepareAll);
  renderConnection();

  return { open, close: () => dialog.close(), refresh, dialog };
}
