// Compatibilidade de uma ação com o catálogo atual (spec 131). Função pura: o servidor (API, MCP, captura,
// exportação, importação, obsolescência) e a UI usam o mesmo predicado; o importador do Unity tem espelho em C#.
// A ação não é reescrita: a geração gravada continua a mesma e só muda o que o predicado aceita.
import { isGotoSegment } from "./action-goto.js";

export const DURATION_TOLERANCE_SECONDS = 1e-4;

const compatible = () => ({ compatible: true, reason: null, field: null });
const incompatible = (field, reason) => ({ compatible: false, reason, field });

const seconds = (value) => `${Number(Number(value).toFixed(3))} s`;

function findItem(catalog, type, identity) {
  if (!identity) return undefined;
  const id = identity.guid + ":" + identity.localFileId;
  return catalog.items.find(item => item?.type === type && item.id === id);
}

function sameSourceAsset(item, identity) {
  return item.sourceAsset?.guid === identity.guid && item.sourceAsset?.localFileId === identity.localFileId;
}

// Mesma geração: nada mudou. Geração diferente: a ação segue válida se o rig, os clipes e os props
// que ela usa continuam no catálogo com a mesma identidade e o que a ação exige deles.
// Limite: a ação não guarda a duração-base do clipe nem o loop do catálogo; na v5 o trecho (clipOut) precisa
// caber na duração atual, e o loop precisa ser uma combinação que a ação aceita (v5, fase Execução).
export function catalogCompatibility(action, catalog) {
  if (!catalog || !Array.isArray(catalog.items)) {
    return incompatible("catalogGenerationId", "Catálogo indisponível: não é possível conferir a compatibilidade da ação.");
  }
  if (catalog.generationId === action.catalogGenerationId) return compatible();

  const rigItem = findItem(catalog, "model", action.rig);
  if (!rigItem) return incompatible("rig", "O rig da ação não existe mais no catálogo atual.");
  if (rigItem.rigSignature !== action.rig.signature) {
    return incompatible("rig", "O rig mudou desde a gravação da ação (assinatura diferente).");
  }

  const v5 = action.schemaVersion >= 5;
  for (const [index, segment] of action.segments.entries()) {
    if (isGotoSegment(segment)) continue;
    const n = index + 1;
    const field = `segments[${index}].clip`;
    const item = findItem(catalog, "animation", segment.clip);
    if (!item || !sameSourceAsset(item, segment.clip)) return incompatible(field, `Clipe do segmento ${n} não existe mais no catálogo atual.`);
    if (item.status !== "ready") return incompatible(field, `Clipe do segmento ${n} não está pronto no catálogo atual.`);
    if (item.rigSignature !== action.rig.signature || item.character?.guid !== action.rig.guid ||
        item.character?.localFileId !== action.rig.localFileId) {
      return incompatible(field, `Clipe do segmento ${n} pertence a outro rig.`);
    }
    if (!Number.isFinite(item.durationSeconds)) return incompatible(field, `Clipe do segmento ${n} está sem duração no catálogo.`);
    if (v5) {
      if (segment.clipOut > item.durationSeconds + DURATION_TOLERANCE_SECONDS) {
        return incompatible(`segments[${index}].clipOut`, `Clipe do segmento ${n} ficou menor: o trecho termina em ${seconds(segment.clipOut)} e o clipe tem ${seconds(item.durationSeconds)}.`);
      }
    } else if (Math.abs(item.durationSeconds - segment.durationSeconds) > DURATION_TOLERANCE_SECONDS) {
      return incompatible(`segments[${index}].durationSeconds`, `Clipe do segmento ${n} mudou de duração (${seconds(segment.durationSeconds)} → ${seconds(item.durationSeconds)}).`);
    }
    if (item.loop === true && !(v5 && segment.phase === "execute")) {
      return incompatible(field, `Clipe do segmento ${n} está em loop, que esta versão ou fase da ação não aceita.`);
    }
  }

  const v7 = action.schemaVersion >= 7;
  const instances = v7 ? action.props ?? [] : action.prop ? [action.prop] : [];
  for (const [index, instance] of instances.entries()) {
    const field = v7 ? `props[${index}].asset` : "prop.asset";
    const prop = findItem(catalog, "prop", instance.asset);
    if (!prop || prop.status !== "ready" || !sameSourceAsset(prop, instance.asset)) {
      return incompatible(field, v7 ? `Prop da instância ${index + 1} não existe mais ou não está pronto no catálogo atual.`
        : "O prop da ação não existe mais ou não está pronto no catálogo atual.");
    }
  }
  return compatible();
}
