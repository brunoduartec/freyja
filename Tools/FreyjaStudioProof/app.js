import { findNode, applyAttachmentTransform, captureAttachment } from "./attachment-preview.js";
import * as THREE from "three";
import { previewTransformToUnity } from "./attachment-transform.js";
import { PreviewScene } from "./preview-scene.js?v=5";
import { AuthoringValidationError, createAuthoringState } from "./authoring-state.js";
import { animationMatchesProfile, animationsForProfile, buildPreparationRequest, folderRowState, identityKey, sourceCharacterProfiles as deriveCharacterProfiles } from "./source-library-state.js";
import { mountStudioShell } from "./studio-shell.js";
import { mountAnimationPicker } from "./animation-picker.js";
import { WORKSPACES, WORKSPACE_ORDER, WORKSPACE_STORAGE_KEY, canonicalAction, hasReadyResources, isActionDirty, isWorkspace, nextWorkspaceForKey, resolveWorkspace, workspaceFromHash } from "./workspace-state.js";
import { addSequenceSegment, createGotoSegment, mapSequenceTime, moveSequenceSegment, phaseAfterMove, removeSequenceSegment, segmentSeconds, sequenceDuration } from "./action-sequence-state.js";
import { catalogCompatibility } from "./action-catalog-compat.js";
import { PUBLISH_POLL_INTERVAL_MS, buildPublishBody, nextPublishStep, publishFormDefaults, publishFormError, publishHttpStep } from "./action-publish-ui-state.js";
import { GOTO_ROLES, GOTO_ROLE_HELP, GOTO_ROLE_LABELS, GotoRuleError, PREVIEW_MAX_SECONDS, PREVIEW_MIN_SECONDS, destinationFromValue, destinationValue, gotoLabel, isGotoSegment, locationGroups, locationIndex, validateGotoSequence } from "./action-goto.js";
import { buildActionTimeline, keyboardTransport, moveEventLocalTime, rulerSeconds, transportRepeat, transportSeek } from "./action-timeline.js";
import { clipTimeToEffective, effectiveDuration, effectiveToClipTime, normalizeTimingDocument, validateSegmentTiming } from "./action-timing-state.js";
import { applyScenePrep, lifecycleDocumentFor, propPlansOf, scenePrepOf, sequenceTimingsOf, wantsLifecycle } from "./action-scene-prep.js";
import { clipLoopAllowed, createTemplateSource, keepTemplateSource, planTemplateAddition, templateSourceStatus } from "./template-fit.js";
import { applyTemplateAddition, localTimeOf, normalizeInstanceEvents, propInstancesOf, timeFieldsFor } from "./template-action.js";
import { canAddInstance, describeInstances, handLabel, setPropInstances } from "./prop-instances-state.js";
import { addOptionAvailability, groupSummary, groupsWithErrors, nextAddPanel } from "./action-panel-state.js";
import { catalogHandScale } from "./template-fit.js";

// Reordenação única para botões, teclado e arrastar. Spec 151: a fase segue a posição; recusas (loop fora de Execução,
// único Execução) aparecem na barra de status e junto ao item da lista. Retorna false ou { phase, changed }.
function reorderSequenceSegment(segmentId, targetIndex) {
  const before = state.actionDraft.segments.find((segment) => segment.id === segmentId)?.phase;
  try {
    state.actionDraft.segments = moveSequenceSegment(state.actionDraft.segments, segmentId, targetIndex, { isLoop: isLoopSegment });
  } catch (error) {
    if (!(error instanceof RangeError)) throw error;
    document.getElementById("actionComposerStatus").textContent = error.message;
    const item = [...$("sequenceSegments").children].find((element) => element.dataset.segmentId === segmentId);
    item?.classList.add("refused");
    item?.querySelector(".sequence-segment-refusal")?.remove();
    const alert = document.createElement("p");
    alert.className = "sequence-segment-refusal";
    alert.setAttribute("role", "alert");
    alert.textContent = error.message;
    item?.append(alert);
    return false;
  }
  renderActionComposer();
  const phase = state.actionDraft.segments.find((segment) => segment.id === segmentId)?.phase;
  const changed = before !== undefined && phase !== before;
  if (changed) setActionComposerStatus(`Clip movido; a fase agora é ${lifecyclePhaseLabels[phase]}.`, "success");
  return { phase, changed };
}

const $ = (id) => document.getElementById(id);
// Seletores pesquisáveis de animação (spec 130): o campo oculto guarda o id escolhido e dispara change, como o select antigo.
const actionClipPicker = mountAnimationPicker({ root: $("actionClipPicker"), input: $("actionClip"), labelId: "actionClipLabel", idPrefix: "act-clip" });
const sourceClipPicker = mountAnimationPicker({ root: $("sourceClipPicker"), input: $("sourceClip"), labelId: "sourceClipLabel", idPrefix: "src-clip" });
const locationParams = new URLSearchParams(window.location.search);
const requestedSample = locationParams.get("sample");
if ([...$("activitySample")?.options ?? []].some((option) => option.value === requestedSample)) {
  $("activitySample").value = requestedSample;
}
const fields = {
  position: ["positionX", "positionY", "positionZ"],
  rotation: ["rotationX", "rotationY", "rotationZ"],
  scale: ["scaleX", "scaleY", "scaleZ"],
};
const state = {
  sampleId: $("activitySample")?.value ?? "collect_water",
  documentId: locationParams.get("document") ?? "",
  sourceNew: false,
  switching: false,
  manifest: null,
  document: null,
  authoring: null,
  etag: null,
  draggingTransform: false,
  actionPausedBeforeTransform: null,
  orbitEnabledBeforeTransform: null,
  timeDisabledBeforeTransform: null,
  playbackDisabledBeforeTransform: null,
  numericGestureGroup: null,
  invalidInput: false,
  connected: false,
  authorized: false,
  pendingExternal: null,
  documentStale: false,
  pollTimer: null,
  pollInFlight: false,
  applyInFlight: false,
  applicationRequestId: "",
  pendingApplyRevision: "",
  lastApplyResult: null,
  applicationConflictHash: "",
  captureInFlight: false,
  transformMode: "translate",
  applicationSnapshot: null,
  actionDraft: null,
  actionEtag: null,
  actionSavedSnapshot: null,
  actionProfileFilter: null,
  sequencePreviewActive: false,
};
const sampleQuery = () => "?sample=" + encodeURIComponent(state.sampleId);
const documentUrl = () => state.documentId ? "/api/authoring/documents/" + encodeURIComponent(state.documentId)
  : "/api/document" + sampleQuery();
const credentialKey = "freyja-studio-authoring";
function authoringFetch(url, options = {}) {
  const headers = new Headers(options.headers);
  const token = readAuthoringToken();
  if (token) {
    headers.set("Authorization", "Bearer " + token);
  }
  return fetch(url, { ...options, headers }).then(response => {
    if (response.status === 401 || response.status === 403) setAuthoringState(false);
    return response;
  });
}

const modeButtons = {
  translate: $("modeTranslate"),
  rotate: $("modeRotate"),
  scale: $("modeScale"),
  pivot: $("modePivot"),
};

function showError(message) {
  $("error").hidden = !message;
  $("error").textContent = message ?? "";
}

// Diagnóstico do gate da spec 118: só com ?probe=118 na URL; sem ele a página não expõe nada.
// Declarado depois de `preview` (ver abaixo).
const probe118 = new URLSearchParams(location.search).get("probe") === "118";
const preview = new PreviewScene($("viewport"), {
  onFrame(time, duration, sequencePosition = null) {
    if (!state.draggingTransform && duration > 0) {
      $("time").max = String(duration);
      $("time").value = String(time);
      $("timeLabel").textContent = time.toFixed(3) + " s";
      if (sequencePosition) setTimelinePlayhead(time);
      if (sequencePosition?.lifecycle) {
        $("sequenceCurrent").textContent = lifecycleLabel(sequencePosition.lifecycle, sequencePosition.index);
        const lifecycle = sequencePosition.lifecycle;
        const several = preview.sequenceProp?.state?.total > 1;
        $("propState").textContent = !preview.sequenceProp ? "Sem prop" : lifecycle.cancelled ? "Oculto"
          : several ? propStateLabel(preview.sequenceProp.state) : lifecycle.propAttached ? "Anexado" : "Solto";
        renderLifecycleControls(state.actionDraft);
      } else if (sequencePosition && state.actionDraft?.segments?.[sequencePosition.index]) {
        const segment = state.actionDraft.segments[sequencePosition.index];
        const clip = sourceCatalog?.items.find((item) => item.id === `${segment.clip.guid}:${segment.clip.localFileId}`);
        $("sequenceCurrent").textContent = `${sequencePosition.index + 1}/${state.actionDraft.segments.length} · ${clip?.name ?? "Clip"}`;
        $("propState").textContent = propStateLabel(preview.sequenceProp?.state);
      }
    }
  },
  onPlayingChange(playing) {
    $("playbackToggle").textContent = playing ? "Pausar" : "Reproduzir";
    $("timelinePlay").textContent = playing ? "Pausar" : "Reproduzir";
    // Repetir (spec 129, T012): ao terminar a ação, recomeça do início enquanto o botão estiver ligado.
    if (!playing && state.transportRepeat && preview.sequenceMode && transportRepeat(preview.sequenceTime, preview.duration, true)) preview.setPlaying(true);
  },
  onContextLost() {
    showError("O preview perdeu o contexto WebGL. Recarregue a página.");
  },
});
const transformControls = preview.transformControls;
let scaleAtDragStart = null;
let pivotDragStart = null;

function setTransformMode(mode) {
  state.transformMode = mode;
  preview.setTransformMode(mode);
  document.querySelectorAll(".gizmo-hint").forEach((hint) => {
    hint.textContent = mode === "pivot"
      ? "Arraste o gizmo para reposicionar o ponto de rotação e escala; o prop fica visualmente no lugar."
      : "Arraste as alças coloridas no objeto. A animação pausa durante o ajuste.";
  });
  for (const [buttonMode, button] of Object.entries(modeButtons)) {
    button.setAttribute("aria-pressed", String(buttonMode === mode));
  }
}

function setTransformControlsEnabled(enabled) {
  state.transformControlsWanted = Boolean(enabled);
  for (const button of Object.values(modeButtons)) button.disabled = !enabled;
  $("uniformScale").disabled = !enabled;
  applyTransformControlsVisibility();
}

/** As alças de manipulação do prop só aparecem na área Encaixe do prop. */
function applyTransformControlsVisibility() {
  preview.setTransformControlsEnabled(Boolean(state.transformControlsWanted) && activeWorkspace === "attachment");
}

for (const [mode, button] of Object.entries(modeButtons)) {
  button.addEventListener("click", () => setTransformMode(mode));
}

transformControls.addEventListener("objectChange", () => {
  if (!preview.prop || !state.authoring) return;
  for (const axis of ["x", "y", "z"]) {
    if (!Number.isFinite(preview.prop.scale[axis]) || preview.prop.scale[axis] < 0.001) {
      preview.prop.scale[axis] = 0.001;
    }
  }
  if (transformControls.mode === "scale" && $("uniformScale").checked && scaleAtDragStart) {
    const current = preview.prop.scale;
    const ratios = ["x", "y", "z"].map((axis) => current[axis] / scaleAtDragStart[axis]);
    const ratio = ratios.reduce((selected, value) =>
      Math.abs(value - 1) > Math.abs(selected - 1) ? value : selected, 1);
    current.copy(scaleAtDragStart).multiplyScalar(Math.max(ratio, 0.001));
  }
  let localPivot = state.authoring.getDraft().localPivot ?? [0, 0, 0];
  if (state.transformMode === "pivot" && pivotDragStart) {
    const localDelta = preview.prop.position.clone().sub(pivotDragStart.position)
      .applyQuaternion(preview.prop.quaternion.clone().invert()).divide(preview.prop.scale);
    const pivotPreview = new THREE.Vector3(...pivotDragStart.pivotPreview).add(localDelta);
    localPivot = [-pivotPreview.x, pivotPreview.y, pivotPreview.z];
    preview.setPivot(pivotPreview.toArray());
    $("pivotStatus").textContent = "Pivot local do prop · (" + localPivot.map(value => value.toFixed(4)).join(", ") + ")";
  }
  const transform = previewTransformToUnity(preview.prop.position, preview.prop.quaternion, preview.prop.scale, localPivot);
  state.authoring.updateDraft({
    localPosition: transform.position,
    localRotation: transform.quaternion,
    localScale: transform.scale,
    localPivot,
  });
  refreshDraft({ renderHands: false });
  syncTransformFields(state.document);
  showTransformFeedback(null);
});

transformControls.addEventListener("dragging-changed", (event) => {
  if (event.value) {
    state.draggingTransform = true;
    scaleAtDragStart = preview.prop?.scale.clone() ?? null;
    pivotDragStart = preview.prop ? { position: preview.prop.position.clone(), pivotPreview: preview.localPivot.toArray() } : null;
    state.actionPausedBeforeTransform = preview.action?.paused ?? null;
    state.orbitEnabledBeforeTransform = preview.controls.enabled;
    state.timeDisabledBeforeTransform = $("time").disabled;
    state.playbackDisabledBeforeTransform = $("playbackToggle").disabled;
    preview.beginTransformDrag();
    if (state.authoring) state.authoring.beginEdit("gizmo-drag");
    preview.controls.enabled = false;
    $("time").disabled = true;
    $("playbackToggle").disabled = true;
    return;
  }
  state.draggingTransform = false;
  scaleAtDragStart = null;
  pivotDragStart = null;
  preview.endTransformDrag();
  if (state.actionPausedBeforeTransform !== null && preview.action) preview.action.paused = state.actionPausedBeforeTransform;
  if (state.orbitEnabledBeforeTransform !== null) preview.controls.enabled = state.orbitEnabledBeforeTransform;
  if (state.timeDisabledBeforeTransform !== null) $("time").disabled = state.timeDisabledBeforeTransform;
  if (state.playbackDisabledBeforeTransform !== null) $("playbackToggle").disabled = state.playbackDisabledBeforeTransform;
  state.actionPausedBeforeTransform = null;
  state.orbitEnabledBeforeTransform = null;
  state.timeDisabledBeforeTransform = null;
  state.playbackDisabledBeforeTransform = null;
  if (state.authoring) state.authoring.commitEdit();
  refreshDraft();
});

function fillSelect(select, values, label, selectedId) {
  select.replaceChildren(...values.map((item) => {
    const option = document.createElement("option");
    option.value = item.id;
    option.textContent = item[label] ?? item.name ?? item.id;
    option.disabled = Boolean(item.disabled);
    return option;
  }));
  if (selectedId && values.some((item) => item.id === selectedId)) select.value = selectedId;
}



let sourceCatalog = null;
const selectedSourceIds = new Set();
let sourcePreparationRunning = false;
let pendingAuthoringAction = null;
let activeWorkspace = null;

// Barra comum Template · Ação e painel de configurações (spec 124). O status de conexão vai para o painel.
const studioShell = mountStudioShell({ active: "action", moveIntoConnection: [document.querySelector(".header-status")] });

function setWorkspace(next, { focusTab = false, updateHash = true } = {}) {
  if (!isWorkspace(next)) return;
  // A Biblioteca virou o painel de configurações: abre o painel sobre a Ação.
  if (next === "library") {
    studioShell.open();
    next = "action";
  }
  const previous = activeWorkspace;
  if (previous === "action" && next !== "action" && state.sequencePreviewActive) {
    restoreAttachmentPreview().catch(error => showError(error.message));
  }
  activeWorkspace = next;
  document.querySelector("main").dataset.activeWorkspace = next;
  for (const element of document.querySelectorAll("main [data-workspace]")) element.hidden = element.dataset.workspace !== next;
  for (const name of WORKSPACE_ORDER) {
    const tab = $(WORKSPACES[name].tab);
    tab.setAttribute("aria-selected", String(name === next));
    tab.tabIndex = name === next ? 0 : -1;
  }
  $("workspaceTitle").textContent = WORKSPACES[next].title;
  document.title = `${WORKSPACES[next].label} · Freyja Studio`;
  try { localStorage.setItem(WORKSPACE_STORAGE_KEY, next); } catch { /* preferência só desta visita */ }
  if (updateHash && location.hash !== WORKSPACES[next].hash) history.replaceState(null, "", WORKSPACES[next].hash);
  if (focusTab) $(WORKSPACES[next].tab).focus();
  if (previous && previous !== next) window.dispatchEvent(new Event("resize"));
  applyTransformControlsVisibility();
  updateWorkspaceChrome();
}

function updateWorkspaceChrome() {
  const attachmentDirty = Boolean(state.authoring?.isDirty || state.sourceNew);
  const actionDirty = isActionDirty(state.actionDraft, state.actionSavedSnapshot);
  $("tabAttachment").querySelector(".unsaved-dot").hidden = !attachmentDirty;
  $("tabAction").querySelector(".unsaved-dot").hidden = !actionDirty;
  $("attachmentEmpty").hidden = Boolean(state.manifest);
  $("actionEmpty").hidden = (sourceCatalog?.items ?? []).some(item => item.type === "animation" && item.status === "ready");
}

{
  const hashWorkspace = workspaceFromHash(location.hash);
  // Sem hash (ou hash desconhecido) abre a Ação; #encaixe e #biblioteca continuam funcionando.
  setWorkspace(hashWorkspace ?? "action");
  const tablist = document.querySelector(".workspace-tabs");
  tablist.addEventListener("click", event => {
    const tab = event.target.closest('[role="tab"]');
    if (tab) setWorkspace(tab.dataset.workspace);
  });
  tablist.addEventListener("keydown", event => {
    const next = nextWorkspaceForKey(activeWorkspace, event.key);
    if (!next) return;
    event.preventDefault();
    setWorkspace(next, { focusTab: true });
  });
  for (const button of document.querySelectorAll("[data-go-workspace]")) {
    button.addEventListener("click", () => setWorkspace(button.dataset.goWorkspace));
  }
  window.addEventListener("hashchange", () => {
    const next = workspaceFromHash(location.hash);
    if (next && next !== activeWorkspace) setWorkspace(next, { updateHash: false });
  });
}

let folderSelection = null;
const sourceFolderRows = {
  models: { label: "modelos", path: "sourceModelFolder", state: "sourceModelFolderState", button: "chooseModelFolder", idle: "Escolher pasta de modelos…" },
  animations: { label: "animações", path: "sourceAnimationFolder", state: "sourceAnimationFolderState", button: "chooseAnimationFolder", idle: "Escolher pasta de animações…" },
  props: { label: "props", path: "sourcePropFolder", state: "sourcePropFolderState", button: "choosePropFolder", idle: "Escolher pasta de props…" },
  animationOutput: { label: "saída preparada de animações e modelos", path: "animationOutputFolder", state: "animationOutputFolderState", button: "chooseAnimationOutputFolder", idle: "Escolher destino…" },
  propOutput: { label: "saída preparada de props", path: "propOutputFolder", state: "propOutputFolderState", button: "choosePropOutputFolder", idle: "Escolher destino…" },
};
const folderRowMessages = {};

function sourceCharacterProfiles(items) {
  return deriveCharacterProfiles(items, state.manifest?.character);
}

function selectedSourceProfile() {
  return sourceCharacterProfiles(sourceCatalog?.items ?? []).find(profile => profile.id === $("sourceCharacter").value) ?? null;
}

function renderFolderRows() {
  const folders = sourceCatalog?.folders ?? {};
  const items = sourceCatalog?.items ?? [];
  for (const [category, row] of Object.entries(sourceFolderRows)) {
    const folder = folders[category];
    $(row.path).textContent = folder?.path || (category.endsWith("Output") ? "Destino não configurado" : "Não selecionada");
    const waiting = folderSelection?.category === category;
    const message = folderRowMessages[category];
    const computed = folderRowState(category, folder, items);
    const shown = waiting ? { state: "waiting", text: "Aguardando o Unity… escolha a pasta na janela do Editor." } : message ?? computed;
    $(row.state).dataset.state = shown.state;
    $(row.state).textContent = shown.text;
    const button = $(row.button);
    button.textContent = waiting ? "Aguardando o Unity…" : row.idle;
    button.disabled = Boolean(folderSelection);
    button.setAttribute("aria-busy", waiting ? "true" : "false");
  }
  $("cancelFolderSelection").hidden = !folderSelection;
  $("cancelFolderSelection").disabled = !folderSelection?.requestId || folderSelection?.cancelling;
}

function itemStatusLabel(item) {
  if (item.status === "ready") return "Pronto para a prévia";
  if (item.status === "failed") return item.diagnostic || "Falhou · selecione para tentar novamente";
  if (item.status === "pending") return "Preparando no Unity…";
  return item.diagnostic || "Encontrado · marque para preparar";
}

const lastActionKey = "freyja-studio-last-action";
function setActionComposerStatus(message, stateName = "") {
  const status = $("actionComposerStatus");
  status.textContent = message;
  status.dataset.state = stateName;
}

// Spec 128: v6 usa os mesmos campos de clip da v5; o deslocamento é o único segmento sem clip.
const isClipSegment = (segment) => !isGotoSegment(segment);
// v5 ou posterior (v6 com deslocamento, v7 com várias instâncias de prop; spec 119).
const isV5Plus = (draft) => draft?.schemaVersion >= 5;
// Versão gravada no documento: v6 só existe com deslocamento (sem ele, grava v5; o servidor também aceita). Usada no save e no rodapé.
const documentVersionOf = (draft) => (draft.schemaVersion === 6 && !draft.segments.some(isGotoSegment) ? 5 : draft.schemaVersion);

function actionCatalogClip(segment) {
  if (!segment?.clip) return null;
  return sourceCatalog?.items.find((item) => item.type === "animation" &&
    item.id === `${segment.clip.guid}:${segment.clip.localFileId}`) ?? null;
}
const isLoopSegment = (segment) => actionCatalogClip(segment)?.loop === true;

// Ciclo de vida (spec 114): fases e repetição. Ação v1–v3 só vira v4 quando o autor edita fases ou repetição.
const lifecyclePhaseLabels = { enter: "Entrada", execute: "Execução", exit: "Saída" };
const legacySequenceSegments = 3;
const maxSequenceSegments = 6;

// Timing, ciclo e props da prévia vêm de action-scene-prep.js (compartilhado com a captura e o editor de pontos).
// Documento do ciclo para a prévia: falha de validação vira mensagem e o ciclo segue com os segmentos crus.
function lifecycleDocument(draft) {
  return lifecycleDocumentFor(draft, { onTimingError: (error) => setActionComposerStatus("Ação inválida: " + error.message, "warning") });
}

// Aplica trecho e ciclo juntos: o ciclo usa a duração efetiva que o trecho define.
function refreshSequenceLifecycle() {
  preview.setSequenceTiming(sequenceTimingsOf(state.actionDraft));
  preview.setSequenceLifecycle({ document: lifecycleDocument(state.actionDraft), iterationLimit: lifecycleWindow() });
}

function enableLifecycle(draft) {
  draft.lifecycleEdited = true;
  draft.repeat = draft.repeat ?? { mode: "once", count: null, stop: null };
  for (const segment of draft.segments ?? []) segment.phase = segment.phase ?? "execute";
}

// Campo numérico vazio vira NaN, que a API recusa com diagnóstico (mesma convenção do prop).
function readRepeatForm() {
  const mode = $("repeatMode").value;
  const numberOf = (id) => (($(id).value ?? "").trim() === "" ? NaN : Number($(id).value));
  if (mode === "count") return { mode, count: numberOf("repeatCount"), stop: null };
  if (mode === "until_stop") return { mode, count: null, stop: { maxWaitSeconds: numberOf("repeatMaxWait"), onDeadline: "cut_to_exit" } };
  return { mode: "once", count: null, stop: null };
}



function lifecycleWindow() {
  const value = Math.round(Number($("previewIterations").value));
  return Number.isFinite(value) ? Math.min(Math.max(value, 1), 10) : 3;
}

function lifecycleLabel(lifecycle, segmentIndex) {
  if (lifecycle.cancelled) return "Cancelado · prop oculto e pose inicial";
  const phase = lifecyclePhaseLabels[lifecycle.phase] ?? "Saída";
  const iteration = lifecycle.phase === "execute" ? ` · iteração ${lifecycle.iteration + 1}` : "";
  const finished = lifecycle.phase === "exit" && lifecycle.finished ? " · concluída" : "";
  const cut = lifecycle.cutByDeadline ? " · corte pelo prazo" : "";
  return `${phase}${iteration} · segmento ${segmentIndex + 1}${finished}${cut}`;
}

function renderLifecycleControls(draft) {
  const repeat = draft?.repeat ?? { mode: "once", count: null, stop: null };
  const active = Boolean(draft) && state.sequencePreviewActive && wantsLifecycle(draft);
  const lifecycle = preview.sequenceLifecycle;
  const writeValue = (id, value) => { if (document.activeElement !== $(id)) $(id).value = value; };
  $("repeatMode").disabled = !draft;
  $("repeatCount").disabled = !draft;
  $("repeatMaxWait").disabled = !draft;
  writeValue("repeatMode", repeat.mode);
  writeValue("repeatCount", String(Number.isFinite(repeat.count) ? repeat.count : 3));
  writeValue("repeatMaxWait", String(repeat.stop?.maxWaitSeconds ?? 5));
  $("repeatCountLabel").hidden = repeat.mode !== "count";
  $("repeatWaitLabel").hidden = repeat.mode !== "until_stop";
  $("requestStop").disabled = !(active && repeat.mode === "until_stop" && lifecycle && lifecycle.stopRequestedAt === null && lifecycle.cancelledAt === null);
  $("simulateCancel").disabled = !(active && lifecycle && lifecycle.cancelledAt === null);
}

// Spec 131: a geração gravada não restringe mais os clipes; o rig é que precisa coincidir (clipes vêm do catálogo atual).
function sequenceRigMatches(draft, clip) {
  return draft.rig.guid === clip.character?.guid && draft.rig.localFileId === clip.character?.localFileId &&
    draft.rig.signature === clip.rigSignature;
}

// Campos de tempo v5 de um clip inteiro, sem velocidade nem trecho.
function timingFieldsFor(clip) {
  return { speed: 1, clipIn: 0, clipOut: clip.durationSeconds, transitionIn: { kind: "cut" } };
}

