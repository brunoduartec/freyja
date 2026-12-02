// Tela Rotina do dia (spec 127): linhas por NPC, régua de 24 h, blocos, miniatura de fases, problemas e estado ao vivo.
// Somente leitura. A resolução da agenda vem do Unity (/api/routine/day); o layout é de routine-day-state.js.
import { mountStudioShell } from "./studio-shell.js";
import { blockAt, filterNpcs, layoutDay, liveMarkerPercent, liveNpcStatus, PROBLEM_LABELS, problemCountLabel } from "./routine-day-state.js";

const $ = (id) => document.getElementById(id);
const LIVE_POLL_MS = 1000;
const TRACK_HEIGHT = 40;
const DAY_NAMES = { monday: "Segunda-feira", tuesday: "Terça-feira", wednesday: "Quarta-feira", thursday: "Quinta-feira",
  friday: "Sexta-feira", saturday: "Sábado", sunday: "Domingo" };

const state = { layout: null, rows: [], selectedKey: null, requestId: 0, live: null };
mountStudioShell({ active: "routine" });

const element = (tag, attributes = {}, ...children) => {
  const node = document.createElement(tag);
  for (const [key, value] of Object.entries(attributes)) {
    if (key === "class") node.className = value;
    else if (key === "text") node.textContent = value;
    else if (key === "style") Object.assign(node.style, value);
    else if (value === true) node.setAttribute(key, "");
    else if (value !== false && value != null) node.setAttribute(key, value);
  }
  node.append(...children.filter(Boolean));
  return node;
};

const hhmm = (minute) => `${String(Math.floor(minute / 60)).padStart(2, "0")}:${String(minute % 60).padStart(2, "0")}`;
const dateTime = (iso) => { const date = new Date(iso); return Number.isNaN(date.getTime()) ? "data desconhecida" : date.toLocaleString("pt-BR"); };
const activityName = (block) => block.activityLabel ?? block.activityId;
const isStudio = (block) => Boolean(block.studioAction) || String(block.activityId).startsWith("studio_");
const notice = (text, tone = "") => { const node = $("routineNotice"); node.textContent = text; node.className = "notice " + tone; };

function currentContext() {
  const flags = $("flags").value.split(",").map((flag) => flag.trim()).filter(Boolean);
  return { dayOfWeek: $("dayOfWeek").value, weather: $("weather").value, flags };
}

async function loadDay() {
  const requestId = ++state.requestId;
  notice("Carregando a rotina…");
  try {
    const response = await fetch("/api/routine/day?" + new URLSearchParams({ context: JSON.stringify(currentContext()) }), { cache: "no-store" });
    const body = await response.json();
    if (requestId !== state.requestId) return;
    if (!response.ok) {
      state.layout = null;
      clearBoard();
      notice(body.error || "Não foi possível carregar a rotina.", "error");
      return;
    }
    state.layout = layoutDay(body.document);
    renderBoard();
    const context = body.document.context ?? {};
    const stamp = `${DAY_NAMES[context.dayOfWeek] ?? context.dayOfWeek} · ${context.weather ?? ""}`;
    if (body.source === "cache") notice(`${body.warning} (${stamp})`, "warning");
    else notice(`Retrato do Unity de ${dateTime(body.savedAtUtc)} · ${stamp}.`);
  } catch (error) {
    if (requestId !== state.requestId) return;
    state.layout = null;
    clearBoard();
    notice("Serviço da Studio indisponível: " + error.message, "error");
  }
}

function clearBoard() {
  $("routineGrid").replaceChildren();
  $("problemSummary").textContent = "—";
  $("problemList").hidden = true;
  state.rows = [];
  state.selectedKey = null;
  renderInspector(null);
}

function ruler() {
  const hours = element("div", { class: "ruler", "aria-hidden": "true" });
  for (let hour = 0; hour <= 24; hour += 2) {
    hours.append(element("span", { class: "tick", style: { left: (hour / 24 * 100) + "%" }, text: String(hour).padStart(2, "0") + "h" }));
  }
  return element("div", { class: "routine-row ruler-row" }, element("div", { class: "npc-head" }), hours);
}

function phaseBar(phases) {
  const bar = element("span", { class: "mini" },
    element("i", { class: "e", style: { width: (phases.enter * 100) + "%" } }));
  for (const fraction of phases.iterations) bar.append(element("i", { class: "l", style: { width: (fraction * 100) + "%" } }));
  bar.append(element("i", { class: "x", style: { width: (phases.exit * 100) + "%" } }));
  return bar;
}

