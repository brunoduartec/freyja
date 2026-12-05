// Tela "Pontos de interação" (spec 133, T004). Liga o estado puro (interaction-editor-state.js), a apresentação
// (interaction-editor-view.js) e a API de perfis ao preview do Studio. O preview é o PreviewScene do Composer:
// renderer, câmera, órbita e TransformControls são reaproveitados; esta tela só adiciona o grupo de referência do objeto,
// os marcadores de aproximação/uso e o marcador do NPC (separado do rig, que entra na reprodução, T005).
import * as THREE from "three";
import { PreviewScene } from "./preview-scene.js";
import { mountStudioShell } from "./studio-shell.js";
import {
  appliedRevisionOf, boundsInThree, capacityText, completePose, conflictSummary, creatableObjects, deletionBlockReason, editorStateFromProfile,
  defaultSlotPoses, facingReport, hasFullPose, keyboardCommand, markerTransform, newProfileState, parseFieldNumber, poseAfterCommand, poseFromMarker, profileBody,
  saveFailureMessage, slotRows, statusText, suggestProfileIdentity, editTargetOf, nextStepHint, actionOptions, unpublishedHelp, connectionText,
} from "./interaction-editor-view.js";
import {
  beginGesture, canRedo, canUndo, createSlot, deleteSlot, duplicateSlot, endGesture, getSelectedSlot, getStatus, isDirty,
  markApplied, markConflict, markSaved, redo, renameSlot, selectSlot, setSlotField, undo, validateEditorState, EDITOR_STATUS,
} from "./interaction-editor-state.js";
import { actionRigOf, alignmentOf, identityKey, playbackPlanOf, referenceCharacterNotice, scrubLabel } from "./interaction-playback.js";
import { applyScenePrep } from "./action-scene-prep.js";
import { visualOf, visualUrlOf } from "./interaction-visual.js";
import { makeMarker, MARKER_COLORS } from "./interaction-markers.js";
import { INTERACTION_PUBLISH_POLL_INTERVAL_MS, destinationInputError, publishBody, publishHttpStep, publishStep } from "./interaction-publish-ui-state.js";

mountStudioShell({ active: "interaction" });

const $ = (id) => document.getElementById(id);
const CREDENTIAL_KEY = "freyja-studio-authoring";
const POSE_TITLE = { approach: "Aproximação", use: "Uso (frente = seta azul)" };
const POSE_AXES = { position: ["X", "Y", "Z"], rotation: ["x", "y", "z", "w"] };
const CHIP_STATE = { [EDITOR_STATUS.DRAFT]: "draft", [EDITOR_STATUS.SAVED]: "saved", [EDITOR_STATUS.APPLIED]: "applied", [EDITOR_STATUS.PROVEN]: "proven" };

const readToken = () => {
  try { return sessionStorage.getItem(CREDENTIAL_KEY) || localStorage.getItem(CREDENTIAL_KEY) || ""; } catch { return ""; }
};

async function api(path, { method = "GET", body, ifMatch } = {}) {
  // Sem chave, as rotas de interação nem são chamadas (evita 403 no console); a tela explica como conectar.
  if (path.startsWith("/api/interaction-") && !readToken()) {
    return { ok: false, status: 403, body: { error: "Conecte a autoria (Configurações ⚙) para usar pontos de interação." } };
  }
  const headers = readToken() ? { Authorization: "Bearer " + readToken() } : {};
  if (body !== undefined) headers["Content-Type"] = "application/json";
  if (ifMatch !== undefined) headers["If-Match"] = `"${ifMatch}"`;
  try {
    const response = await fetch(path, { method, cache: "no-store", headers, body: body === undefined ? undefined : JSON.stringify(body) });
    const payload = await response.json().catch(() => ({}));
    return { ok: response.ok, status: response.status, body: payload };
  } catch {
    return { ok: false, status: 0, body: { error: "Serviço local indisponível." } };
  }
}

// Estado da tela. `editor` é o estado puro do editor (null antes de abrir ou criar um perfil).
const page = {
  sourceCatalog: null,
  interactionCatalog: null,
  profiles: [],
  editor: null,
  applyStatus: null,
  pose: "approach",
  dragging: false,
  catalogStatus: null,
  loaded: false,
  // Documentos de ação lidos da API (por id), reprodução carregada no preview e chave da malha do objeto.
  actionDocs: new Map(),
  playback: null,
  visualKey: null,
  visualRequest: 0,
};

const notice = (text, error = false) => {
  const element = $("notice");
  element.textContent = text;
  element.classList.toggle("error", error);
};

function commitEditor(next) {
  page.editor = next;
  renderAll();
}

/** Uma operação do editor como um único passo do histórico (gesto aberto e fechado). Não roda durante arrasto. */
function transact(change) {
  if (!page.editor || page.dragging) return false;
  try {
    commitEditor(endGesture(change(beginGesture(page.editor))));
    return true;
  } catch (error) {
    notice(error.message, true);
    renderAll();
    return false;
  }
}

function writePose(state, slotId, which, pose) {
  const withPosition = setSlotField(state, slotId, `${which}.position`, pose.position);
  return setSlotField(withPosition, slotId, `${which}.rotation`, pose.rotation);
}

// Preview: reaproveita o PreviewScene; grupo de referência e marcadores são deste módulo.

