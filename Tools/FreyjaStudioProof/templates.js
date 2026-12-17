import * as THREE from "three";
import { PreviewScene } from "./preview-scene.js";
import { mountStudioShell } from "./studio-shell.js";
import { applyAttachmentTransform, findNode } from "./attachment-preview.js";
import { previewTransformToUnity } from "./attachment-transform.js";
import { IDENTITY_TRANSFORM, canSave, draftFromTemplate, emptyDraft, handBone, isDirty, savePayload } from "./tool-template-state.js";
import { boneLocalToTemplate, handScaleOf, templateToFit as templateToBoneLocal } from "./template-fit.js";
import { clampTemplateScale, maxTemplateScale, propSizeReport } from "./prop-size.js";
import { mountAnimationPicker } from "./animation-picker.js";
import { categoryFromFit, composeFit, objectFromFit } from "./category-fit.js";

const $ = (id) => document.getElementById(id);
const NEW = "";
const state = { library: null, templates: [], categories: [], category: null, draft: null, saved: null, loading: 0 };
const CATEGORY = "category:";
let transformMode = "translate";
const OVERSIZE_MESSAGE = "Tamanho reduzido ao limite: o prop ficava maior que o personagem. Salve para gravar.";

const preview = new PreviewScene($("viewport"), {
  onFrame(time, duration) {
    $("timeline").max = String(Math.max(duration, 0.001));
    if (!timelineDragging) $("timeline").value = String(time);
    $("time").textContent = time.toFixed(2) + " s";
  },
  onPlayingChange(playing) {
    $("play").textContent = playing ? "❚❚" : "▶";
    $("play").setAttribute("aria-label", playing ? "Pausar" : "Reproduzir");
  },
  onContextLost() { setStatus("A prévia perdeu o contexto WebGL. Recarregue a página.", true); },
});
let timelineDragging = false;

function setStatus(message, error = false) {
  $("status").textContent = message;
  $("status").classList.toggle("error", error);
}

async function api(path, options = {}) {
  const response = await fetch(path, { cache: "no-store", ...options,
    headers: { "Content-Type": "application/json", ...(options.headers ?? {}) } });
  const body = await response.json().catch(() => ({}));
  if (!response.ok) throw Object.assign(new Error(body.error ?? `Falha (${response.status}).`), { status: response.status });
  return body;
}

/** Escala da mão em relação ao personagem (≈100 nos rigs Mixamo); o template guarda metros. */
function handScale() {
  if (!preview.boneObject || !preview.character) return 1;
  const hand = preview.boneObject.getWorldScale(preview.prop.position.clone());
  const body = preview.character.getWorldScale(preview.prop.position.clone());
  return handScaleOf(hand.x, body.x);
}

const animationById = (id) => state.library?.animations.find((item) => item.id === id);
const propById = (id) => state.library?.props.find((item) => item.id === id);

/** Maior escala de template para o prop (spec 125); Infinity quando o prop não tem medidas. */
function scaleLimit(propId = state.draft?.propId) {
  return maxTemplateScale(propById(propId)?.preparedDimensionsMeters, state.library?.referenceCharacterHeightMeters);
}

/** Escala travada no limite, ou null se já estava dentro dele. */
function limitedScale(scale, propId) {
  const limit = scaleLimit(propId);
  return Math.max(...scale) > limit + 1e-6 ? clampTemplateScale(scale, limit) : null;
}

function fillSelect(select, items, selected, label = (item) => item.name) {
  select.replaceChildren(...items.map((item) => new Option(label(item), item.id ?? item.file, false, (item.id ?? item.file) === selected)));
}