// Elevação automática de uma ação v4 (com fases) para v5 (spec 145, FR-007): dispara ao abrir "Velocidade e trecho"
// de um segmento ou ao usar um template. Sem pergunta. Eventos mudam de tempo local para tempo do clip; com
// velocidade 1 e trecho inteiro os valores são iguais, então o documento não muda de tempo nesta elevação.
function convertDraftToV5() {
  const draft = state.actionDraft;
  if (!draft || isV5Plus(draft)) return;
  for (const segment of draft.segments) {
    const clip = actionCatalogClip(segment);
    Object.assign(segment, { speed: 1, clipIn: 0, clipOut: clip?.durationSeconds ?? segment.durationSeconds, transitionIn: { kind: "cut" } });
  }
  draft.events = (draft.events ?? []).map(({ localTimeSeconds, ...event }) => ({ ...event, clipTimeSeconds: localTimeSeconds }));
  draft.schemaVersion = 5;
  setActionComposerStatus("Velocidade e trecho disponíveis em cada segmento. Ajuste se quiser e salve.");
  renderActionComposer();
}

// Edita velocidade ou trecho de um segmento v5. Valor inválido é recusado e mantido o anterior;
// evento que sai do trecho deixa a ação inválida com aviso, sem descartar o evento.
function setSegmentTiming(segment, patch) {
  const draft = state.actionDraft;
  const previous = { ...segment };
  const clip = actionCatalogClip(segment);
  Object.assign(segment, patch);
  try {
    validateSegmentTiming(segment, clip?.durationSeconds ?? null);
    segment.durationSeconds = effectiveDuration(segment);
  } catch (error) {
    Object.assign(segment, previous);
    setActionComposerStatus(error.message, "error");
    renderActionComposer();
    return;
  }
  try {
    normalizeTimingDocument(draft);
    setActionComposerStatus("Velocidade e trecho atualizados.");
  } catch (error) {
    setActionComposerStatus("Ação inválida até corrigir o evento: " + error.message, "warning");
  }
  renderActionComposer();
  if (state.sequencePreviewActive) refreshSequenceLifecycle();
}

// Disclosure "Velocidade e trecho" de cada segmento com ciclo de vida (spec 145, T008). Abrir uma ação v4 eleva
// a ação para v5 sozinho; quem está aberto continua aberto depois do redesenho (openTimingSegments).
const openTimingSegments = new Set();
function timingDisclosureFor(segment, label) {
  const details = document.createElement("details");
  details.className = "sequence-segment-disclosure";
  details.open = openTimingSegments.has(segment.id);
  const summary = document.createElement("summary");
  summary.textContent = "Velocidade e trecho";
  details.append(summary);
  details.addEventListener("toggle", () => {
    if (!details.open) { openTimingSegments.delete(segment.id); return; }
    openTimingSegments.add(segment.id);
    if (!isV5Plus(state.actionDraft)) convertDraftToV5();
  });
  if (isV5Plus(state.actionDraft)) details.append(timingControlsFor(segment, label));
  return details;
}

// Controles v5 de um segmento: velocidade (0,25–4) e início/fim do trecho em segundos do clip.
function timingControlsFor(segment, label) {
  const row = document.createElement("div");
  row.className = "sequence-segment-timing";
  const field = (text, value, min, max, step, key) => {
    const wrapper = document.createElement("label");
    wrapper.textContent = text;
    const input = document.createElement("input");
    input.type = "number";
    input.min = String(min);
    input.max = String(max);
    input.step = String(step);
    input.value = String(value);
    input.setAttribute("aria-label", `${text} de ${label}`);
    input.addEventListener("change", () => setSegmentTiming(segment, { [key]: Number(input.value) }));
    wrapper.append(input);
    return wrapper;
  };
  row.append(
    field("Velocidade", segment.speed, 0.25, 4, 0.05, "speed"),
    field("Início do trecho (s)", segment.clipIn, 0, 600, 0.001, "clipIn"),
    field("Fim do trecho (s)", segment.clipOut, 0, 600, 0.001, "clipOut"),
  );
  return row;
}

// Publicação em andamento (spec 155): desabilita o botão Publicar até o job terminar ou ser descartado.
let publishBusy = false;

function renderActionComposer() {
  const segments = state.actionDraft?.segments ?? [];
  const selectedClip = $("actionClip").value;
  const inScope = (item) => state.actionDraft ? sequenceRigMatches(state.actionDraft, item)
    : state.actionProfileFilter ? animationMatchesProfile(item, state.actionProfileFilter) : true;
  // Spec 130: todos os clipes aparecem. Os que não servem a esta ação (rig diferente, loop) ficam visíveis,
  // não selecionáveis e com o motivo. Sequências não aceitam clips em loop.
  const clips = (sourceCatalog?.items ?? []).filter((item) => item.type === "animation").map((item) => {
    const base = item.state ?? (item.status === "ready" ? "ready" : "not-prepared");
    if (base !== "ready") return { ...item, state: base };
    if (!inScope(item)) return { ...item, state: "incompatible", diagnostic: state.actionDraft ? "Rig diferente do da ação em edição." : "Não corresponde ao modelo escolhido." };
    if (item.loop) return { ...item, state: "incompatible", diagnostic: "Clipe em loop: sequências não aceitam loop." };
    return { ...item, state: "ready" };
  });
  const accepted = clips.filter((item) => item.state === "ready");
  const keep = accepted.some((item) => item.id === selectedClip) ? selectedClip : accepted[0]?.id ?? "";
  actionClipPicker.setItems(clips, { selectedId: keep });
  $("addActionClip").disabled = !$("actionClip").value || segments.length >= maxSequenceSegments;
  $("saveAction").disabled = !state.actionDraft || !state.actionDraft.name?.trim() || segments.length < 1;
  // Publicar só com ação salva (há ETag); o rascunho sujo é salvo antes, dentro de publishAction.
  $("publishAction").disabled = $("saveAction").disabled || !state.actionEtag || publishBusy;
  $("actionVersion").textContent = state.actionDraft ? `Documento v${documentVersionOf(state.actionDraft)}` : "";
  if (sourceCatalog && $("actionComposerStatus").textContent === "Aguardando catálogo de animações.") {
    setActionComposerStatus(accepted.length ? "Escolha um clip e adicione à sequência." : "Nenhum clip compatível pronto. Prepare animações na Biblioteca.");
  }
  updateWorkspaceChrome();
  renderActionProp();
  renderTemplateControls();
  renderTemplateNotices();
  const previewSignature = segments.length ? previewSignatureOf(state.actionDraft) : null;
  if (previewSignature && previewSignature !== state.previewSignature) {
    state.previewSignature = previewSignature;
    scheduleActionPreview();
  }
  updateTimelineTransport();
  const list = $("sequenceSegments");
  list.replaceChildren(...segments.map((segment, index) => {
    const item = document.createElement("li");
    item.className = "sequence-segment";
    item.dataset.segmentId = segment.id;
    const label = document.createElement("div");
    label.className = "sequence-segment-label";
    const name = document.createElement("strong");
    const goto = isGotoSegment(segment);
    name.textContent = goto ? gotoLabel(segment, locationLabelOf) : actionCatalogClip(segment)?.name ?? "Clip indisponível";
    const detail = document.createElement("span");
    detail.textContent = goto
      ? `${segmentSeconds(segment).toFixed(3)} s estimados (prévia) · segmento ${index + 1}`
      : `${segment.durationSeconds.toFixed(3)} s · segmento ${index + 1}` +
        (segment.source ? ` · de template: ${templateChoiceFor(segment.source.templateId)?.name ?? "template indisponível"}` : "");
    item.classList.toggle("goto", goto);
    label.append(name, detail);
    const controls = document.createElement("div");
    controls.className = "sequence-segment-controls";
    const phase = document.createElement("select");
    phase.setAttribute("aria-label", `Fase de ${name.textContent}`);
    phase.append(...Object.entries(lifecyclePhaseLabels).map(([value, label]) => new Option(label, value)));
    phase.value = segment.phase ?? "execute";
    phase.addEventListener("change", () => {
      enableLifecycle(state.actionDraft);
      if (goto) { editGoto(segment, { phase: phase.value }); return; }
      segment.phase = phase.value;
      renderActionComposer();
    });
    const up = document.createElement("button");
    up.type = "button";
    up.textContent = "Subir";
    up.setAttribute("aria-label", `Mover ${name.textContent} para cima`);
    up.disabled = index === 0;
    up.addEventListener("click", () => {
      reorderSequenceSegment(segment.id, index - 1);
    });
    const down = document.createElement("button");
    down.type = "button";
    down.textContent = "Descer";
    down.setAttribute("aria-label", `Mover ${name.textContent} para baixo`);
    down.disabled = index === segments.length - 1;
    down.addEventListener("click", () => {
      reorderSequenceSegment(segment.id, index + 1);
    });
    const remove = document.createElement("button");
    remove.type = "button";
    remove.textContent = "Remover";
    remove.setAttribute("aria-label", `Remover ${name.textContent}`);
    remove.addEventListener("click", () => {
      state.actionDraft.segments = removeSequenceSegment(state.actionDraft.segments, segment.id);
      renderActionComposer();
    });
    controls.append(phase, up, down, remove);
    item.append(label, controls);
    if (goto) item.append(gotoEditRow(segment, name.textContent));
    else if (wantsLifecycle(state.actionDraft)) item.append(timingDisclosureFor(segment, name.textContent));
    return item;
  }));
  $("sequenceDuration").textContent = segments.length ? `${sequenceDuration(segments).toFixed(3)} s` : "0.000 s";
  renderGotoControls();
  renderLifecycleControls(state.actionDraft);
  renderActionTimeline();
  if (!state.sequencePreviewActive) {
    $("sequenceCurrent").textContent = "Nenhum";
    $("propState").textContent = "Nenhum";
  }
}

// Prop e eventos (spec 109): um prop por ação; attach/detach ancorados a segmentos.
const actionPropControls = ["actionProp", "actionAnchor", "fitPositionX", "fitPositionY", "fitPositionZ", "fitScale",
  "fitRotationX", "fitRotationY", "fitRotationZ", "fitRotationW", "attachSegment", "attachTime", "detachSegment", "detachTime"];

function propCatalogItems() {
  return (sourceCatalog?.items ?? []).filter((item) => item.type === "prop" && item.status === "ready");
}

function propAnchorOptions(draft) {
  const clip = draft?.segments?.some(isClipSegment) ? actionCatalogClip(draft.segments.find(isClipSegment)) : null;
  return (clip?.bones ?? []).filter((bone) => ["RightHand", "LeftHand"].includes(bone.semanticId))
    .map((bone) => ({ id: `${bone.semanticId}|${bone.nodePath}`, name: `${bone.semanticId} · ${bone.name ?? bone.nodePath.split("/").at(-1)}` }));
}

// Mantém um attach e um detach ligados a segmentos existentes; referências órfãs são reancoradas explicitamente.


function fillSegmentSelect(select, allSegments, selectedId) {
  // Eventos de prop só se ancoram em clip (spec 128): deslocamentos não aparecem aqui.
  const segments = allSegments.filter(isClipSegment);
  select.replaceChildren(...segments.map((segment, index) => {
    const option = document.createElement("option");
    option.value = segment.id;
    option.textContent = `${index + 1} · ${actionCatalogClip(segment)?.name ?? "Clip"} (${segment.durationSeconds.toFixed(3)} s)`;
    return option;
  }));
  if (selectedId && segments.some((segment) => segment.id === selectedId)) select.value = selectedId;
}

function renderActionProp() {
  const draft = state.actionDraft;
  const segments = draft?.segments ?? [];
  if (draft) normalizeInstanceEvents(draft);
  // Spec 119: com duas ou três instâncias o formulário de um prop fica desabilitado; cada instância aparece na lista.
  const multi = propInstancesOf(draft).length > 1;
  const hasProp = Boolean(draft?.prop);
  const propKey = hasProp ? `${draft.prop.asset.guid}:${draft.prop.asset.localFileId}` : "";
  fillSelect(
    $("actionProp"),
    [{ id: "", name: "Nenhum prop" }, ...propCatalogItems().map((item) => ({ id: item.id, name: item.name ?? item.id }))],
    "name",
    propKey,
  );
  const locked = Boolean(draft?.prop?.source);
  $("actionProp").disabled = segments.length === 0 || locked;
  const anchorOptions = propAnchorOptions(draft);
  const anchorKey = hasProp ? `${draft.prop.anchor.semanticId}|${draft.prop.anchor.nodePath}` : "";
  fillSelect($("actionAnchor"), anchorOptions.length ? anchorOptions : [{ id: "", name: "Nenhuma âncora de mão no rig" }], "name", anchorKey);
  $("actionAnchor").disabled = !hasProp || anchorOptions.length === 0 || locked;
  const fit = hasProp ? draft.prop.fit : { localPosition: [0, 0, 0], localRotation: [0, 0, 0, 1], localScale: [1, 1, 1] };
  [["fitPositionX", fit.localPosition[0]], ["fitPositionY", fit.localPosition[1]], ["fitPositionZ", fit.localPosition[2]],
    ["fitRotationX", fit.localRotation[0]], ["fitRotationY", fit.localRotation[1]], ["fitRotationZ", fit.localRotation[2]],
    ["fitRotationW", fit.localRotation[3]], ["fitScale", fit.localScale[0]]].forEach(([id, value]) => { $(id).value = String(value); });
  for (const id of ["fitPositionX", "fitPositionY", "fitPositionZ", "fitScale", "fitRotationX", "fitRotationY", "fitRotationZ", "fitRotationW"]) $(id).disabled = !hasProp || locked;
  $("templateLockNote").hidden = !locked;
  if (locked) {
    const choice = templateChoiceFor(draft.prop.source.templateId);
    $("editTemplateLink").hidden = !choice;
    if (choice) $("editTemplateLink").href = "/?template=" + encodeURIComponent(choice.file);
  }
  const events = draft?.events ?? [];
  const attach = events.find((event) => event.type === "attach"), detach = events.find((event) => event.type === "detach");
  fillSegmentSelect($("attachSegment"), segments, attach?.segmentId);
  fillSegmentSelect($("detachSegment"), segments, detach?.segmentId);
  $("attachTime").value = attach ? String(localTimeOf(draft, attach)) : "";
  $("detachTime").value = detach ? String(localTimeOf(draft, detach)) : "";
  for (const id of ["attachSegment", "attachTime", "detachSegment", "detachTime"]) $(id).disabled = !hasProp;
  if (multi) for (const id of actionPropControls) $(id).disabled = true;
  $("propMultiNote").hidden = !multi;
  renderPropInstances();
}

// Lista de instâncias (spec 119): mão, eventos e origem de cada prop; remover e atualizar pela origem do template.
function propNameOf(instance) {
  return propCatalogItems().find((item) => item.id === `${instance.asset.guid}:${instance.asset.localFileId}`)?.name ?? "Prop";
}

function renderPropInstances() {
  const draft = state.actionDraft;
  const instances = propInstancesOf(draft);
  const rows = instances.map((instance, index) => {
    const row = describeInstances(draft)[index];
    const item = document.createElement("li");
    item.className = "prop-instance";
    const title = document.createElement("strong");
    title.textContent = `${index + 1} · ${propNameOf(instance)} · mão ${handLabel(instance.anchor?.semanticId).toLowerCase()}`;
    const summary = document.createElement("span");
    summary.className = "hint";
    summary.textContent = row.summary;
    item.append(title, summary);
    if (instance.source) {
      const choice = templateChoiceFor(instance.source.templateId);
      const status = templateSourceStatus(instance.source, choice);
      const origin = document.createElement("span");
      origin.className = "hint";
      origin.textContent = status === "missing" ? "Origem: template apagado ou fora da pasta; a cópia continua nesta ação."
        : `Origem: ${choice?.name ?? "template"}${status === "changed" ? " · revisão nova disponível" : ""}. Encaixe somente leitura.`;
      item.append(origin);
      if (status === "changed") {
        const update = document.createElement("button");
        update.type = "button";
        update.textContent = "Atualizar";
        update.dataset.propAction = "update";
        update.dataset.templateId = instance.source.templateId;
        item.append(update);
      }
      if (choice) {
        const edit = document.createElement("a");
        edit.href = "/?template=" + encodeURIComponent(choice.file);
        edit.textContent = "Editar no Template";
        item.append(edit);
      }
    }
    const remove = document.createElement("button");
    remove.type = "button";
    remove.textContent = "Remover instância";
    remove.dataset.propAction = "remove";
    remove.dataset.instanceId = instance.id;
    item.append(remove);
    return item;
  });
  $("propInstanceList").replaceChildren(...rows);
  $("propInstanceEmpty").hidden = instances.length > 0;
}

function removePropInstance(instanceId) {
  const draft = state.actionDraft;
  if (!draft) return;
  setPropInstances(draft, propInstancesOf(draft).filter((prop) => prop.id !== instanceId));
  renderActionComposer();
  setActionComposerStatus("Instância removida. Salve a ação para gravar a mudança.", "success");
  refreshSequenceProp();
}

$("propInstanceList").addEventListener("click", (event) => {
  const button = event.target.closest("button[data-prop-action]");
  if (!button) return;
  if (button.dataset.propAction === "update") updateTemplateSources(button.dataset.templateId);
  else removePropInstance(button.dataset.instanceId);
});

// Plano de cada prop para a prévia (uma entrada por instância, spec 119): referências do catálogo, encaixe e
// eventos do rascunho; sem efeito de jogo. Lista vazia limpa a prévia.
function sequencePropPlan(draft) {
  return propPlansOf(draft, (instance) => {
    const item = propCatalogItems().find((candidate) => candidate.id === `${instance.asset.guid}:${instance.asset.localFileId}`);
    if (!item?.previewPath) throw new Error("O prop escolhido não tem prévia publicada na geração atual.");
    return item.previewPath;
  });
}

function propStateLabel(propState) {
  if (!propState) return "Sem prop";
  if (propState.total > 1) return `${propState.attachedCount} de ${propState.total} anexados`;
  if (propState.attached) return "Anexado";
  const event = state.actionDraft?.events?.find((item) => item.id === propState.lastEventId);
  return event?.type === "detach" ? "Solto" : "Solto · antes do attach";
}

async function refreshSequenceProp() {
  if (!state.sequencePreviewActive) return;
  try {
    await preview.setSequenceProp(sequencePropPlan(state.actionDraft));
    preview.seekSequence(preview.sequenceTime);
  } catch (error) {
    setActionComposerStatus(error.message, "error");
  }
}

// Lê o formulário para o rascunho. Valores vazios viram NaN, que a API recusa com diagnóstico.
function readActionPropForm() {
  const draft = state.actionDraft;
  if (!draft) return;
  // Com várias instâncias (v7) o formulário de um prop não se aplica: não pode apagar as instâncias.
  if (propInstancesOf(draft).length > 1) return;
  const propKey = $("actionProp").value;
  const item = propCatalogItems().find((candidate) => candidate.id === propKey);
  if (!item) {
    draft.prop = null;
    draft.events = [];
    return;
  }
  const number = (id) => (($(id).value ?? "").trim() === "" ? NaN : Number($(id).value));
  const anchorValue = $("actionAnchor").value || propAnchorOptions(draft)[0]?.id || "";
  const separator = anchorValue.indexOf("|");
  const sameAsset = draft.prop && draft.prop.asset.guid === item.sourceAsset.guid && draft.prop.asset.localFileId === item.sourceAsset.localFileId;
  if (sameAsset && draft.prop.source) return;
  const scale = number("fitScale");
  const previousEvents = draft.events ?? [];
  draft.prop = {
    id: sameAsset ? draft.prop.id : crypto.randomUUID(),
    asset: { guid: item.sourceAsset.guid, localFileId: item.sourceAsset.localFileId },
    anchor: { semanticId: anchorValue.slice(0, separator), nodePath: anchorValue.slice(separator + 1) },
    fit: {
      localPosition: [number("fitPositionX"), number("fitPositionY"), number("fitPositionZ")],
      localRotation: [number("fitRotationX"), number("fitRotationY"), number("fitRotationZ"), number("fitRotationW")],
      localScale: [scale, scale, scale],
      localPivot: draft.prop?.fit?.localPivot ?? [0, 0, 0],
    },
  };
  const eventId = (type) => previousEvents.find((event) => event.type === type)?.id ?? crypto.randomUUID();
  const attachSegment = $("attachSegment").value, detachSegment = $("detachSegment").value;
  draft.events = [
    { id: eventId("attach"), propInstanceId: draft.prop.id, type: "attach", segmentId: attachSegment, ...timeFieldsFor(draft, attachSegment, number("attachTime")) },
    { id: eventId("detach"), propInstanceId: draft.prop.id, type: "detach", segmentId: detachSegment, ...timeFieldsFor(draft, detachSegment, number("detachTime")) },
  ];
}

function wireActionPropControls() {
  for (const id of actionPropControls) {
    const control = $(id);
    const sync = () => {
      if (!state.actionDraft) return;
      readActionPropForm();
      updateWorkspaceChrome();
    };
    control.addEventListener("input", sync);
    control.addEventListener("change", () => {
      sync();
      renderActionProp();
      refreshSequenceProp();
    });
  }
}
wireActionPropControls();

async function openActionDefinition(id = $("actionIdInput").value.trim()) {
  if (!id) {
    setActionComposerStatus("Informe o ID da ação para abri-la.", "warning");
    return;
  }
  if (!(await leaveActionDraft())) return;
  setActionComposerStatus("Abrindo ação…");
  try {
    const response = await authoringFetch("/api/actions/" + encodeURIComponent(id), { cache: "no-store" });
    const result = await response.json();
    if (!response.ok) {
      if ([401, 403].includes(response.status)) openAuthoringDialog("Abrir ações salvas exige a chave de autoria.", () => openActionDefinition());
      throw new Error(result.error || "Não foi possível abrir a ação.");
    }
    if (![1, 2, 3, 4, 5, 6, 7].includes(result.schemaVersion)) throw new Error("Versão de ação não suportada pelo editor.");
    const draft = result.schemaVersion === 1 ? { ...result, schemaVersion: 2 } : result;
    state.actionDraft = draft;
    loadTemplateChoices().then(() => renderActionComposer());
    state.actionEtag = response.headers.get("ETag");
    state.actionSavedSnapshot = canonicalAction(draft);
    $("actionName").value = draft.name;
    $("actionIdInput").value = draft.id;
    sessionStorage.setItem(lastActionKey, draft.id);
    renderActionComposer();
    setActionComposerStatus(result.schemaVersion === 1
      ? "Ação v1 aberta. Ao salvá-la no Composer, ela será gravada como v2 com o mesmo segmento."
      : "Ação aberta. Edite a ordem ou a lista e salve para criar uma nova revisão.", "success");
  } catch (error) {
    setActionComposerStatus(error.message, "error");
  }
}

async function persistActionDefinition() {
  const draft = state.actionDraft;
  if (!draft) return;
  readActionPropForm();
  if (wantsLifecycle(draft)) draft.repeat = readRepeatForm();
  // Com fases ou repetição grava v4; sem elas, sem prop continua v2 (ou v1 convertida) e com prop, ou v3 já existente, v3.
  const lifecycle = wantsLifecycle(draft);
  const useV3 = Boolean(draft.prop) || draft.schemaVersion === 3;
  const timed = lifecycle && isV5Plus(draft);
  const document = lifecycle ? {
    schemaVersion: timed ? documentVersionOf(draft) : 4,
    id: draft.id,
    name: $("actionName").value.trim(),
    catalogGenerationId: draft.catalogGenerationId,
    rig: draft.rig,
    segments: draft.segments.map((segment) => (timed
      ? timedSegmentForSave(segment)
      : { ...segment, phase: segment.phase ?? "execute" })),
    // Spec 119: a v7 grava `props` (sem `prop`); eventos `transfer` levam o destino.
    ...(draft.schemaVersion === 7 ? { props: draft.props } : { prop: draft.prop ?? null }),
    events: (draft.schemaVersion === 7 || draft.prop) ? draft.events.map((event) => (timed
      ? { id: event.id, propInstanceId: event.propInstanceId, type: event.type, segmentId: event.segmentId, clipTimeSeconds: event.clipTimeSeconds,
        ...(event.type === "transfer" ? { toAnchor: event.toAnchor, toFit: event.toFit } : {}) }
      : event)) : [],
    repeat: draft.repeat ?? { mode: "once", count: null, stop: null },
  } : {
    schemaVersion: useV3 ? 3 : 2,
    id: draft.id,
    name: $("actionName").value.trim(),
    catalogGenerationId: draft.catalogGenerationId,
    rig: draft.rig,
    segments: draft.segments,
    ...(useV3 ? { prop: draft.prop ?? null, events: draft.prop ? draft.events : [] } : {}),
  };
  if (!document.name) {
    setActionComposerStatus("Informe o nome da ação.", "warning");
    return;
  }
  setActionComposerStatus("Validando e salvando a ação…");
  try {
    const updating = Boolean(state.actionEtag);
    const response = await authoringFetch(updating ? "/api/actions/" + encodeURIComponent(document.id) : "/api/actions", {
      method: updating ? "PUT" : "POST",
      headers: { "Content-Type": "application/json", ...(updating ? { "If-Match": state.actionEtag } : {}) },
      body: JSON.stringify(document),
    });
    const result = await response.json();
    if (response.status === 412) {
      setActionComposerStatus("A ação mudou em outra sessão. Seu rascunho foi mantido; abra a revisão atual em outro momento.", "warning");
      return;
    }
    if (!response.ok) {
      openGroupsForField(result.field);
      if ([401, 403].includes(response.status)) openAuthoringDialog("Salvar a ação exige a chave de autoria.", () => persistActionDefinition());
      const where = result.field && result.field !== "document" ? ` Campo: ${result.field}.` : "";
      const capability = result.code === "unsupported_timing_capability" ? "Velocidade ou trecho não aprovados para esta geração e rig. " : "";
      throw new Error(capability + (result.error || "Não foi possível salvar a ação.") + where);
    }
    state.actionDraft = result;
    state.actionEtag = response.headers.get("ETag");
    state.actionSavedSnapshot = canonicalAction(result);
    $("actionIdInput").value = result.id;
    sessionStorage.setItem(lastActionKey, result.id);
    renderActionComposer();
    setActionComposerStatus(`Salvo · revisão ${result.revision.slice(0, 12)}.`, "success");
  } catch (error) {
    setActionComposerStatus(error.message, "error");
  }
}

// Erro de validação do servidor abre o grupo do campo (spec 145): Props e eventos, ou Repetição.
// Também move o foco para o controle apontado pelo campo (ou, sem mapeamento, o primeiro do grupo).
const errorControlPatterns = [[/count/, "repeatCount"], [/maxWait|stop/, "repeatMaxWait"], [/repeat/, "repeatMode"], [/anchor/, "actionAnchor"], [/fit/, "fitPositionX"]];
function openGroupsForField(field) {
  const open = groupsWithErrors([{ field }]);
  if (open.props) $("groupProps").open = true;
  if (open.repeat) $("groupRepeat").open = true;
  const match = errorControlPatterns.find(([pattern]) => pattern.test(String(field ?? "")));
  const fallback = open.repeat ? "repeatMode" : open.props ? "actionProp" : null;
  (match ? $(match[1]) : fallback ? $(fallback) : null)?.focus();
}