const preview = new PreviewScene($("viewport"), {
  onFrame: (time, duration) => onPreviewFrame(time, duration),
  onPlayingChange: () => renderPlayback(),
});
const gizmo = preview.transformControls;
const reference = new THREE.Group();
reference.name = "FreyjaInteractionObjectReference";
reference.add(new THREE.AxesHelper(0.5));
const pivot = new THREE.Mesh(new THREE.SphereGeometry(0.03, 12, 8), new THREE.MeshBasicMaterial({ color: 0xffffff }));
pivot.name = "FreyjaInteractionPivot";
const floor = new THREE.Mesh(new THREE.PlaneGeometry(2, 2),
  new THREE.MeshBasicMaterial({ color: 0x3a4a48, transparent: true, opacity: 0.35, side: THREE.DoubleSide }));
floor.rotation.x = -Math.PI / 2;
floor.position.y = 0.001;
floor.name = "FreyjaInteractionFloor";
const bounds = new THREE.Box3Helper(new THREE.Box3(), new THREE.Color(0x8fd3c7));
bounds.visible = false;
// Malha do objeto (T005b): entra no grupo de referência com o transform do catálogo; sem visual, o grupo fica vazio.
const visualGroup = new THREE.Group();
visualGroup.name = "FreyjaInteractionObjectVisual";
reference.add(pivot, floor, bounds, visualGroup);
preview.scene.add(reference);

// Marcador do NPC: separado do rig (que só entra na reprodução). Fica na pose de uso, com a mesma frente.
const npcAnchor = new THREE.Group();
npcAnchor.name = "FreyjaNpcAnchor";
npcAnchor.add(new THREE.Mesh(new THREE.CylinderGeometry(0.12, 0.12, 0.9, 12),
  new THREE.MeshBasicMaterial({ color: 0x5b6f9c, transparent: true, opacity: 0.45 })));
npcAnchor.visible = false;
reference.add(npcAnchor);

const markers = new Map();
function syncScene() {
  const live = new Set();
  const state = page.editor;
  for (const slot of state?.draft.slots ?? []) {
    for (const which of ["approach", "use"]) {
      const pose = slot[which];
      if (!hasFullPose(pose)) continue;
      const key = `${slot.slotId}/${which}`;
      let marker = markers.get(key);
      if (!marker) {
        marker = makeMarker(MARKER_COLORS[which]);
        marker.userData = { slotId: slot.slotId, pose: which };
        reference.add(marker);
        markers.set(key, marker);
      }
      live.add(key);
      marker.visible = true;
      marker.scale.setScalar(slot.slotId === state.selectedSlotId ? 1.25 : 1);
      if (!(page.dragging && gizmo.object === marker)) {
        const transform = markerTransform(pose);
        marker.position.fromArray(transform.position);
        marker.quaternion.fromArray(transform.quaternion);
      }
    }
  }
  for (const [key, marker] of markers) {
    if (!live.has(key)) {
      reference.remove(marker);
      markers.delete(key);
    }
  }
  const selected = getSelectedSlot(state ?? { selectedSlotId: null });
  const use = selected?.use;
  if (hasFullPose(use)) {
    const transform = markerTransform(use);
    npcAnchor.position.fromArray(transform.position);
    npcAnchor.quaternion.fromArray(transform.quaternion);
  }
  const box = boundsInThree(currentObjectRecord()?.bounds);
  bounds.visible = Boolean(box);
  if (box) {
    bounds.box.min.fromArray(box.min);
    bounds.box.max.fromArray(box.max);
  }
  floor.position.y = (box ? box.min[1] : 0) + 0.001;
  npcAnchor.visible = hasFullPose(use) && !page.playback;
  alignCharacter();
  syncVisual().catch((error) => setSceneNote(`A malha do objeto não carregou (${error.message}). Só bounds.`, true));
  attachGizmo();
}

function attachGizmo() {
  const marker = page.editor ? markers.get(`${page.editor.selectedSlotId}/${page.pose}`) : null;
  if (marker?.visible) gizmo.attach(marker);
  else gizmo.detach();
}

gizmo.addEventListener("dragging-changed", (event) => {
  preview.controls.enabled = !event.value;
  if (!page.editor) return;
  if (event.value) {
    page.dragging = true;
    page.editor = beginGesture(page.editor);
  } else {
    page.dragging = false;
    commitEditor(endGesture(page.editor));
  }
});

gizmo.addEventListener("objectChange", () => {
  const marker = gizmo.object;
  const state = page.editor;
  if (!state || !marker?.userData?.slotId) return;
  const pose = poseFromMarker(marker.position.toArray(), marker.quaternion.toArray());
  try {
    page.editor = writePose(state, marker.userData.slotId, marker.userData.pose, pose);
  } catch (error) {
    notice(error.message, true);
  }
  alignCharacter();
  renderPanel();
});

function resetView() {
  // Enquadra o objeto (limites do catálogo), a origem e os marcadores; sem objeto, uma vista padrão.
  const box = new THREE.Box3(new THREE.Vector3(-0.5, 0, -0.5), new THREE.Vector3(0.5, 1, 0.5));
  if (bounds.visible) box.copy(bounds.box);
  box.expandByPoint(new THREE.Vector3(0, 0, 0));
  for (const marker of markers.values()) if (marker.visible) box.expandByPoint(marker.position);
  const center = box.getCenter(new THREE.Vector3());
  const size = box.getSize(new THREE.Vector3());
  const distance = Math.max(size.x, size.y, size.z, 1) * 1.6;
  preview.controls.target.copy(center);
  preview.camera.position.set(center.x + distance * 0.7, center.y + distance * 0.55, center.z + distance);
  preview.controls.update();
}
resetView();

