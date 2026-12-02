import { api, randomUUID } from "./lib.mjs";
const real = (await api("GET", "/api/actions/a6d89b19-2376-4715-9bde-2bd8d20c3964")).json;
const cat = (await api("GET", "/api/source-catalog")).json;
const pick = name => cat.items.find(i => i.type === "animation" && i.status === "ready" && i.name === name && !i.loop);
const enterClip = pick("PickUp_Table"), execClip = pick("Fishing01_Loop") ?? pick("FishingThrow01"), exitClip = pick("FishingThrow01");
const tpl = (await api("GET", "/api/templates/Pescar_com_vara.tooluse")).json.document;
const seg = (clip, phase, dur) => ({ id: randomUUID(), clip: { ...clip.sourceAsset }, durationSeconds: dur ?? clip.durationSeconds, playback: "once", speed: 1, phase });
const enter = seg(enterClip, "enter"), exec = seg(execClip, "execute", execClip.durationSeconds), exit = seg(exitClip, "exit");
const propId = randomUUID();
const doc = {
  schemaVersion: 4, id: randomUUID(), name: "ZZ vara 114-test " + String(Date.now()).slice(-5),
  catalogGenerationId: cat.generationId, rig: real.rig,
  segments: [enter, exec, exit],
  prop: { id: propId, asset: { guid: tpl.prop.guid, localFileId: tpl.prop.localFileId },
    anchor: { semanticId: "RightHand", nodePath: real.prop.anchor.nodePath },
    fit: { localPosition: tpl.localPosition, localRotation: tpl.localRotation, localScale: tpl.localScale, localPivot: tpl.localPivot } },
  events: [
    { id: randomUUID(), propInstanceId: propId, type: "attach", segmentId: exec.id, localTimeSeconds: 0 },
    { id: randomUUID(), propInstanceId: propId, type: "detach", segmentId: exec.id, localTimeSeconds: Math.max(0, exec.durationSeconds - 0.01) },
  ],
  repeat: real.repeat,
};
const v = await api("POST", "/api/actions/validate", doc);
console.log("validate:", v.status, JSON.stringify(v.json).slice(0, 300));
if (v.status === 200) { const c = await api("POST", "/api/actions", doc); console.log("create:", c.status, c.json?.id ?? JSON.stringify(c.json).slice(0, 200)); }
console.log("ids:", doc.id);