function renderTemplates() {
  const options = [{ file: NEW, name: "＋ Novo template" }, ...state.templates.filter((item) => !item.error)];
  const selected = state.category ? CATEGORY + state.category.document.id : state.draft?.file ?? NEW;
  $("templateFile").replaceChildren(
    optionGroup("Categorias (vários objetos)", state.categories.map((item) =>
      new Option(`Categoria: ${item.name}`, CATEGORY + item.id, false, CATEGORY + item.id === selected))),
    // Os gerados ficam fora da lista: são editados pela categoria.
    optionGroup("Templates avulsos (um objeto)", options.filter((item) => !item.category).map((item) =>
      new Option(item.file === NEW ? item.name : `${item.name} · ${item.prop ?? ""}`, item.file, false, item.file === selected))));
}

function optionGroup(label, options) {
  const group = Object.assign(document.createElement("optgroup"), { label });
  group.append(...options);
  return group;
}

function fillProps(selected) {
  const category = state.category?.document;
  if (!category) return fillSelect($("prop"), state.library.props, selected);
  const members = new Set(category.objects.map((item) => item.propId));
  const option = (item) => new Option(item.name, item.id, false, item.id === selected);
  $("prop").replaceChildren(
    optionGroup(`Na categoria ${category.name}`, state.library.props.filter((item) => members.has(item.id)).map(option)),
    optionGroup("Fora desta categoria", state.library.props.filter((item) => !members.has(item.id)).map(option)));
}

/** Diz na tela o que a alteração atinge e oferece o atalho para a categoria do prop. */
function renderScope() {
  const category = state.category;
  const prop = propById(state.draft.propId);
  const name = prop?.name ?? "o objeto";
  const owner = state.categories.find((item) => item.id !== category?.document.id && item.propIds.includes(state.draft.propId));
  let scope = "single", title = "Editando um template avulso", detail = `Vale só para ${name}, com esta animação.`;
  if (category && !isMember()) {
    scope = "outside";
    title = `${name} não é da categoria ${category.document.name}`;
    detail = owner ? `Para ajustar, abra a categoria ${owner.name}.` : "Para ajustar, clique em “Incluir na categoria”.";
  } else if (category) {
    const count = category.document.objects.length;
    scope = category.target;
    title = scope === "category" ? `Editando a categoria ${category.document.name} inteira` : `Editando só ${name}`;
    detail = scope === "category"
      ? `A posição na mão muda nos ${count} objetos.`
      : `Muda o ponto de pega, o giro e o tamanho deste objeto. Os outros ${count - 1} não mudam.`;
  }
  $("scope").hidden = false;
  $("scope").dataset.scope = scope;
  $("scopeTitle").textContent = title;
  $("scopeDetail").textContent = detail;
  $("scopeGo").hidden = !owner;
  $("scopeGo").dataset.category = owner?.id ?? "";
  $("scopeGo").textContent = owner ? `Abrir categoria ${owner.name}` : "";
}

// Spec 130: o seletor recebe todos os clipes do catálogo; só os prontos (state "ready") são escolhíveis.
// Catálogo antigo, sem a lista completa, usa a lista de utilizáveis.
const animationCatalog = () => state.library.catalog ?? state.library.animations.map((item) => ({ ...item, state: "ready" }));
const animationPicker = mountAnimationPicker({ root: $("animationPicker"), input: $("animation"), labelId: "animationLabel", idPrefix: "tpl-clip" });

const isMember = () => state.category?.document.objects.some((item) => item.propId === state.draft.propId);
const member = () => state.category.document.objects.find((item) => item.propId === state.draft.propId);
const dirtyNow = () => state.category
  ? JSON.stringify(state.category.document) !== state.category.saved
  : Boolean(state.draft) && isDirty(state.draft, state.saved);

/** Monta o rascunho da prévia a partir da categoria, do template e do objeto escolhidos. */
function composeDraft(propId) {
  const { document: category, templateKey } = state.category;
  const object = category.objects.find((item) => item.propId === propId);
  const template = category.templates.find((item) => item.key === templateKey);
  state.draft = { ...emptyDraft(state.library), animationId: template.animationId, propId, hand: category.hand,
    ...(object ? composeFit(category, object) : {}) };
}