function blockButton(npc, block) {
  const problemText = block.problems.map((problem) => `${PROBLEM_LABELS[problem.code] ?? problem.code}: ${problem.message}`).join("\n");
  const label = isStudio(block) ? "Ação " + activityName(block).replace(/^studio_/, "") : activityName(block);
  const title = `${hhmm(block.start)}–${hhmm(block.end)} · ${label}${problemText ? "\n" + problemText : ""}`;
  const button = element("button", {
    type: "button", class: `act ${block.kind}`, "data-npc": npc.npcId, "data-entry": block.id, title,
    "aria-label": `${npc.name}, ${hhmm(block.start)} às ${hhmm(block.end)}, ${label}${block.problems.length ? ", com problema" : ""}`,
    style: { left: block.left + "%", width: `calc(${block.width}% - 2px)`, top: (block.track * TRACK_HEIGHT + 4) + "px" },
  });
  if (block.phases) button.append(phaseBar(block.phases));
  button.append(element("span", { class: "act-label", text: label }));
  button.addEventListener("click", () => activateBlock(npc, block));
  button.addEventListener("keydown", (event) => {
    if (event.key === "Enter" || event.key === " ") { event.preventDefault(); activateBlock(npc, block); return; }
    if (event.key === "ArrowRight" || event.key === "ArrowLeft") {
      event.preventDefault();
      const row = npc.blocks.slice().sort((a, b) => a.start - b.start);
      const index = row.indexOf(block) + (event.key === "ArrowRight" ? 1 : -1);
      const next = row[index];
      if (next) document.querySelector(`[data-npc="${npc.npcId}"][data-entry="${next.id}"]`)?.focus();
    }
  });
  return button;
}

/** Ação Studio abre o Composer na ação; bloco comum só seleciona e mostra no inspetor. */
function activateBlock(npc, block) {
  if (isStudio(block) && block.studioAction?.actionId) {
    location.assign("/avancado?action=" + encodeURIComponent(block.studioAction.actionId) + "#acao");
    return;
  }
  state.selectedKey = `${npc.npcId}|${block.id}`;
  document.querySelectorAll(".act.selected").forEach((node) => node.classList.remove("selected"));
  document.querySelector(`[data-npc="${npc.npcId}"][data-entry="${block.id}"]`)?.classList.add("selected");
  renderInspector({ npc, block });
}

function renderBoard() {
  const layout = state.layout;
  state.rows = [];
  const rows = layout.npcs.map((npc) => {
    const head = element("div", { class: "npc-head" },
      element("h3", { text: npc.name }),
      element("span", { class: "live-state", "data-live": "", "aria-live": "off" }),
      npc.problems.length ? element("span", { class: "npc-problems", text: problemCountLabel(npc.problems.length) }) : null);
    const lane = element("div", { class: "lane", style: { height: (npc.tracks * TRACK_HEIGHT + 8) + "px" } });
    for (const gap of npc.gaps) lane.append(element("div", { class: "gap", title: gap.message, style: { left: gap.left + "%", width: gap.width + "%" } }));
    const buttons = npc.blocks.map((block) => {
      const button = blockButton(npc, block);
      lane.append(button);
      return { block, node: button };
    });
    const now = element("div", { class: "now-line", hidden: true, "aria-hidden": "true" });
    lane.append(now);
    const row = element("div", { class: "routine-row", role: "group", "aria-label": npc.name, "data-npc": npc.npcId }, head, lane);
    state.rows.push({ npc, row, head, lane, now, buttons, state: head.querySelector("[data-live]") });
    return row;
  });
  $("routineGrid").replaceChildren(ruler(), ...rows);
  renderProblems();
  applyFilter();
  applyLive();
}

function renderProblems() {
  const { summary, problems } = state.layout;
  $("problemSummary").textContent = problemCountLabel(summary.total);
  $("problemSummary").className = summary.total ? "has-problems" : "";
  $("problemList").hidden = !summary.total;
  const groups = summary.byCode.map((group) => element("section", { class: "problem-group" },
    element("h4", { text: `${group.label} · ${group.count}` }),
    element("ul", {}, ...problems.filter((problem) => problem.code === group.code).map((problem) => element("li", {},
      element("button", { type: "button", text: `${problem.npcId ? npcName(problem.npcId) : "Dia"}${problem.entryId ? " · " + entryTime(problem) : ""}: ${problem.message}`,
        onclick: () => focusProblem(problem) }))))));
  $("problemGroups").replaceChildren(...groups);
}

const npcName = (npcId) => state.layout.npcs.find((npc) => npc.npcId === npcId)?.name ?? npcId;
const entryTime = (problem) => {
  const npc = state.layout.npcs.find((item) => item.npcId === problem.npcId);
  const block = npc?.blocks.find((item) => item.id === problem.entryId);
  return block ? `${hhmm(block.start)}–${hhmm(block.end)}` : "";
};

function focusProblem(problem) {
  const npc = state.layout.npcs.find((item) => item.npcId === problem.npcId);
  if (!npc) return;
  const block = npc.blocks.find((item) => item.id === problem.entryId) ?? null;
  if (block) {
    const node = document.querySelector(`[data-npc="${npc.npcId}"][data-entry="${block.id}"]`);
    node?.scrollIntoView({ block: "center", inline: "center" });
    node?.focus();
    state.selectedKey = `${npc.npcId}|${block.id}`;
    renderInspector({ npc, block });
  } else {
    renderInspector({ npc, block: null, problem });
  }
}