// Painel: campos numéricos, lista de slots, indicadores e avisos.

function buildPoseFields() {
  const container = $("poseFields");
  for (const which of ["approach", "use"]) {
    const title = document.createElement("p");
    title.className = "hint";
    title.textContent = POSE_TITLE[which];
    title.style.gridColumn = "1 / -1";
    container.append(title);
    for (const kind of ["position", "rotation"]) {
      POSE_AXES[kind].forEach((axis, index) => {
        const label = document.createElement("label");
        const span = document.createElement("span");
        span.textContent = `${kind === "position" ? "Posição" : "Rotação"} ${axis}`;
        const input = document.createElement("input");
        input.type = "text";
        input.inputMode = "decimal";
        input.autocomplete = "off";
        input.dataset.pose = which;
        input.dataset.kind = kind;
        input.dataset.index = String(index);
        input.setAttribute("aria-label", `${POSE_TITLE[which]}: ${span.textContent} (local do objeto)`);
        input.addEventListener("change", () => onPoseInput(input));
        label.append(span, input);
        container.append(label);
      });
    }
  }
}

function onPoseInput(input) {
  const slot = getSelectedSlot(page.editor ?? { draft: { slots: [] }, selectedSlotId: null });
  const value = parseFieldNumber(input.value);
  if (!slot || value === null) {
    notice("Valor numérico inválido ou nenhum slot selecionado.", true);
    renderPanel();
    return;
  }
  const { pose: which, kind } = input.dataset;
  const values = [...completePose(slot[which])[kind]];
  values[Number(input.dataset.index)] = value;
  transact((state) => setSlotField(state, slot.slotId, `${which}.${kind}`, values));
}

function applyCommand(command) {
  const slot = getSelectedSlot(page.editor ?? { draft: { slots: [] }, selectedSlotId: null });
  if (!slot) {
    notice("Selecione um slot para editar o ponto.", true);
    return;
  }
  const next = poseAfterCommand(completePose(slot[page.pose]), command);
  transact((state) => writePose(state, slot.slotId, page.pose, next));
}

function renderPoseFields() {
  const slot = getSelectedSlot(page.editor ?? { draft: { slots: [] }, selectedSlotId: null });
  for (const input of $("poseFields").querySelectorAll("input")) {
    const pose = slot?.[input.dataset.pose];
    const value = pose?.[input.dataset.kind]?.[Number(input.dataset.index)];
    input.value = value === undefined ? "" : String(Number(value.toFixed(4)));
    input.disabled = !slot;
  }
}

function renderSlotList() {
  const list = $("slotList");
  if (!page.editor) {
    list.replaceChildren();
    return;
  }
  list.replaceChildren(...slotRows(page.editor).map((row) => {
    const button = document.createElement("button");
    button.type = "button";
    button.dataset.slot = row.slotId;
    button.setAttribute("aria-current", row.selected ? "true" : "false");
    button.textContent = row.label;
    if (row.incomplete) button.append(flag("incompleto"));
    if (row.dirty) button.append(flag("alterado"));
    button.addEventListener("click", () => {
      if (page.dragging) return;
      unloadPlayback();
      commitEditor(selectSlot(page.editor, row.slotId));
      prefetchActionDoc();
    });
    const item = document.createElement("li");
    item.append(button);
    return item;
  }));
}

function flag(text) {
  const span = document.createElement("span");
  span.className = "flag";
  span.textContent = `(${text})`;
  return span;
}

function renderSelects() {
  const state = page.editor;
  const slot = getSelectedSlot(state ?? { draft: { slots: [] }, selectedSlotId: null });
  $("slotLabel").value = state && slot ? state.labels[slot.slotId] ?? slot.slotId : "";
  $("actionSelect").value = slot?.action?.id ?? "";
  for (const option of $("activitySelect").options) option.selected = Boolean(slot?.activityIds?.includes(option.value));
  for (const control of ["slotDuplicate", "slotDelete", "slotRename", "slotLabel", "actionSelect", "activitySelect", "turnUse"]) {
    $(control).disabled = !slot;
  }
  $("saveProfile").disabled = !state;
  $("publishProfile").disabled = !state || publishing;
  $("slotCreate").disabled = !state;
  renderPlayback();
}

function renderFacing() {
  const slot = getSelectedSlot(page.editor ?? { draft: { slots: [] }, selectedSlotId: null });
  const text = $("facingText");
  const alert = $("facingAlert");
  if (!slot) {
    text.textContent = "";
    alert.hidden = true;
    return;
  }
  const report = facingReport(slot, currentObjectRecord()?.bounds ?? null);
  if (!report.front) {
    text.textContent = report.note;
    alert.hidden = true;
    return;
  }
  const facing = report.front.map((value) => value.toFixed(2));
  text.textContent = `Frente do uso (Unity, +Z girado): (${facing.join(", ")}). Mesma seta do marcador azul.` +
    (report.note ? ` ${report.note}` : "");
  alert.hidden = !report.inside;
}

function renderValidation() {
  const list = $("validationList");
  if (!page.editor) {
    list.replaceChildren();
    return;
  }
  const { errors, warnings } = validateEditorState(page.editor);
  $("capacityText").textContent = capacityText(page.editor);
  const items = [
    ...errors.map((error) => ({ kind: "error", message: error.message })),
    ...warnings.map((warning) => ({ kind: "warning", message: warning.message })),
  ];
  list.replaceChildren(...items.map((item) => {
    const li = document.createElement("li");
    li.className = item.kind;
    li.textContent = item.message;
    return li;
  }));
}