async function openCategory(id, { propId, templateKey } = {}) {
  const { document: category, etag } = await api("/api/categories/" + encodeURIComponent(id));
  state.category = { document: category, etag, saved: JSON.stringify(category), target: "category",
    templateKey: templateKey ?? category.templates[0].key };
  state.saved = null;
  composeDraft(propId ?? category.objects[0].propId);
  setStatus("");
}

function renderMode() {
  const category = state.category;
  $("categoryFields").hidden = !category;
  $("membership").hidden = !category;
  $("targetField").hidden = !category || !isMember();
  $("propLabel").textContent = category ? "Objeto" : "Prop";
  $("handLabel").textContent = category ? "Mão (vale para a categoria toda)" : "Mão";
  $("save").textContent = category ? "Salvar categoria" : "Salvar";
  for (const button of document.querySelectorAll("[data-hand]")) button.disabled = Boolean(category) && !isMember();
  renderScope();
  $("nameField").hidden = Boolean(category);
  $("animationField").hidden = Boolean(category);
  // Pivô é o ponto de pega (vem do objeto); tamanho também é do objeto.
  document.querySelector('[data-mode="pivot"]').disabled = Boolean(category);
  document.querySelector('[data-mode="scale"]').disabled = category?.target === "category";
  if ((category && transformMode === "pivot") || (category?.target === "category" && transformMode === "scale")) {
    document.querySelector('[data-mode="translate"]').click();
  }
  if (!category) return;
  fillSelect($("categoryTemplate"), category.document.templates.map((item) => ({ id: item.key, name: item.label })), category.templateKey);
  for (const button of document.querySelectorAll("[data-target]")) {
    button.setAttribute("aria-checked", String(button.dataset.target === category.target));
  }
  $("categoryCount").textContent = `${category.document.objects.length} objetos`;
  $("objectName").textContent = propById(state.draft.propId)?.name ?? "";
  $("include").hidden = isMember();
  $("exclude").hidden = !isMember() || category.document.objects.length < 2;
}

function renderForm() {
  const draft = state.draft;
  $("name").value = draft.name;
  animationPicker.setItems(animationCatalog(), { selectedId: draft.animationId });
  fillProps(draft.propId);
  for (const button of document.querySelectorAll("[data-hand]")) {
    button.setAttribute("aria-checked", String(button.dataset.hand === draft.hand));
  }
  renderMode();
  renderDirty();
}

function renderDirty() {
  const dirty = dirtyNow();
  const problem = state.category ? "" : canSave(state.draft, state.library);
  $("save").disabled = Boolean(problem) || (!dirty && Boolean(state.category || state.draft.file));
  $("save").classList.toggle("dirty", dirty);
  $("save").title = problem;
  const d = state.draft;
  const fmt = (values) => values.map((value) => value.toFixed(3)).join(", ");
  $("values").innerHTML = "";
  for (const [label, value] of [["Arquivo", state.category ? `${state.category.document.id}.toolcategory` : d.file ?? "(novo)"], ["Posição", fmt(d.localPosition)],
    ["Rotação (quat.)", fmt(d.localRotation)], ["Tamanho", fmt(d.localScale)], ["Pivot", fmt(d.localPivot ?? [0, 0, 0])],
    ["Tamanho do prop", propSizeText()]]) {
    $("values").append(Object.assign(document.createElement("dt"), { textContent: label }),
      Object.assign(document.createElement("dd"), { textContent: value }));
  }
}

/** "62 cm · 35% da altura do Ivo" para o rascunho atual, ou "—" sem medidas. */
function propSizeText() {
  const prop = propById(state.draft.propId);
  const height = state.library?.referenceCharacterHeightMeters;
  if (!prop?.preparedDimensionsMeters || !(height > 0)) return "—";
  const report = propSizeReport(prop.preparedDimensionsMeters, state.draft.localScale, height);
  return `${Math.round(report.meters * 100)} cm · ${Math.round(report.percent)}% da altura do Ivo`;
}

