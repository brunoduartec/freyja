const clone = (value) => structuredClone(value);

export class AuthoringValidationError extends Error {
  constructor(field, message) {
    super(message);
    this.name = "AuthoringValidationError";
    this.field = field;
  }
}

function vector(values, length, field, { positive = false, normalize = false } = {}) {
  if (!Array.isArray(values) || values.length !== length || values.some((value) => !Number.isFinite(value))) {
    throw new AuthoringValidationError(field, `O campo ${field} precisa conter ${length} números finitos.`);
  }
  if (positive && values.some((value) => value <= 0)) {
    throw new AuthoringValidationError(field, `O campo ${field} precisa conter valores positivos.`);
  }
  if (!normalize) return [...values];
  const magnitude = Math.hypot(...values);
  if (magnitude < 1e-8) throw new AuthoringValidationError(field, "A rotação precisa ter um quaternion não nulo.");
  return values.map((value) => value / magnitude);
}

export function validateTransform(transform) {
  if (!transform || typeof transform !== "object") {
    throw new AuthoringValidationError("transform", "A transformação do encaixe é obrigatória.");
  }
  return {
    localPosition: vector(transform.localPosition, 3, "localPosition"),
    localRotation: vector(transform.localRotation, 4, "localRotation", { normalize: true }),
    localScale: vector(transform.localScale, 3, "localScale", { positive: true }),
    localPivot: transform.localPivot === undefined ? [0, 0, 0] : vector(transform.localPivot, 3, "localPivot"),
  };
}

function transformSnapshot(document) {
  return {
    localPosition: [...document.localPosition],
    localRotation: [...document.localRotation],
    localScale: [...document.localScale],
    localPivot: [...(document.localPivot ?? [0, 0, 0])],
  };
}

function sameSnapshot(first, second) {
  return JSON.stringify(first) === JSON.stringify(second);
}

function onBase(document, base) {
  return {
    ...clone(document),
    schemaVersion: base.schemaVersion,
    id: base.id,
    revision: base.revision,
    generationId: base.generationId,
    baselineTransform: clone(base.baselineTransform),
  };
}

export class AuthoringState {
  constructor(document, { etag = null } = {}) {
    if (!document || typeof document !== "object") throw new TypeError("É necessário um documento de encaixe.");
    validateTransform(document);
    this._savedSnapshot = clone(document);
    this._draft = clone(document);
    this._etag = etag;
    this._origin = document.revision ? "saved" : "draft";
    this._undo = [];
    this._redo = [];
    this._transaction = null;
  }

  get origin() { return this._origin; }
  get etag() { return this._etag; }
  get canUndo() { return this._undo.length > 0 && !this._transaction; }
  get canRedo() { return this._redo.length > 0 && !this._transaction; }
  get isDirty() { return !sameSnapshot(this._draft, this._savedSnapshot); }

  getDraft() { return clone(this._draft); }
  getSavedSnapshot() { return clone(this._savedSnapshot); }

  acceptExternal(document, etag = null) {
    validateTransform(document);
    this._savedSnapshot = clone(document);
    this._draft = clone(document);
    this._etag = etag;
    this._origin = "saved";
    this._undo = [];
    this._redo = [];
    this._transaction = null;
  }

  rebaseOn(document, etag = null) {
    validateTransform(document);
    this._savedSnapshot = clone(document);
    this._draft = onBase(this._draft, document);
    this._undo = this._undo.map((snapshot) => onBase(snapshot, document));
    this._redo = this._redo.map((snapshot) => onBase(snapshot, document));
    this._etag = etag;
    this._origin = "saved";
    this._transaction = null;
  }

  beginEdit(label = "edit") {
    if (this._transaction) throw new Error("Já existe uma edição em andamento.");
    this._transaction = { label, before: clone(this._draft) };
  }

  updateDraft(patch) {
    if (!this._transaction) throw new Error("Inicie uma edição antes de atualizar o rascunho.");
    const changes = typeof patch === "function" ? patch(this.getDraft()) : patch;
    if (!changes || typeof changes !== "object") throw new TypeError("A edição precisa produzir um objeto.");
    const candidate = { ...this._draft, ...clone(changes) };
    const validated = validateTransform(candidate);
    candidate.localPosition = validated.localPosition;
    candidate.localScale = validated.localScale;
    candidate.localPivot = validated.localPivot;
    candidate.localRotation = Object.hasOwn(changes, "localRotation")
      ? validated.localRotation
      : [...this._draft.localRotation];
    this._draft = candidate;
  }

  replaceDraft(document) {
    if (!this._transaction) throw new Error("Inicie uma edição antes de substituir o rascunho.");
    const candidate = clone(document);
    const validated = validateTransform(candidate);
    candidate.localPosition = validated.localPosition;
    candidate.localScale = validated.localScale;
    candidate.localPivot = validated.localPivot;
    candidate.localRotation = sameSnapshot(candidate.localRotation, this._draft.localRotation)
      ? [...this._draft.localRotation]
      : [...candidate.localRotation];
    this._draft = candidate;
  }

  commitEdit() {
    if (!this._transaction) throw new Error("Não existe uma edição em andamento.");
    const before = this._transaction.before;
    this._transaction = null;
    if (sameSnapshot(before, this._draft)) return false;
    this._undo.push(before);
    this._redo = [];
    return true;
  }

  cancelEdit() {
    if (!this._transaction) return false;
    this._draft = this._transaction.before;
    this._transaction = null;
    return true;
  }

  edit(label, update) {
    this.beginEdit(label);
    try {
      const next = typeof update === "function" ? update(this.getDraft()) : update;
      this.replaceDraft(next);
      return this.commitEdit();
    } catch (error) {
      this.cancelEdit();
      throw error;
    }
  }

  resetToBaseline() {
    const baseline = this._draft.baselineTransform;
    if (!baseline) return false;
    return this.edit("reset", (draft) => ({
      ...draft,
      ...transformSnapshot(baseline),
    }));
  }

  undo() {
    if (!this.canUndo) return false;
    this._redo.push(clone(this._draft));
    this._draft = this._undo.pop();
    return true;
  }

  redo() {
    if (!this.canRedo) return false;
    this._undo.push(clone(this._draft));
    this._draft = this._redo.pop();
    return true;
  }

  markSaved(document, etag = null) {
    validateTransform(document);
    this._savedSnapshot = clone(document);
    this._draft = clone(document);
    this._etag = etag;
    this._origin = "saved";
    this._transaction = null;
  }
}

export function createAuthoringState(document, options) {
  return new AuthoringState(document, options);
}