function renderChips() {
  const status = page.editor ? CHIP_STATE[getStatus(page.editor)] : null;
  for (const chip of $("stateChips").children) chip.setAttribute("aria-current", chip.dataset.state === status ? "step" : "false");
  const applied = page.editor && page.applyStatus?.status === "applied" && page.applyStatus.dryRun === false
    ? `Último pedido aplicado: revisão ${page.applyStatus.revision}.` : "";
  const proven = status === "proven" ? "" : " Comprovação no Unity: sem registro no servidor (pendente).";
  $("applyStatus").textContent = page.editor ? `${statusText(page.editor)}. ${applied}${proven}`.trim() : "";
}

function renderHistory() {
  $("undo").disabled = !page.editor || !canUndo(page.editor);
  $("redo").disabled = !page.editor || !canRedo(page.editor);
}

function renderNextStep() {
  const text = nextStepHint({ hasObjects: creatableObjects(page.sourceCatalog).length > 0, editor: page.editor, playbackLoaded: Boolean(page.playback) });
  $("nextStep").textContent = text ? `Próximo passo: ${text}` : "";
  $("nextStep").hidden = !text;
}

// Id e nome sugeridos do objeto escolhido aparecem como placeholder; o que o autor digita vence.
function renderIdentitySuggestion() {
  const picked = creatableObjects(page.sourceCatalog)[Number($("objectSelect").value)];
  const suggestion = picked ? suggestProfileIdentity(picked, page.profiles) : { id: "", name: "" };
  $("profileId").placeholder = suggestion.id || "sugerido";
  $("profileName").placeholder = suggestion.name || "sugerido";
}

function renderAll() {
  renderNextStep();
  renderIdentitySuggestion();
  for (const radio of document.querySelectorAll('input[name="activePose"]')) radio.checked = radio.value === page.pose;
  renderSlotList();
  renderSelects();
  renderPoseFields();
  renderFacing();
  renderValidation();
  renderChips();
  renderHistory();
  syncScene();
  renderPanel();
}

// Panel "lite" para atualizações durante o arrasto (não recria a lista).
function renderPanel() {
  renderPoseFields();
  renderFacing();
  renderHistory();
  renderValidation();
  renderChips();
}

function currentObjectRecord() {
  // Sem rascunho aberto, o objeto escolhido em "Novo perfil" já aparece no preview (malha e limites).
  const object = page.editor?.draft.object ?? creatableObjects(page.sourceCatalog)[Number($("objectSelect").value)];
  if (!object) return null;
  return (page.sourceCatalog?.interactionObjects ?? []).find((entry) => entry.prefabGuid === object.prefabGuid && entry.fileId === object.fileId) ?? null;
}

// Ações do slot selecionado (slot.action vem de interactionCatalog.actions; a revisão é o token texto publicado).

function fillCatalogSelects() {
  // Spec 152 (T005): rótulo com o nome da ação; o id fica no tooltip e continua sendo o valor gravado no perfil.
  $("actionSelect").replaceChildren(new Option("— escolha uma ação publicada —", ""),
    ...actionOptions(page.interactionCatalog).map(({ value, label, title }) => Object.assign(new Option(label, value), { title })));
  $("actionHelp").textContent = unpublishedHelp(page.interactionCatalog);
  const capabilities = page.interactionCatalog?.activityCapabilities ?? {};
  $("activitySelect").replaceChildren(...Object.keys(capabilities).map((id) => new Option(`${id} (${capabilities[id]})`, id)));
}