/** Carrega a combinação animação + prop do rascunho na prévia e prende o prop na mão. */
async function syncPreview({ keepTime = true } = {}) {
  const animation = animationById(state.draft.animationId);
  const prop = propById(state.draft.propId);
  if (!animation || !prop) return;
  const token = ++state.loading;
  $("loading").hidden = false;
  const time = keepTime ? preview.time : 0;
  try {
    const reloaded = await preview.loadAssets({ previewPath: animation.previewPath }, { previewPath: prop.previewPath });
    if (token !== state.loading) return;
    if (reloaded || preview.clip?.id !== animation.id) {
      preview.selectClip(animation, animation.loop);
      preview.seek(reloaded ? 0 : Math.min(time, preview.duration));
    }
    const bone = handBone(animation, state.draft.hand);
    preview.setBone(findNode(preview.character, bone?.nodePath));
    applyAttachmentTransform(preview, { ...templateToBoneLocal(state.draft, handScale()), localPivot: state.draft.localPivot ?? [0, 0, 0] });
    // Prop fora da categoria não tem ponto de pega: só dá para incluir.
    preview.setTransformControlsEnabled(!state.category || isMember());
    if (reloaded) frame("context");
  } catch (error) {
    setStatus("Não foi possível montar a prévia: " + error.message, true);
  } finally {
    if (token === state.loading) $("loading").hidden = true;
  }
}

async function openTemplate(file) {
  if (state.draft && dirtyNow() && !confirm("Há alterações não salvas. Descartar?")) {
    renderTemplates();
    return;
  }
  const generated = state.templates.find((item) => item.file === file)?.category;
  state.category = null;
  if (file.startsWith(CATEGORY)) {
    await openCategory(file.slice(CATEGORY.length));
  } else if (generated) {
    // Template gerado aberto por link: cai na categoria, no mesmo objeto.
    const { document: template } = await api("/api/templates/" + encodeURIComponent(file));
    const { document: category } = await api("/api/categories/" + encodeURIComponent(generated));
    await openCategory(generated, { propId: template.propId,
      templateKey: category.templates.find((item) => item.animationId === template.animationId)?.key });
  } else if (file === NEW) {
    const previous = state.draft;
    state.draft = emptyDraft(state.library);
    if (previous) Object.assign(state.draft, { animationId: previous.animationId, propId: previous.propId, hand: previous.hand });
    const limited = limitedScale(state.draft.localScale, state.draft.propId);
    if (limited) state.draft.localScale = limited;
    state.saved = null;
    setStatus(limited ? OVERSIZE_MESSAGE : "", Boolean(limited));
  } else {
    const { document: template, etag } = await api("/api/templates/" + encodeURIComponent(file));
    state.draft = draftFromTemplate(file, etag, template);
    state.saved = structuredClone(state.draft);
    // Template antigo acima do limite: trava no rascunho, mas o salvo fica igual para aparecer como alterado.
    const limited = limitedScale(state.draft.localScale, state.draft.propId);
    if (limited) state.draft.localScale = limited;
    const missing = [!animationById(template.animationId) && `animação ${template.animation?.name}`,
      !propById(template.propId) && `prop ${template.prop?.name}`].filter(Boolean);
    if (limited) setStatus(OVERSIZE_MESSAGE, true);
    else setStatus(missing.length ? `Fora das pastas de ferramentas: ${missing.join(" e ")}.` : `Aberto: ${file}`, missing.length > 0);
  }
  renderTemplates();
  renderForm();
  await syncPreview({ keepTime: false });
}

async function saveCategory() {
  const category = state.category;
  $("save").disabled = true;
  try {
    const result = await api("/api/categories/" + category.document.id,
      { method: "PUT", body: JSON.stringify(category.document), headers: { "If-Match": category.etag } });
    Object.assign(category, { document: result.document, etag: result.etag, saved: JSON.stringify(result.document) });
    state.templates = (await api("/api/templates")).templates;
    state.categories = (await api("/api/categories")).categories;
    renderTemplates();
    renderForm();
    setStatus(`Categoria salva: ${result.generated.length} templates atualizados.`);
  } catch (error) {
    setStatus(error.message, true);
    renderDirty();
  }
}

