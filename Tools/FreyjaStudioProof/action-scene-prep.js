// Preparação de cena compartilhada (spec 133, FR-006): trecho e velocidade (spec 118), ciclo (spec 114),
// props (spec 119) e deslocamento "Ir até" (spec 128) de uma ação. Usada pelo playback do Composer, pela página de
// captura (capture-preview.js) e, depois, pelo editor de pontos. Browser-safe: sem node:* e sem DOM.
//
// Parte derivada do documento: timing, ciclo e props (trechos de eventos, durações efetivas).
// Parte que depende do catálogo (itens de clip e previewPath do prop): vem do chamador, que a resolve no seu contexto.
import { isGotoSegment } from "./action-goto.js";
import { normalizeTimingDocument } from "./action-timing-state.js";
import { propInstancesOf } from "./template-action.js";

const isV5Plus = (doc) => doc?.schemaVersion >= 5;

// Ciclo de vida (spec 114): ação v4+ ou v1–v3 que o autor editou em fases/repetição.
export function wantsLifecycle(doc) {
  return Boolean(doc) && (doc.schemaVersion >= 4 || doc.lifecycleEdited === true);
}

// Trecho e velocidade por segmento (spec 118). v1–v4 tocam o clip inteiro (null); goto vira null.
export function sequenceTimingsOf(doc) {
  if (!isV5Plus(doc)) return null;
  return doc.segments.map((segment) => (isGotoSegment(segment) ? null : { speed: segment.speed, clipIn: segment.clipIn, clipOut: segment.clipOut }));
}

// Itens da sequência para `PreviewScene.loadSequence`: deslocamento não tem clip; clip vem de `clipItemOf(segment, index)`.
export function sequenceItemsOf(doc, clipItemOf) {
  return doc.segments.map((segment, index) => (isGotoSegment(segment)
    ? { gotoStep: true, id: segment.id, previewSeconds: segment.previewSeconds }
    : clipItemOf(segment, index)));
}

// Documento do ciclo: v5+ usa a duração efetiva (trecho e velocidade) e os eventos em tempo local.
// Falha de validação: com `onTimingError` o ciclo segue com os segmentos crus (comportamento do Composer);
// sem ele, o erro sobe ao chamador.
export function lifecycleDocumentFor(doc, { onTimingError } = {}) {
  let segments = doc.segments;
  let events = doc.events ?? [];
  if (isV5Plus(doc)) {
    try { const timed = normalizeTimingDocument(doc); segments = timed.segments; events = timed.events; }
    catch (error) { if (!onTimingError) throw error; onTimingError(error); }
  }
  return {
    schemaVersion: doc.schemaVersion,
    segments: segments.map((segment) => (isGotoSegment(segment)
      // Deslocamento: intervalo de prévia, sem clip (spec 128).
      ? { id: segment.id, kind: "goto", phase: segment.phase ?? "execute", previewSeconds: segment.previewSeconds, durationSeconds: segment.previewSeconds }
      : {
        id: segment.id, durationSeconds: segment.durationSeconds, phase: segment.phase ?? "execute",
        ...(isV5Plus(doc) ? { speed: segment.speed, clipIn: segment.clipIn, clipOut: segment.clipOut, transitionIn: segment.transitionIn } : {}),
      })),
    events,
    repeat: doc.repeat ?? { mode: "once", count: null, stop: null },
  };
}

// Um plano por instância de prop (v7; v3–v6 têm uma). `previewPathOf(instance, index)` resolve a prévia no catálogo.
// Sem instância, devolve null (limpa o prop da prévia).
export function propPlansOf(doc, previewPathOf) {
  const instances = propInstancesOf(doc);
  if (!instances.length) return null;
  const timed = isV5Plus(doc) ? normalizeTimingDocument(doc) : doc;
  return instances.map((instance, index) => ({
    instanceId: instance.id,
    previewPath: previewPathOf(instance, index),
    fit: instance.fit,
    anchor: instance.anchor,
    segments: timed.segments.map((segment) => ({ id: segment.id, durationSeconds: segment.durationSeconds })),
    events: (timed.events ?? []).filter((event) => (event.propInstanceId ?? instance.id) === instance.id),
  }));
}

// Preparação completa para a prévia. Cada parte é derivada do documento, a menos que o chamador a informe
// (`items`, `timings`, `propPlans`: já resolvidos no catálogo do servidor, por exemplo). Ordem de aplicação: ver applyScenePrep.
export function scenePrepOf(doc, options = {}) {
  const { clipItemOf, propPreviewPathOf, iterationLimit, onTimingError } = options;
  const pick = (value, derive) => (value !== undefined ? value : derive());
  return {
    items: pick(options.items, () => (clipItemOf ? sequenceItemsOf(doc, clipItemOf) : null)),
    timings: pick(options.timings, () => sequenceTimingsOf(doc)),
    lifecycle: wantsLifecycle(doc) ? { document: lifecycleDocumentFor(doc, { onTimingError }), iterationLimit: iterationLimit ?? undefined } : null,
    propPlans: pick(options.propPlans, () => (propPreviewPathOf ? propPlansOf(doc, propPreviewPathOf) : null)),
  };
}

// Aplica a preparação num PreviewScene já carregado com `prep.items` (loadSequence é do chamador).
// Ordem igual à do playback: trecho, ciclo, props.
export async function applyScenePrep(preview, prep) {
  preview.setSequenceTiming(prep.timings);
  preview.setSequenceLifecycle(prep.lifecycle);
  await preview.setSequenceProp(prep.propPlans);
}