function applyFilter() {
  const visible = new Set(filterNpcs(state.layout?.npcs ?? [], $("npcFilter").value).map((npc) => npc.npcId));
  for (const { npc, row } of state.rows) row.hidden = !visible.has(npc.npcId);
}

function renderInspector(selection) {
  const panel = $("inspector");
  if (!selection) {
    panel.replaceChildren(element("p", { class: "hint", text: "Escolha um bloco para ver a receita, o destino e os problemas. Blocos de ação abrem no Composer." }));
    return;
  }
  const { npc, block, problem } = selection;
  if (!block) {
    panel.replaceChildren(element("h3", { text: npc.name }),
      element("p", { class: "problem-reason", text: problem?.message ?? "Problema da agenda." }),
      element("p", { class: "hint", text: "Problema sem bloco associado." }));
    return;
  }
  const rows = [
    ["Horário", `${hhmm(block.start)} às ${hhmm(block.end)}`],
    ["Atividade", activityName(block)],
    ["Destino", block.targetId ?? "—"],
    ["Origem", block.origin || "—"],
    ["Receita", block.recipe ?? "não informada no retrato"],
  ];
  const study = block.studioAction ? [
    ["Ação", block.studioAction.actionId],
    ["Estado", block.studioAction.status],
    ["Fases (s)", `entrada ${block.studioAction.enterSeconds} · iteração ${block.studioAction.iterationSeconds} · saída ${block.studioAction.exitSeconds}`],
    ["Repetição", block.phases?.untilStop ? "até a agenda (prévia de 3 iterações)" : `${block.phases?.count ?? block.studioAction.repeatCount} iterações`],
  ] : [];
  const problems = block.problems.length
    ? element("ul", { class: "reasons" }, ...block.problems.map((item) => element("li", {},
        element("strong", { text: PROBLEM_LABELS[item.code] ?? item.code }), ` — ${item.message}`)))
    : element("p", { class: "hint", text: "Sem problemas neste bloco." });
  const open = block.studioAction?.actionId ? element("a", { class: "open-action",
    href: "/avancado?action=" + encodeURIComponent(block.studioAction.actionId) + "#acao", text: "Abrir ação no Composer" }) : null;
  panel.replaceChildren(
    element("h3", { text: `${npc.name} · ${activityName(block)}` }),
    dl(rows), study.length ? dl(study) : null, open, element("h4", { text: "Problemas" }), problems);
}

const dl = (pairs) => element("dl", { class: "facts" }, ...pairs.flatMap(([key, value]) => [element("dt", { text: key }), element("dd", { text: String(value) })]));

/** Linha de hora e estado por NPC; fora do Play Mode, nada é inventado e o estado some. */
function applyLive() {
  const live = state.live;
  const running = live?.state === "running";
  const marker = liveMarkerPercent(live);
  $("liveClock").hidden = !running;
  if (running) $("liveClock").textContent = `Jogo: ${hhmm(live.gameMinute)}`;
  const connection = $("connection");
  connection.textContent = running ? `Jogo em Play Mode · ${hhmm(live.gameMinute)}` : (live?.reason ?? "Jogo parado");
  connection.classList.toggle("offline", !running);
  for (const entry of state.rows) {
    entry.now.hidden = marker === null;
    if (marker !== null) entry.now.style.left = marker + "%";
    const status = liveNpcStatus(entry.npc, live);
    entry.state.textContent = running ? status.label : "";
    entry.state.dataset.state = running ? status.state : "";
    for (const { block, node } of entry.buttons) {
      node.classList.toggle("now", running && blockAt(entry.npc, live.gameMinute)?.id === block.id);
    }
  }
}

async function pollLive() {
  try {
    const response = await fetch("/api/routine/live", { cache: "no-store" });
    state.live = await response.json();
  } catch {
    state.live = { state: "stopped", reason: "Jogo parado: o Studio não lê o estado do jogo." };
  }
  applyLive();
}

// Ligações da tela.
for (const id of ["dayOfWeek", "weather", "flags"]) $(id).addEventListener("change", loadDay);
$("flags").addEventListener("keydown", (event) => { if (event.key === "Enter") loadDay(); });
$("refreshRoutine").addEventListener("click", loadDay);
$("npcFilter").addEventListener("input", applyFilter);
// Teclado: "/" leva ao filtro de NPC, como nas listas do Studio.
document.addEventListener("keydown", (event) => {
  if (event.key === "/" && !/INPUT|SELECT|TEXTAREA/.test(document.activeElement?.tagName ?? "")) {
    event.preventDefault();
    $("npcFilter").focus();
  }
});

loadDay();
pollLive();
setInterval(pollLive, LIVE_POLL_MS);