async function save() {
  if (state.category) return saveCategory();
  const problem = canSave(state.draft, state.library);
  if (problem) return setStatus(problem, true);
  $("save").disabled = true;
  try {
    const body = JSON.stringify(savePayload(state.draft));
    const result = state.draft.file
      ? await api("/api/templates/" + encodeURIComponent(state.draft.file), { method: "PUT", body, headers: { "If-Match": state.draft.etag } })
      : await api("/api/templates", { method: "POST", body });
    state.draft = draftFromTemplate(result.file, result.etag, result.document);
    state.saved = structuredClone(state.draft);
    state.templates = (await api("/api/templates")).templates;
    renderTemplates();
    renderForm();
    setStatus(`Salvo em Assets/_Project/Studio/Templates/${result.file}. O Unity importa sozinho como ToolUseTemplate.`);
  } catch (error) {
    setStatus(error.message, true);
    renderDirty();
  }
}

function updateDraft(patch, { preview: refresh = false } = {}) {
  Object.assign(state.draft, patch);
  if (state.category && isMember()) {
    const { document: category, target } = state.category;
    if (patch.localPosition || patch.localRotation || patch.localScale) {
      if (target === "category") Object.assign(category, categoryFromFit(state.draft, member()));
      else Object.assign(member(), objectFromFit(state.draft, category));
      // O pivô da prévia só muda ao soltar a alça (composeDraft): trocar no meio do arraste desalinharia a conta.
    }
  }
  renderDirty();
  if (refresh) syncPreview();
}

// Alças de transformação → rascunho em coordenadas Unity.
const controls = preview.transformControls;
controls.addEventListener("objectChange", () => {
  if (!preview.prop) return;
  for (const axis of ["x", "y", "z"]) preview.prop.scale[axis] = Math.max(preview.prop.scale[axis], 0.001);
  if (controls.mode === "scale" && scaleAtDragStart) {
    // Tamanho é sempre proporcional: o template guarda um multiplicador uniforme.
    const ratios = ["x", "y", "z"].map((axis) => preview.prop.scale[axis] / scaleAtDragStart[axis]);
    const ratio = ratios.reduce((best, value) => (Math.abs(value - 1) > Math.abs(best - 1) ? value : best), 1);
    preview.prop.scale.copy(scaleAtDragStart).multiplyScalar(Math.max(ratio, 0.001));
  }
  // Ajuste de pivô (port do app.js): o deslocamento do prop vira pivô no referencial do prop, em Unity.
  let localPivot = state.draft.localPivot ?? [0, 0, 0];
  if (transformMode === "pivot" && pivotDragStart) {
    const localDelta = preview.prop.position.clone().sub(pivotDragStart.position)
      .applyQuaternion(preview.prop.quaternion.clone().invert()).divide(preview.prop.scale);
    const pivotPreview = new THREE.Vector3(...pivotDragStart.pivotPreview).add(localDelta);
    localPivot = [-pivotPreview.x, pivotPreview.y, pivotPreview.z];
    preview.setPivot(pivotPreview.toArray());
    updateDraft({ localPivot });
  }
  const transform = previewTransformToUnity(preview.prop.position, preview.prop.quaternion, preview.prop.scale, localPivot);
  const next = boneLocalToTemplate({ localPosition: transform.position, localRotation: transform.quaternion, localScale: transform.scale, localPivot }, handScale());
  // Arrastar o pivô não muda o tamanho: pula o limite do spec 125.
  if (transformMode === "pivot" && pivotDragStart) return updateDraft(next);
  // Spec 125: o gizmo não pode passar do limite; trava o rascunho e reaplica a prévia.
  const limited = limitedScale(next.localScale, state.draft.propId);
  if (!limited) return updateDraft(next);
  next.localScale = limited;
  updateDraft(next);
  applyAttachmentTransform(preview, { ...templateToBoneLocal(state.draft, handScale()), localPivot: state.draft.localPivot ?? [0, 0, 0] });
  setStatus("Tamanho limitado: o prop não pode ficar maior que o personagem.", true);
});
let scaleAtDragStart = null;
let pivotDragStart = null;
controls.addEventListener("dragging-changed", (event) => {
  preview.controls.enabled = !event.value;
  if (event.value) {
    scaleAtDragStart = preview.prop?.scale.clone() ?? null;
    pivotDragStart = preview.prop ? { position: preview.prop.position.clone(), pivotPreview: preview.localPivot.toArray() } : null;
    preview.beginTransformDrag();
  } else {
    scaleAtDragStart = null;
    pivotDragStart = null;
    preview.endTransformDrag();
    if (state.category && isMember()) { composeDraft(state.draft.propId); renderDirty(); syncPreview(); }
  }
});

