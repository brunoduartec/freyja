// Estado derivado da "Biblioteca do projeto": perfis de personagem, animações por modelo e estado de cada pasta.

export const SOURCE_FOLDER_CATEGORIES = ["models", "animations", "props", "animationOutput", "propOutput"];
const ORIGIN_TYPES = { models: "model", animations: "animation", props: "prop" };

export function identityKey(identity) {
  return identity?.guid && identity?.localFileId !== undefined && identity?.localFileId !== null
    ? `${identity.guid}:${identity.localFileId}`.toLowerCase() : "";
}

function profileKey(characterIdentity, rigSignature) {
  return `${characterIdentity}|${(rigSignature || "").toLowerCase()}`;
}

/**
 * Perfis disponíveis, em ordem de preferência de origem: modelos preparados, personagens usados por
 * animações prontas e, por último, o personagem da amostra ativa.
 */
export function sourceCharacterProfiles(items = [], activeCharacter = null) {
  const profiles = new Map();
  const add = (profile) => {
    const existing = profiles.get(profile.id);
    if (!existing) profiles.set(profile.id, profile);
    else if (!existing.path && profile.path) profiles.set(profile.id, { ...existing, path: profile.path });
  };
  for (const item of items.filter(value => value.type === "model" && value.status === "ready")) {
    const characterIdentity = identityKey(item.character) || identityKey(item.sourceAsset) || String(item.id || "").toLowerCase();
    if (!characterIdentity) continue;
    add({ id: profileKey(characterIdentity, item.rigSignature), characterIdentity, source: "model",
      name: item.characterName || item.name || "Modelo preparado", path: item.characterPath || item.path || "",
      rigSignature: item.rigSignature || "", heightMeters: item.heightMeters });
  }
  for (const item of items.filter(value => value.type === "animation")) {
    const characterIdentity = identityKey(item.character);
    if (!characterIdentity) continue;
    add({ id: profileKey(characterIdentity, item.rigSignature), characterIdentity, source: "animation",
      name: item.characterName || "Personagem preparado", path: item.characterPath || "", rigSignature: item.rigSignature || "" });
  }
  const activeIdentity = identityKey(activeCharacter?.sourceAsset);
  if (activeIdentity) {
    add({ id: profileKey(activeIdentity, activeCharacter.rigSignature), characterIdentity: activeIdentity, source: "sample",
      name: activeCharacter.name || "Amostra ativa", path: activeCharacter.sourceAssetPath || "Perfil da amostra ativa",
      rigSignature: activeCharacter.rigSignature || "" });
  }
  return [...profiles.values()].sort((a, b) => a.name.localeCompare(b.name, "pt-BR") || a.path.localeCompare(b.path, "pt-BR"));
}

export function animationMatchesProfile(item, profile) {
  return Boolean(item && profile && identityKey(item.character) === profile.characterIdentity &&
    (!profile.rigSignature || !item.rigSignature || item.rigSignature === profile.rigSignature));
}

/** Separa animações prontas para o perfil das que estão prontas para outro modelo. */
export function animationsForProfile(items = [], profile = null) {
  const ready = items.filter(item => item.type === "animation" && item.status === "ready");
  if (!profile) return { compatible: [], otherModel: ready };
  return {
    compatible: ready.filter(item => animationMatchesProfile(item, profile)),
    otherModel: ready.filter(item => !animationMatchesProfile(item, profile)),
  };
}

/** Estado exibido em cada linha de pasta (origens e saídas). */
export function folderRowState(category, folder, items = []) {
  const type = ORIGIN_TYPES[category];
  if (!folder?.path) return { state: "unselected", text: type ? "Escolha uma pasta para listar os recursos." : "Escolha onde gravar o catálogo preparado." };
  if ((category === "models" || category === "props") && folder.path === "Assets") {
    return { state: "invalid", text: `A raiz Assets é ampla demais para ${category === "models" ? "modelos" : "props"}; escolha uma subpasta dedicada.` };
  }
  if (folder.diagnostic && !/nenhum recurso/i.test(folder.diagnostic)) return { state: "invalid", text: folder.diagnostic };
  if (!type) return { state: "selected", text: "Destino configurado" };
  const found = items.filter(item => item.type === type);
  if (!found.length) return { state: "selected-empty", text: emptyText(type) };
  const ready = found.filter(item => item.status === "ready").length;
  return { state: "selected-with-items", count: found.length,
    text: `${found.length} encontrado${found.length === 1 ? "" : "s"} · ${ready} pronto${ready === 1 ? "" : "s"}` };
}

function emptyText(type) {
  if (type === "model") return "Vazia · nenhum personagem humanoide encontrado";
  if (type === "animation") return "Vazia · nenhum clip de animação encontrado";
  return "Vazia · nenhum prop encontrado";
}

/** Corpo do pedido de preparação; animações exigem um perfil (modelo) escolhido. */
export function buildPreparationRequest(selectedItems, profile) {
  const items = selectedItems.map(item => ({ id: item.id, type: item.type }));
  const needsCharacter = items.some(item => item.type === "animation");
  if (needsCharacter && !profile?.characterIdentity) {
    throw new Error("Escolha o modelo do personagem antes de preparar animações.");
  }
  return needsCharacter ? { items, characterId: profile.characterIdentity } : { items };
}