function bindSlotControls() {
  $("actionSelect").addEventListener("change", (event) => {
    const slot = getSelectedSlot(page.editor ?? { draft: { slots: [] }, selectedSlotId: null });
    if (!slot) return;
    const id = event.target.value;
    const published = page.interactionCatalog?.actions?.[id];
    unloadPlayback();
    if (transact((state) => setSlotField(state, slot.slotId, "action", id ? { id, revision: String(published.revision) } : null))) {
      prefetchActionDoc();
    }
  });
  $("activitySelect").addEventListener("change", (event) => {
    const slot = getSelectedSlot(page.editor ?? { draft: { slots: [] }, selectedSlotId: null });
    if (!slot) return;
    const values = [...event.target.selectedOptions].map((option) => option.value);
    transact((state) => setSlotField(state, slot.slotId, "activityIds", values));
  });
  $("slotCreate").addEventListener("click", () => {
    if (!page.editor || page.dragging) return;
    try {
      const created = createSlot(page.editor, { label: `Assento ${page.editor.draft.slots.length + 1}` });
      const defaults = defaultSlotPoses();
      const opened = beginGesture(created);
      const poses = writePose(writePose(opened, created.selectedSlotId, "approach", defaults.approach), created.selectedSlotId, "use", defaults.use);
      commitEditor(endGesture(poses));
    } catch (error) { notice(error.message, true); }
  });
  $("slotDuplicate").addEventListener("click", () => {
    const slot = getSelectedSlot(page.editor ?? { draft: { slots: [] }, selectedSlotId: null });
    if (!slot || page.dragging) return;
    try { commitEditor(duplicateSlot(page.editor, slot.slotId)); notice("Slot duplicado com ID novo."); }
    catch (error) { notice(error.message, true); }
  });
  $("slotDelete").addEventListener("click", () => {
    const slot = getSelectedSlot(page.editor ?? { draft: { slots: [] }, selectedSlotId: null });
    if (!slot || page.dragging) return;
    const isSlotReferenced = (slotId) => Boolean(deletionBlockReason(page.editor, slotId, page.applyStatus));
    const reason = deletionBlockReason(page.editor, slot.slotId, page.applyStatus);
    if (reason) {
      notice(reason, true);
      return;
    }
    try {
      // Sem slot selecionado os campos ficam vazios: a seleção volta ao primeiro slot restante.
      const next = deleteSlot(page.editor, slot.slotId, { isSlotReferenced });
      commitEditor(selectSlot(next, next.draft.slots[0]?.slotId ?? null));
      notice("Slot excluído do rascunho.");
    }
    catch (error) { notice(error.message, true); }
  });
  $("slotRename").addEventListener("click", () => {
    const slot = getSelectedSlot(page.editor ?? { draft: { slots: [] }, selectedSlotId: null });
    if (!slot || page.dragging) return;
    try { commitEditor(renameSlot(page.editor, slot.slotId, $("slotLabel").value)); }
    catch (error) { notice(error.message, true); }
  });
  $("turnUse").addEventListener("click", () => applyCommand({ kind: "rotate", degrees: 15 }));
  $("undo").addEventListener("click", () => { if (page.editor && !page.dragging && canUndo(page.editor)) commitEditor(undo(page.editor)); });
  $("redo").addEventListener("click", () => { if (page.editor && !page.dragging && canRedo(page.editor)) commitEditor(redo(page.editor)); });
  $("resetView").addEventListener("click", resetView);
  $("loadPlayback").addEventListener("click", loadPlayback);
  $("playbackToggle").addEventListener("click", () => { if (page.playback) preview.togglePlaying(); });
  $("playbackTime").addEventListener("input", (event) => {
    if (!page.playback) return;
    preview.setPlaying(false);
    preview.seekSequence(Number(event.target.value));
  });
  $("unloadPlayback").addEventListener("click", unloadPlayback);
  $("characterSelect").addEventListener("change", renderCharacterNotice);
  $("objectSelect").addEventListener("change", () => { renderAll(); resetView(); });
  for (const radio of document.querySelectorAll('input[name="activePose"]')) {
    radio.addEventListener("change", () => {
      page.pose = radio.value;
      attachGizmo();
      renderPanel();
    });
  }
  for (const radio of document.querySelectorAll('input[name="gizmoMode"]')) {
    radio.addEventListener("change", () => preview.setTransformMode(radio.value));
  }
}

// Teclado: setas, PageUp/PageDown e R valem com o foco no viewport; Ctrl+Z e Shift+Ctrl+Z valem fora de campos de texto.

const isEditable = (element) => element instanceof HTMLElement &&
  (["INPUT", "SELECT", "TEXTAREA"].includes(element.tagName) || element.isContentEditable);

$("viewport").addEventListener("keydown", (event) => {
  if (event.ctrlKey || event.metaKey || event.altKey) return;
  const command = keyboardCommand(event.key, { shift: event.shiftKey });
  if (!command) return;
  event.preventDefault();
  applyCommand(command);
});

// Ctrl+S / Cmd+S salva pelo mesmo caminho do botão, inclusive com o foco num campo.
document.addEventListener("keydown", (event) => {
  if (!(event.ctrlKey || event.metaKey) || event.altKey || event.shiftKey || event.key.toLowerCase() !== "s") return;
  event.preventDefault();
  saveProfile().catch((error) => notice(error.message, true));
});

document.addEventListener("keydown", (event) => {
  if (isEditable(event.target)) return;
  if (!(event.ctrlKey || event.metaKey) || event.key.toLowerCase() !== "z") return;
  event.preventDefault();
  if (!page.editor || page.dragging) return;
  commitEditor(event.shiftKey ? redo(page.editor) : undo(page.editor));
});

// Reprodução (T005): a ação do slot selecionado toca no personagem alinhado ao ponto de uso. Lógica em interaction-playback.js.

const selectedSlotOrNull = () => getSelectedSlot(page.editor ?? { draft: { slots: [] }, selectedSlotId: null });
const sourceItems = () => page.sourceCatalog?.items ?? [];

async function fetchActionDoc(id) {
  const result = await api(`/api/actions/${encodeURIComponent(id)}`);
  if (!result.ok) throw new Error(result.body.error ?? `Ação indisponível (HTTP ${result.status}).`);
  page.actionDocs.set(id, result.body);
  return result.body;
}

// Lê a ação do slot (cache por id) e pré-seleciona o rig como personagem de referência quando não há escolha.
async function prefetchActionDoc() {
  const slot = selectedSlotOrNull();
  if (slot?.action && !page.actionDocs.has(slot.action.id)) {
    await fetchActionDoc(slot.action.id).catch(() => {});
  }
  const rig = actionRigOf(page.actionDocs.get(slot?.action?.id));
  if (rig && !$("characterSelect").value && [...$("characterSelect").options].some((option) => option.value === identityKey(rig))) {
    $("characterSelect").value = identityKey(rig);
  }
  renderCharacterNotice();
}

function renderCharacterNotice() {
  const slot = selectedSlotOrNull();
  const doc = slot?.action ? page.actionDocs.get(slot.action.id) : null;
  const id = $("characterSelect").value;
  const selectedModel = (page.sourceCatalog?.items ?? []).find((item) => item.type === "model" && item.id === id) ?? null;
  const text = referenceCharacterNotice({ selectedModel, actionRig: page.playback?.rig ?? actionRigOf(doc) });
  $("characterNotice").textContent = text ?? "";
  $("characterNotice").hidden = !text;
}