for (const button of document.querySelectorAll("[data-mode]")) {
  button.addEventListener("click", () => {
    transformMode = button.dataset.mode;
    preview.setTransformMode(button.dataset.mode);
    for (const other of document.querySelectorAll("[data-mode]")) other.setAttribute("aria-pressed", String(other === button));
  });
}
for (const button of document.querySelectorAll("[data-hand]")) {
  button.addEventListener("click", () => {
    if (state.category) {
      state.category.document.hand = button.dataset.hand;
      composeDraft(state.draft.propId);
      syncPreview();
    } else updateDraft({ hand: button.dataset.hand }, { preview: true });
    renderForm();
  });
}
let viewAngle = "perspective";
function showViewAngle() {
  for (const button of document.querySelectorAll("[data-view]")) button.setAttribute("aria-checked", String(button.dataset.view === viewAngle));
}
/** Enquadra a mão ou o corpo mantendo a vista escolhida. */
function frame(preset) {
  preview.setViewPreset(preset);
  preview.setViewAngle(viewAngle);
}
for (const button of document.querySelectorAll("[data-view]")) {
  button.addEventListener("click", () => { viewAngle = button.dataset.view; preview.setViewAngle(viewAngle); showViewAngle(); });
}
preview.controls.addEventListener("end", () => {
  if (preview.releaseViewAngle()) { viewAngle = "perspective"; showViewAngle(); }
});
$("viewHand").addEventListener("click", () => frame("detail"));
$("viewBody").addEventListener("click", () => frame("context"));
$("play").addEventListener("click", () => preview.togglePlaying());
$("timeline").addEventListener("input", () => { timelineDragging = true; preview.setPlaying(false); preview.seek(Number($("timeline").value)); });
$("timeline").addEventListener("change", () => { timelineDragging = false; });
$("name").addEventListener("input", () => updateDraft({ name: $("name").value }));
$("animation").addEventListener("change", () => updateDraft({ animationId: $("animation").value }, { preview: true }));
$("prop").addEventListener("change", () => {
  const propId = $("prop").value;
  if (state.category) {
    composeDraft(propId);
    renderForm();
    setStatus("");
    syncPreview();
    return;
  }
  const limited = limitedScale(state.draft.localScale, propId);
  updateDraft({ propId, ...(limited ? { localScale: limited } : {}) }, { preview: true });
  if (limited) setStatus(OVERSIZE_MESSAGE, true);
});
$("templateFile").addEventListener("change", () => openTemplate($("templateFile").value).catch((error) => setStatus(error.message, true)));
$("categoryTemplate").addEventListener("change", () => {
  state.category.templateKey = $("categoryTemplate").value;
  composeDraft(state.draft.propId);
  renderForm();
  syncPreview({ keepTime: false });
});
for (const button of document.querySelectorAll("[data-target]")) {
  button.addEventListener("click", () => { state.category.target = button.dataset.target; renderForm(); });
}
/** Ponto de pega inicial: centro do topo da malha (ou o meio), em coordenadas do prop (Unity). */
function topCenter() {
  const root = preview.prop, box = new THREE.Box3();
  root.updateWorldMatrix(true, true);
  const inverse = root.matrixWorld.clone().invert();
  root.traverse((node) => {
    if (!node.isMesh) return;
    node.geometry.computeBoundingBox();
    box.union(node.geometry.boundingBox.clone().applyMatrix4(inverse.clone().multiply(node.matrixWorld)));
  });
  // O modelo fica deslocado por -pivô dentro do contêiner; soma de volta.
  const [px, py, pz] = preview.localPivot.toArray();
  const center = box.getCenter(new THREE.Vector3());
  // Na categoria "item" a mão envolve o corpo do objeto: o ponto é o meio, não o topo.
  const height = state.category.document.id === "item" ? center.y : box.max.y;
  return [-(center.x + px), height + py, center.z + pz].map((value) => Math.round(value * 1e6) / 1e6);
}
$("include").addEventListener("click", () => {
  const prop = propById(state.draft.propId);
  state.category.document.objects.push({ propId: prop.id, label: prop.name.slice(0, 30), point: topCenter(), rotation: [0, 0, 0, 1], scale: 1 });
  composeDraft(prop.id);
  renderForm();
  syncPreview();
  setStatus("Incluído. Marque o ponto de pega em “Só um objeto” e salve.");
});
$("exclude").addEventListener("click", () => {
  const objects = state.category.document.objects;
  objects.splice(objects.indexOf(member()), 1);
  composeDraft(objects[0].propId);
  renderForm();
  syncPreview();
});
$("reset").addEventListener("click", () => {
  if (state.category) {
    state.category.document = JSON.parse(state.category.saved);
    composeDraft(isMember() ? state.draft.propId : state.category.document.objects[0].propId);
    renderForm();
    syncPreview();
    return;
  }
  const base = state.saved ?? IDENTITY_TRANSFORM;
  updateDraft(structuredClone({ localPosition: base.localPosition, localRotation: base.localRotation, localScale: base.localScale, localPivot: base.localPivot ?? [0, 0, 0] }), { preview: true });
});
$("save").addEventListener("click", save);
$("scopeGo").addEventListener("click", () => {
  const propId = state.draft.propId;
  if (dirtyNow() && !confirm("Há alterações não salvas. Descartar?")) return;
  openCategory($("scopeGo").dataset.category, { propId })
    .then(() => { renderTemplates(); renderForm(); return syncPreview({ keepTime: false }); })
    .catch((error) => setStatus(error.message, true));
});
window.addEventListener("beforeunload", (event) => {
  if (dirtyNow()) event.preventDefault();
});