// Segmento gravado na forma v5/v6: clip com trecho e velocidade, ou deslocamento sem clip (spec 128).
function timedSegmentForSave(segment) {
  if (isGotoSegment(segment)) return { id: segment.id, kind: "goto", phase: segment.phase ?? "execute", destination: segment.destination, previewSeconds: segment.previewSeconds };
  return { id: segment.id, clip: segment.clip, durationSeconds: segment.durationSeconds, playback: "once", speed: segment.speed,
    phase: segment.phase ?? "execute", clipIn: segment.clipIn, clipOut: segment.clipOut, transitionIn: segment.transitionIn,
    ...(segment.source ? { source: segment.source } : {}) };
}

// Mensagens da prévia têm linha própria: a prévia automática não sobrescreve as mensagens das ações do autor.
function setPreviewStatus(message, stateName = "") {
  const node = $("previewStatus");
  node.textContent = message;
  node.dataset.state = stateName;
}

// Carregar a prévia recarrega o preview: o transporte fica desabilitado até terminar (spec 129, T012).
async function previewActionSequence({ quiet = false } = {}) {
  // Só a recarga mais recente libera o transporte: uma recarga antiga que termina não pode liberá-lo com a prévia velha.
  const run = (state.previewRun = (state.previewRun ?? 0) + 1);
  state.previewLoading = true;
  updateTimelineTransport();
  try {
    return await loadActionPreview({ quiet });
  } finally {
    if (run === state.previewRun) state.previewLoading = false;
    updateTimelineTransport();
  }
}

async function loadActionPreview({ quiet = false } = {}) {
  const draft = state.actionDraft;
  if (!draft?.segments?.length) return;
  const items = draft.segments.map((segment) => (isGotoSegment(segment)
    ? { gotoStep: true, id: segment.id, previewSeconds: segment.previewSeconds }
    : actionCatalogClip(segment)));
  if (items.some((item) => !item || (!item.gotoStep && item.status !== "ready"))) {
    setPreviewStatus("Um clip não está pronto na geração atual. O rascunho foi mantido.", "error");
    return;
  }
  // Spec 131: geração diferente só bloqueia a prévia se rig, clipes ou props usados mudaram no catálogo.
  const compatibility = catalogCompatibility(draft, sourceCatalog);
  if (!compatibility.compatible) {
    setPreviewStatus(`${compatibility.reason} O rascunho foi mantido.`, "error");
    return;
  }
  if (items.some((item) => !item.gotoStep && !sequenceRigMatches(draft, item))) {
    setPreviewStatus("Os clips não pertencem ao mesmo rig e à mesma geração.", "error");
    return;
  }
  try {
    setPreviewStatus("Carregando a prévia da sequência…");
    const loaded = await preview.loadSequence(items);
    if (loaded === false && !preview.sequenceMode) return;
    // Mesma preparação da captura (FR-006): trecho/velocidade, ciclo e props saem de action-scene-prep.js.
    const prep = scenePrepOf(draft, { iterationLimit: lifecycleWindow(), onTimingError: (error) => setActionComposerStatus("Ação inválida: " + error.message, "warning"), propPlans: sequencePropPlan(draft) });
    await applyScenePrep(preview, prep);
    state.sequencePreviewActive = true;
    state.previewSignature = previewSignatureOf(draft);
    $("restoreActionPreview").hidden = false;
    $("time").disabled = false;
    $("playbackToggle").disabled = false;
    $("time").max = String(preview.duration);
    $("loop").checked = false;
    $("loop").disabled = true;
    $("viewDetail").disabled = true;
    $("viewContext").disabled = true;
    setTransformControlsEnabled(false);
    // Recarga silenciosa não redesenha a timeline: o foco de teclado do clip continua no lugar.
    if (quiet) updateTimelineTransport();
    else renderActionComposer();
    // Recarga automática (quiet) não troca a mensagem da última ação do autor (ex.: recusa de fase).
    setPreviewStatus("Prévia pronta. O indicador usa tempo absoluto e identifica o segmento ativo.", "success");
  } catch (error) {
    setPreviewStatus(error.message, "error");
  }
}

async function restoreAttachmentPreview() {
  state.sequencePreviewActive = false;
  $("restoreActionPreview").hidden = true;
  $("loop").disabled = false;
  $("viewDetail").disabled = false;
  $("viewContext").disabled = false;
  $("time").disabled = true;
  $("playbackToggle").disabled = true;
  try {
    await loadManifest();
    syncDocumentSelections(currentDocument());
    await loadScene();
    renderActionComposer();
  } catch (error) {
    setActionComposerStatus("Não foi possível restaurar o preview atual: " + error.message, "error");
  }
}

function renderSourceCatalog() {
  const container = $("sourceResults");
  const items = sourceCatalog?.items ?? [];
  const folders = sourceCatalog?.folders ?? {};
  const broadPropsFolder = folders.props?.path === "Assets";
  const broadModelsFolder = folders.models?.path === "Assets";
  const profiles = sourceCharacterProfiles(items);
  const activeCharacter = state.manifest?.character;
  const activeIdentity = identityKey(activeCharacter?.sourceAsset);
  const preferredProfile = profiles.find(profile => profile.source === "model") ?? profiles[0];
  const selectedProfileId = $("sourceCharacter").value || (activeIdentity
    ? `${activeIdentity}|${(activeCharacter?.rigSignature || "").toLowerCase()}` : preferredProfile?.id ?? "");
  fillSelect($("sourceCharacter"), [{ id: "", name: profiles.length ? "Escolha um modelo" : "Nenhum modelo preparado" }, ...profiles.map(profile => ({
    ...profile, name: `${profile.name}${profile.rigSignature ? " · rig " + profile.rigSignature.slice(0, 8) : ""}${profile.path ? " · " + profile.path : ""}`,
  }))], "name", selectedProfileId);
  const currentProfile = profiles.find(profile => profile.id === $("sourceCharacter").value) ?? null;
  $("sourceCharacterStatus").textContent = currentProfile
    ? `${currentProfile.name}${currentProfile.source === "sample" ? " (amostra ativa)" : ""} · animações filtradas por este rig.`
    : profiles.length === 0
      ? "Nenhum modelo disponível. Escolha a pasta de modelos, marque um personagem e prepare-o no Unity."
      : "Escolha um modelo para filtrar as animações compatíveis.";

  const { compatible: readyAnimations, otherModel } = animationsForProfile(items, currentProfile);
  $("composeWithProfile").disabled = !currentProfile || readyAnimations.length === 0;
  const readyProps = broadPropsFolder ? [] : items.filter(item => item.type === "prop" && item.status === "ready");
  sourceClipPicker.setItems(composerClipItems(items, currentProfile), { selectedId: $("sourceClip").value });
  fillSelect($("sourceProp"), [{ id: "", name: readyProps.length ? "Escolha um prop" : "Nenhum prop pronto" },
    ...readyProps.map(item => ({ ...item, name: `${item.name} · ${item.path}` }))], "name", $("sourceProp").value);
  const unpreparedAnimations = items.filter(item => item.type === "animation" && item.status !== "ready").length;
  $("sourceClipStatus").textContent = !currentProfile ? "Escolha um modelo para ver as animações compatíveis."
    : readyAnimations.length
      ? (otherModel.length ? `${otherModel.length} animação(ões) pronta(s) para outro modelo foram ocultadas; marque-as abaixo para preparar para ${currentProfile.name}.` : "")
      : otherModel.length || unpreparedAnimations
        ? `Nenhuma animação pronta para ${currentProfile.name}. Marque animações em “Arquivos encontrados” e prepare-as para este modelo.`
        : "Nenhuma animação encontrada. Escolha a pasta de animações.";

  renderFolderRows();
  const typeOrder = { model: 0, animation: 1, prop: 2 };
  const orderedItems = [...items].sort((a, b) => (typeOrder[a.type] ?? 9) - (typeOrder[b.type] ?? 9) || a.path.localeCompare(b.path, "pt-BR") || a.name.localeCompare(b.name, "pt-BR"));
  const candidates = orderedItems.filter(item => item.status !== "ready" &&
    !(broadPropsFolder && item.type === "prop") && !(broadModelsFolder && item.type === "model"));
  const groups = [
    { type: "model", title: "Modelos para preparar", list: candidates.filter(item => item.type === "model") },
    { type: "animation", title: "Animações para preparar", list: candidates.filter(item => item.type === "animation") },
    { type: "animation", title: currentProfile ? `Prontas para outro modelo · preparar para ${currentProfile.name}` : "", list: currentProfile ? otherModel : [], replace: true },
    { type: "prop", title: "Props para preparar", list: candidates.filter(item => item.type === "prop") },
  ];
  const typeLabel = { model: "Modelo", animation: "Animação", prop: "Prop" };
  const rows = [];
  for (const group of groups) {
    if (!group.list.length) continue;
    const heading = document.createElement("h4");
    heading.className = "source-group-heading";
    heading.textContent = `${group.title} (${group.list.length})`;
    rows.push(heading, ...group.list.map(item => {
      const row = document.createElement("label");
      row.className = "source-item";
      const checkbox = document.createElement("input");
      checkbox.type = "checkbox";
      checkbox.checked = selectedSourceIds.has(item.id);
      checkbox.disabled = sourcePreparationRunning || (!group.replace && !["not-prepared", "failed"].includes(item.status));
      checkbox.addEventListener("change", () => {
        if (checkbox.checked) selectedSourceIds.add(item.id); else selectedSourceIds.delete(item.id);
        updatePreparationControls();
      });
      const details = document.createElement("span");
      details.className = "source-item-details";
      const name = document.createElement("strong");
      name.textContent = `${typeLabel[item.type] ?? item.type} · ${item.name}`;
      const path = document.createElement("span");
      path.textContent = item.path;
      const status = document.createElement("span");
      status.className = item.status === "failed" ? "source-item-status failed" : "source-item-status";
      status.textContent = group.replace
        ? `Pronta para ${item.characterName || "outro modelo"} · preparar substitui essa versão`
        : itemStatusLabel(item);
      details.append(name, path, status);
      row.append(checkbox, details);
      return row;
    }));
  }
  container.replaceChildren(...rows);
  const count = type => items.filter(item => item.type === type).length;
  $("sourceItemCount").textContent = `${broadModelsFolder ? 0 : count("model")} modelos · ${count("animation")} animações · ${broadPropsFolder ? 0 : count("prop")} props`;

  const messages = [];
  if (!folders.models?.path && !profiles.length) messages.push("Escolha a pasta que contém os modelos de personagem.");
  if (!folders.animations?.path) messages.push("Escolha a pasta que contém os clips de animação.");
  if (!folders.props?.path) messages.push("Escolha uma pasta específica que contenha somente props.");
  const readyCount = readyAnimations.length + readyProps.length;
  $("sourceStatus").textContent = `${readyCount} prontos para prévia · ${candidates.length} encontrados para preparar. ${messages.join(" ")}`.trim();
  updateSourceChoice();
  updatePreparationControls();
}

function preparableSourceItems() {
  const items = sourceCatalog?.items ?? [];
  const profile = selectedSourceProfile();
  const otherModel = profile ? animationsForProfile(items, profile).otherModel : [];
  return items.filter(item => ["not-prepared", "failed"].includes(item.status) || otherModel.includes(item));
}

function updatePreparationControls() {
  const allowed = new Set(preparableSourceItems().map(item => item.id));
  for (const id of [...selectedSourceIds]) if (!allowed.has(id)) selectedSourceIds.delete(id);
  $("prepareSources").disabled = sourcePreparationRunning || selectedSourceIds.size === 0;
  $("prepareSources").textContent = selectedSourceIds.size
    ? `Preparar ${selectedSourceIds.size} selecionado${selectedSourceIds.size === 1 ? "" : "s"} no Unity`
    : "Preparar selecionados no Unity";
}

window.addEventListener("studio:catalog-updated", () => { refreshSourceCatalog(); });
$("authoringButton").addEventListener("click", () => studioShell.close(), { capture: true });

async function refreshSourceCatalog() {
  $("sourceStatus").textContent = "Atualizando biblioteca…";
  try {
    const response = await fetch("/api/source-catalog", { cache: "no-store" });
    const result = await response.json();
    if (!response.ok) throw new Error(result.error);
    sourceCatalog = result;
    renderSourceCatalog();
    renderActionComposer();
  } catch (error) {
    $("sourceStatus").textContent = error.message;
  }
  if (!activeWorkspace) setWorkspace(resolveWorkspace({ hasReadyResources: hasReadyResources(sourceCatalog?.items ?? []) }));
}

$("actionName").addEventListener("input", () => {
  if (state.actionDraft) state.actionDraft.name = $("actionName").value;
  renderActionComposer();
});
$("actionClip").addEventListener("change", () => {
  $("addActionClip").disabled = !$("actionClip").value || (state.actionDraft?.segments.length ?? 0) >= maxSequenceSegments;
});
$("addActionClip").addEventListener("click", () => {
  const item = sourceCatalog?.items.find((candidate) => candidate.id === $("actionClip").value && candidate.type === "animation");
  if (!item) return;
  if (!state.actionDraft) {
    if (!item.character?.guid || !item.character?.localFileId || !item.rigSignature) {
      setActionComposerStatus("O clip preparado não tem uma identidade de rig completa.", "error");
      return;
    }
    state.actionDraft = {
      schemaVersion: 2,
      id: crypto.randomUUID(),
      name: $("actionName").value.trim() || "Nova ação",
      catalogGenerationId: sourceCatalog.generationId,
      rig: { ...item.character, signature: item.rigSignature },
      segments: [],
    };
    state.actionEtag = null;
    state.actionSavedSnapshot = null;
    $("actionName").value = state.actionDraft.name;
    $("actionIdInput").value = state.actionDraft.id;
  }
  if (!sequenceRigMatches(state.actionDraft, item)) {
    setActionComposerStatus("Selecione um clip do mesmo rig e geração publicados para esta ação.", "warning");
    return;
  }
  try {
    if (state.actionDraft.segments.length >= legacySequenceSegments) enableLifecycle(state.actionDraft);
    const previousPhase = state.actionDraft.segments.at(-1)?.phase;
    state.actionDraft.segments = addSequenceSegment(state.actionDraft.segments, item, undefined, maxSequenceSegments);
    if (isV5Plus(state.actionDraft)) Object.assign(state.actionDraft.segments.at(-1), timingFieldsFor(item));
    if (wantsLifecycle(state.actionDraft)) state.actionDraft.segments.at(-1).phase = previousPhase ?? "execute";
    renderActionComposer();
    setActionComposerStatus("Segmento adicionado. A ordem da lista será a ordem de reprodução.", "success");
  } catch (error) {
    setActionComposerStatus(error.message, "warning");
  }
});
$("loadAction").addEventListener("click", () => openActionDefinition());
$("actionIdInput").addEventListener("keydown", (event) => {
  if (event.key === "Enter") openActionDefinition();
});
$("saveAction").addEventListener("click", persistActionDefinition);
$("publishAction").addEventListener("click", publishAction);
$("publishTemplate").addEventListener("change", () => { $("publishCapabilityLabel").hidden = $("publishTemplate").value !== "at_slot"; });
$("publishCancel").addEventListener("click", () => { $("publishDialog").close(); setActionComposerStatus("Publicação cancelada. Nada foi alterado."); });
$("publishConfirm").addEventListener("click", confirmPublishDialog);
$("publishDialog").addEventListener("close", () => { publishDialogContext = null; });
$("addActionGoto").addEventListener("click", insertGoto);
$("gotoDestination").addEventListener("change", () => { $("gotoDestinationHelp").textContent = destinationHelpOf($("gotoDestination").value); });
// Menu "+ Adicionar" (spec 145): um painel aberto por vez. Esc e "Fechar" devolvem o foco ao botão do menu;
// confirmar (a ação mudou) fecha o painel. Estado de tela só: nada disso vai para o documento.
const addOptionIds = { clip: "addOptionClip", template: "addOptionTemplate", goto: "addOptionGoto" };
const addPanelIds = { clip: "addPanelClip", template: "addPanelTemplate", goto: "addPanelGoto" };
let addPanel = null;
function setAddMenuOpen(open) {
  $("addMenuList").hidden = !open;
  $("addMenuButton").setAttribute("aria-expanded", String(open));
}
function setAddPanel(choice) {
  addPanel = nextAddPanel(addPanel, choice);
  for (const [name, id] of Object.entries(addPanelIds)) {
    $(id).hidden = addPanel !== name;
    $(addOptionIds[name]).setAttribute("aria-expanded", String(addPanel === name));
  }
  setAddMenuOpen(false);
  if (!addPanel) $("addMenuButton").focus();
  else $(addPanelIds[addPanel]).querySelector("select, input:not([type=hidden]), button:not(:disabled)")?.focus();
}
// Habilitação e razão de cada opção (action-panel-state.js). Chamado a cada redesenho do Composer.
function renderAddMenu() {
  const availability = addOptionAvailability(state.actionDraft, templateChoices);
  const reasons = [];
  for (const [name, id] of Object.entries(addOptionIds)) {
    const option = availability[name];
    $(id).disabled = !option.enabled;
    $(id).title = option.reason;
    if (!option.enabled && option.reason) reasons.push(`${$(id).textContent}: ${option.reason}`);
  }
  $("addMenuNote").textContent = reasons.join(" · ");
  $("addMenuNote").title = reasons.join(" · ");
  const summary = groupSummary(state.actionDraft);
  $("groupPropsSummary").textContent = summary.props;
  $("groupRepeatSummary").textContent = summary.repeat;
}
$("addMenuButton").addEventListener("click", () => setAddMenuOpen($("addMenuList").hidden));
for (const [name, id] of Object.entries(addOptionIds)) {
  $(id).addEventListener("click", () => setAddPanel(name));
}
$("panelAction").addEventListener("keydown", (event) => {
  if (event.key !== "Escape") return;
  if (!$("addMenuList").hidden) { event.preventDefault(); setAddMenuOpen(false); $("addMenuButton").focus(); }
  else if (addPanel) { event.preventDefault(); setAddPanel(null); }
});
for (const id of Object.values(addPanelIds)) {
  let before = "";
  $(id).addEventListener("click", () => { before = state.actionDraft ? previewSignatureOf(state.actionDraft) : ""; }, { capture: true });
  $(id).addEventListener("click", (event) => {
    if (event.target.closest("[data-close-add]")) return setAddPanel(null);
    const after = state.actionDraft ? previewSignatureOf(state.actionDraft) : "";
    if (event.target.closest("button") && after !== before) setAddPanel(null);
  });
}
loadLocations();
$("repeatMode").addEventListener("change", () => {
  if (!state.actionDraft) return;
  enableLifecycle(state.actionDraft);
  state.actionDraft.repeat = readRepeatForm();
  renderActionComposer();
  if (state.sequencePreviewActive) refreshSequenceLifecycle();
});
for (const id of ["repeatCount", "repeatMaxWait"]) {
  $(id).addEventListener("change", () => {
    if (!state.actionDraft) return;
    enableLifecycle(state.actionDraft);
    state.actionDraft.repeat = readRepeatForm();
    renderActionComposer();
    if (state.sequencePreviewActive) refreshSequenceLifecycle();
  });
}
$("previewIterations").addEventListener("change", () => {
  if (state.sequencePreviewActive && wantsLifecycle(state.actionDraft)) {
    refreshSequenceLifecycle();
  }
  renderActionComposer();
});
$("requestStop").addEventListener("click", () => {
  if (!preview.requestSequenceStop()) setActionComposerStatus("Pedido de término indisponível: a ação precisa estar em repetição até o término e não cancelada.", "warning");
  else setActionComposerStatus(`Término pedido em ${preview.sequenceTime.toFixed(3)} s. A ação conclui a iteração, se o prazo permitir, e toca a saída.`, "success");
  renderActionComposer();
});
$("simulateCancel").addEventListener("click", () => {
  if (!preview.simulateSequenceCancel()) setActionComposerStatus("Cancelamento simulado indisponível nesta prévia.", "warning");
  else setActionComposerStatus(`Cancelamento simulado em ${preview.sequenceTime.toFixed(3)} s: prop oculto e pose inicial.`, "success");
  renderActionComposer();
});
// Template de ferramenta na aba Ação (spec 129, T005/T005a). O encaixe vem do template, como cópia com origem.
let templateChoices = [];
const templatePhaseRank = { enter: 0, execute: 1, exit: 2 };
const templatePhaseLabels = { enter: "Entrada", execute: "Execução", exit: "Saída" };

async function fetchTemplateDocument(file) {
  const response = await fetch("/api/templates/" + encodeURIComponent(file), { cache: "no-store" });
  const body = await response.json();
  if (!response.ok) throw new Error(body.error ?? "Template indisponível.");
  return body.document;
}

function templateChoiceFor(id) {
  return templateChoices.find((item) => item.id === id) ?? null;
}

function setTemplateStatus(message, stateName = "") {
  const node = $("actionTemplateStatus");
  node.textContent = message;
  node.dataset.state = stateName;
}

function previewReadyForTemplates() {
  return Boolean(preview.character && preview.sequenceMode);
}

function renderTemplateControls() {
  $("addActionTemplate").disabled = !$("actionTemplate").value || !previewReadyForTemplates();
}

async function loadTemplateChoices() {
  try {
    const response = await fetch("/api/templates", { cache: "no-store" });
    const body = await response.json();
    templateChoices = (body.templates ?? []).filter((item) => !item.error);
  } catch {
    templateChoices = [];
  }
  fillSelect($("actionTemplate"), [{ id: "", name: templateChoices.length ? "Escolha um template" : "Nenhum template salvo" },
    ...templateChoices.map((item) => ({ id: item.file, name: item.name }))], "name", $("actionTemplate").value);
  renderTemplateControls();
  renderAddMenu();
}

function animationForTemplate(document) {
  return sourceCatalog?.items.find((item) => item.type === "animation" &&
    item.id === `${document.animation?.guid}:${document.animation?.localFileId}`) ?? null;
}

// Prévia do personagem: o composer carrega com a ação (se houver clips) ou com o clip do template escolhido.
async function ensureTemplatePreview(file) {
  if (previewReadyForTemplates()) return true;
  if (state.actionDraft?.segments?.length) {
    await previewActionSequence();
    return previewReadyForTemplates();
  }
  const animation = animationForTemplate(await fetchTemplateDocument(file));
  if (!animation || animation.status !== "ready") return false;
  await preview.loadSequence([animation]);
  return previewReadyForTemplates();
}


function createTemplateDraft(animation) {
  return {
    schemaVersion: 5, id: crypto.randomUUID(), name: $("actionName").value.trim() || "Nova ação",
    catalogGenerationId: sourceCatalog.generationId, rig: { ...animation.character, signature: animation.rigSignature }, segments: [],
  };
}

// Aplica o plano ao rascunho. Devolve false (com motivo na tela) quando a ação não pode virar v5.
function applyTemplateToDraft(draft, plan, animation) {
  // Template exige v5: a elevação é automática (spec 145, FR-007) e, depois, vale a mesma regra do servidor.
  state.actionDraft = draft;
  if (!isV5Plus(draft)) {
    if (draft.segments.length) convertDraftToV5();
    else draft.schemaVersion = 5;
    if (!isV5Plus(draft)) {
      setTemplateStatus("Não foi possível preparar a ação para o template. Confira os segmentos e tente de novo.", "warning");
      return false;
    }
  }
  try {
    const next = applyTemplateAddition(draft, plan, animation, { maxSegments: maxSequenceSegments });
    // Substitui o rascunho inteiro: a subida para v7 remove `prop` e Object.assign não apagaria a chave.
    for (const key of Object.keys(draft)) delete draft[key];
    Object.assign(draft, next);
    state.actionDraft = draft;
    return true;
  } catch (error) {
    if (!(error instanceof RangeError)) throw error;
    setTemplateStatus(error.message, "warning");
    return false;
  }
}

// Escala da mão (spec 129, T007): o catálogo do Unity por modelo tem prioridade; sem o campo, a medição da prévia.
// A medição fica também no status (data-hand-scale-measured) para o check comparar as duas.
function templateHandScale(animation, hand, nodePath) {
  const measured = preview.handScaleAt(nodePath);
  $("actionTemplateStatus").dataset.handScaleMeasured = String(measured);
  return catalogHandScale(sourceCatalog?.items, animation.character, hand) ?? measured;
}

async function addActionTemplate(modeOverride) {
  const file = $("actionTemplate").value;
  if (!templateChoices.some((item) => item.file === file)) return setTemplateStatus("Escolha um template.", "warning");
  const mode = typeof modeOverride === "string" ? modeOverride : $("actionTemplateMode").value;
  const phase = $("actionTemplatePhase").value;
  $("offerClipOnly").hidden = true;
  try {
    const document = await fetchTemplateDocument(file);
    const animation = animationForTemplate(document);
    if (!animation || animation.status !== "ready") return setTemplateStatus("O clip deste template não está pronto na geração atual.", "error");
    if (state.actionDraft && !sequenceRigMatches(state.actionDraft, animation)) return setTemplateStatus("O clip deste template é de outro rig desta ação.", "warning");
    if (!(await ensureTemplatePreview(file))) return setTemplateStatus("Aguardando a prévia do personagem.", "warning");
    const bone = animation.bones?.find((item) => item.semanticId === document.hand);
    if (!bone) return setTemplateStatus("A animação deste template não tem a mão escolhida.", "warning");
    const handScale = templateHandScale(animation, document.hand, bone.nodePath);
    if (!(handScale > 0)) return setTemplateStatus("Aguardando a prévia do personagem.", "warning");
    const isNew = !state.actionDraft;
    const draft = state.actionDraft ?? createTemplateDraft(animation);
    const plan = planTemplateAddition({ template: document, animation, draftProps: propInstancesOf(draft), mode, phase, handScale });
    if (!plan.ok) {
      setTemplateStatus(plan.message, "warning");
      $("offerClipOnly").hidden = !plan.offerClipOnly;
      return;
    }
    // Spec 119/145: uma segunda instância numa ação v5/v6 sobe a ação para v7 sem pergunta (applyTemplateAddition).
    if (!applyTemplateToDraft(draft, plan, animation)) {
      if (isNew) state.actionDraft = null;
      return;
    }
    if (isNew) {
      state.actionEtag = null;
      state.actionSavedSnapshot = null;
      $("actionName").value = draft.name;
      $("actionIdInput").value = draft.id;
    }
    renderActionComposer();
    if (state.sequencePreviewActive) await refreshSequenceProp();
    const what = plan.clip && plan.prop ? "clip e prop" : plan.clip ? "clip" : "prop";
    const instanceNote = plan.instance?.newInstance ? ` Nova instância: ${propInstancesOf(draft).length} de 3.` : "";
    setTemplateStatus(`Template adicionado: ${what}.${instanceNote} O encaixe fica somente leitura nesta ação; edite no template.`, "success");
  } catch (error) {
    setTemplateStatus(error.message, "error");
  }
}