// Alinhamento do rig: raiz no ponto de uso do slot selecionado. Só move o personagem, nunca o perfil.
function alignCharacter() {
  const align = alignmentOf(selectedSlotOrNull());
  if (!page.playback || !preview.character || !align) return;
  preview.character.position.fromArray(align.position);
  preview.character.quaternion.fromArray(align.quaternion);
  preview.character.updateMatrixWorld(true);
}

async function loadPlayback() {
  const slot = selectedSlotOrNull();
  if (!slot) return notice("Selecione um slot para reproduzir a ação.", true);
  if (!slot.action) return notice("Escolha uma ação publicada antes de reproduzir.", true);
  if (!alignmentOf(slot)) return notice("Defina o ponto de uso (posição e rotação) antes de reproduzir.", true);
  try {
    notice("Carregando a reprodução…");
    const doc = await fetchActionDoc(slot.action.id);
    const plan = playbackPlanOf(doc, sourceItems());
    await preview.loadSequence(plan.items);
    await applyScenePrep(preview, plan.prep);
    page.playback = { slotId: slot.slotId, rig: plan.rig };
    preview.character.visible = true;
    preview.setPlaying(false);
    preview.seekSequence(0);
    $("playbackTime").max = String(preview.duration);
    $("playbackTime").value = "0";
    alignCharacter();
    const revisionNote = doc.revision !== undefined && String(doc.revision) !== slot.action.revision
      ? ` Revisão da ação (${doc.revision}) difere da gravada no perfil (${slot.action.revision}).` : "";
    notice(`Reprodução pronta: ${plan.propCount} prop(s), ${preview.duration.toFixed(2)} s.${revisionNote}`);
    syncScene();
    renderPlayback();
  } catch (error) {
    notice(error.message, true);
  }
}

// Descarrega a reprodução: o personagem sai da cena e volta o marcador do NPC. Não mexe no perfil.
function unloadPlayback() {
  if (!page.playback) return;
  preview.setPlaying(false);
  if (preview.character) preview.character.visible = false;
  preview.clearSequenceProp();
  page.playback = null;
  $("playbackTime").value = "0";
  syncScene();
  renderPlayback();
}

function onPreviewFrame(time, duration) {
  if (!page.playback) return;
  $("playbackTime").value = String(time);
  $("playbackReadout").textContent = scrubLabel(time, duration);
}

function renderPlayback() {
  const loaded = Boolean(page.playback);
  $("loadPlayback").disabled = !selectedSlotOrNull()?.action;
  $("playbackToggle").disabled = !loaded;
  $("playbackTime").disabled = !loaded;
  $("unloadPlayback").disabled = !loaded;
  $("playbackToggle").textContent = loaded && preview.playing ? "Pausar" : "Reproduzir";
  renderNextStep();
  $("playbackReadout").textContent = loaded ? scrubLabel(preview.sequenceTime, preview.duration) : "";
  renderCharacterNotice();
}

// Malha do objeto (T005b): carregada quando o catálogo traz visual.glb; sem ele, o aviso diz o que falta.
function setSceneNote(text, error = false) {
  const node = $("sceneNote");
  node.textContent = text;
  node.classList.toggle("error", error);
}

function clearVisual() {
  for (const child of [...visualGroup.children]) {
    visualGroup.remove(child);
    preview.disposeObject(child);
  }
}

async function syncVisual() {
  const record = currentObjectRecord();
  const key = record ? JSON.stringify([record.prefabGuid, record.fileId, record.visual ?? null]) : null;
  if (key === page.visualKey) return;
  page.visualKey = key;
  const request = ++page.visualRequest;
  clearVisual();
  const visual = record ? visualOf(record) : { status: "absent", reason: "Escolha um objeto para ver a malha." };
  if (visual.status !== "ok") {
    setSceneNote(visual.reason, visual.status === "invalid");
    return;
  }
  setSceneNote("Carregando a malha do objeto…");
  const gltf = await preview.loader.loadAsync(visualUrlOf(visual.glb));
  if (request !== page.visualRequest) {
    preview.disposeObject(gltf.scene);
    return;
  }
  visualGroup.add(gltf.scene);
  visualGroup.position.fromArray(visual.position);
  visualGroup.quaternion.fromArray(visual.rotation);
  setSceneNote(`Malha do objeto (${visual.glb}) no referencial do objeto: confira a frente contra a seta do uso.`);
}

// Perfis: listar, abrir, criar, salvar (If-Match) e reconciliar a aplicação no Unity.

async function refreshProfiles() {
  const result = await api("/api/interaction-profiles");
  if (!result.ok) {
    page.profiles = [];
    $("connection").textContent = result.status === 403
      ? "Autoria desconectada: a lista e o salvamento de perfis pedem a chave (Configurações ⚙)."
      : `Perfis indisponíveis: ${result.body.error ?? `HTTP ${result.status}`}`;
    $("profileSelect").replaceChildren(new Option("Conecte a autoria para listar perfis", ""));
    return;
  }
  page.profiles = result.body.items ?? [];
  $("connection").textContent = connectionText(result.body.storage);
  $("profileSelect").replaceChildren(new Option(page.profiles.length ? "Escolha um perfil" : "Nenhum perfil salvo", ""),
    ...page.profiles.map((profile) => new Option(`${profile.name ?? profile.id} (${profile.id}, rev. ${profile.revision})`, profile.id)));
}

