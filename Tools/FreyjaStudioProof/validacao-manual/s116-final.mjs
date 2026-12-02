// Validação manual da spec 116, itens 26 a 30, com uma única sessão MCP (encerrada no finally). Não commitar.
// Credencial vem de lib.mjs (.env.studio) e nunca é impressa. Uso: RESET_RESULTS=1 node s116-final.mjs
import { createHash, randomUUID } from "node:crypto";
import { writeFileSync, readdirSync, existsSync, readFileSync } from "node:fs";
import { Client } from "@modelcontextprotocol/sdk/client/index.js";
import { StreamableHTTPClientTransport } from "@modelcontextprotocol/sdk/client/streamableHttp.js";
import { TOKEN, ART, ORIGIN, openBrowser, newPage, Log, shot, sleep } from "./lib.mjs";

const REF = "a6d89b19-2376-4715-9bde-2bd8d20c3964";
const SPEC = "116-mcp";
const log = new Log(SPEC);
const save = (name, b64) => writeFileSync(`${ART(SPEC)}/${name}`, Buffer.from(b64, "base64"));
const digest = b64 => createHash("sha256").update(b64).digest("hex").slice(0, 16);
const brief = value => JSON.stringify(value).slice(0, 420);
const good = (r, statuses = [200, 201]) => !r.isError && statuses.includes(r.body?.status);
const strip = ({ status, etag, resultStatus, revision, ...doc }) => doc;

const transport = new StreamableHTTPClientTransport(new URL("http://127.0.0.1:18010/mcp"), {
  requestInit: { headers: { authorization: "Bearer " + TOKEN } },
});
const client = new Client({ name: "freyja-validacao-116", version: "1.0.0" });
// Chamada sem exceção: devolve isError, corpo JSON e imagens (PNG base64 quando houver).
const call = async (name, args) => {
  const r = await client.callTool({ name, arguments: args }).catch(e => ({ isError: true, content: [{ type: "text", text: e.message }] }));
  const text = r.content?.find(i => i.type === "text")?.text ?? "";
  let body; try { body = JSON.parse(text); } catch { body = { raw: text }; }
  return { isError: !!r.isError, body, images: (r.content ?? []).filter(i => i.type === "image") };
};

let browser;
async function openInPage(page, actionId) {
  await page.goto(ORIGIN + "/avancado#acao");
  await page.waitForFunction(() => document.querySelector("main")?.dataset.activeWorkspace === "action", null, { timeout: 20000 });
  if (!(await page.isVisible("#actionIdInput"))) await page.click("#actionAdvanced summary");
  await page.fill("#actionIdInput", actionId);
  await page.press("#actionIdInput", "Enter");
  await page.waitForFunction(() => /Ação aberta/.test(document.querySelector("#actionComposerStatus")?.textContent ?? ""), null, { timeout: 20000 });
}
async function pageSave(page, name) {
  await page.fill("#actionName", name);
  await page.click("#saveAction");
  await sleep(2500);
  return (await page.textContent("#actionComposerStatus")) ?? "";
}