$("actionTemplate").addEventListener("change", async () => {
  const file = $("actionTemplate").value;
  $("offerClipOnly").hidden = true;
  renderTemplateControls();
  if (!file) return setTemplateStatus("");
  setTemplateStatus("Preparando a prévia do personagem…");
  try {
    const ready = await ensureTemplatePreview(file);
    setTemplateStatus(ready ? "" : "Aguardando a prévia do personagem. O clip deste template precisa estar pronto na geração atual.", ready ? "" : "warning");
  } catch (error) {
    setTemplateStatus(error.message, "error");
  }
  renderTemplateControls();
});
// Aviso de template desatualizado (spec 129, T006). Nada muda sozinho: Atualizar e Manter são escolhas do autor.
function templateSourcesOf(draft) {
  return [...(draft?.segments ?? []).map((segment) => segment.source), ...propInstancesOf(draft).map((prop) => prop.source)].filter(Boolean);
}

function renderTemplateNotices() {
  const seen = new Set();
  const items = [];
  for (const source of templateSourcesOf(state.actionDraft)) {
    const status = templateSourceStatus(source, templateChoiceFor(source.templateId));
    if (status === "none" || status === "current" || seen.has(source.templateId)) continue;
    seen.add(source.templateId);
    const item = document.createElement("li");
    const text = document.createElement("span");
    item.append(text);
    if (status === "missing") {
      text.textContent = "Template apagado ou fora da pasta: a cópia continua nesta ação.";
    } else {
      text.textContent = `${templateChoiceFor(source.templateId).name} mudou desde que foi usado nesta ação. `;
      for (const [label, action] of [["Atualizar", "update"], ["Manter", "keep"]]) {
        const button = document.createElement("button");
        button.type = "button";
        button.textContent = label;
        button.dataset.templateAction = action;
        button.dataset.templateId = source.templateId;
        item.append(button);
      }
    }
    items.push(item);
  }
  $("templateNotices").replaceChildren(...items);
}

// Atualizar: clip, prop e ajuste das origens deste template passam à revisão atual; os demais segmentos não mudam.
async function updateTemplateSources(templateId) {
  const draft = state.actionDraft;
  const choice = templateChoiceFor(templateId);
  if (!draft || !choice) return;
  try {
    const document = await fetchTemplateDocument(choice.file);
    const animation = animationForTemplate(document);
    if (!animation || animation.status !== "ready") return setTemplateStatus("O clip deste template não está pronto na geração atual.", "error");
    const owned = draft.segments.filter((segment) => segment.source?.templateId === templateId);
    const clipChanged = owned.some((segment) => segment.clip.guid !== animation.sourceAsset.guid || segment.clip.localFileId !== animation.sourceAsset.localFileId);
    if (clipChanged) {
      if (!sequenceRigMatches(draft, animation)) return setTemplateStatus("O clip atual do template é de outro rig desta ação.", "warning");
      const blocked = owned.find((segment) => !clipLoopAllowed(animation.loop, segment.phase));
      if (blocked) return setTemplateStatus("O clip atual do template está em loop e não cabe na fase deste segmento.", "warning");
    }
    // Spec 119: cada instância copiada deste template é atualizada pela própria mão (sem trocar de instância).
    const ownedProps = propInstancesOf(draft).filter((prop) => prop.source?.templateId === templateId);
    const ownsProp = ownedProps.length > 0;
    let handScale = null;
    if (ownsProp) {
      await ensureTemplatePreview(choice.file);
      const bone = animation.bones?.find((item) => item.semanticId === document.hand);
      if (!bone) return setTemplateStatus("A animação deste template não tem a mão escolhida.", "warning");
      handScale = templateHandScale(animation, document.hand, bone.nodePath);
      if (!(handScale > 0)) return setTemplateStatus("Aguardando a prévia do personagem.", "warning");
    }
    const next = createTemplateSource(document);
    for (const segment of owned) {
      if (segment.clip.guid !== animation.sourceAsset.guid || segment.clip.localFileId !== animation.sourceAsset.localFileId) {
        segment.clip = { guid: animation.sourceAsset.guid, localFileId: animation.sourceAsset.localFileId };
        segment.durationSeconds = animation.durationSeconds;
        Object.assign(segment, timingFieldsFor(animation));
      }
      segment.source = next;
    }
    for (const instance of ownedProps) {
      // A instância atualizada não conta como ocupante da própria mão; as outras não podem perder a mão.
      const others = propInstancesOf(draft).filter((prop) => prop !== instance);
      const plan = planTemplateAddition({ template: document, animation, draftProps: others, mode: "prop", phase: null, handScale });
      if (!plan.ok) return setTemplateStatus(plan.message, "warning");
      Object.assign(instance, { asset: plan.prop.asset, anchor: plan.prop.anchor, fit: plan.prop.fit, source: plan.source });
    }
    if (ownsProp) normalizeInstanceEvents(draft);
    renderActionComposer();
    if (state.sequencePreviewActive) await refreshSequenceProp();
    setTemplateStatus("Template atualizado nesta ação. Salve para gravar a mudança.", "success");
  } catch (error) {
    setTemplateStatus(error.message, "error");
  }
}

// Manter: registra a revisão atual do template e mantém a cópia do ajuste como está.
function keepTemplateChoice(templateId) {
  const choice = templateChoiceFor(templateId);
  if (!state.actionDraft || !choice) return;
  for (const segment of state.actionDraft.segments) {
    if (segment.source?.templateId === templateId) segment.source = keepTemplateSource(segment.source, choice);
  }
  for (const instance of propInstancesOf(state.actionDraft)) {
    if (instance.source?.templateId === templateId) instance.source = keepTemplateSource(instance.source, choice);
  }
  renderActionComposer();
  setTemplateStatus("Mantido: a cópia segue como está nesta ação.", "success");
}

$("templateNotices").addEventListener("click", (event) => {
  const button = event.target.closest("button[data-template-action]");
  if (!button) return;
  if (button.dataset.templateAction === "update") updateTemplateSources(button.dataset.templateId);
  else keepTemplateChoice(button.dataset.templateId);
});
// Prévia da ação (spec 129, T011): abrir ou alterar a ação carrega a prévia sozinha, sem botão.
function previewSignatureOf(draft) {
  return JSON.stringify({ v: draft.schemaVersion, segments: draft.segments, prop: draft.prop ?? null, props: draft.props ?? null, events: draft.events ?? [], repeat: draft.repeat ?? null });
}

let actionPreviewTimer = null;
function scheduleActionPreview() {
  clearTimeout(actionPreviewTimer);
  // Pendente já conta como carregando: o transporte não toca uma prévia que vai ser trocada.
  state.previewPending = true;
  updateTimelineTransport();
  actionPreviewTimer = setTimeout(async () => {
    const time = state.sequencePreviewActive ? preview.sequenceTime : 0;
    state.previewPending = false;
    await previewActionSequence({ quiet: true });
    if (state.sequencePreviewActive && time > 0) preview.seekSequence(Math.min(time, preview.duration));
  }, 300);
}

// Transporte da timeline (spec 129, T012): Reproduzir/Pausar, Parar, Repetir, régua e teclado. Um cursor só: o da prévia.
function updateTimelineTransport() {
  const ready = Boolean(state.sequencePreviewActive && preview.sequenceMode && !state.previewLoading && !state.previewPending);
  for (const id of ["timelinePlay", "timelineStop", "timelineRepeat"]) $(id).disabled = !ready;
}

$("timelinePlay").addEventListener("click", () => {
  if (state.sequencePreviewActive) preview.togglePlaying();
});
$("timelineRepeat").addEventListener("click", () => {
  state.transportRepeat = !state.transportRepeat;
  $("timelineRepeat").setAttribute("aria-pressed", String(state.transportRepeat));
});
let timelineScrubbing = false;
function scrubTimelineTo(event) {
  const rect = $("timelineRuler").getBoundingClientRect();
  preview.seekSequence(transportSeek(rulerSeconds(event.clientX, rect.left, rect.width, timelineState.totalSeconds), preview.duration));
}
// A régua tem um cursor só (o da prévia), espelhado nas faixas pelo mesmo setTimelinePlayhead.
const rulerPlayhead = document.createElement("div");
rulerPlayhead.className = "timeline-playhead";
$("timelineRuler").append(rulerPlayhead);
$("timelineRuler").addEventListener("pointerdown", (event) => {
  if (!state.sequencePreviewActive || event.button !== 0) return;
  $("timelineRuler").setPointerCapture(event.pointerId);
  timelineScrubbing = true;
  preview.setPlaying(false);
  scrubTimelineTo(event);
});
$("timelineRuler").addEventListener("pointermove", (event) => {
  if (timelineScrubbing) scrubTimelineTo(event);
});
for (const type of ["pointerup", "pointercancel"]) {
  $("timelineRuler").addEventListener(type, () => { timelineScrubbing = false; });
}
$("actionTimeline").addEventListener("keydown", (event) => {
  if (!state.sequencePreviewActive || event.target.closest("input, select, textarea")) return;
  // Com um clip focado, ← e → continuam movendo o clip (comportamento da 117); o transporte fica com espaço, Home e End.
  if (event.target.matches("button.timeline-clip") && event.key !== " " && event.key !== "Home" && event.key !== "End") return;
  const command = keyboardTransport(event.key, preview.sequenceTime, preview.duration);
  if (!command) return;
  event.preventDefault();
  if (command.type === "toggle") preview.togglePlaying();
  else preview.seekSequence(command.seconds);
});

$("addActionTemplate").addEventListener("click", () => addActionTemplate());
$("offerClipOnly").addEventListener("click", () => addActionTemplate("clip"));
loadTemplateChoices();

$("restoreActionPreview").addEventListener("click", restoreAttachmentPreview);
// Biblioteca de ações (spec 117, T005/T006): lista e busca pela API de ações; abrir, duplicar e excluir.
const actionLibraryState = { cursor: null, query: "", token: 0 };
const repeatLabels = { once: "uma vez", count: "contagem", until_stop: "até parar" };
const libraryDateFormat = new Intl.DateTimeFormat("pt-BR", { dateStyle: "short", timeStyle: "short" });

function setActionLibraryStatus(message, stateName = "") {
  const status = $("actionLibraryStatus");
  status.textContent = message;
  status.dataset.state = stateName;
}

function libraryButton(label, accessibleName, onClick) {
  const button = document.createElement("button");
  button.type = "button";
  button.textContent = label;
  button.setAttribute("aria-label", accessibleName);
  button.addEventListener("click", onClick);
  return button;
}

function actionLibraryItem(item) {
  const row = document.createElement("li");
  row.className = "action-library-item";
  row.dataset.actionId = item.id;
  const title = document.createElement("strong");
  title.textContent = item.name;
  const detail = document.createElement("span");
  detail.className = "hint";
  const updated = Number.isNaN(Date.parse(item.updatedAt)) ? "" : " · revisada " + libraryDateFormat.format(new Date(item.updatedAt));
  detail.textContent = `${item.segmentCount} segmento(s) · ${item.rig.name ?? "rig " + item.rig.guid.slice(0, 8)} · ${repeatLabels[item.repeatMode] ?? item.repeatMode} · v${item.schemaVersion}${updated}`;
  row.append(title, detail);
  if (item.stale) {
    const stale = document.createElement("span");
    stale.className = "action-library-stale";
    stale.textContent = `Referência obsoleta: ${item.staleReason ?? "o catálogo mudou o que esta ação usa."}`;
    row.append(stale);
  }
  const controls = document.createElement("div");
  controls.className = "action-library-controls";
  controls.append(
    libraryButton("Abrir", `Abrir ${item.name}`, () => openActionDefinition(item.id)),
    libraryButton("Duplicar", `Duplicar ${item.name}`, () => duplicateLibraryAction(item)),
    libraryButton("Excluir", `Excluir ${item.name}`, () => deleteLibraryAction(item)),
  );
  row.append(controls);
  return row;
}

async function loadActionLibrary({ append = false } = {}) {
  const token = ++actionLibraryState.token;
  const params = new URLSearchParams({ limit: "20", query: actionLibraryState.query });
  if (append && actionLibraryState.cursor) params.set("cursor", actionLibraryState.cursor);
  setActionLibraryStatus("Carregando ações…");
  try {
    const response = await authoringFetch("/api/actions?" + params, { cache: "no-store" });
    const result = await response.json();
    if (token !== actionLibraryState.token) return;
    if (!response.ok) {
      setActionLibraryStatus(response.status === 401 || response.status === 403
        ? "Listar ações exige a chave de autoria. Use Avançado: abrir por ID ou informe a chave."
        : result.error || "Não foi possível listar as ações.", "error");
      return;
    }
    const list = $("actionLibraryList");
    if (!append) list.replaceChildren();
    for (const item of result.items) list.append(actionLibraryItem(item));
    actionLibraryState.cursor = result.nextCursor;
    $("actionLibraryMore").hidden = !result.nextCursor;
    $("actionLibraryEmpty").hidden = list.children.length > 0;
    setActionLibraryStatus(`${list.children.length} ação(ões) exibida(s)${result.nextCursor ? "; há mais." : "."}`);
  } catch (error) {
    if (token === actionLibraryState.token) setActionLibraryStatus(error.message, "error");
  }
}

// Publicação (spec 155, T007): salva o rascunho sujo, pede a publicação e acompanha o job até o fim.
// Passos e campos vêm de action-publish-ui-state.js; a escrita no Unity continua no servidor e na ponte.
let publishDialogContext = null; // { action, planned } enquanto o painel de publicação está aberto

async function publishAction() {
  if (publishBusy || !state.actionDraft || !state.actionEtag) return;
  try {
    if (isActionDirty(state.actionDraft, state.actionSavedSnapshot)) {
      await persistActionDefinition();
      // Falha ao salvar (validação, 412, nome vazio) deixa o rascunho sujo: não publica.
      if (isActionDirty(state.actionDraft, state.actionSavedSnapshot)) return;
    }
    await sendPublish(state.actionDraft, buildPublishBody({ revision: state.actionDraft.revision }));
  } catch (error) {
    setActionComposerStatus(error.message, "error");
  }
}

async function sendPublish(action, body) {
  if (publishBusy) return;
  publishBusy = true;
  renderActionComposer();
  try {
    const { step, job, stale } = await runPublish(action, body);
    // Ação trocada durante a espera: o resultado é de outra ação e não entra na tela atual.
    if (stale) return;
    if (step.kind === "form") openPublishDialog(step, action, job, body);
    else if (step.kind === "auth") openAuthoringDialog(step.text, () => publishAction());
    else {
      setActionComposerStatus(step.text, ["done", "noop"].includes(step.kind) ? "success" : "error");
      if (["done", "noop"].includes(step.kind)) loadActionLibrary();
    }
  } catch (error) {
    setActionComposerStatus(error.message, "error");
  } finally {
    publishBusy = false;
    renderActionComposer();
  }
}

async function runPublish(action, body) {
  const base = "/api/actions/" + encodeURIComponent(action.id) + "/publish";
  const isCurrent = () => state.actionDraft?.id === action.id;
  setActionComposerStatus("Publicando a ação…");
  const started = await authoringFetch(base, { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) });
  const startBody = await started.json().catch(() => ({}));
  if (!started.ok) return { step: publishHttpStep(started.status, startBody) };
  for (;;) {
    if (!isCurrent()) return { stale: true };
    const response = await authoringFetch(base + "/" + encodeURIComponent(startBody.publishId), { cache: "no-store" });
    const job = await response.json().catch(() => ({}));
    if (!isCurrent()) return { stale: true };
    if (!response.ok) return { step: publishHttpStep(response.status, job) };
    const step = nextPublishStep(job);
    if (step.kind !== "wait") return { step, job };
    setActionComposerStatus(step.text);
    await new Promise(resolve => setTimeout(resolve, PUBLISH_POLL_INTERVAL_MS));
  }
}

function openPublishDialog(step, action, job, sent) {
  const planned = step.mode === "planned";
  const form = publishFormDefaults(job, sent, action);
  $("publishTitle").textContent = planned ? "Confirmar publicação" : "Publicar pela primeira vez";
  $("publishMessage").textContent = planned
    ? "Confira o que será gravado no projeto do Unity antes de confirmar."
    : "Falta informar o que não dá para saber pela ação. Os campos vêm com sugestões.";
  $("publishActivityId").value = form.activityId;
  $("publishTemplate").value = form.template;
  $("publishCapability").value = form.capability;
  for (const id of ["publishActivityId", "publishTemplate", "publishCapability"]) $(id).disabled = planned;
  $("publishCapabilityLabel").hidden = form.template !== "at_slot";
  $("publishDiff").textContent = step.diff ?? "";
  $("publishDiff").hidden = !step.diff;
  $("publishError").hidden = true;
  publishDialogContext = { action, planned };
  const dialog = $("publishDialog");
  if (!dialog.open) dialog.showModal();
  (planned ? $("publishConfirm") : $("publishActivityId")).focus();
}

async function confirmPublishDialog() {
  const context = publishDialogContext;
  if (!context) return;
  const template = $("publishTemplate").value;
  const form = {
    activityId: $("publishActivityId").value.trim(),
    template,
    capability: template === "at_slot" ? $("publishCapability").value.trim() : "",
  };
  const error = publishFormError(form);
  if (error) {
    $("publishError").textContent = error;
    $("publishError").hidden = false;
    return;
  }
  $("publishDialog").close();
  // needs_input envia confirm:false (o Unity responde planned com o diff); planned envia confirm:true.
  await sendPublish(context.action, buildPublishBody({ revision: context.action.revision, ...form, confirm: context.planned }));
}

// Rascunho pendente ao trocar de ação: continuar, descartar ou salvar antes (reusa o diálogo de saída).
async function leaveActionDraft() {
  const draft = state.actionDraft;
  if (!draft || !isActionDirty(draft, state.actionSavedSnapshot)) return true;
  const choice = await confirmLeave({ title: "Alterações da ação não salvas",
    message: "Esta ação tem alterações não salvas. Escolha como continuar antes de abrir outra." });
  if (choice === "stay") return false;
  if (choice === "save") {
    await persistActionDefinition();
    return !(state.actionDraft && isActionDirty(state.actionDraft, state.actionSavedSnapshot));
  }
  state.actionDraft = null;
  state.actionEtag = null;
  state.actionSavedSnapshot = null;
  renderActionComposer();
  return true;
}

async function duplicateLibraryAction(item) {
  if (!(await leaveActionDraft())) return;
  setActionLibraryStatus("Duplicando ação…");
  try {
    const response = await authoringFetch("/api/actions/" + encodeURIComponent(item.id) + "/duplicate", { method: "POST" });
    const result = await response.json();
    if (!response.ok) throw new Error(result.error || "Não foi possível duplicar a ação.");
    setActionLibraryStatus(`Cópia criada: ${result.name}.`, "success");
    await loadActionLibrary();
    await openActionDefinition(result.id);
  } catch (error) {
    setActionLibraryStatus(error.message, "error");
  }
}

function confirmActionDelete(name) {
  return new Promise(resolve => {
    const dialog = $("actionDeleteDialog");
    $("actionDeleteMessage").textContent = `Excluir “${name}”? Ações publicadas como atividade ou importadas no Unity não podem ser excluídas.`;
    const finish = confirmed => {
      dialog.close();
      dialog.removeEventListener("click", onClick);
      dialog.removeEventListener("cancel", onCancel);
      resolve(confirmed);
    };
    const onClick = event => {
      const choice = event.target.closest("[data-choice]")?.dataset.choice;
      if (choice) finish(choice === "delete");
    };
    const onCancel = event => { event.preventDefault(); finish(false); };
    dialog.addEventListener("click", onClick);
    dialog.addEventListener("cancel", onCancel);
    dialog.showModal();
  });
}

async function deleteLibraryAction(item) {
  if (!(await confirmActionDelete(item.name))) return;
  setActionLibraryStatus("Excluindo ação…");
  try {
    const response = await authoringFetch("/api/actions/" + encodeURIComponent(item.id), {
      method: "DELETE", headers: { "If-Match": `"${item.revision}"` },
    });
    const result = await response.json().catch(() => ({}));
    if (response.status === 412) {
      setActionLibraryStatus("A ação mudou em outra sessão. Atualize a lista antes de excluir.", "warning");
      return;
    }
    if (!response.ok) throw new Error(result.error || "Não foi possível excluir a ação.");
    if (state.actionDraft?.id === item.id) {
      state.actionDraft = null;
      state.actionEtag = null;
      state.actionSavedSnapshot = null;
      $("actionName").value = "";
      $("actionIdInput").value = "";
      renderActionComposer();
    }
    setActionLibraryStatus(`Ação “${item.name}” excluída.`, "success");
    await loadActionLibrary();
  } catch (error) {
    setActionLibraryStatus(error.message, "error");
  }
}

let actionLibraryTimer = 0;
$("actionLibraryQuery").addEventListener("input", () => {
  clearTimeout(actionLibraryTimer);
  actionLibraryTimer = setTimeout(() => {
    actionLibraryState.query = $("actionLibraryQuery").value.trim();
    actionLibraryState.cursor = null;
    loadActionLibrary();
  }, 250);
});
$("actionLibraryMore").addEventListener("click", () => loadActionLibrary({ append: true }));

// Timeline em faixas (spec 117, US2/T008–T009; estudo ACTION_TIMELINE_VISUAL_STUDY.md, nível 1).
// Arrastar (Pointer Events) e teclado chamam a mesma operação do modelo: reorderSequenceSegment para clips,
// moveEventLocalTime para marcadores. Só a 1ª iteração é editável; as seguintes são só leitura.
const timelineState = { playhead: 0, totalSeconds: 0, selection: null, focusSegmentId: null };

// Passo "Ir até" (spec 128): inserir, editar, mover e remover. Regras no action-goto.js (mesmas do servidor).
const gotoDefaults = { destination: "role:delivery_target", seconds: 3 };
function locationsState() {
  state.locations ??= { doc: null, index: null, groups: [], source: null, message: "" };
  return state.locations;
}
function locationLabelOf(id) {
  return locationsState().index?.points.get(id)?.label ?? id;
}

// Lista de locais: a rota do Studio é a fonte; sem ela, a última lista lida fica em cache local (aviso na tela).
const LOCATION_CACHE_KEY = "freyja.studio.locations.v1";
async function loadLocations() {
  let doc = null, source = null, message = "";
  try {
    const response = await fetch("/api/locations", { cache: "no-store" });
    if (response.ok) {
      doc = await response.json();
      source = "scene";
      try { localStorage.setItem(LOCATION_CACHE_KEY, JSON.stringify(doc)); } catch { /* cache é opcional */ }
    } else {
      message = (await response.json().catch(() => ({}))).error ?? "Lista de locais indisponível.";
    }
  } catch { message = "Não foi possível ler a lista de locais."; }
  if (!doc) {
    try {
      const cached = localStorage.getItem(LOCATION_CACHE_KEY);
      if (cached) { doc = JSON.parse(cached); source = "cache"; }
    } catch { doc = null; }
  }
  Object.assign(locationsState(), { doc, index: locationIndex(doc), groups: locationGroups(doc), source, message });
  renderGotoControls();
}

// Preenche o seletor de destino: papéis e locais agrupados por região. Um local salvo que sumiu da lista é mantido.
function fillDestinationSelect(select, selected) {
  const roles = document.createElement("optgroup");
  roles.label = "Papel na atividade";
  for (const role of GOTO_ROLES) roles.append(new Option(GOTO_ROLE_LABELS[role], `role:${role}`));
  const groups = locationsState().groups.map((group) => {
    const element = document.createElement("optgroup");
    element.label = `Local · ${group.regionId}`;
    for (const item of group.items) element.append(new Option(item.label, `location:${item.id}`));
    return element;
  });
  select.replaceChildren(roles, ...groups);
  if (selected && ![...select.options].some((option) => option.value === selected)) {
    const saved = document.createElement("optgroup");
    saved.label = "Salvo sem conferência na lista atual";
    const value = selected.startsWith("location:") ? selected.slice("location:".length) : selected;
    saved.append(new Option(selected.startsWith("location:") ? locationLabelOf(value) : value, selected));
    select.append(saved);
  }
  if (selected) select.value = selected;
}

function destinationHelpOf(value) {
  if (!value) return "";
  if (value.startsWith("role:")) return GOTO_ROLE_HELP[value.slice("role:".length)] ?? "";
  return "Local nomeado: o personagem anda até este ponto registrado na cena.";
}

function locationNoticeText() {
  const loc = locationsState();
  if (loc.source === "scene") return "";
  if (loc.source === "cache") return "Lista de locais indisponível agora: usando a última lista exportada (cache neste navegador). " + loc.message;
  return "Lista de locais indisponível: exporte a cena Ilha_Principal pelo Unity. Destinos por local não aparecem; papéis seguem disponíveis.";
}

// Atualiza o painel "Ir até": habilitação, seletores, ajuda e avisos. Chamado a cada redesenho do Composer.
function renderGotoControls() {
  const draft = state.actionDraft;
  const clips = draft?.segments.filter(isClipSegment).length ?? 0;
  const ready = Boolean(draft) && isV5Plus(draft) && clips > 0;
  $("actionGotoFieldset").disabled = !ready;
  $("gotoLockedNotice").textContent = !draft ? "Adicione um clip para começar a ação."
    : !isV5Plus(draft) ? "Abra \"Velocidade e trecho\" em um segmento para atualizar a ação antes de inserir um deslocamento."
    : clips === 0 ? "A ação precisa de ao menos um clip antes de um deslocamento." : "";
  const destination = $("gotoDestination");
  const current = destination.value || gotoDefaults.destination;
  fillDestinationSelect(destination, current);
  $("gotoDestinationHelp").textContent = destinationHelpOf(destination.value);
  $("gotoLocationsNotice").textContent = locationNoticeText();
  const after = $("gotoAfter");
  const previous = after.value;
  const segments = draft?.segments ?? [];
  after.replaceChildren(new Option("No início da ação", "-1"), ...segments.map((segment, index) =>
    new Option(`Depois de ${index + 1} · ${isGotoSegment(segment) ? gotoLabel(segment, locationLabelOf) : actionCatalogClip(segment)?.name ?? "Clip"}`, String(index))));
  after.value = previous && [...after.options].some((option) => option.value === previous) ? previous : String(segments.length - 1);
  $("addActionGoto").disabled = !ready;
  renderAddMenu();
}

