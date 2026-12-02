// Áreas do Freyja Studio (Biblioteca, Encaixe do prop, Ação) e rastreio de alterações da ação.

export const WORKSPACES = {
  library: { hash: "#biblioteca", tab: "tabLibrary", label: "Biblioteca", title: "Biblioteca do projeto" },
  attachment: { hash: "#encaixe", tab: "tabAttachment", label: "Encaixe do prop", title: "Encaixe do prop" },
  action: { hash: "#acao", tab: "tabAction", label: "Ação", title: "Composição de ação" },
};
export const WORKSPACE_ORDER = ["library", "attachment", "action"];
export const WORKSPACE_STORAGE_KEY = "freyja-studio-workspace";

export function isWorkspace(value) {
  return typeof value === "string" && Object.hasOwn(WORKSPACES, value);
}

export function workspaceFromHash(hash) {
  const normalized = String(hash || "").toLowerCase();
  return WORKSPACE_ORDER.find(name => WORKSPACES[name].hash === normalized) ?? null;
}

/** Ordem: hash válido → valor salvo → padrão (Biblioteca sem recursos prontos; Encaixe com eles). */
export function resolveWorkspace({ hash = "", stored = null, hasReadyResources = false } = {}) {
  return workspaceFromHash(hash) ?? (isWorkspace(stored) ? stored : hasReadyResources ? "attachment" : "library");
}

/** O catálogo tem ao menos uma animação e um prop prontos. */
export function hasReadyResources(items = []) {
  return items.some(item => item.type === "animation" && item.status === "ready") &&
    items.some(item => item.type === "prop" && item.status === "ready");
}

/** Representação estável do que a pessoa edita numa ação: nome e segmentos em ordem. */
export function canonicalAction(draft) {
  if (!draft) return "";
  return JSON.stringify({
    id: draft.id ?? "",
    name: (draft.name ?? "").trim(),
    segments: (draft.segments ?? []).map(segment => ({
      id: segment.id ?? "",
      clip: segment.clip ? `${segment.clip.guid}:${segment.clip.localFileId}` : "",
      durationSeconds: segment.durationSeconds ?? null,
      phase: segment.phase ?? "execute",
    })),
    repeat: draft.repeat ? { mode: draft.repeat.mode ?? "once", count: draft.repeat.count ?? null, stop: draft.repeat.stop ?? null } : null,
    prop: draft.prop ? canonicalProp(draft.prop) : null,
    // Spec 119 (v7): instâncias de prop na ordem da lista; eventos ligados à instância pelo ID.
    props: draft.props ? draft.props.map(canonicalProp) : null,
    events: (draft.events ?? []).map(event => ({
      id: event.id ?? "", type: event.type ?? "", segmentId: event.segmentId ?? "",
      propInstanceId: event.propInstanceId ?? "",
      localTimeSeconds: event.localTimeSeconds ?? null,
      clipTimeSeconds: event.clipTimeSeconds ?? null,
      toAnchor: event.toAnchor ? `${event.toAnchor.semanticId ?? ""}|${event.toAnchor.nodePath ?? ""}` : null,
    })),
  });
}

function canonicalProp(prop) {
  return {
    id: prop.id ?? "",
    asset: `${prop.asset?.guid ?? ""}:${prop.asset?.localFileId ?? ""}`,
    anchor: `${prop.anchor?.semanticId ?? ""}|${prop.anchor?.nodePath ?? ""}`,
    fit: [...(prop.fit?.localPosition ?? []), ...(prop.fit?.localRotation ?? []),
      ...(prop.fit?.localScale ?? []), ...(prop.fit?.localPivot ?? [])],
  };
}

export function isActionDirty(draft, savedSnapshot) {
  if (!draft) return false;
  if (!savedSnapshot) return (draft.segments?.length ?? 0) > 0;
  return canonicalAction(draft) !== savedSnapshot;
}

/** Próxima aba para navegação por teclado (setas, Home, End). */
export function nextWorkspaceForKey(current, key) {
  const index = WORKSPACE_ORDER.indexOf(current);
  if (key === "Home") return WORKSPACE_ORDER[0];
  if (key === "End") return WORKSPACE_ORDER.at(-1);
  if (key === "ArrowRight") return WORKSPACE_ORDER[(index + 1) % WORKSPACE_ORDER.length];
  if (key === "ArrowLeft") return WORKSPACE_ORDER[(index - 1 + WORKSPACE_ORDER.length) % WORKSPACE_ORDER.length];
  return null;
}