async function refreshApplyStatus(id) {
  const result = await api(`/api/interaction-profiles/${encodeURIComponent(id)}/apply-request`);
  page.applyStatus = result.ok ? result.body : null;
  const revision = appliedRevisionOf(page.applyStatus);
  if (page.editor && revision !== null && revision === page.editor.saved.revision && !isDirty(page.editor) &&
      page.editor.status !== EDITOR_STATUS.DRAFT) {
    page.editor = markApplied(page.editor, { revision });
  }
}

function confirmDiscard() {
  return !page.editor || !isDirty(page.editor) || window.confirm("Há alterações não salvas neste perfil. Descartá-las?");
}

async function openSelectedProfile() {
  const id = $("profileSelect").value;
  if (!id || !confirmDiscard()) return;
  const result = await api(`/api/interaction-profiles/${encodeURIComponent(id)}`);
  if (!result.ok) {
    notice(saveFailureMessage(result.status, result.body), true);
    return;
  }
  page.editor = editorStateFromProfile(result.body, { catalog: page.interactionCatalog });
  unloadPlayback();
  await refreshApplyStatus(id);
  prefetchActionDoc();
  notice(`Perfil "${id}" aberto na revisão ${result.body.revision}.`);
  renderAll();
}

async function editObject() {
  const objects = creatableObjects(page.sourceCatalog);
  const picked = objects[Number($("objectSelect").value)];
  if (!picked) {
    notice("Escolha um objeto interativo exportado pelo Unity.", true);
    return;
  }
  const typedId = $("profileId").value.trim();
  const target = typedId ? { action: "create" } : editTargetOf(picked, page.profiles);
  if (target.action === "open") {
    $("profileSelect").value = target.id;
    await openSelectedProfile();
    resetView();
    return;
  }
  if (target.action === "choose") {
    notice(`Este objeto tem ${target.ids.length} perfis (${target.ids.join(", ")}). Escolha um em "Perfil salvo" e clique em "Abrir perfil".`, true);
    return;
  }
  createDraftProfile(picked, typedId);
}

function createDraftProfile(picked, typedId) {
  if (!confirmDiscard()) return;
  const suggestion = suggestProfileIdentity(picked, page.profiles);
  const id = typedId || suggestion.id;
  if (!/^[a-z0-9][a-z0-9_-]{1,63}$/.test(id)) {
    notice("Id inválido: use de 2 a 64 caracteres minúsculos, números, _ ou -.", true);
    return;
  }
  const name = $("profileName").value.trim() || (typedId ? id : suggestion.name);
  const object = { prefabGuid: picked.prefabGuid, fileId: picked.fileId, displayPath: picked.displayPath };
  try {
    page.editor = newProfileState({ id, name, object }, { catalog: page.interactionCatalog, seedSlots: picked.slots ?? [] });
  } catch (error) {
    notice(error.message, true);
    return;
  }
  page.applyStatus = null;
  unloadPlayback();
  notice(`Rascunho "${id}" criado. Defina a ação e os pontos; o primeiro salvamento registra o perfil no servidor.`);
  renderAll();
  resetView();
}

// Devolve true quando o perfil foi gravado; false quando houve erro ou conflito (a mensagem já está na tela).
async function saveProfile() {
  const state = page.editor;
  if (!state || page.dragging) return false;
  const validation = validateEditorState(state);
  if (!validation.valid) {
    notice(`Corrija antes de salvar: ${validation.errors[0].message}`, true);
    renderValidation();
    return false;
  }
  const isNew = state.serverRevision === null;
  const id = state.draft.id;
  const result = isNew
    ? await api("/api/interaction-profiles", { method: "POST", body: profileBody(state) })
    : await api(`/api/interaction-profiles/${encodeURIComponent(id)}`, { method: "PUT", body: profileBody(state), ifMatch: state.serverRevision });
  if (result.ok) {
    page.editor = markSaved(state, { document: result.body, serverRevision: result.body.revision });
    notice(`Perfil salvo na revisão ${result.body.revision}.`);
    await refreshProfiles();
    $("profileSelect").value = id;
    await refreshApplyStatus(id);
  } else if (result.status === 412 && result.body.document) {
    const serverDocument = result.body.document;
    page.editor = markConflict(state, { serverRevision: result.body.currentRevision ?? serverDocument.revision, serverDocument });
    const fields = conflictSummary(page.editor.conflict);
    notice(saveFailureMessage(412, result.body) + (fields.length ? ` Campos em conflito: ${fields.join("; ")}.` : ""), true);
  } else {
    notice(saveFailureMessage(result.status, result.body), true);
  }
  renderAll();
  return result.ok;
}

// Publicação na aba Pontos (spec 155, adendo): salva o rascunho se preciso, envia a revisão salva e acompanha o job.
// O servidor faz dry-run e aplicação no prefab de destino (registro de aplicações ou o caminho do diálogo).
let publishing = false;
const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

function showPublishStep(step) {
  notice(step.text, step.kind === "refused" || step.kind === "failed" || step.kind === "error");
  const diff = $("publishDiff");
  diff.textContent = step.diff ?? "";
  diff.hidden = !step.diff;
}