function readPreviewSeconds(input) {
  if ((input.value ?? "").trim() === "") return NaN;
  return Number(input.value);
}

// Insere depois do segmento escolhido. Em ação v5, a inserção eleva a ação para v6 sem pergunta (spec 145, FR-007).
function insertGoto() {
  const draft = state.actionDraft;
  if (!draft) return;
  let destination;
  try { destination = destinationFromValue($("gotoDestination").value); }
  catch { setActionComposerStatus("Escolha o destino do deslocamento.", "warning"); return; }
  const previewSeconds = readPreviewSeconds($("gotoPreviewSeconds"));
  if (!Number.isFinite(previewSeconds) || previewSeconds < PREVIEW_MIN_SECONDS || previewSeconds > PREVIEW_MAX_SECONDS) {
    setActionComposerStatus(`A duração de prévia deve estar entre ${PREVIEW_MIN_SECONDS} e ${PREVIEW_MAX_SECONDS} segundos.`, "warning");
    return;
  }
  const after = Number($("gotoAfter").value);
  const previous = draft.segments[after] ?? null;
  const segment = createGotoSegment({ destination, phase: previous?.phase ?? "execute", previewSeconds });
  applyGotoInsertion({ segment, position: after + 1 });
}

// Única porta de entrada para inserir: valida a sequência inteira antes de tocar no rascunho.
function applyGotoInsertion(pending) {
  const draft = state.actionDraft;
  const next = [...draft.segments.slice(0, pending.position), pending.segment, ...draft.segments.slice(pending.position)];
  try {
    validateGotoSequence(next, { repeat: draft.repeat ?? { mode: "once", count: null, stop: null }, index: locationsState().index });
  } catch (error) {
    if (!(error instanceof GotoRuleError)) throw error;
    setActionComposerStatus(error.message + " Nada foi alterado.", "warning");
    renderGotoControls();
    return false;
  }
  // Elevação monotônica: só sobe a v6 quando estava na v5; v6 e v7 ficam como estão.
  if (draft.schemaVersion === 5) draft.schemaVersion = 6;
  draft.segments = next;
  renderActionComposer();
  setActionComposerStatus(`"${gotoLabel(pending.segment, locationLabelOf)}" inserido.`, "success");
  return true;
}

// Edição de um deslocamento existente (destino, prévia ou fase): mesma validação, sem gravar se recusar.
function editGoto(segment, patch) {
  const draft = state.actionDraft;
  const candidate = draft.segments.map((item) => (item.id === segment.id ? { ...item, ...patch } : item));
  try {
    validateGotoSequence(candidate, { repeat: draft.repeat ?? { mode: "once", count: null, stop: null }, index: locationsState().index });
  } catch (error) {
    if (!(error instanceof GotoRuleError)) throw error;
    setActionComposerStatus(error.message + " A alteração foi desfeita.", "warning");
    renderActionComposer();
    return false;
  }
  Object.assign(segment, patch);
  setActionComposerStatus("Deslocamento atualizado.", "success");
  renderActionComposer();
  return true;
}

// Linha de edição de um deslocamento na lista: destino e duração estimada da prévia.
function gotoEditRow(segment, label) {
  const row = document.createElement("div");
  row.className = "sequence-segment-timing goto-edit";
  const destinationLabel = document.createElement("label");
  destinationLabel.textContent = "Destino";
  const select = document.createElement("select");
  select.setAttribute("aria-label", `Destino de ${label}`);
  fillDestinationSelect(select, destinationValue(segment.destination));
  select.addEventListener("change", () => editGoto(segment, { destination: destinationFromValue(select.value) }));
  destinationLabel.append(select);
  const secondsLabel = document.createElement("label");
  secondsLabel.textContent = "Prévia (s)";
  const input = document.createElement("input");
  input.type = "number";
  input.min = String(PREVIEW_MIN_SECONDS);
  input.max = String(PREVIEW_MAX_SECONDS);
  input.step = "0.5";
  input.value = String(segment.previewSeconds);
  input.setAttribute("aria-label", `Duração de prévia de ${label}`);
  input.addEventListener("change", () => editGoto(segment, { previewSeconds: readPreviewSeconds(input) }));
  secondsLabel.append(input);
  row.append(destinationLabel, secondsLabel);
  return row;
}

const timelineLabelOf = (draft) => Object.fromEntries(draft.segments.map((segment) => [segment.id,
  isGotoSegment(segment) ? gotoLabel(segment, locationLabelOf) : actionCatalogClip(segment)?.name ?? "Clip indisponível"]));
const timelinePhaseName = { enter: "Entrada", execute: "Loop", exit: "Saída" };

function timelineSegmentIndex(draft, segmentId) {
  return draft.segments.findIndex((segment) => segment.id === segmentId);
}

function placeOnTrack(element, leftRatio, widthRatio) {
  element.style.left = `${leftRatio * 100}%`;
  if (widthRatio !== undefined) element.style.width = `${widthRatio * 100}%`;
}

function timelineRow(label, lane, children, stop) {
  const row = document.createElement("div");
  row.className = "timeline-row";
  const name = document.createElement("span");
  name.className = "timeline-row-label";
  name.textContent = label;
  const track = document.createElement("div");
  track.className = "timeline-track";
  track.dataset.lane = lane;
  const playhead = document.createElement("div");
  playhead.className = "timeline-playhead";
  placeOnTrack(playhead, timelineState.playhead / (timelineState.totalSeconds || 1));
  track.append(...children, playhead);
  if (stop) {
    const line = document.createElement("div");
    line.className = "timeline-stop-line";
    line.title = stop.text;
    placeOnTrack(line, stop.leftRatio);
    track.append(line);
  }
  row.append(name, track);
  return row;
}

function timelinePhaseBlock(block) {
  const element = document.createElement("div");
  element.className = `timeline-phase timeline-phase-${block.phase}`;
  element.textContent = block.badge ? `${block.label} · ${block.badge}` : block.label;
  placeOnTrack(element, block.leftRatio, block.widthRatio);
  return element;
}

// Clip da 1ª iteração: botão focável (teclado) e arrastável (Pointer Events). As repetições são só leitura.
function timelineClipBlock(block, draft) {
  const index = timelineSegmentIndex(draft, block.segmentId);
  const element = document.createElement(block.editable ? "button" : "div");
  element.className = "timeline-clip" + (block.faded ? " faded" : "") + (block.editable ? "" : " readonly") + (block.kind === "goto" ? " goto" : "");
  element.textContent = `${block.label} · ${block.durationSeconds.toFixed(3)} s${block.kind === "goto" ? " (prévia)" : ""}`;
  if (!block.editable) element.setAttribute("aria-label", `${block.label}, repetição ${block.iteration + 1}, só leitura`);
  placeOnTrack(element, block.leftRatio, block.widthRatio);
  if (!block.editable) return element;
  element.type = "button";
  element.dataset.segmentId = block.segmentId;
  element.setAttribute("aria-label", `${block.label}, ${block.durationSeconds.toFixed(3)} s${block.kind === "goto" ? " estimados" : ""}, posição ${index + 1} de ${draft.segments.length}. Setas movem.`);
  if (timelineState.selection?.id === block.segmentId) element.classList.add("selected");
  element.addEventListener("keydown", (event) => {
    if (event.key !== "ArrowLeft" && event.key !== "ArrowRight") return;
    event.preventDefault();
    moveClipTo(block.segmentId, index + (event.key === "ArrowLeft" ? -1 : 1));
  });
  element.addEventListener("pointerdown", (event) => startClipDrag(event, block.segmentId));
  return element;
}

// Mesma operação do teclado: reorderSequenceSegment recalcula a fase (spec 151) e recusa loop fora de Execução.
function moveClipTo(segmentId, targetIndex) {
  const draft = state.actionDraft;
  if (!draft || targetIndex < 0 || targetIndex >= draft.segments.length) return false;
  // O foco é marcado antes: a reordenação redesenha a timeline e o clip movido recebe o foco de novo.
  timelineState.focusSegmentId = segmentId;
  const result = reorderSequenceSegment(segmentId, targetIndex);
  if (!result) {
    timelineState.focusSegmentId = null;
    return false;
  }
  timelineState.selection = { kind: "segment", id: segmentId };
  const label = timelineLabelOf(state.actionDraft)[segmentId] ?? "Clip";
  const phaseNote = result.changed ? ` A fase agora é ${lifecyclePhaseLabels[result.phase]}.` : "";
  setActionComposerStatus(`${label} movido para a posição ${targetIndex + 1} de ${state.actionDraft.segments.length}.${phaseNote}`, "success");
  return true;
}

// Destino do arrasto = clip de 1ª iteração cujo centro está mais perto do ponteiro. Usado durante o movimento e ao soltar.
function dropTargetIndex(track, clientX, originIndex) {
  let target = originIndex, best = Infinity;
  for (const candidate of track.querySelectorAll("button.timeline-clip[data-segment-id]")) {
    const rect = candidate.getBoundingClientRect();
    const distance = Math.abs(rect.left + rect.width / 2 - clientX);
    if (distance < best) { best = distance; target = timelineSegmentIndex(state.actionDraft, candidate.dataset.segmentId); }
  }
  return target;
}

// Spec 151: indica a fase resultante (ou a recusa) do destino atual, sem alterar o rascunho.
function previewClipDrop(element, segmentId, targetIndex) {
  const { phase, changed, refused } = phaseAfterMove(state.actionDraft.segments, segmentId, targetIndex, { isLoop: isLoopSegment });
  element.classList.toggle("refused", Boolean(refused));
  if (refused) setActionComposerStatus(refused, "warning");
  else if (phase === undefined) setActionComposerStatus("Soltar aqui: reordena o clip.");
  else setActionComposerStatus(changed ? `Soltar aqui: vira ${lifecyclePhaseLabels[phase]}.` : `Soltar aqui: segue em ${lifecyclePhaseLabels[phase]}.`);
}

function startClipDrag(event, segmentId) {
  if (event.button !== 0) return;
  const element = event.currentTarget;
  const track = element.closest(".timeline-track");
  const originIndex = timelineSegmentIndex(state.actionDraft, segmentId);
  const startX = event.clientX;
  const statusElement = $("actionComposerStatus");
  const statusBefore = { text: statusElement.textContent, state: statusElement.dataset.state };
  let moved = false;
  element.setPointerCapture(event.pointerId);
  const onMove = (move) => {
    const dx = move.clientX - startX;
    if (Math.abs(dx) > 3) moved = true;
    if (!moved) return;
    // O próprio clip arrastado está deslocado pelo transform; o destino é medido na posição de origem (como ao soltar).
    element.style.transform = "";
    const target = dropTargetIndex(track, move.clientX, originIndex);
    element.style.transform = `translateX(${dx}px)`;
    previewClipDrop(element, segmentId, target);
  };
  const finish = (end, cancelled) => {
    element.removeEventListener("pointermove", onMove);
    element.removeEventListener("pointerup", onUp);
    element.removeEventListener("pointercancel", onCancel);
    element.style.transform = "";
    element.classList.remove("refused");
    if (cancelled) { setActionComposerStatus(statusBefore.text, statusBefore.state); return; }
    if (!moved) {
      timelineState.selection = { kind: "segment", id: segmentId };
      renderActionTimeline();
      return;
    }
    const target = dropTargetIndex(track, end.clientX, originIndex);
    if (target !== originIndex) moveClipTo(segmentId, target);
    else {
      setActionComposerStatus(statusBefore.text, statusBefore.state);
      renderActionTimeline();
    }
  };
  const onUp = (end) => finish(end, false);
  const onCancel = () => finish(null, true);
  element.addEventListener("pointermove", onMove);
  element.addEventListener("pointerup", onUp);
  element.addEventListener("pointercancel", onCancel);
}

// Marcador: arrastar dentro do clip da 1ª iteração ou digitar o tempo local no inspetor (mesma operação).
function timelineMarkerBlock(marker, timeline) {
  const element = document.createElement("button");
  element.type = "button";
  element.className = `timeline-marker ${marker.type}` + (marker.editable ? "" : " readonly faded");
  element.dataset.eventId = marker.eventId;
  // Iterações seguintes: só o losango pequeno, sem rótulo, para não sobrepor a 1ª iteração (mockup).
  element.textContent = marker.editable ? marker.label : "";
  element.setAttribute("aria-label", `${marker.label}, tempo global ${marker.timeSeconds.toFixed(3)} s${marker.editable ? "" : ", repetição: só leitura"}`);
  placeOnTrack(element, marker.leftRatio);
  if (state.actionDraft && timelineState.selection?.id === marker.eventId) element.classList.add("selected");
  if (!marker.editable) { element.disabled = true; return element; }
  element.addEventListener("click", () => {
    timelineState.selection = { kind: "event", id: marker.eventId };
    renderActionTimeline();
  });
  element.addEventListener("pointerdown", (event) => startMarkerDrag(event, marker, timeline));
  return element;
}

function startMarkerDrag(event, marker, timeline) {
  if (event.button !== 0) return;
  const element = event.currentTarget;
  const track = element.closest(".timeline-track");
  const clip = timeline.lanes.animation.find((item) => item.segmentId === marker.segmentId && item.editable);
  element.setPointerCapture(event.pointerId);
  const timeAt = (clientX) => {
    const rect = track.getBoundingClientRect();
    return Math.min(Math.max((clientX - rect.left) / rect.width, 0), 1) * timeline.totalSeconds;
  };
  const onMove = (move) => {
    const inside = clip && timeAt(move.clientX) >= clip.startSeconds - 1e-9 && timeAt(move.clientX) <= clip.endSeconds + 1e-9;
    element.classList.toggle("refused", !inside);
  };
  const onUp = (end) => {
    element.removeEventListener("pointermove", onMove);
    element.removeEventListener("pointerup", onUp);
    element.classList.remove("refused");
    const at = timeAt(end.clientX);
    if (!clip || at < clip.startSeconds - 1e-9 || at > clip.endSeconds + 1e-9) {
      setActionComposerStatus("Recusado: o marcador fica dentro do clip do próprio evento. Solte sobre o bloco do clip.", "warning");
      renderActionTimeline();
      return;
    }
    setEventLocalTime(marker.eventId, at - clip.startSeconds);
  };
  element.addEventListener("pointermove", onMove);
  element.addEventListener("pointerup", onUp);
}

// Tempo local digitado ou arrastado: a mesma função valida o segmento e arredonda a 1 ms.
function setEventLocalTime(eventId, localTimeSeconds) {
  const draft = state.actionDraft;
  try {
    draft.events = moveEventLocalTime({ segments: draft.segments, events: draft.events }, eventId, localTimeSeconds);
    if (isV5Plus(draft)) {
      // v5/v6 guardam o evento em tempo do clip: clipIn + t · speed do segmento (spec 118).
      draft.events = draft.events.map((event) => {
        if (event.id !== eventId) return event;
        const segment = draft.segments.find((candidate) => candidate.id === event.segmentId);
        const { localTimeSeconds: moved, ...rest } = event;
        return { ...rest, clipTimeSeconds: segment.clipIn + moved * segment.speed };
      });
    }
  } catch (error) {
    if (!(error instanceof RangeError)) throw error;
    setActionComposerStatus(error.message, "warning");
    renderActionTimeline();
    return false;
  }
  timelineState.selection = { kind: "event", id: eventId };
  renderActionComposer();
  setActionComposerStatus("Marcador movido. O tempo local foi gravado com precisão de 1 ms.", "success");
  return true;
}

function renderTimelineInspector(timeline, draft) {
  const inspector = $("timelineInspector");
  inspector.replaceChildren();
  const selection = timelineState.selection;
  if (!selection) {
    inspector.textContent = "Selecione um clip ou um marcador para ver os valores exatos.";
    return;
  }
  if (selection.kind === "segment") {
    const block = timeline.lanes.animation.find((item) => item.segmentId === selection.id && !item.faded);
    const index = timelineSegmentIndex(draft, selection.id);
    const segment = draft.segments[index];
    inspector.textContent = block
      ? `${timelineLabelOf(draft)[selection.id]} · fase ${timelinePhaseName[segment.phase ?? "execute"]} · início ${block.startSeconds.toFixed(3)} s · duração ${block.durationSeconds.toFixed(3)} s · posição ${index + 1} de ${draft.segments.length}.`
      : "Clip não encontrado na sequência atual.";
    return;
  }
  const marker = timeline.lanes.events.find((item) => item.eventId === selection.id && !item.faded);
  const event = draft.events.find((item) => item.id === selection.id);
  if (!marker || !event) { inspector.textContent = "Marcador não encontrado."; return; }
  inspector.append(`${marker.label} · ${timelineLabelOf(draft)[event.segmentId] ?? "clip"} · tempo local `);
  const input = document.createElement("input");
  input.type = "number";
  input.min = "0";
  input.step = "0.001";
  input.value = event.localTimeSeconds.toFixed(3);
  input.setAttribute("aria-label", `Tempo local do ${marker.label} em segundos`);
  input.addEventListener("change", () => setEventLocalTime(event.id, Number(input.value)));
  inspector.append(input, ` s · tempo global ${marker.timeSeconds.toFixed(3)} s.`);
}

function renderActionTimeline() {
  const container = $("actionTimeline");
  const lanes = $("timelineLanes");
  const draft = state.actionDraft;
  // Vazia: some por classe, não por hidden, porque hidden é controlado pela troca de área (data-workspace).
  container.classList.toggle("empty", !draft?.segments?.length);
  if (!draft?.segments?.length) {
    lanes.replaceChildren();
    $("timelineInspector").textContent = "";
    return;
  }
  const stopRequestedAt = state.sequencePreviewActive ? (preview.sequenceLifecycle?.stopRequestedAt ?? null) : null;
  // Spec 119: uma faixa de prop por instância (com os eventos só dela); régua, fases e eventos são comuns.
  const instances = propInstancesOf(draft);
  const lifecycleDoc = lifecycleDocument(draft);
  const timelineOptions = { iterationLimit: lifecycleWindow(), stopRequestedAt, playheadSeconds: timelineState.playhead, segmentLabels: timelineLabelOf(draft) };
  let timeline, propLanes;
  try {
    timeline = buildActionTimeline({ ...lifecycleDoc, prop: null }, { ...timelineOptions, propName: "Prop" });
    propLanes = instances.map((instance) => buildActionTimeline(
      { ...lifecycleDoc, prop: instance, events: lifecycleDoc.events.filter((event) => event.propInstanceId === instance.id) },
      { ...timelineOptions, propName: propNameOf(instance) },
    ).lanes.prop);
  } catch (error) {
    lanes.replaceChildren();
    $("timelineInspector").textContent = "Linha do tempo indisponível: " + error.message;
    return;
  }
  timelineState.totalSeconds = timeline.totalSeconds;
  const stop = timeline.stop;
  const rows = [
    timelineRow("Fase", "phase", timeline.lanes.phases.map(timelinePhaseBlock), stop),
    timelineRow("Animação", "animation", timeline.lanes.animation.map((block) => timelineClipBlock(block, draft)), stop),
  ];
  for (const lane of propLanes) {
    const intervals = lane.intervals.map((interval) => {
      const bar = document.createElement("div");
      bar.className = "timeline-prop" + (interval.faded ? " faded" : "") + (interval.syntheticDetach ? " synthetic" : "");
      bar.textContent = interval.syntheticDetach ? `${lane.label} · desanexo no corte` : lane.label;
      placeOnTrack(bar, interval.leftRatio, interval.widthRatio);
      return bar;
    });
    rows.push(timelineRow("Prop", "prop", intervals, stop));
  }
  rows.push(timelineRow("Eventos", "events", timeline.lanes.events.map((marker) => timelineMarkerBlock(marker, timeline)), stop));
  lanes.replaceChildren(...rows);
  renderTimelineInspector(timeline, draft);
  if (timelineState.focusSegmentId) {
    lanes.querySelector(`button.timeline-clip[data-segment-id="${timelineState.focusSegmentId}"]`)?.focus();
    timelineState.focusSegmentId = null;
  }
}

// Playhead único, sincronizado com o preview por onFrame (posição da sequência).
function setTimelinePlayhead(seconds) {
  timelineState.playhead = seconds;
  for (const playhead of document.querySelectorAll("#actionTimeline .timeline-playhead")) {
    placeOnTrack(playhead, timelineState.totalSeconds > 0 ? seconds / timelineState.totalSeconds : 0);
  }
}

$("timelineStop").addEventListener("click", () => {
  if (state.sequencePreviewActive) {
    preview.setPlaying(false);
    preview.seekSequence(0);
  }
  timelineState.playhead = 0;
  setTimelinePlayhead(0);
  setActionComposerStatus("Parado no início. O rascunho foi mantido.", "success");
});

const rememberedActionId = sessionStorage.getItem(lastActionKey);
if (rememberedActionId) $("actionIdInput").value = rememberedActionId;
loadActionLibrary();
renderActionComposer();
// Link vindo da Rotina (spec 127): /avancado?action=<id>#acao abre a ação na timeline em faixas.
const requestedActionId = locationParams.get("action");
if (requestedActionId && /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(requestedActionId)) {
  $("actionIdInput").value = requestedActionId;
  openActionDefinition(requestedActionId);
}

function sourceFolderLabel(category) {
  return sourceFolderRows[category]?.label || "pasta";
}

async function requestSourceFolder(category, resumeRequestId = null) {
  if (folderSelection && !resumeRequestId) return;
  const label = sourceFolderLabel(category);
  const status = $("folderSelectionStatus");
  delete folderRowMessages[category];
  folderSelection = { category, requestId: resumeRequestId, cancelling: false };
  renderFolderRows();
  status.textContent = `Aguardando o Unity abrir a pasta de ${label}…`;
  try {
    let requestId = resumeRequestId;
    if (!requestId) {
      const created = await authoringFetch("/api/source-folders/select", {
        method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ category }),
      });
      const request = await created.json();
      if (!created.ok) throw Object.assign(new Error(request.error || "Não foi possível solicitar a seleção da pasta."), { status: created.status });
      requestId = request.requestId;
    }
    folderSelection.requestId = requestId;
    renderFolderRows();
    await pollSourceFolder(category, requestId);
  } catch (error) {
    if (error.status === 401 || error.status === 403) {
      openAuthoringDialog(`Escolher a pasta de ${label} exige a chave de autoria.`, () => requestSourceFolder(category, resumeRequestId || error.requestId));
      status.textContent = "Conecte a autoria para escolher a pasta.";
    } else {
      folderRowMessages[category] = { state: "error", text: error.message + " A pasta anterior foi mantida." };
      status.textContent = error.message;
    }
  } finally {
    folderSelection = null;
    renderFolderRows();
  }
}

async function cancelSourceFolderSelection() {
  if (!folderSelection?.requestId || folderSelection.cancelling) return;
  folderSelection.cancelling = true;
  renderFolderRows();
  try {
    const response = await authoringFetch(`/api/source-folders/select/${encodeURIComponent(folderSelection.requestId)}`, { method: "DELETE" });
    if (!response.ok && response.status !== 404) {
      const result = await response.json().catch(() => ({}));
      throw new Error(result.error || "Não foi possível cancelar a espera.");
    }
  } catch (error) {
    $("folderSelectionStatus").textContent = error.message;
    if (folderSelection) folderSelection.cancelling = false;
    renderFolderRows();
  }
}

async function pollSourceFolder(category, requestId) {
  const label = sourceFolderLabel(category);
  const status = $("folderSelectionStatus");
  status.textContent = `Selecione uma pasta de ${label} dentro de Assets no Unity Editor…`;
  for (let attempt = 0; attempt < 240; attempt += 1) {
    await new Promise(resolve => setTimeout(resolve, 500));
    const response = await authoringFetch(`/api/source-folders/select/${encodeURIComponent(requestId)}`, { cache: "no-store" });
    const result = await response.json();
    if (!response.ok) throw Object.assign(new Error(result.error || "Não foi possível consultar o seletor de pasta."), { status: response.status, requestId });
    if (result.status === "pending") continue;
    if (result.status === "selected") {
      status.textContent = `Pasta de ${label} selecionada: ${result.folder.path}.` +
        (category.endsWith("Output") ? " Os próximos catálogos serão gravados neste destino." : " Os arquivos encontrados aparecem abaixo para preparação.");
      folderSelection = null;
      await refreshSourceCatalog();
    } else if (result.status === "cancelled") {
      const text = result.diagnostic || "Seleção cancelada. A pasta anterior foi mantida.";
      folderRowMessages[category] = { state: "cancelled", text };
      status.textContent = text;
    } else throw new Error(result.diagnostic || result.error || "A solicitação do seletor expirou.");
    return;
  }
  throw new Error("O Unity não respondeu em 2 minutos. Confirme que o Editor está aberto e tente novamente.");
}

async function prepareSelectedSources(resumeRequestId = null) {
  if (sourcePreparationRunning || selectedSourceIds.size === 0) return;
  const selectedItems = [...selectedSourceIds].map(id => sourceCatalog?.items.find(value => value.id === id)).filter(Boolean);
  if (!selectedItems.length) return;
  const profile = selectedSourceProfile();
  let body;
  try { body = buildPreparationRequest(selectedItems, profile); }
  catch (error) { $("sourcePreparationStatus").textContent = error.message; return; }
  const replacing = profile ? selectedItems.filter(item => item.type === "animation" && item.status === "ready" && !animationMatchesProfile(item, profile)) : [];
  if (replacing.length && !window.confirm(`${replacing.length} animação(ões) já preparada(s) para outro modelo serão substituída(s) pela versão de ${profile.name}. Continuar?`)) return;
  sourcePreparationRunning = true;
  updatePreparationControls();
  $("sourcePreparationStatus").textContent = "Enviando seleção para o Unity Editor… Confirme que está aberto em Edit Mode.";
  try {
    let requestId = resumeRequestId;
    if (!requestId) {
      const created = await authoringFetch("/api/source-preparation", {
        method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(body),
      });
      const request = await created.json();
      if (!created.ok) throw Object.assign(new Error(request.error || "Não foi possível iniciar a preparação."), { status: created.status });
      requestId = request.requestId;
    }
    await pollSourcePreparation(requestId);
  } catch (error) {
    if (error.status === 401 || error.status === 403) {
      openAuthoringDialog("Preparar recursos no Unity exige a chave de autoria.", () => prepareSelectedSources(resumeRequestId || error.requestId));
      $("sourcePreparationStatus").textContent = "Conecte a autoria para preparar os recursos.";
    } else $("sourcePreparationStatus").textContent = error.message;
  } finally {
    sourcePreparationRunning = false;
    if (sourceCatalog) renderSourceCatalog(); else updatePreparationControls();
  }
}