async function start() {
  try {
    const [library, templates, categories] = await Promise.all([api("/api/tools"), api("/api/templates"), api("/api/categories")]);
    state.categories = categories.categories;
    state.library = library;
    state.templates = templates.templates;
    $("folders").textContent = `Animações: ${library.folders.animations} · Props: ${library.folders.props} · Templates: ${templates.folder}`;
    if (!library.animations.length || !library.props.length) {
      $("loading").textContent = "Nenhuma animação ou prop pronto. No Unity: Freyja › Studio › Preparar ferramentas para o Studio.";
      return;
    }
    if (library.pending.length) setStatus(`${library.pending.length} item(ns) ainda não preparados no Unity.`, true);
    const requested = new URLSearchParams(location.search).get("template");
    const known = templates.templates.some((item) => item.file === requested) ||
      state.categories.some((item) => CATEGORY + item.id === requested);
    await openTemplate(known ? requested : NEW);
  } catch (error) {
    $("loading").textContent = error.message;
  }
}

mountStudioShell({ active: "template" });
// Depois de preparar itens pelo painel, recarrega as listas mantendo o rascunho atual.
window.addEventListener("studio:catalog-updated", async () => {
  try {
    state.library = await api("/api/tools");
    renderForm();
    await syncPreview();
  } catch (error) { setStatus(error.message, true); }
});

window.freyjaTemplates = { state, preview };
start();
