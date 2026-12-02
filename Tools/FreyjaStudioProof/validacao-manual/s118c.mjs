// Sonda complementar do item 18 (não commitar): crossfade dentro da mesma fase, para ver a mensagem "adiado".
import { api, Log, ORIGIN } from "./lib.mjs";
import { randomUUID } from "node:crypto";

const log = new Log("118-timing");
const catalog = await (await fetch(ORIGIN + "/api/source-catalog")).json();
const clipOf = n => catalog.items.find(i => i.type === "animation" && i.name === n && i.status === "ready");
const picks = [[clipOf("PickUp_Table"), "enter"], [clipOf("Interact"), "execute"], [clipOf("Interact"), "execute"], [clipOf("FishingThrow01"), "exit"]];
const seg = ([clip, phase]) => ({ id: randomUUID(), clip: { guid: clip.sourceAsset.guid, localFileId: clip.sourceAsset.localFileId },
  durationSeconds: clip.durationSeconds, playback: "once", speed: 1, phase, clipIn: 0, clipOut: clip.durationSeconds, transitionIn: { kind: "cut" } });
const doc = {
  schemaVersion: 5, id: randomUUID(), name: "ZZ118 sonda crossfade", catalogGenerationId: catalog.generationId,
  rig: { ...clipOf("Interact").character, signature: clipOf("Interact").rigSignature },
  segments: picks.map(seg), prop: null, events: [], repeat: { mode: "once", count: null, stop: null },
};
const created = await api("POST", "/api/actions", doc);
if (created.status !== 201) {
  console.log("controle sem crossfade não criado:", created.status, JSON.stringify(created.json).slice(0, 200));
  process.exit(1);
}
const id = created.json.id;
try {
  const cur = await api("GET", `/api/actions/${id}`);
  const { status, etag, resultStatus, revision, ...body } = cur.json;
  body.segments[2].transitionIn = { kind: "crossfade", durationSeconds: 0.2 };
  const r = await api("PUT", `/api/actions/${id}`, body, cur.etag);
  const msg = `HTTP ${r.status} ${JSON.stringify(r.json).slice(0, 260)}`;
  const adiado = /adiado/i.test(JSON.stringify(r.json));
  log.item("18b", "Crossfade dentro da mesma fase (Execução, 2.º segmento) é recusado com 'adiado'", r.status >= 400 && adiado ? "PASSOU" : "FALHOU",
    `controle sem crossfade criado com HTTP 201 (fixture v5 válida). PUT com crossfade de 0,2 s no 2.º segmento de Execução: ${msg}`);
} finally {
  const g = await api("GET", `/api/actions/${id}`);
  const r = await api("DELETE", `/api/actions/${id}`, undefined, `"${g.json.revision}"`);
  console.log("limpeza sonda", id, "status", r.status);
}