async function pollSourcePreparation(requestId) {
  $("sourcePreparationStatus").textContent = "Pedido aceito. Aguardando preparação por item no Unity…";
  for (let attempt = 0; attempt < 350; attempt += 1) {
    await new Promise(resolve => setTimeout(resolve, 500));
    const response = await authoringFetch(`/api/source-preparation/${encodeURIComponent(requestId)}`, { cache: "no-store" });
    const result = await response.json();
    if (!response.ok) throw Object.assign(new Error(result.error || "Não foi possível consultar a preparação."), { status: response.status, requestId });
    if (result.status === "pending") continue;
    if (!["completed", "partial", "failed"].includes(result.status) || !Array.isArray(result.items)) {
      throw new Error(result.diagnostic || "A preparação expirou ou terminou sem resultados. Atualize a biblioteca e tente novamente.");
    }
    const outcomes = result.items ?? [];
    const succeeded = outcomes.filter(item => item.status === "ready");
    const failed = outcomes.filter(item => item.status !== "ready");
    for (const item of succeeded) selectedSourceIds.delete(item.id);
    const summary = `${succeeded.length} preparados · ${failed.length} com falha`;
    $("sourcePreparationStatus").textContent = failed.length
      ? `${summary}. ${failed.map(item => `${item.name || item.id}: ${item.diagnostic || "falha sem detalhe"}`).join(" ")}`
      : `${summary}. Já aparecem nas listas acima.`;
    await refreshSourceCatalog();
    return;
  }
  throw new Error("O Unity não concluiu em 3 minutos. O pedido expirou; atualize a biblioteca e tente novamente.");
}
function updateSourceChoice() {
  const selectedProfile = selectedSourceProfile();
  const clip = sourceCatalog?.items.find(item => item.id === $("sourceClip").value && item.type === "animation");
  const compatible = animationMatchesProfile(clip, selectedProfile);
  $("useSourcePair").disabled = !compatible || !$("sourceProp").value;
  if (selectedProfile && $("sourceClip").value && !compatible) {
    $("sourceCharacterStatus").textContent = "Esta animação não corresponde ao perfil selecionado. Escolha outro clip ou personagem.";
  }
  const prop = sourceCatalog?.items.find(item => item.id === $("sourceProp").value && item.type === "prop");
  const dimensions = prop?.preparedDimensionsMeters;
  if (!prop || !Array.isArray(dimensions) || dimensions.length !== 3 || !dimensions.every(Number.isFinite)) {
    $("preparedSize").textContent = "A preparação de tamanho aparece ao escolher um objeto.";
    return;
  }
  const format = value => (value * 100).toFixed(1) + " cm";
  const largest = Math.max(...dimensions);
  const ratio = sourceCatalog.referenceCharacterHeightMeters > 0
    ? " · " + (100 * largest / sourceCatalog.referenceCharacterHeightMeters).toFixed(0) + "% da altura do personagem de referência"
    : "";
  const profile = prop.scaleProfileApplied ? "Tabela de escala ×" : "Fator padrão ×";
  $("preparedSize").textContent = "Modelo preparado: " + dimensions.map(format).join(" × ") + ratio +
    " · " + profile + Number(prop.preparedScaleFactor || 1).toPrecision(3) +
    ". O multiplicador abaixo ajusta o encaixe na mão.";
}
// Spec 130: o seletor pesquisável mostra todos os clipes; só os prontos para o perfil escolhido são selecionáveis.
// Pronta para outro modelo, incompatível ou ignorada aparece com o motivo e não pode ser usada.
function composerClipItems(items, profile) {
  return items.filter(item => item.type === "animation").map(item => {
    const base = item.state ?? (item.status === "ready" ? "ready" : "not-prepared");
    if (base !== "ready") return { ...item, state: base };
    if (!profile) return { ...item, state: "incompatible", diagnostic: "Escolha um modelo para usar esta animação." };
    if (!animationMatchesProfile(item, profile)) {
      return { ...item, state: "incompatible", diagnostic: `Pronta para outro modelo. Escolha esse modelo ou prepare a animação para ${profile.name}.` };
    }
    return { ...item, state: "ready" };
  });
}
$("sourceCharacter").addEventListener("change", () => {
  sourceClipPicker.setItems([], { selectedId: "" });
  renderSourceCatalog();
});
$("sourceClip").addEventListener("change", updateSourceChoice);
$("sourceProp").addEventListener("change", updateSourceChoice);
$("useSourcePair").addEventListener("click", async () => {
  if (state.authoring?.isDirty || state.sourceNew) {
    const choice = await confirmLeave();
    if (choice === "stay") return;
    if (choice === "save") {
      try { await saveDocument(); await applySavedRevision(); } catch (error) { showError(error.message); return; }
    } else localStorage.removeItem(draftKey());
  }
  try {
    const query = new URLSearchParams({ clip: $("sourceClip").value, prop: $("sourceProp").value });
    const response = await fetch("/api/source-manifest?" + query);
    const manifest = await response.json();
    if (!response.ok) throw new Error(manifest.error);
    const clip = manifest.clips[0], prop = manifest.props[0];
    const bone = manifest.bones.find(item => item.semanticId === currentDocument()?.bone?.semanticId) ??
      manifest.bones.find(item => item.semanticId === "RightHand");
    if (!bone) throw new Error("A mão selecionada não está disponível para esta animação.");
    const baseline = structuredClone(prop.baselineTransform);
    if (!baseline) throw new Error("O objeto não contém um ajuste inicial válido.");
    const draft = {
      schemaVersion: 1, id: "source-draft", revision: "", sourceCatalog: true,
      sampleId: state.sampleId, generationId: manifest.generationId, rigSignature: manifest.character.rigSignature,
      character: manifest.character.sourceAsset,
      clip: { ...clip.sourceAsset, id: clip.id }, prop: { ...prop.sourceAsset, id: prop.id },
      bone: { semanticId: bone.semanticId, nodePath: bone.nodePath },
      baselineTransform: baseline, ...structuredClone(baseline),
      localPivot: [0, 0, 0],
    };
    state.documentId = "";
    state.sourceNew = true;
    state.etag = null;
    state.manifest = manifest;
    state.document = draft;
    state.authoring = createAuthoringState(draft);
    fillSelect($("character"), [manifest.character], "name", manifest.character.id);
    fillSelect($("clip"), manifest.clips, "name", clip.id);
    fillSelect($("prop"), manifest.props, "name", prop.id);
    fillSelect($("bone"), manifest.bones, "name", bone.id);
    fillSelect($("captureClip"), manifest.clips, "name", clip.id);
    await loadScene();
    // Ossos Mixamo têm escala ~100 em relação ao personagem: sem compensar, o prop nasce 100× maior.
    const handScale = preview.boneObject && preview.character
      ? preview.boneObject.getWorldScale(new THREE.Vector3()).x / (preview.character.getWorldScale(new THREE.Vector3()).x || 1) : 1;
    if (handScale > 1.5 || handScale < 0.67) {
      for (const transform of [draft.baselineTransform, draft]) transform.localScale = transform.localScale.map(value => value / handScale);
      state.authoring = createAuthoringState(draft);
      applyTransform(draft);
    }
    refreshDraft();
    $("saveStatus").textContent = "Novo encaixe para " + state.sampleId + " · salve para criar no projeto.";
    setWorkspace("attachment");
    showError(null);
  } catch (error) { showError(error.message); }
});
$("composeWithProfile").addEventListener("click", () => {
  const profile = selectedSourceProfile();
  if (!profile) return;
  state.actionProfileFilter = profile;
  setWorkspace("action");
  renderActionComposer();
  setActionComposerStatus(state.actionDraft
    ? "A ação aberta mantém o rig dela; crie uma nova ação para usar os clips de " + profile.name + "."
    : `Mostrando os clips prontos para ${profile.name}. Adicione-os à sequência.`, state.actionDraft ? "warning" : "success");
});
$("refreshSources").addEventListener("click", refreshSourceCatalog);
$("chooseModelFolder").addEventListener("click", () => requestSourceFolder("models"));
$("chooseAnimationFolder").addEventListener("click", () => requestSourceFolder("animations"));
$("choosePropFolder").addEventListener("click", () => requestSourceFolder("props"));
$("chooseAnimationOutputFolder").addEventListener("click", () => requestSourceFolder("animationOutput"));
$("choosePropOutputFolder").addEventListener("click", () => requestSourceFolder("propOutput"));
$("cancelFolderSelection").addEventListener("click", cancelSourceFolderSelection);
$("prepareSources").addEventListener("click", () => prepareSelectedSources());
refreshSourceCatalog();

function renderSampleSearch() {
  const container = $("sampleResults");
  const manifest = state.manifest;
  if (!manifest) return;
  const records = [
    { type: "Personagem", name: manifest.character.name, select: "character", id: manifest.character.id },
    ...manifest.clips.map((item) => ({ type: "Clip", name: item.name, select: "clip", id: item.id })),
    ...manifest.bones.map((item) => ({ type: "Mão", name: item.name, select: "bone", id: item.id })),
    ...manifest.props.map((item) => ({ type: "Prop", name: item.name, select: "prop", id: item.id })),
  ];
  const query = $("sampleSearch").value.trim().normalize("NFD").replace(/[\u0300-\u036f]/g, "").toLocaleLowerCase("pt-BR");
  const matches = query ? records.filter((record) =>
    `${record.type} ${record.name}`.normalize("NFD").replace(/[\u0300-\u036f]/g, "").toLocaleLowerCase("pt-BR").includes(query)) : [];
  container.replaceChildren(...matches.map((record) => {
    const button = document.createElement("button");
    button.type = "button";
    button.className = "sample-result";
    button.textContent = `${record.type} · ${record.name}`;
    button.addEventListener("click", () => {
      const select = $(record.select);
      select.value = record.id;
      select.dispatchEvent(new Event("change", { bubbles: true }));
      select.focus();
    });
    return button;
  }));
  $("searchStatus").textContent = query
    ? matches.length ? `${matches.length} resultado(s) na geração exportada.` : "Nenhum resultado na geração exportada."
    : "Busque personagem, clip, mão ou prop nesta geração.";
}

function renderBoneHierarchy() {
  const container = $("boneHierarchy");
  const manifest = state.manifest;
  if (!container || !manifest) return;
  const paths = manifest.bones.map((bone) => bone.nodePath.split("/").filter(Boolean));
  let commonPrefixLength = paths[0]?.length ?? 0;
  for (const path of paths.slice(1)) {
    let index = 0;
    while (index < commonPrefixLength && index < path.length && paths[0][index] === path[index]) index += 1;
    commonPrefixLength = index;
  }
  const pivot = Math.max(0, commonPrefixLength - 1);
  const root = { name: "", children: new Map(), bone: null };
  for (let index = 0; index < manifest.bones.length; index += 1) {
    const bone = manifest.bones[index];
    let node = root;
    for (const name of paths[index].slice(pivot)) {
      if (!node.children.has(name)) node.children.set(name, { name, children: new Map(), bone: null });
      node = node.children.get(name);
    }
    node.bone = bone;
  }

  const list = document.createElement("ul");
  list.setAttribute("role", "group");
  const appendNodes = (nodes, parent) => {
    for (const node of nodes.values()) {
      const item = document.createElement("li");
      item.setAttribute("role", "treeitem");
      if (node.children.size) item.setAttribute("aria-expanded", "true");
      if (node.bone) {
        const compatible = Boolean(preview.character && (() => {
          try { return findNode(preview.character, node.bone.nodePath); } catch { return null; }
        })());
        const button = document.createElement("button");
        button.type = "button";
        button.className = "bone-node";
        button.disabled = !compatible;
        button.setAttribute("aria-pressed", String(node.bone.id === $("bone").value));
        const name = document.createElement("span");
        name.textContent = node.bone.name;
        const status = document.createElement("span");
        status.className = "bone-status";
        status.textContent = compatible
          ? node.bone.id === $("bone").value ? "Ativa · aceita o prop" : "Compatível"
          : "Indisponível no GLB";
        button.append(name, status);
        button.addEventListener("click", () => {
          $("bone").value = node.bone.id;
          $("bone").dispatchEvent(new Event("change", { bubbles: true }));
        });
        item.append(button);
      } else {
        const label = document.createElement("span");
        label.textContent = node.name;
        item.append(label);
      }
      if (node.children.size) {
        const childList = document.createElement("ul");
        childList.setAttribute("role", "group");
        appendNodes(node.children, childList);
        item.append(childList);
      }
      parent.append(item);
    }
  };
  appendNodes(root.children, list);
  container.replaceChildren();
  const label = document.createElement("div");
  label.textContent = `${manifest.character.name} · Rig`;
  container.append(label, list);
}

function currentDocument() {
  return state.authoring?.getDraft() ?? state.document;
}

function syncTransformFields(document) {
  if (!document) return;
  for (let index = 0; index < 3; index += 1) {
    $(fields.position[index]).value = String(document.localPosition[index]);
    $(fields.scale[index]).value = String(document.localScale[index]);
  }
  const pivot = document.localPivot ?? [0, 0, 0];
  $("pivotStatus").textContent = "Pivot local do prop · (" + pivot.map(value => Number(value).toFixed(4)).join(", ") + ")";
  const rotation = new THREE.Euler().setFromQuaternion(new THREE.Quaternion(...document.localRotation), "XYZ");
  [rotation.x, rotation.y, rotation.z].forEach((radians, index) => {
    $(fields.rotation[index]).value = THREE.MathUtils.radToDeg(radians).toFixed(3);
  });
}

function showTransformFeedback(message, fieldId = null) {
  const feedback = $("transformFeedback");
  feedback.hidden = !message;
  feedback.textContent = message ?? "";
  for (const id of [...fields.position, ...fields.rotation, ...fields.scale]) {
    $(id).setAttribute("aria-invalid", String(id === fieldId));
  }
  state.invalidInput = Boolean(message);
  updateSaveAvailability();
}

function draftKey() {
  return "freyja-studio-draft:" + state.sampleId + ":" + (state.documentId || "default");
}

function saveRecoveryDraft() {
  try {
    if (state.authoring?.isDirty || state.sourceNew) {
      localStorage.setItem(draftKey(), JSON.stringify({
        sampleId: state.sampleId,
        documentId: state.documentId,
        base: state.authoring.getSavedSnapshot(),
        draft: state.authoring.getDraft(),
        etag: state.etag,
        savedAt: new Date().toISOString(),
      }));
    } else if (state.authoring) {
      localStorage.removeItem(draftKey());
    }
  } catch (error) {
    console.warn("Rascunho local indisponível:", error.message);
  }
}

async function restoreRecoveryDraft() {
  let recovered;
  try { recovered = JSON.parse(localStorage.getItem(draftKey())); } catch { return; }
  if (!recovered?.draft || !state.authoring || recovered.sampleId !== state.sampleId ||
      recovered.documentId !== state.documentId) return;
  const restoringNewSource = recovered.draft.sourceCatalog === true && recovered.draft.id === "source-draft" && !state.documentId;
  if (!restoringNewSource && recovered.draft.id !== state.document.id) return;
  if (!window.confirm("Há um rascunho recuperável deste encaixe. Deseja restaurá-lo?")) {
    localStorage.removeItem(draftKey());
    return;
  }
  try {
    if (restoringNewSource) {
      const query = new URLSearchParams({ clip: recovered.draft.clip.id, prop: recovered.draft.prop.id });
      const response = await fetch("/api/source-manifest?" + query);
      const manifest = await response.json();
      if (!response.ok) throw new Error(manifest.error);
      assertDocumentMatchesManifest(recovered.draft, manifest);
      state.sourceNew = true;
      state.manifest = manifest;
      state.document = recovered.base;
      state.authoring = createAuthoringState(recovered.base, { etag: recovered.etag });
      fillSelect($("character"), [manifest.character], "name", manifest.character.id);
      fillSelect($("clip"), manifest.clips, "name", recovered.draft.clip.id);
      fillSelect($("prop"), manifest.props, "name", recovered.draft.prop.id);
      fillSelect($("bone"), manifest.bones, "name", manifest.bones[0]?.id);
      fillSelect($("captureClip"), manifest.clips, "name", recovered.draft.clip.id);
    }
    assertDocumentMatchesManifest(recovered.draft, state.manifest);
    const external = state.authoring.getSavedSnapshot();
    const currentEtag = state.etag;
    const sameRevision = recovered.etag === currentEtag && recovered.base?.revision === external.revision;
    if (!sameRevision) state.authoring.acceptExternal(recovered.base, recovered.etag);
    state.authoring.edit("restore-draft", () => recovered.draft);
    refreshDraft();
    syncTransformFields(state.document);
    syncDocumentSelections(state.document);
    if (!sameRevision) showRevisionConflict(external, currentEtag, {
      message: "A revisão salva mudou desde o rascunho. Compare e escolha como continuar.",
    });
  } catch (error) {
    showError("Não foi possível restaurar o rascunho: " + error.message);
  }
}

window.addEventListener("beforeunload", event => {
  if (!state.authoring?.isDirty && !state.sourceNew) return;
  saveRecoveryDraft();
  event.preventDefault();
  event.returnValue = "";
});

// Diálogo de troca com rascunho pendente: encaixe (padrão) ou ação (spec 117, T006).
function confirmLeave({ title = "Alterações ainda não salvas", message = "Escolha como continuar antes de trocar de encaixe." } = {}) {
  return new Promise(resolve => {
    const dialog = $("leaveDialog");
    $("leaveTitle").textContent = title;
    $("leaveMessage").textContent = message;
    const finish = choice => {
      dialog.close();
      dialog.removeEventListener("click", onClick);
      dialog.removeEventListener("cancel", onCancel);
      resolve(choice);
    };
    const onClick = event => {
      const choice = event.target.closest("[data-choice]")?.dataset.choice;
      if (choice) finish(choice);
    };
    const onCancel = event => { event.preventDefault(); finish("stay"); };
    dialog.addEventListener("click", onClick);
    dialog.addEventListener("cancel", onCancel);
    dialog.showModal();
  });
}

function refreshDraft({ renderHands = true } = {}) {
  if (!state.authoring) return;
  state.document = state.authoring.getDraft();
  const dirty = state.authoring.isDirty || state.sourceNew;
  saveRecoveryDraft();
  $("saveStatus").textContent = dirty
    ? "Rascunho editado · ainda não salvo."
    : state.document.revision ? "Salvo no projeto · " + state.document.revision : "Novo encaixe.";
  $("undo").disabled = !state.authoring.canUndo;
  $("redo").disabled = !state.authoring.canRedo;
  if (renderHands) renderBoneHierarchy();
  updateSaveAvailability();
}

function valuesFromFields(ids) {
  return ids.map((id) => $(id).value.trim() === "" ? Number.NaN : Number($(id).value));
}

function applyTransform(document = currentDocument()) {
  applyAttachmentTransform(preview, document);
}

function assertDocumentMatchesManifest(document, manifest) {
  if (document.generationId !== manifest.generationId) {
    throw new Error("O documento salvo pertence a outra geração. Recarregue ou recrie a amostra.");
  }
  const sameAsset = (reference, asset) => reference?.guid === asset?.guid && reference?.localFileId === asset?.localFileId;
  if (!sameAsset(document.character, manifest.character?.sourceAsset)) throw new Error("A identidade do personagem não corresponde ao manifesto.");
  const clip = manifest.clips.find((item) => item.id === document.clip?.id);
  if (!clip || !sameAsset(document.clip, clip.sourceAsset)) throw new Error("A identidade do clip não corresponde ao manifesto.");
  const prop = manifest.props.find((item) => item.id === document.prop?.id);
  if (!prop || !sameAsset(document.prop, prop.sourceAsset)) throw new Error("A identidade do prop não corresponde ao manifesto.");
  if (!manifest.bones.some((bone) => bone.semanticId === document.bone?.semanticId && bone.nodePath === document.bone?.nodePath)) {
    throw new Error("O osso não corresponde ao manifesto.");
  }
}

function showDocument(document, etag) {
  if (state.authoring) state.authoring.markSaved(document, etag);
  state.document = structuredClone(document);
  state.etag = etag;
  if (state.manifest) {
    const selectedClip = state.manifest.clips.find((clip) => clip.id === document.clip?.id);
    if (selectedClip) $("clip").value = selectedClip.id;
    const selectedProp = state.manifest.props.find((prop) => prop.id === document.prop?.id);
    if (selectedProp) $("prop").value = selectedProp.id;
    const selectedBone = state.manifest.bones.find((bone) =>
      bone.semanticId === document.bone?.semanticId && bone.nodePath === document.bone?.nodePath);
    if (selectedBone) $("bone").value = selectedBone.id;
  }
  syncTransformFields(document);
  showTransformFeedback(null);
  applyTransform(document);
  if (state.authoring) refreshDraft();
  else $("saveStatus").textContent = document.revision ? "Documento salvo · " + document.revision : "Novo documento de teste.";
  updateSaveAvailability();
}

async function loadDocument() {
  const response = await authoringFetch(documentUrl(), { cache: "no-store" });
  if (state.documentId && !response.ok) {
    if (response.status === 403) openAuthoringDialog("Abrir este encaixe exige a chave de autoria.", () => window.location.reload());
    throw new Error((await response.json()).error);
  }
  state.connected = true;
  if (response.status === 404) {
    state.etag = null;
    return null;
  }
  if (response.status === 409) {
    const result = await response.json();
    state.documentStale = true;
    $("saveStatus").textContent = result.error || "O documento salvo não corresponde à geração carregada.";
    return null;
  }
  const document = await response.json();
  if (!response.ok) throw new Error(document.error);
  showDocument(document, response.headers.get("ETag"));
  return document;
}

async function loadManifest() {
  const source = state.document?.sourceCatalog;
  const sourceQuery = new URLSearchParams({
    clip: state.document?.clip?.id ?? "", prop: state.document?.prop?.id ?? "",
  });
  const response = await fetch(source ? "/api/source-manifest?" + sourceQuery : "/api/manifest" + sampleQuery());
  const manifest = await response.json();
  if (!response.ok) throw new Error(manifest.error);
  if (manifest.schemaVersion !== 1 || !manifest.generationId || !manifest.character || !Array.isArray(manifest.clips) ||
      !Array.isArray(manifest.bones) || !Array.isArray(manifest.props)) {
    throw new Error("O manifesto não corresponde ao contrato de preview da R1.");
  }
  state.manifest = manifest;
  if (state.document) assertDocumentMatchesManifest(state.document, manifest);
  if (sourceCatalog) renderSourceCatalog();
  fillSelect($("character"), [manifest.character], "name", manifest.character.id);
  fillSelect($("clip"), manifest.clips, "name", state.document?.clip?.id);
  const savedBone = manifest.bones.find((bone) =>
    bone.semanticId === state.document?.bone?.semanticId && bone.nodePath === state.document?.bone?.nodePath);
  fillSelect($("bone"), manifest.bones, "name", savedBone?.id ?? manifest.bones[0]?.id);
  fillSelect($("prop"), manifest.props, "name", state.document?.prop?.id);
  renderSampleSearch();
  renderBoneHierarchy();
  $("assetStatus").textContent = "Geração " + manifest.generationId + " · " + manifest.exporter.name + " " + manifest.exporter.version;
  $("playbackToggle").disabled = false;
  $("time").disabled = false;
  $("compare").disabled = false;
  fillSelect($("captureClip"), manifest.clips, "name", state.document?.clip?.id);
  updateCaptureClipControls();
  updateSaveAvailability();
  return manifest;
}

async function loadSampleDocument() {
  state.document = await loadDocument();
  if (state.documentId && state.document?.sampleId !== state.sampleId) {
    throw new Error("A definição selecionada pertence a outra amostra.");
  }
  const manifest = await loadManifest();
  if (state.document) return;

  const clip = manifest.clips[0];
  const prop = manifest.props[0];
  const bone = manifest.bones.find((item) => item.semanticId === "RightHand") ?? manifest.bones[0];
  const baselineTransform = structuredClone(prop.baselineTransform ?? {
    localPosition: [0, 0, 0], localRotation: [0, 0, 0, 1], localScale: prop.localScale, localPivot: [0, 0, 0],
  });
  showDocument({
    schemaVersion: 1,
    id: state.sampleId === "fish" ? "ivo-fishing-rod" : "ivo-water-bucket-proof",
    revision: "",
    generationId: manifest.generationId,
    character: manifest.character.sourceAsset,
    clip: { ...clip.sourceAsset, id: clip.id },
    prop: { ...prop.sourceAsset, id: prop.id },
    bone: { semanticId: bone.semanticId, nodePath: bone.nodePath },
    baselineTransform,
    localPosition: [...baselineTransform.localPosition],
    localRotation: [...baselineTransform.localRotation],
    localScale: [...baselineTransform.localScale],
    localPivot: [...(baselineTransform.localPivot ?? [0, 0, 0])],
  }, state.etag);
}

function updateSaveAvailability() {
  $("exportAttachment").disabled = !state.documentId || !state.document?.revision ||
    state.authoring?.isDirty || state.documentStale || Boolean(state.pendingExternal) || state.switching;
  $("save").disabled = !state.manifest || !state.authoring || !state.connected || state.invalidInput ||
    state.documentStale || Boolean(state.pendingExternal);
  updateCaptureAvailability();
  updateWorkspaceChrome();
}

function setConnection(connected, message = null) {
  state.connected = connected;
  $("connection").textContent = message ?? (connected ? "Serviço local conectado" : "Serviço local desconectado · rascunho preservado");
  updateSaveAvailability();
}

function fieldValue(document, key) {
  if (!document) return "—";
  if (key === "hand") return `${document.bone?.semanticId ?? "?"} · ${document.bone?.nodePath ?? "?"}`;
  if (key === "clip" || key === "prop") return document[key]?.id ?? "—";
  const value = document[key];
  if (key === "localRotation" && Array.isArray(value) && value.length === 4) {
    const euler = new THREE.Euler().setFromQuaternion(new THREE.Quaternion(...value).normalize(), "XYZ");
    return [euler.x, euler.y, euler.z].map(radians => THREE.MathUtils.radToDeg(radians).toFixed(2) + "°").join(", ");
  }
  return Array.isArray(value) ? value.map((item) => Number(item).toFixed(4)).join(", ") : String(value ?? "—");
}