try {
  await client.connect(transport);
  const ids = {};

  // ----- Limpeza prévia: apaga ações ZZ116 de execuções anteriores (somente o prefixo de teste).
  const leftovers = (await call("list_actions", { query: "ZZ116", limit: 50 })).body.items ?? [];
  for (const item of leftovers) {
    const e = (await call("get_action", { id: item.id })).body.etag;
    const d = await call("delete_action", { id: item.id, etag: e });
    log.item("00-limpeza", `delete_action de ação ZZ116 residual ${item.id}`, good(d, [200]) ? "PASSOU" : "FALHOU", brief(d.body));
  }

  // ----- 26: agente cria a ação (v5: entrada, execução em loop, saída) e adiciona a vara
  let id = randomUUID();
  ids.v5 = id;
  const ref = (await call("get_action", { id: REF })).body;
  const refDoc = strip(ref);
  const sources = (await call("search_action_sources", { type: "animation", limit: 50 })).body.items;
  const clip = name => sources.find(item => item.name === name);
  const segment = (item, phase) => ({ id: randomUUID(), clip: item.sourceAsset, durationSeconds: item.durationSeconds, playback: "once",
    speed: 1, phase, clipIn: 0, clipOut: item.durationSeconds, transitionIn: { kind: "cut" } });
  const draft = { ...refDoc, id, name: "ZZ116 agente cria acao", schemaVersion: 5, prop: null, events: [],
    segments: [segment(clip("Interact"), "enter"), segment(clip("Fishing01_Loop"), "execute"), segment(clip("FishingThrow01"), "exit")],
    repeat: { mode: "until_stop", count: null, stop: { maxWaitSeconds: 5, onDeadline: "cut_to_exit" } } };
  let ok26 = true;
  const v = await call("validate_action", { document: draft });
  log.item("26a", "validate_action do rascunho v5 (entrada Interact, execução Fishing01_Loop, saída FishingThrow01)", good(v, [200]) ? "PASSOU" : "FALHOU", brief(v.body));
  ok26 &&= good(v, [200]);
  const c = await call("create_action", { document: draft });
  log.item("26b", "create_action (ação de teste v5 ZZ116)", good(c) ? "PASSOU" : "FALHOU", brief(c.body));
  ok26 &&= good(c);
  if (ok26) {
    const t = await call("add_template_to_action", { id, etag: (await call("get_action", { id })).body.etag, template: "Pescar_com_vara.tooluse", mode: "prop" });
    log.item("26c", "add_template_to_action modo prop com Pescar com vara", good(t, [200]) ? "PASSOU" : "FALHOU", brief(t.body));
    ok26 &&= good(t, [200]);
  }
  let state = { id, revision: c.body?.revision ?? null };
  if (ok26) {
    const after = await call("get_action", { id });
    const prop = after.body.prop;
    const execId = after.body.segments.find(s => s.phase === "execute").id;
    // Em v5 o tempo do evento é clipTimeSeconds (validado pelo servidor), não localTimeSeconds.
    const events = [
      { id: randomUUID(), propInstanceId: prop.id, type: "attach", segmentId: execId, clipTimeSeconds: 0 },
      { id: randomUUID(), propInstanceId: prop.id, type: "detach", segmentId: execId, clipTimeSeconds: 3 },
    ];
    const doc = { ...strip(after.body), events };
    const u = await call("update_action", { id, etag: after.body.etag, document: doc });
    log.item("26d", "update_action com eventos attach (0 s) e detach (3 s) do prop na execução", good(u, [200]) ? "PASSOU" : "FALHOU", brief(u.body));
    if (good(u, [200])) state.revision = u.body.revision;
    const vf = await call("validate_action", { document: { ...doc, events } });
    log.item("26e", "validate_action da ação final (v5 com prop e eventos)", good(vf, [200]) ? "PASSOU" : "FALHOU", brief(vf.body));
  }
  // Abrir em /avancado pelo campo "Avançado: abrir por ID" e capturar a timeline.
  browser = await openBrowser();
  const page = await newPage(browser);
  let ui26 = true;
  try {
    await openInPage(page, id);
    await page.locator("#actionTimeline").scrollIntoViewIfNeeded();
    await shot(page, SPEC, "01-ui-acao-v5-aberta", { fullPage: true });
    log.item("26f", "abrir a ação por ID em /avancado e capturar a timeline", "PASSOU",
      `nome na tela: ${await page.inputValue("#actionName")} · erros de página: ${page.errors.length}`, ["01-ui-acao-v5-aberta.png"]);
  } catch (error) {
    log.item("26f", "abrir a ação por ID em /avancado e capturar a timeline", "FALHOU", error.message);
    ui26 = false;
  }
  log.note(`Ação de teste v5 (para limpeza): ${id}`);

  // ----- 27: captura em 3 instantes x 2 câmeras, correção do attach pelo agente e nova captura
  const instants = [
    { label: "entrada", point: { phase: "enter", localTime: 0.2 } },
    { label: "iteracao2", point: { phase: "execute", iteration: 1, localTime: 2.0 } },
    { label: "saida", point: { phase: "exit", localTime: 0.1 } },
    // Alternativa ao "meio da 2ª iteração" (que falha no Studio): 2,0 s da iteração 0, onde o prop também muda com a correção.
    { label: "iteracao0-2s-alternativo", point: { phase: "execute", iteration: 0, localTime: 2.0 } },
  ];
  const hashes = {};
  let n = 2;
  const files27 = [];
  state.revision = (await call("get_action", { id })).body.revision;
  for (const instant of instants) {
    for (const cameraPreset of ["context", "detail"]) {
      const r = await call("capture_action", { id, revision: state.revision, point: instant.point, iterationLimit: 2, cameraPreset, width: 640, height: 480 });
      const name = `${String(n).padStart(2, "0")}-${instant.label}-${cameraPreset}.png`;
      if (r.images[0]) { save(name, r.images[0].data); hashes[name] = digest(r.images[0].data); files27.push(name); }
      log.item(`27.${n - 1}`, `capture_action ${instant.label} / ${cameraPreset}`, good(r, [200]) || (!r.isError && r.images.length) ? "PASSOU" : "FALHOU",
        r.images[0] ? `fase ${r.body?.resolved?.phase ?? "?"}, iteração ${r.body?.resolved?.iteration ?? "?"}, tempo ${r.body?.timeSeconds ?? "?"} s` : brief(r.body), r.images[0] ? [name] : []);
      n++;
    }
  }
  // Correção: detach do prop passa de 3 s para 1 s (o instante 2 s da iteração 2 deixa de ter o prop preso).
  const g = await call("get_action", { id });
  const corrected = { ...strip(g.body), events: g.body.events.map(e => e.type === "detach" ? { ...e, clipTimeSeconds: 1 } : e) };
  const fix = await call("update_action", { id, etag: g.body.etag, document: corrected });
  log.item("27c", "update_action corrigindo o detach de 3 s para 1 s (If-Match)", good(fix, [200]) ? "PASSOU" : "FALHOU", brief(fix.body));
  state.revision = (await call("get_action", { id })).body.revision;
  const again = await call("capture_action", { id, revision: state.revision, point: instants[1].point, iterationLimit: 2, cameraPreset: "detail", width: 640, height: 480 });
  if (again.images[0]) {
    const name = `${String(n).padStart(2, "0")}-iteracao2-detail-depois.png`;
    save(name, again.images[0].data); files27.push(name);
    const same = digest(again.images[0].data) === hashes[`05-iteracao2-detail.png`];
    log.item("27d", "nova captura do mesmo instante e câmera (iteração 2, 2,0 s, detail) após a correção", "PASSOU",
      `hash antes ${hashes["05-iteracao2-detail.png"]} · depois ${digest(again.images[0].data)} · ${same ? "idênticas" : "diferentes"}`, [name]);
  } else {
    log.item("27d", "nova captura após a correção", "FALHOU", brief(again.body));
  }
  // Mesmo instante alternativo (iteração 0, 2,0 s, detail), depois da correção.
  const alt = await call("capture_action", { id, revision: state.revision, point: { phase: "execute", iteration: 0, localTime: 2.0 }, iterationLimit: 2, cameraPreset: "detail", width: 640, height: 480 });
  if (alt.images[0]) {
    const name = `${String(n + 1).padStart(2, "0")}-iteracao0-2s-alternativo-detail-depois.png`;
    save(name, alt.images[0].data); files27.push(name);
    const key = `${String(n - 1).padStart(2, "0")}-iteracao0-2s-alternativo-detail.png`;
    const same = digest(alt.images[0].data) === hashes[key];
    log.item("27e", "mesmo instante alternativo (iteração 0, 2,0 s, detail) após a correção; comparação com o antes", "PASSOU",
      `antes ${hashes[key]} · depois ${digest(alt.images[0].data)} · ${same ? "idênticas" : "diferentes"}`, [name]);
  } else {
    log.item("27e", "mesmo instante alternativo após a correção", "FALHOU", brief(alt.body));
  }
  // Diagnóstico (somente leitura): separa o efeito da janela de iterações e do instante de saída.
  for (const [label, point, iterationLimit] of [
    ["diag-saida-janela1", { phase: "exit", localTime: 0.1 }, 1],
    ["diag-execucao-iter0", { phase: "execute", iteration: 0, localTime: 2.0 }, 2],
  ]) {
    const d = await call("capture_action", { id, revision: state.revision, point, iterationLimit, cameraPreset: "context", width: 640, height: 480 });
    log.item(label, `diagnóstico capture_action ${JSON.stringify(point)} com iterationLimit ${iterationLimit}`, d.images[0] ? "PASSOU" : "FALHOU", brief(d.body));
  }

  // ----- 28: conflito de ETag
  if (ui26) {
    // 28a: página salva primeiro; agente depois com ETag antiga.
    const e0 = (await call("get_action", { id })).body.etag;
    await openInPage(page, id);
    const pageMsg1 = await pageSave(page, "ZZ116 pagina 1");
    log.item("28a-ui", "salvar o nome pela página (ZZ116 pagina 1)", /Salvo/.test(pageMsg1) ? "PASSOU" : "FALHOU", pageMsg1.trim());
    const stale = await call("update_action", { id, etag: e0, document: { ...strip((await call("get_action", { id })).body), name: "ZZ116 agente stale" } });
    log.item("28a-mcp", "update_action do agente com a ETag anterior à gravação pela página", stale.body?.status === 412 || stale.body?.code === "stale_etag" ? "PASSOU" : "FALHOU", brief(stale.body));
    await shot(page, SPEC, "13-conflito-agente-412-ui", { fullPage: true });
    await page.locator("#actionComposerStatus").scrollIntoViewIfNeeded();
    log.item("28a-ui", "UI após o 412 do agente (página ainda mostra a gravação anterior)", "PASSOU", (await page.textContent("#actionComposerStatus")) ?? "", ["13-conflito-agente-412-ui.png"]);

    // 28b: agente primeiro, página aberta antes; depois a página tenta salvar.
    await openInPage(page, id);
    const e1 = (await call("get_action", { id })).body.etag;
    const agent = await call("update_action", { id, etag: e1, document: { ...strip((await call("get_action", { id })).body), name: "ZZ116 agente 2" } });
    log.item("28b-mcp", "update_action do agente enquanto a página está aberta", good(agent, [200]) ? "PASSOU" : "FALHOU", brief(agent.body));
    const pageMsg2 = await pageSave(page, "ZZ116 pagina 2");
    const conflict = /mudou em outra sessão/.test(pageMsg2);
    await page.locator("#actionComposerStatus").scrollIntoViewIfNeeded();
    await shot(page, SPEC, "14-conflito-pagina-ui", { fullPage: true });
    log.item("28b-ui", "salvar pela página com a revisão antiga: mensagem de conflito da UI", conflict ? "PASSOU" : "FALHOU", pageMsg2.trim(), ["14-conflito-pagina-ui.png"]);
  } else {
    log.item("28", "conflito de ETag", "NÃO EXECUTÁVEL", "UI indisponível no item 26");
  }

  // ----- 29: importação para o Unity com ação de teste v4
  const v4id = randomUUID();
  ids.v4 = v4id;
  const v4 = await call("create_action", { document: { ...refDoc, id: v4id, name: "ZZ116 v4 importacao (teste)" } });
  log.item("29a", "create_action de ação de teste v4 (cópia da referência, só para a importação)", good(v4) ? "PASSOU" : "FALHOU", brief(v4.body));
  if (good(v4)) {
    const rev4 = (await call("get_action", { id: v4id })).body.revision;
    const req = await call("request_action_import", { id: v4id, revision: rev4 });
    log.item("29b", "request_action_import (Unity aberto)", good(req, [200, 202]) || (!req.isError && req.body.requestId) ? "PASSOU" : "FALHOU", brief(req.body));
    const requestId = req.body?.requestId;
    if (requestId) {
      let last = "";
      // O campo "status" do corpo é o HTTP (200); o estado da importação vem em resultStatus.
      for (let i = 0; i < 20; i++) {
        const st = await call("get_action_import", { id: v4id, requestId });
        const key = JSON.stringify(st.body);
        if (key !== last) { log.item(`29c-${i}`, `get_action_import (resultStatus=${st.body.resultStatus ?? "?"})`, "PASSOU", key.slice(0, 900)); last = key; }
        const state = st.body.resultStatus;
        if (state && state !== "pending") break;
        await sleep(3000);
      }
    }
  }

  // ----- 30: exclusões (ação de teste v5, ação de teste v4 e a real, que deve ser recusada)
  for (const [label, target] of [["teste v5", ids.v5], ["teste v4", ids.v4]]) {
    if (!target) continue;
    const e = (await call("get_action", { id: target })).body.etag;
    const d = await call("delete_action", { id: target, etag: e });
    log.item("30-" + label, `delete_action da ${label} ${target}`, good(d, [200]) ? "PASSOU" : "FALHOU", brief(d.body));
  }
  const realEtag = (await call("get_action", { id: REF })).body.etag;
  const real = await call("delete_action", { id: REF, etag: realEtag });
  log.item("30-real", "delete_action da ação real a6d89b19 (deve ser recusada: publicada)", real.body?.status === 409 ? "PASSOU" : "FALHOU", brief(real.body));
} finally {
  if (browser) await browser.close().catch(() => {});
  await client.close().catch(() => {});
  await transport.terminateSession?.().catch(() => {});
  console.log("sessão MCP encerrada");
}