// Diálogo simples pedindo o caminho do prefab. Resolve com o caminho ou null (cancelado).
function askDestination() {
  const dialog = $("destinationDialog");
  const input = $("destinationPath");
  const error = $("destinationError");
  input.value = "";
  error.hidden = true;
  dialog.showModal();
  input.focus();
  return new Promise((resolve) => {
    const finish = (value) => {
      if (dialog.open) dialog.close();
      resolve(value);
    };
    $("destinationForm").onsubmit = (event) => {
      event.preventDefault();
      const problem = destinationInputError(input.value);
      if (problem) {
        error.textContent = problem;
        error.hidden = false;
        return;
      }
      finish(input.value.trim());
    };
    $("destinationCancel").onclick = () => finish(null);
    dialog.oncancel = () => finish(null);
  });
}

async function publishProfile() {
  if (!page.editor || publishing || page.dragging) return;
  publishing = true;
  renderSelects();
  try {
    if (isDirty(page.editor) || page.editor.serverRevision === null) {
      notice("Salvando o rascunho antes de publicar…");
      const saved = await saveProfile();
      if (!saved || !page.editor || isDirty(page.editor)) return;
    }
    const id = page.editor.draft.id;
    const revision = page.editor.serverRevision;
    const post = (destinationPath) => api(`/api/interaction-profiles/${encodeURIComponent(id)}/publish`,
      { method: "POST", body: publishBody({ revision, destinationPath }) });
    let started = await post(undefined);
    if (started.status === 422 && started.body?.code === "destination_required") {
      notice("Este perfil ainda não tem prefab de destino. Informe o caminho do prefab.");
      const destinationPath = await askDestination();
      if (!destinationPath) {
        notice("Publicação cancelada: nenhum prefab informado.");
        return;
      }
      started = await post(destinationPath);
    }
    if (!started.ok) {
      showPublishStep(publishHttpStep(started.status, started.body));
      return;
    }
    const publishId = started.body.publishId;
    for (;;) {
      const polled = await api(`/api/interaction-profiles/${encodeURIComponent(id)}/publish/${encodeURIComponent(publishId)}`);
      if (!polled.ok) {
        showPublishStep(publishHttpStep(polled.status, polled.body));
        return;
      }
      const step = publishStep(polled.body);
      if (step.kind === "wait") {
        notice(step.text);
        await sleep(INTERACTION_PUBLISH_POLL_INTERVAL_MS);
        continue;
      }
      showPublishStep(step);
      if (step.kind === "applied" || step.kind === "noop") await refreshApplyStatus(id);
      return;
    }
  } finally {
    publishing = false;
    renderAll();
  }
}

// Inicialização: catálogos e perfis; sem catálogo de interação ou objetos, a tela diz isso em vez de inventar dados.

function fillObjectSelect() {
  const objects = creatableObjects(page.sourceCatalog);
  $("objectSelect").replaceChildren(...(objects.length
    ? objects.map((object, index) => new Option(`${object.displayPath}`, String(index)))
    : [new Option("Nenhum objeto interativo no catálogo local", "")]));
  $("createProfile").disabled = objects.length === 0;
}

function fillCharacterSelect() {
  const models = (page.sourceCatalog?.items ?? []).filter((item) => item.type === "model");
  $("characterSelect").replaceChildren(new Option("Nenhum", ""),
    ...models.map((model) => new Option(model.name ?? model.id, model.id)));
}

function explainCatalog() {
  const notes = [];
  if (page.sourceCatalog?.interactionObjectsDiagnostic) notes.push(page.sourceCatalog.interactionObjectsDiagnostic);
  if (!creatableObjects(page.sourceCatalog).length) {
    notes.push("Sem objetos interativos no catálogo local (previews/source-catalog.json, seção interactionObjects). Exporte pelo Unity.");
  }
  if (page.catalogStatus === 403) {
    notes.push("Conecte a autoria para ler ações publicadas e atividades.");
  } else if (!page.interactionCatalog) {
    notes.push("Catálogo de interação ausente: ações publicadas e atividades não estão disponíveis. Exporte pelo Unity.");
  }
  $("catalogNotice").textContent = notes.join(" ");
  $("catalogNotice").hidden = notes.length === 0;
}

// Carrega catálogos e perfis. Sem chave não há requisição autenticada; ao voltar o foco à aba, recarrega se houver chave.
async function loadData() {
  const [source, interaction] = await Promise.all([api("/api/source-catalog"), api("/api/interaction-catalog")]);
  page.sourceCatalog = source.ok ? source.body : null;
  if (!source.ok) notice(`Catálogo do Studio indisponível: ${source.body.error ?? source.status}`, true);
  page.interactionCatalog = interaction.ok ? interaction.body : null;
  page.catalogStatus = interaction.status;
  fillCatalogSelects();
  fillObjectSelect();
  fillCharacterSelect();
  explainCatalog();
  await refreshProfiles();
  page.loaded = Boolean(readToken()) && interaction.status !== 403;
  renderAll();
  prefetchActionDoc();
}

$("openProfile").addEventListener("click", openSelectedProfile);
$("createProfile").addEventListener("click", () => editObject().catch((error) => notice(error.message, true)));
$("saveProfile").addEventListener("click", saveProfile);
$("publishProfile").addEventListener("click", () => publishProfile().catch((error) => notice(error.message, true)));
window.addEventListener("beforeunload", (event) => {
  if (page.editor && isDirty(page.editor)) event.preventDefault();
});
window.addEventListener("focus", () => {
  if (!page.loaded && readToken()) loadData().catch((error) => notice(error.message, true));
});

buildPoseFields();
bindSlotControls();
loadData().catch((error) => notice(error.message, true));