function showRevisionConflict(externalDocument, etag, { deleted = false, message = null } = {}) {
  state.pendingExternal = { document: externalDocument ? structuredClone(externalDocument) : null, etag, deleted };
  const panel = $("revisionConflict");
  panel.hidden = false;
  $("conflictSummary").textContent = message ?? (deleted
    ? "O documento salvo foi removido em outra sessão. Você pode recriá-lo mantendo o rascunho."
    : "Outra sessão salvou alterações. Escolha qual revisão deve permanecer no arquivo local.");
  const draft = currentDocument();
  const values = [
    ["posição", "localPosition"], ["rotação", "localRotation"], ["escala", "localScale"],
    ["clip", "clip"], ["prop", "prop"], ["mão", "hand"],
  ];
  const rows = values.map(([label, key]) => {
    const row = document.createElement("div");
    row.className = "revision-diff-row";
    const name = document.createElement("strong");
    name.textContent = label;
    const ours = document.createElement("span");
    ours.textContent = "Rascunho: " + fieldValue(draft, key);
    const theirs = window.document.createElement("span");
    theirs.textContent = "Externa: " + fieldValue(externalDocument, key);
    row.append(name, ours, theirs);
    return row;
  });
  $("revisionDiff").replaceChildren(...rows);
  $("loadExternal").disabled = !externalDocument && !deleted;
  $("keepDraft").disabled = !state.authoring || (!externalDocument && !deleted);
  updateSaveAvailability();
}

function clearRevisionConflict() {
  state.pendingExternal = null;
  $("revisionConflict").hidden = true;
  updateSaveAvailability();
}

async function adoptExternalDocument(document, etag) {
  assertDocumentMatchesManifest(document, state.manifest);
  state.authoring.acceptExternal(document, etag);
  state.document = state.authoring.getDraft();
  state.etag = etag;
  state.documentStale = false;
  clearRevisionConflict();
  syncTransformFields(state.document);
  showTransformFeedback(null);
  syncDocumentSelections(state.document);
  refreshDraft();
  await loadScene();
  $("saveStatus").textContent = "Revisão externa carregada · " + document.revision;
}

function syncDocumentSelections(document) {
  if (!state.manifest) return;
  if (state.manifest.clips.some((clip) => clip.id === document.clip?.id)) $("clip").value = document.clip.id;
  if (state.manifest.props.some((prop) => prop.id === document.prop?.id)) $("prop").value = document.prop.id;
  const bone = state.manifest.bones.find((item) =>
    item.semanticId === document.bone?.semanticId && item.nodePath === document.bone?.nodePath);
  if (bone) $("bone").value = bone.id;
}

function rebaseDraftOnExternal() {
  if (!state.pendingExternal || !state.authoring) return;
  const { document: externalDocument, etag, deleted } = state.pendingExternal;
  let base = externalDocument;
  let baseEtag = etag;
  if (deleted) {
    base = { ...state.authoring.getSavedSnapshot(), revision: "" };
    baseEtag = null;
  }
  assertDocumentMatchesManifest(base, state.manifest);
  state.authoring.rebaseOn(base, baseEtag);
  state.etag = baseEtag;
  state.documentStale = false;
  clearRevisionConflict();
  state.document = state.authoring.getDraft();
  syncDocumentSelections(state.document);
  syncTransformFields(state.document);
  applyTransform(state.document);
  refreshDraft();
  $("saveStatus").textContent = "Rascunho mantido sobre a revisão externa · salve para publicar.";
}

async function pollDocument() {
  const url = documentUrl();
  // Encaixe ainda não salvo: não há o que acompanhar até a primeira gravação (evita 404 a cada segundo).
  if (state.missingDocumentUrl === url && !state.etag) return;
  const headers = {};
  if (state.etag) headers["If-None-Match"] = state.etag;
  const response = await authoringFetch(url, { headers, cache: "no-store" });
  if (url !== documentUrl() || state.switching) return;
  if (response.status === 304) {
    setConnection(true);
    const wasDocumentStale = state.documentStale;
    state.documentStale = false;
    if (state.manifest) {
      $("assetStatus").textContent = "Geração " + state.manifest.generationId + " · " + state.manifest.exporter.name + " " + state.manifest.exporter.version;
    }
    if (wasDocumentStale) refreshDraft();
    return;
  }
  if (response.status === 404) {
    const result = await response.json();
    setConnection(true);
    if (result.error?.startsWith("Manifesto de preview")) {
      state.documentStale = true;
      $("saveStatus").textContent = result.error;
      $("assetStatus").textContent = result.error;
      updateSaveAvailability();
      return;
    }
    const hadSavedRevision = Boolean(state.authoring?.getSavedSnapshot().revision || state.etag);
    if (!hadSavedRevision) state.missingDocumentUrl = url;
    if (!state.authoring) return;
    if (hadSavedRevision && state.authoring.isDirty) {
      showRevisionConflict(null, null, { deleted: true });
    } else if (hadSavedRevision) {
      state.documentStale = true;
      $("saveStatus").textContent = "O documento salvo foi removido em outra sessão. Recarregue para criar um novo documento.";
      updateSaveAvailability();
    }
    return;
  }
  const result = await response.json();
  if (response.status === 409 && result.staleDocument) {
    setConnection(true);
    state.documentStale = true;
    $("saveStatus").textContent = result.error || "O documento salvo pertence a outra geração de preview.";
    updateSaveAvailability();
    return;
  }
  if (!response.ok) {
    setConnection(true);
    state.documentStale = true;
    $("saveStatus").textContent = result.error || "Falha ao validar a amostra exportada.";
    $("assetStatus").textContent = result.error || "A amostra exportada está indisponível.";
    updateSaveAvailability();
    return;
  }
  setConnection(true);
  const wasDocumentStale = state.documentStale;
  state.documentStale = false;
  if (state.manifest) {
    $("assetStatus").textContent = "Geração " + state.manifest.generationId + " · " + state.manifest.exporter.name + " " + state.manifest.exporter.version;
  }
  if (wasDocumentStale) refreshDraft();
  if (state.documentId && state.manifest && result.generationId !== state.manifest.generationId) {
    state.documentStale = true;
    $("saveStatus").textContent = "O catálogo mudou. Reabra o encaixe para validar a nova geração.";
    updateSaveAvailability();
    return;
  }
  const etag = response.headers.get("ETag");
  if (!state.authoring) {
    showDocument(result, etag);
    state.authoring = createAuthoringState(result, { etag });
    refreshDraft();
    return;
  }
  if (etag === state.etag) return;
  if (etag === state.pendingExternal?.etag) return;
  if (state.authoring.isDirty) {
    showRevisionConflict(result, etag);
    return;
  }
  await adoptExternalDocument(result, etag);
}

async function pollApplicationStatus() {
  const sampleId = state.sampleId;
  const documentId = state.documentId;
  if (state.switching) {
    $("applicationStatus").textContent = "Verificando a aplicação no Unity…";
    return;
  }
  if (state.sourceNew) {
    $("applicationStatus").textContent = "Salve o encaixe para verificar a aplicação no Unity.";
    return;
  }
  const savedSnapshot = state.authoring?.getSavedSnapshot() ?? state.document;
  if (state.applyInFlight && savedSnapshot?.revision === state.pendingApplyRevision) {
    $("applicationStatus").textContent = "Aplicando revisão " + state.pendingApplyRevision + " no Unity…";
    return;
  }
  if (["conflict", "kept", "failed", "expired"].includes(state.lastApplyResult?.status) &&
      state.lastApplyResult.revision === savedSnapshot?.revision) {
    $("applicationStatus").textContent = state.lastApplyResult.status === "conflict"
      ? "Conflito no destino do Unity · escolha como resolver abaixo."
      : state.lastApplyResult.status === "kept"
        ? "Revisão salva · configuração atual do Unity mantida; ainda não aplicada."
        : "Não aplicado no Unity · " + (state.lastApplyResult.diagnostic || "tente novamente após corrigir a causa.");
    return;
  }
  const query = new URLSearchParams({ sample: sampleId, ...(documentId ? { document: documentId } : {}) });
  const response = await fetch("/api/unity-application?" + query, { cache: "no-store" });
  if (state.documentId !== documentId || state.switching || sampleId !== state.sampleId) return;
  const snapshot = await response.json();
  if (!response.ok) throw new Error(snapshot.error || "Falha ao consultar o status do Unity.");
  state.applicationSnapshot = snapshot;
  const saved = state.authoring?.getSavedSnapshot() ?? state.document;
  const sameDocument = saved && (documentId
    ? snapshot.appliedRevision === saved.revision
    : snapshot.document?.id === saved.id && snapshot.document?.revision === saved.revision &&
      snapshot.document?.generationId === saved.generationId && snapshot.appliedRevision === saved.revision);
  if (snapshot.status === "applied" && sameDocument) {
    $("applicationStatus").textContent = snapshot.sceneDirty
      ? "Unity aplicado · cena com alterações não salvas."
      : "Unity aplicado · cena salva.";
  } else if (snapshot.status === "not_applied") {
    $("applicationStatus").textContent = "Unity ainda não aplicou esta revisão.";
  } else {
    $("applicationStatus").textContent = "Unity sem confirmação · " + (snapshot.reasonCode || "status indisponível");
  }
}

function schedulePoll(delay = 1000) {
  clearTimeout(state.pollTimer);
  state.pollTimer = null;
  if (document.visibilityState !== "visible" || state.pollInFlight) return;
  state.pollTimer = window.setTimeout(runPoll, delay);
}

async function runPoll() {
  if (document.visibilityState !== "visible" || state.pollInFlight) return;
  state.pollInFlight = true;
  try {
    const results = await Promise.allSettled([pollDocument(), pollApplicationStatus()]);
    const failure = results.find((result) => result.status === "rejected");
    if (failure) {
      setConnection(false);
      $("applicationStatus").textContent = "Unity sem confirmação · serviço indisponível.";
    }
  } finally {
    state.pollInFlight = false;
    schedulePoll(1000);
  }
}

function startPolling() {
  document.addEventListener("visibilitychange", () => {
    clearTimeout(state.pollTimer);
    state.pollTimer = null;
    if (document.visibilityState === "visible") schedulePoll(0);
  });
  schedulePoll(0);
}

function updateCaptureClipControls() {
  const clip = state.manifest?.clips.find((item) => item.id === $("captureClip").value);
  if (!clip) {
    $("captureDuration").textContent = "Nenhum clip disponível.";
    updateCaptureAvailability();
    return;
  }
  const duration = Number(clip.durationSeconds);
  const input = $("captureTime");
  if (Number.isFinite(duration)) {
    input.max = String(duration);
    if (Number(input.value) > duration) input.value = String(duration);
    $("captureDuration").textContent = `Duração do clip: ${duration.toFixed(3)} s.`;
  } else {
    input.removeAttribute("max");
    $("captureDuration").textContent = "Duração validada pelo modelo ao capturar.";
  }
  updateCaptureAvailability();
}

function updateCaptureAvailability() {
  const hasClip = state.manifest?.clips.some((item) => item.id === $("captureClip").value);
  const origin = $("captureOrigin").value;
  const saved = state.authoring?.getSavedSnapshot();
  const originReady = origin === "draft" ? Boolean(currentDocument()) : Boolean(saved?.revision);
  $("captureButton").disabled = !state.connected || !preview.character || !hasClip || !originReady ||
    state.captureInFlight || state.documentStale || Boolean(state.pendingExternal);
}

function pngPreviewUrl(path) {
  return "/api/preview/" + path.split("/").map(encodeURIComponent).join("/");
}

async function captureRevision() {
  const origin = $("captureOrigin").value;
  const documentSnapshot = origin === "saved" ? state.authoring?.getSavedSnapshot() : currentDocument();
  if (!documentSnapshot) throw new Error("Não há documento para capturar.");
  if (origin === "saved" && !documentSnapshot.revision) throw new Error("Salve uma revisão antes de capturar a origem salva.");
  const clip = state.manifest?.clips.find((item) => item.id === $("captureClip").value);
  if (!clip) throw new Error("Selecione um clip válido.");
  const timeSeconds = Number($("captureTime").value);
  const [width, height] = $("captureResolution").value.split("x").map(Number);
  const bone = state.manifest.bones.find((item) =>
    item.semanticId === documentSnapshot.bone?.semanticId && item.nodePath === documentSnapshot.bone?.nodePath);
  const prop = state.manifest.props.find((item) => item.id === documentSnapshot.prop?.id);
  if (!bone || !prop) throw new Error("A mão ou o prop da revisão não pertence ao manifesto atual.");

  const originalBonePath = state.document?.bone?.nodePath;
  const originalProp = state.manifest.props.find((item) => item.id === $("prop").value) ?? state.manifest.props[0];
  state.captureInFlight = true;
  updateCaptureAvailability();
  $("captureStatus").textContent = "Renderizando captura…";
  $("captureResult").hidden = true;
  try {
    const rendered = await captureAttachment(preview, state.manifest, documentSnapshot, {
      clip,
      timeSeconds,
      cameraPreset: $("capturePreset").value,
      width,
      height,
    });
    const response = await authoringFetch("/api/captures" + sampleQuery(), {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        schemaVersion: 1,
        origin,
        document: documentSnapshot,
        generationId: state.manifest.generationId,
        clipId: clip.id,
        timeSeconds,
        cameraPreset: $("capturePreset").value,
        width,
        height,
        camera: rendered.camera,
        pngBase64: rendered.pngBase64,
      }),
    });
    const result = await response.json();
    if (!response.ok) throw new Error(result.error || "Não foi possível gravar a captura.");
    const identity = result.origin === "draft"
      ? `rascunho ${result.draftHash}`
      : `revisão ${result.document.revision}`;
    $("captureImage").src = pngPreviewUrl(result.pngPath);
    $("capturePngLink").href = pngPreviewUrl(result.pngPath);
    $("captureSidecarLink").href = pngPreviewUrl(result.metadataPath);
    $("captureIdentity").textContent = `${identity} · ${result.generationId} · ${result.clipId} · ${result.timeSeconds.toFixed(3)} s · ${result.width}×${result.height} · SHA-256 ${result.sha256}`;
    $("captureResult").hidden = false;
    $("captureStatus").textContent = "Captura PNG e metadados gravados localmente.";
    setConnection(true);
  } finally {
    try {
      const restoreProp = state.manifest.props.find((item) => item.id === originalProp?.id) ?? prop;
      await preview.loadAssets(state.manifest.character, restoreProp);
      const restoreBone = state.manifest.bones.find((item) => item.nodePath === originalBonePath) ?? state.manifest.bones[0];
      const restoreBoneObject = restoreBone ? findNode(preview.character, restoreBone.nodePath) : null;
      if (restoreBoneObject) preview.setBone(restoreBoneObject);
      applyTransform(currentDocument());
    } catch (restoreError) {
      showError("A captura terminou, mas não foi possível restaurar o preview: " + restoreError.message);
    } finally {
      state.captureInFlight = false;
      updateCaptureAvailability();
    }
  }
}

function selectPreviewHand() {
  if (!preview.character || !preview.prop || !state.manifest) return;
  const selectedBone = state.manifest.bones.find((bone) => bone.id === $("bone").value);
  if (!selectedBone) return;
  const nextBone = findNode(preview.character, selectedBone.nodePath);
  if (!nextBone) {
    showError("A mão " + selectedBone.name + " não foi encontrada no GLB exportado.");
    $("boneStatus").textContent = selectedBone.name + " indisponível no GLB desta geração.";
    $("save").disabled = true;
    return;
  }
  preview.setBone(nextBone);
  if (state.authoring) {
    state.authoring.edit("change-hand", (draft) => ({
      ...draft,
      bone: { semanticId: selectedBone.semanticId, nodePath: selectedBone.nodePath },
    }));
    refreshDraft();
  }
  applyTransform(state.document);
  showError(null);
  $("boneStatus").textContent = selectedBone.name + " ativa · o prop é compatível com esta mão.";
  if (preview.viewPreset === "detail") preview.frameHand();
  renderBoneHierarchy();
}

async function loadScene() {
  if (state.sequencePreviewActive) {
    state.sequencePreviewActive = false;
    $("restoreActionPreview").hidden = true;
    $("loop").disabled = false;
    $("viewDetail").disabled = false;
    $("viewContext").disabled = false;
    $("sequenceCurrent").textContent = "Nenhum";
  }
  const manifest = state.manifest;
  if (!manifest) return;
  const character = manifest.character;
  const clip = manifest.clips.find((item) => item.id === $("clip").value) ?? manifest.clips[0];
  const bone = manifest.bones.find((item) => item.id === $("bone").value) ?? manifest.bones[0];
  const propDefinition = manifest.props.find((item) => item.id === $("prop").value) ?? manifest.props[0];
  if (!clip || !bone || !propDefinition) throw new Error("Selecione um clip, osso e prop válidos.");
  $("loading").hidden = false;
  await preview.loadAssets(character, propDefinition);
  setTransformControlsEnabled(false);
  $("loop").checked = clip.loop;
  preview.selectClip(clip, clip.loop);
  const boneObject = findNode(preview.character, bone.nodePath);
  if (!boneObject) throw new Error("O osso não foi encontrado no GLB: " + bone.nodePath);
  preview.setBone(boneObject);
  setTransformControlsEnabled(true);
  applyTransform();
  preview.seek(0);
  preview.setPlaying(false);
  preview.setViewPreset("context");
  $("frameHand").disabled = false;
  $("viewDetail").disabled = false;
  $("viewContext").disabled = false;
  $("viewDetail").setAttribute("aria-pressed", "false");
  $("viewContext").setAttribute("aria-pressed", "true");
  $("viewStatus").textContent = "Vista de contexto · personagem inteiro.";
  $("boneStatus").textContent = bone.name + " ativa · o prop é compatível com esta mão.";
  renderBoneHierarchy();
  $("loading").hidden = true;
}

function asVector(values) {
  return new THREE.Vector3(values[0], values[1], values[2]);
}

function vectorError(actual, expected) {
  const delta = asVector(actual).sub(asVector(expected));
  return { length: delta.length(), perAxis: delta.toArray().map(Math.abs) };
}

function scaleError(actual, expected) {
  const delta = vectorError(actual, expected).perAxis;
  return {
    deltaPerAxis: delta,
    relativeErrorPerAxis: delta.map((value, index) => value / (Math.abs(expected[index]) || 1)),
  };
}

function quaternionToUnity(quaternion) {
  return [quaternion.x, -quaternion.y, -quaternion.z, quaternion.w];
}

function quaternionAngleDegrees(actual, expected) {
  const first = new THREE.Quaternion(...actual).normalize();
  const second = new THREE.Quaternion(...expected).normalize();
  return 2 * Math.acos(Math.min(1, Math.abs(first.dot(second)))) * THREE.MathUtils.RAD2DEG;
}

function relativeUnityPosition(object) {
  const point = preview.character.worldToLocal(object.getWorldPosition(new THREE.Vector3()));
  point.x = -point.x;
  return point.toArray();
}

function relativeUnityRotation(object) {
  const rootRotation = preview.character.getWorldQuaternion(new THREE.Quaternion());
  const objectRotation = object.getWorldQuaternion(new THREE.Quaternion());
  return quaternionToUnity(rootRotation.invert().multiply(objectRotation));
}

function relativeScale(object) {
  const objectScale = object.getWorldScale(new THREE.Vector3());
  const rootScale = preview.character.getWorldScale(new THREE.Vector3());
  return objectScale.toArray().map((value, index) => value / (rootScale.getComponent(index) || 1));
}

function relativeUnityBucketBounds() {
  let mesh = null;
  preview.prop.traverse((candidate) => {
    if (!mesh && candidate.isMesh && candidate.geometry) mesh = candidate;
  });
  if (!mesh) throw new Error("O GLB do balde não contém uma malha para comparar a AABB.");
  mesh.geometry.computeBoundingBox();
  const bounds = mesh.geometry.boundingBox;
  const center = bounds.getCenter(new THREE.Vector3());
  const makePoint = (y) => {
    const worldPoint = new THREE.Vector3(center.x, y, center.z).applyMatrix4(mesh.matrixWorld);
    const characterPoint = preview.character.worldToLocal(worldPoint);
    characterPoint.x = -characterPoint.x;
    return characterPoint.toArray();
  };
  return { pointA: makePoint(bounds.min.y), pointB: makePoint(bounds.max.y) };
}

async function compareSamples() {
  const button = $("compare");
  button.disabled = true;
  $("compareStatus").textContent = "Lendo amostras Unity…";
  let temporaryMixer = null;
  const original = {
    clipId: $("clip").value,
    time: Number($("time").value),
    timeLabel: $("timeLabel").textContent,
    playing: preview.playing,
    actionPaused: preview.action?.paused,
  };

  try {
    const unityResponse = await fetch("/api/unity-report");
    const unityReport = await unityResponse.json();
    if (!unityResponse.ok) throw new Error(unityReport.error ?? "Relatório Unity indisponível.");
    if (unityReport.generationId !== state.manifest.generationId ||
        unityReport.clips.reduce((count, clip) => count + clip.samples.length, 0) !== 10) {
      throw new Error("O relatório Unity precisa corresponder à geração atual e conter 10 amostras.");
    }

    preview.setPlaying(false);
    const samples = [];
    for (const clipReport of unityReport.clips) {
      const clip = state.manifest.clips.find((candidate) => candidate.id === clipReport.id);
      if (!clip) throw new Error("O relatório inclui um clip ausente do manifesto: " + clipReport.id);
      const animation = preview.characterAnimations.find((candidate) => candidate.name === clip.exportedName);
      if (!animation) throw new Error("O GLB não contém a animação: " + clip.exportedName);

      temporaryMixer = new THREE.AnimationMixer(preview.character);
      const action = temporaryMixer.clipAction(animation);
      action.setLoop(clip.loop ? THREE.LoopRepeat : THREE.LoopOnce, Infinity);
      action.play();

      for (const unitySample of clipReport.samples) {
        temporaryMixer.setTime(unitySample.timeSeconds);
        preview.character.updateMatrixWorld(true);
        const reference = unitySample.characterSpace;
        const bounds = relativeUnityBucketBounds();
        const browserValues = {
          handPosition: relativeUnityPosition(preview.boneObject),
          handRotation: relativeUnityRotation(preview.boneObject),
          handScaleRelativeToRoot: relativeScale(preview.boneObject),
          propPosition: relativeUnityPosition(preview.prop),
          propRotation: relativeUnityRotation(preview.prop),
          propScaleRelativeToRoot: relativeScale(preview.prop),
          propAnchorA: bounds.pointA,
          propAnchorB: bounds.pointB,
        };
        const handPosition = vectorError(browserValues.handPosition, reference.handPosition);
        const propPosition = vectorError(browserValues.propPosition, reference.propPosition);
        const handScale = scaleError(browserValues.handScaleRelativeToRoot, reference.handScaleRelativeToRoot);
        const propScale = scaleError(browserValues.propScaleRelativeToRoot, reference.propScaleRelativeToRoot);
        samples.push({
          clipId: clipReport.id,
          clipName: clipReport.name,
          label: unitySample.label,
          timeSeconds: unitySample.timeSeconds,
          browserUnitySpace: browserValues,
          unityReference: reference,
          deltas: {
            handPositionMeters: handPosition.length,
            handPositionPerAxisMeters: handPosition.perAxis,
            handRotationDegrees: quaternionAngleDegrees(browserValues.handRotation, reference.handRotation),
            handScalePerAxis: handScale.deltaPerAxis,
            handScaleRelativeErrorPerAxis: handScale.relativeErrorPerAxis,
            propPositionMeters: propPosition.length,
            propPositionPerAxisMeters: propPosition.perAxis,
            propRotationDegrees: quaternionAngleDegrees(browserValues.propRotation, reference.propRotation),
            propScalePerAxis: propScale.deltaPerAxis,
            propScaleRelativeErrorPerAxis: propScale.relativeErrorPerAxis,
            propAnchorAMeters: vectorError(browserValues.propAnchorA, reference.propAnchorA).length,
            propAnchorBMeters: vectorError(browserValues.propAnchorB, reference.propAnchorB).length,
          },
        });
      }
      temporaryMixer.stopAllAction();
      temporaryMixer = null;
    }

    const maxima = {
      handPositionMeters: Math.max(...samples.map((sample) => sample.deltas.handPositionMeters)),
      handRotationDegrees: Math.max(...samples.map((sample) => sample.deltas.handRotationDegrees)),
      handScaleRelativeError: Math.max(...samples.flatMap((sample) => sample.deltas.handScaleRelativeErrorPerAxis)),
      propPositionMeters: Math.max(...samples.map((sample) => sample.deltas.propPositionMeters)),
      propRotationDegrees: Math.max(...samples.map((sample) => sample.deltas.propRotationDegrees)),
      propScaleRelativeError: Math.max(...samples.flatMap((sample) => sample.deltas.propScaleRelativeErrorPerAxis)),
      propAnchorAMeters: Math.max(...samples.map((sample) => sample.deltas.propAnchorAMeters)),
      propAnchorBMeters: Math.max(...samples.map((sample) => sample.deltas.propAnchorBMeters)),
    };
    const browserReport = {
      schemaVersion: 1,
      generatedAtUtc: new Date().toISOString(),
      generationId: state.manifest.generationId,
      unityReportGeneratedAtUtc: unityReport.generatedAtUtc,
      attachmentTransformUnity: {
        localPosition: currentDocument().localPosition,
        localRotation: currentDocument().localRotation,
        localScale: currentDocument().localScale,
      },
      sampleCount: samples.length,
      tolerances: { positionMeters: 0.005, rotationDegrees: 1, relativeScale: 0.01 },
      coordinateMapping: {
        basis: "UnityGLTF 2.25.1 generation 71ffd0b6998747ef88ada08f27d76e00",
        unityFromGltfPositionAxisSigns: [-1, 1, 1],
        unityFromGltfQuaternionComponentSigns: [1, -1, -1, 1],
        alsoAppliedToUnityAttachmentBeforeGLBParenting: true,
        evidence: "hand transforms align across both clips after this mapping",
      },
      bucketPointsSource: "first GLB mesh local AABB bottom/top centers; not verified handle landmarks",
      maxima,
      decision: "partial",
      limitation: "AABB points are not verified handle landmarks; this comparison does not establish CS-02 PASS.",
      samples,
    };
    const saveResponse = await authoringFetch("/api/browser-comparison", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(browserReport),
    });
    const saved = await saveResponse.json();
    if (!saveResponse.ok) throw new Error(saved.error ?? "Não foi possível guardar a comparação local.");
    $("compareStatus").textContent =
      "10/10 amostras · máx. mão " + maxima.handPositionMeters.toFixed(4) +
      " m / " + maxima.handRotationDegrees.toFixed(2) + "° · prop " +
      maxima.propPositionMeters.toFixed(4) + " m / " + maxima.propRotationDegrees.toFixed(2) +
      "° · AABB " + Math.max(maxima.propAnchorAMeters, maxima.propAnchorBMeters).toFixed(4) +
      " m · escala máx. " +
      (100 * Math.max(maxima.handScaleRelativeError, maxima.propScaleRelativeError)).toFixed(2) +
      "% · guardado em data/browser-comparison.json · CS-02 parcial";
  } catch (error) {
    $("compareStatus").textContent = error.message;
  } finally {
    if (temporaryMixer) temporaryMixer.stopAllAction();
    if (preview.mixer && preview.action) {
      preview.setPlaying(false);
      preview.seek(original.time);
      preview.setPlaying(original.playing);
      preview.action.paused = original.actionPaused;
    }
    $("clip").value = original.clipId;
    $("time").value = String(original.time);
    $("timeLabel").textContent = original.timeLabel;
    button.disabled = false;
  }
}

async function saveDocument() {
  if (!currentDocument() || !state.manifest || state.invalidInput || !state.connected ||
      state.documentStale || state.pendingExternal) throw new Error("Resolva o estado do documento antes de salvar.");
  const selectedClip = state.manifest.clips.find((item) => item.id === $("clip").value);
  const selectedBone = state.manifest.bones.find((item) => item.id === $("bone").value);
  const selectedProp = state.manifest.props.find((item) => item.id === $("prop").value);
  if (!selectedClip || !selectedBone || !selectedProp) throw new Error("Selecione clip, mão e prop válidos antes de salvar.");
  state.authoring.edit("save-reference", (draft) => ({
    ...draft,
    clip: { ...selectedClip.sourceAsset, id: selectedClip.id },
    bone: { semanticId: selectedBone.semanticId, nodePath: selectedBone.nodePath },
    prop: { ...selectedProp.sourceAsset, id: selectedProp.id },
  }));
  refreshDraft();
  const document = {
    ...currentDocument(),
    schemaVersion: 1,
    generationId: state.manifest.generationId,
  };
  const headers = { "Content-Type": "application/json" };
  if (state.etag) headers["If-Match"] = state.etag;
  else headers["If-None-Match"] = "*";
  let response;
  try {
    const creating = state.sourceNew || !state.documentId;
    response = await authoringFetch(creating ? "/api/authoring/documents" : documentUrl(), {
      method: creating ? "POST" : "PUT", headers,
      body: JSON.stringify(creating ? { sampleId: state.sampleId, document } : document),
    });
  } catch (error) {
    setConnection(false);
    throw error;
  }
  const result = await response.json();
  if (response.status === 409) {
    setConnection(true);
    if (result.document) showRevisionConflict(result.document, response.headers.get("ETag"));
    else {
      state.documentStale = true;
      $("saveStatus").textContent = result.error || "A revisão deixou de corresponder à geração atual.";
      updateSaveAvailability();
    }
    throw new Error(result.error || "O documento mudou desde a última leitura. Resolva a revisão externa antes de salvar.");
  }
  if (!response.ok) throw new Error(result.error);
  setConnection(true);
  state.documentStale = false;
  clearRevisionConflict();
  if (state.sourceNew || !state.documentId) {
    localStorage.removeItem(draftKey());
    state.documentId = result.id;
    state.sourceNew = false;
    const url = new URL(window.location.href);
    url.searchParams.set("document", result.id);
    url.searchParams.set("sample", state.sampleId);
    history.replaceState(null, "", url);
    listDocuments().catch(error => showError(error.message));
  }
  showDocument(result, response.headers.get("ETag"));
  return result;
}

async function applySavedRevision(choice = "apply", expectedStateHash = "") {
  if (state.applyInFlight) return;
  const saved = state.authoring?.getSavedSnapshot() ?? state.document;
  if (!saved?.id || !saved?.revision || !state.documentId) throw new Error("Salve uma revisão antes de atualizar o Unity.");
  const body = { documentId: state.documentId, revision: saved.revision, sampleId: state.sampleId, choice };
  if (expectedStateHash) body.expectedStateHash = expectedStateHash;
  state.applyInFlight = choice !== "keep";
  state.pendingApplyRevision = saved.revision;
  state.lastApplyResult = null;
  state.applicationRequestId = "";
  $("applicationConflict").hidden = true;
  $("save").disabled = true;
  $("keepUnityAttachment").disabled = true;
  $("replaceUnityAttachment").disabled = true;
  $("applicationStatus").textContent = choice === "replace"
    ? "Revalidando o estado local antes de substituir…" : "Enviando a revisão salva ao Unity…";
  $("saveStatus").textContent = "Documento salvo · " + saved.revision + " · " + $("applicationStatus").textContent;
  try {
    const response = await authoringFetch("/api/authoring/documents/" + encodeURIComponent(state.documentId) + "/apply", {
      method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(body),
    });
    const result = await response.json();
    if (!response.ok) throw new Error(result.error || "Não foi possível solicitar a aplicação no Unity.");
    if (result.status !== "pending") return handleApplicationResult(result, saved.revision);
    state.applicationRequestId = result.requestId;
    const deadline = Date.now() + 180_000;
    while (Date.now() < deadline) {
      await new Promise(resolvePromise => window.setTimeout(resolvePromise, 1_000));
      const current = state.authoring?.getSavedSnapshot() ?? state.document;
      if (state.switching || state.documentId !== result.documentId || current?.revision !== result.revision ||
          state.sampleId !== result.sampleId) return;
      const statusResponse = await authoringFetch("/api/authoring/applications/" + encodeURIComponent(result.requestId), { cache: "no-store" });
      const status = await statusResponse.json();
      if (!statusResponse.ok) throw new Error(status.error || "Não foi possível consultar a aplicação do Unity.");
      if (status.requestId !== result.requestId || status.documentId !== result.documentId ||
          status.revision !== result.revision || status.sampleId !== result.sampleId) continue;
      if (status.status !== "pending") return handleApplicationResult(status, saved.revision);
      $("applicationStatus").textContent = "Aplicando revisão " + saved.revision + " no Unity…";
    }
    handleApplicationResult({ status: "expired", revision: saved.revision,
      diagnostic: "O Unity não confirmou a aplicação em até três minutos. A revisão continua salva; tente novamente." }, saved.revision);
  } catch (error) {
    state.lastApplyResult = { status: "failed", revision: saved.revision, diagnostic: error.message };
    $("applicationStatus").textContent = "Falha ao atualizar o Unity · " + error.message;
    $("saveStatus").textContent = "Documento salvo · " + saved.revision + " · atualização pendente.";
  } finally {
    state.applyInFlight = false;
    state.applicationRequestId = "";
    $("keepUnityAttachment").disabled = false;
    $("replaceUnityAttachment").disabled = false;
    updateSaveAvailability();
  }
}

function handleApplicationResult(result, savedRevision) {
  if (result.revision && result.revision !== savedRevision) return;
  state.lastApplyResult = result;
  if (result.status === "conflict") {
    state.applicationConflictHash = result.currentStateHash || "";
    $("applicationConflictSummary").textContent = (result.diagnostic || "A configuração local mudou.") +
      (state.applicationConflictHash ? " Estado atual: " + state.applicationConflictHash : "");
    $("applicationConflict").hidden = !state.applicationConflictHash;
    $("applicationStatus").textContent = "Conflito no destino do Unity · a revisão permanece salva.";
    $("saveStatus").textContent = "Revisão salva · resolva a divergência antes de aplicar.";
  } else if (result.status === "applied" || result.status === "already-applied") {
    $("applicationConflict").hidden = true;
    $("applicationStatus").textContent = "Aplicado no Unity · " + (result.destination?.npcId || "world_ivo") +
      " / " + (result.destination?.activityId || state.sampleId) + " · revisão " + savedRevision;
    $("saveStatus").textContent = "Salvo e aplicado · " + savedRevision;
  } else if (result.status === "kept") {
    $("applicationConflict").hidden = true;
    $("applicationStatus").textContent = "Configuração do Unity mantida · revisão salva, ainda não aplicada.";
    $("saveStatus").textContent = result.diagnostic || "A revisão continua salva e não aplicada.";
  } else {
    $("applicationConflict").hidden = true;
    $("applicationStatus").textContent = "Não aplicado no Unity · " +
      (result.diagnostic || "a revisão continua salva; tente novamente.");
    $("saveStatus").textContent = "Documento salvo · " + savedRevision + " · atualização pendente.";
  }
  return result;
}

$("loadExternal").addEventListener("click", async () => {
  const pending = state.pendingExternal;
  if (!pending || (!pending.document && !pending.deleted)) return;
  try {
    let externalDocument = pending.document;
    let etag = pending.etag;
    if (pending.deleted) {
      externalDocument = { ...state.authoring.getSavedSnapshot(), revision: "" };
      etag = null;
    }
    await adoptExternalDocument(externalDocument, etag);
    showError(null);
  } catch (error) {
    showError(error.message);
  }
});

$("keepDraft").addEventListener("click", () => {
  try {
    rebaseDraftOnExternal();
    showError(null);
  } catch (error) {
    showError(error.message);
  }
});

function numericFieldGroup(id) {
  if (fields.position.includes(id)) return "position";
  if (fields.rotation.includes(id)) return "rotation";
  return "scale";
}

function handleNumericInput(event) {
  if (!state.authoring) return;
  if (!state.numericGestureGroup) {
    state.authoring.beginEdit("numeric-transform");
    state.numericGestureGroup = numericFieldGroup(event.currentTarget.id);
  }
  const group = numericFieldGroup(event.currentTarget.id);
  const position = valuesFromFields(fields.position);
  let scale = valuesFromFields(fields.scale);
  if (group === "scale" && $("uniformScale").checked) {
    const index = fields.scale.indexOf(event.currentTarget.id);
    const previous = state.authoring.getDraft().localScale;
    const factor = scale[index] / previous[index];
    if (Number.isFinite(factor) && factor > 0) {
      scale = previous.map(value => value * factor);
      fields.scale.forEach((id, axis) => { if (axis !== index) $(id).value = String(scale[axis]); });
    }
  }
  const patch = { localPosition: position, localScale: scale };
  if (group === "rotation") {
    const degrees = valuesFromFields(fields.rotation);
    const rotation = new THREE.Quaternion().setFromEuler(new THREE.Euler(
      ...degrees.map(THREE.MathUtils.degToRad), "XYZ",
    ));
    patch.localRotation = rotation.toArray();
  }
  try {
    state.authoring.updateDraft(patch);
    state.document = state.authoring.getDraft();
    applyTransform(state.document);
    showTransformFeedback(null);
    refreshDraft({ renderHands: false });
  } catch (error) {
    const invalidField = error instanceof AuthoringValidationError
      ? error.field === "localPosition" ? fields.position.find((id) => $(id).value.trim() === "" || !Number.isFinite(Number($(id).value)))
        : error.field === "localRotation" ? fields.rotation.find((id) => $(id).value.trim() === "" || !Number.isFinite(Number($(id).value)))
          : fields.scale.find((id) => $(id).value.trim() === "" || !Number.isFinite(Number($(id).value)) || Number($(id).value) <= 0)
      : event.currentTarget.id;
    showTransformFeedback(error.message, invalidField ?? event.currentTarget.id);
  }
}

function finishNumericEdit() {
  if (!state.numericGestureGroup || !state.authoring) return;
  if (state.invalidInput) {
    const invalidField = [...fields.position, ...fields.rotation, ...fields.scale]
      .find((id) => $(id).getAttribute("aria-invalid") === "true");
    const invalidValue = invalidField ? $(invalidField).value : null;
    state.authoring.cancelEdit();
    refreshDraft();
    syncTransformFields(state.document);
    if (invalidField) {
      $(invalidField).value = invalidValue;
      $(invalidField).setAttribute("aria-invalid", "true");
    }
  } else {
    state.authoring.commitEdit();
    refreshDraft();
  }
  state.numericGestureGroup = null;
}

for (const id of [...fields.position, ...fields.rotation, ...fields.scale]) {
  $(id).addEventListener("input", handleNumericInput);
  $(id).addEventListener("blur", finishNumericEdit);
  $(id).addEventListener("keydown", (event) => {
    if (event.key === "Enter") event.currentTarget.blur();
  });
}
$("bone").addEventListener("change", selectPreviewHand);
$("reset").addEventListener("click", () => {
  if (!state.authoring) return;
  state.authoring.resetToBaseline();
  refreshDraft();
  syncTransformFields(state.document);
  applyTransform(state.document);
  showTransformFeedback(null);
});
async function applyHistory(direction) {
  finishNumericEdit();
  if (!state.authoring?.[direction]()) return;
  refreshDraft();
  syncTransformFields(state.document);
  syncDocumentSelections(state.document);
  try {
    await loadScene();
    showTransformFeedback(null);
  } catch (error) {
    showError(error.message);
  }
}
$("undo").addEventListener("click", () => applyHistory("undo"));
$("redo").addEventListener("click", () => applyHistory("redo"));
$("playbackToggle").addEventListener("click", () => preview.togglePlaying());
$("time").addEventListener("input", () => {
  if (preview.sequenceMode) preview.seekSequence(Number($("time").value));
  else preview.seek(Number($("time").value));
});
$("loop").addEventListener("change", () => {
  preview.setLoop($("loop").checked);
});
$("save").addEventListener("click", async () => {
  try {
    await saveDocument();
    await applySavedRevision();
    showError(null);
  } catch (error) {
    showError(error.message);
  }
});
$("keepUnityAttachment").addEventListener("click", async () => {
  try { await applySavedRevision("keep", state.applicationConflictHash); }
  catch (error) { showError(error.message); }
});
$("replaceUnityAttachment").addEventListener("click", async () => {
  try { await applySavedRevision("replace", state.applicationConflictHash); }
  catch (error) { showError(error.message); }
});
$("compare").addEventListener("click", compareSamples);
$("sampleSearch").addEventListener("input", renderSampleSearch);
$("clip").addEventListener("change", async () => {
  if (state.sequencePreviewActive) {
    await restoreAttachmentPreview();
    return;
  }
  const clip = state.manifest?.clips.find((item) => item.id === $("clip").value);
  if (!clip || !preview.character) return;
  $("loop").checked = clip.loop;
  try {
    preview.selectClip(clip, clip.loop);
    state.authoring?.edit("change-clip", (draft) => ({
      ...draft, clip: { ...clip.sourceAsset, id: clip.id },
    }));
    refreshDraft();
  } catch (error) {
    syncDocumentSelections(currentDocument());
    showError(error.message);
    return;
  }
  preview.setViewPreset(preview.viewPreset);
  $("viewStatus").textContent = preview.viewPreset === "detail" ? "Vista de detalhe · mão ativa." : "Vista de contexto · personagem inteiro.";
});
function selectPreviewView(preset) {
  try {
    preview.setViewPreset(preset);
    $("viewDetail").setAttribute("aria-pressed", String(preset === "detail"));
    $("viewContext").setAttribute("aria-pressed", String(preset === "context"));
    $("viewStatus").textContent = preset === "detail" ? "Vista de detalhe · mão ativa." : "Vista de contexto · personagem inteiro.";
  } catch (error) {
    showError(error.message);
  }
}
$("frameHand").addEventListener("click", () => selectPreviewView("detail"));
$("viewDetail").addEventListener("click", () => selectPreviewView("detail"));
$("viewContext").addEventListener("click", () => selectPreviewView("context"));
$("prop").addEventListener("change", async () => {
  const prop = state.manifest?.props.find(item => item.id === $("prop").value);
  if (!prop || !state.authoring) return;
  try {
    await loadScene();
    state.authoring.edit("change-prop", draft => ({
      ...draft, prop: { ...prop.sourceAsset, id: prop.id },
    }));
    refreshDraft();
    showError(null);
  } catch (error) {
    syncDocumentSelections(currentDocument());
    await loadScene().catch(() => {});
    showError(error.message);
  }
});
async function listDocuments() {
  const response = await authoringFetch("/api/authoring/documents" + sampleQuery(), { cache: "no-store" });
  if (response.status === 403) {
    setAuthoringState(false);
    if (state.documentId) throw new Error("Conecte a autoria para abrir este encaixe.");
    return;
  }
  if (!response.ok) throw new Error((await response.json()).error);
  setAuthoringState(true);
  const { documents } = await response.json();
  const options = [{ id: "", label: "Encaixe padrão" }, ...documents.map(item => {
    const prop = state.manifest?.props?.find(value => value.id === item.propId)?.name ??
      sourceCatalog?.items.find(value => value.id === item.propId)?.name ?? "Objeto indisponível";
    const clip = state.manifest?.clips?.find(value => value.id === item.clipId)?.name ??
      sourceCatalog?.items.find(value => value.id === item.clipId)?.name ?? "Animação indisponível";
    const hand = item.hand === "LeftHand" ? "mão esquerda" : "mão direita";
    const activity = state.sampleId === "fish" ? "Pesca" : "Coleta de água";
    return { ...item, label: ["Ivo", activity, prop, clip, hand].filter(Boolean).join(" · ") };
  })];
  fillSelect($("attachmentDocument"), options, "label", state.documentId);
}

async function selectAttachment(nextSample, nextDocument) {
  if (state.switching || state.captureInFlight ||
      (nextSample === state.sampleId && nextDocument === state.documentId && !state.sourceNew)) return;
  const restoreSelectors = () => {
    $("activitySample").value = state.sampleId;
    $("attachmentDocument").value = state.documentId;
  };
  if (state.authoring?.isDirty || state.sourceNew) {
    const choice = await confirmLeave();
    if (choice === "stay") { restoreSelectors(); return; }
    if (choice === "save") {
      try { await saveDocument(); await applySavedRevision(); }
      catch (error) { restoreSelectors(); showError(error.message); return; }
    } else {
      localStorage.removeItem(draftKey());
    }
  }
  const previous = {
    sampleId: state.sampleId, documentId: state.documentId, sourceNew: state.sourceNew, manifest: state.manifest,
    document: state.document, authoring: state.authoring, etag: state.etag,
    pendingExternal: state.pendingExternal, documentStale: state.documentStale,
  };
  state.switching = true;
  $("activitySample").disabled = true;
  $("attachmentDocument").disabled = true;
  state.sampleId = nextSample;
  state.documentId = nextDocument;
  state.sourceNew = false;
  state.manifest = null;
  state.document = null;
  state.authoring = null;
  state.etag = null;
  clearRevisionConflict();
  state.documentStale = false;
  state.applicationSnapshot = null;
  $("loading").hidden = false;
  updateSaveAvailability();
  try {
    await loadSampleDocument();
    listDocuments().catch(error => showError(error.message));
    state.authoring = createAuthoringState(state.document, { etag: state.etag });
    await restoreRecoveryDraft();
    refreshDraft();
    await loadScene();
    const url = new URL(window.location.href);
    url.searchParams.set("sample", state.sampleId);
    if (state.documentId) url.searchParams.set("document", state.documentId);
    else url.searchParams.delete("document");
    history.replaceState(null, "", url);
    showError(null);
  } catch (error) {
    Object.assign(state, previous);
    restoreSelectors();
    try { await loadManifest(); syncDocumentSelections(state.document); await loadScene(); }
    catch (restoreError) { console.warn("Falha ao restaurar a prévia:", restoreError.message); }
    refreshDraft();
    showError(error.message);
  } finally {
    state.switching = false;
    $("activitySample").disabled = false;
    $("attachmentDocument").disabled = false;
    updateSaveAvailability();
    pollApplicationStatus().catch(() => {});
  }
}

async function listLegacyDocuments() {
  const response = await authoringFetch("/api/authoring/legacy-documents");
  if (!response.ok) throw new Error((await response.json()).error);
  const { documents } = await response.json();
  const entries = documents.filter(item => item.sampleId === state.sampleId);
  fillSelect($("legacyAttachment"), [
    { id: "", label: "Selecione um encaixe anterior" },
    ...entries.map(item => ({ id: item.id, label: item.sampleId + " · revisão " + item.revision })),
  ], "label");
  $("legacyStatus").textContent = entries.length ? "" : "Nenhum encaixe anterior encontrado para esta atividade.";
}

$("legacyAttachment").addEventListener("focus", () => {
  listLegacyDocuments().catch(error => { $("legacyStatus").textContent = error.message; });
});
$("importLegacy").addEventListener("click", async () => {
  const id = $("legacyAttachment").value;
  if (!id) { $("legacyStatus").textContent = "Escolha um encaixe anterior."; return; }
  try {
    const response = await authoringFetch("/api/authoring/import-legacy", {
      method: "POST", headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ id, sampleId: state.sampleId }),
    });
    const result = await response.json();
    if (!response.ok) throw new Error(result.error);
    await listDocuments();
    $("legacyStatus").textContent = "Encaixe copiado para o projeto. Selecione-o na lista de encaixes.";
  } catch (error) { $("legacyStatus").textContent = error.message; }
});

function readAuthoringToken() {
  try { return sessionStorage.getItem(credentialKey) || localStorage.getItem(credentialKey) || ""; }
  catch { return ""; }
}

function storeAuthoringToken(token, remember) {
  try {
    sessionStorage.setItem(credentialKey, token);
    if (remember) localStorage.setItem(credentialKey, token); else localStorage.removeItem(credentialKey);
  } catch { /* armazenamento indisponível: a chave vale só até recarregar */ }
}

function clearAuthoringToken() {
  try { sessionStorage.removeItem(credentialKey); localStorage.removeItem(credentialKey); } catch { /* ignorado */ }
}

function setAuthoringState(authorized, detail = "") {
  state.authorized = authorized;
  const status = $("authoringStatus");
  status.dataset.state = authorized ? "connected" : "disconnected";
  status.textContent = authorized ? "Autoria conectada" : detail || "Autoria desconectada · só leitura";
  $("authoringButton").textContent = authorized ? "Desconectar" : "Conectar";
}

async function checkAuthoring() {
  try {
    const response = await authoringFetch("/api/authoring-status", { cache: "no-store" });
    const result = await response.json();
    if (!result.configured) setAuthoringState(false, "Autoria indisponível · serviço sem STUDIO_AGENT_TOKEN");
    else setAuthoringState(Boolean(result.authorized));
    return Boolean(result.authorized);
  } catch {
    setAuthoringState(false, "Autoria: serviço indisponível");
    return false;
  }
}

function openAuthoringDialog(reason = "", action = null) {
  if (action) pendingAuthoringAction = action;
  const dialog = $("authoringDialog");
  $("authoringReason").textContent = reason ||
    "Salvar encaixes e ações, escolher pastas e preparar recursos no Unity exige a chave do serviço local.";
  $("authoringError").hidden = true;
  $("authoringToken").value = "";
  if (!dialog.open) dialog.showModal();
  $("authoringToken").focus();
}

$("authoringButton").addEventListener("click", () => {
  if (state.authorized) {
    clearAuthoringToken();
    setAuthoringState(false);
    listDocuments().catch(() => {});
    return;
  }
  openAuthoringDialog();
});
$("toggleAuthoringToken").addEventListener("click", () => {
  const input = $("authoringToken");
  const reveal = input.type === "password";
  input.type = reveal ? "text" : "password";
  $("toggleAuthoringToken").textContent = reveal ? "Ocultar" : "Mostrar";
  $("toggleAuthoringToken").setAttribute("aria-pressed", String(reveal));
});
$("copyAuthoringCommand").addEventListener("click", async () => {
  try {
    await navigator.clipboard.writeText($("authoringCommand").textContent);
    $("copyAuthoringCommand").textContent = "Copiado";
  } catch {
    const range = document.createRange();
    range.selectNodeContents($("authoringCommand"));
    getSelection().removeAllRanges();
    getSelection().addRange(range);
    $("copyAuthoringCommand").textContent = "Selecionado · use Cmd+C";
  }
  setTimeout(() => { $("copyAuthoringCommand").textContent = "Copiar comando"; }, 2000);
});
$("cancelAuthoring").addEventListener("click", () => {
  pendingAuthoringAction = null;
  $("authoringDialog").close();
});
$("authoringForm").addEventListener("submit", async event => {
  event.preventDefault();
  const token = $("authoringToken").value.trim();
  const error = $("authoringError");
  if (!token) {
    error.textContent = "Cole a chave de autoria para continuar.";
    error.hidden = false;
    return;
  }
  $("submitAuthoring").disabled = true;
  storeAuthoringToken(token, $("rememberAuthoring").checked);
  try {
    if (!await checkAuthoring()) throw new Error("Chave recusada pelo serviço local. Confira se copiou a chave inteira do .env.studio.");
    $("authoringDialog").close();
    showError(null);
    await listDocuments().catch(() => {});
    if (state.documentId && !state.document) window.location.reload();
    const action = pendingAuthoringAction;
    pendingAuthoringAction = null;
    if (action) await action();
  } catch (failure) {
    clearAuthoringToken();
    setAuthoringState(false);
    error.textContent = failure.message;
    error.hidden = false;
  } finally {
    $("submitAuthoring").disabled = false;
  }
});
checkAuthoring();
$("activitySample").addEventListener("change", event => selectAttachment(event.target.value, ""));
$("attachmentDocument").addEventListener("focus", () => {
  if (!state.switching) listDocuments().catch(error => showError(error.message));
});
$("attachmentDocument").addEventListener("change", event => selectAttachment(state.sampleId, event.target.value));
$("exportAttachment").addEventListener("click", async () => {
  try {
    const snapshot = state.authoring.getSavedSnapshot();
    const response = await authoringFetch(documentUrl() + "/export?revision=" + encodeURIComponent(snapshot.revision));
    if (!response.ok) throw new Error((await response.json()).error);
    const url = URL.createObjectURL(await response.blob());
    const link = window.document.createElement("a");
    link.href = url;
    link.download = "freyja-attachment-" + snapshot.id + "-" + snapshot.revision + ".json";
    link.click();
    setTimeout(() => URL.revokeObjectURL(url), 1_000);
  } catch (error) {
    showError(error.message);
  }
});
$("captureClip").addEventListener("change", updateCaptureClipControls);
$("captureTime").addEventListener("input", updateCaptureAvailability);
$("captureOrigin").addEventListener("change", updateCaptureAvailability);
$("captureResolution").addEventListener("change", updateCaptureAvailability);
$("capturePreset").addEventListener("change", updateCaptureAvailability);
$("captureButton").addEventListener("click", async () => {
  try {
    $("captureButton").disabled = true;
    await captureRevision();
    showError(null);
  } catch (error) {
    $("captureStatus").textContent = error.message;
    showError(null);
  } finally {
    updateCaptureAvailability();
  }
});

window.freyjaStudio = { state, preview }; // inspeção e testes de navegador
try {
  await loadSampleDocument();
  listDocuments().catch(error => showError(error.message));
  state.authoring = createAuthoringState(state.document, { etag: state.etag });
  await restoreRecoveryDraft();
  refreshDraft();
  await loadScene();
  startPolling();
} catch (error) {
  $("loading").textContent = error.message;
  $("assetStatus").textContent = error.message;
}

if (probe118) {
  window.freyja118Probe = { sample: (times, nodePath) => times.map((t) => preview.sampleSequenceBone(t, nodePath)) };
}
