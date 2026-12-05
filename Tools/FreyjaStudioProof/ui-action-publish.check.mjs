// Publicação pela tela Ação (spec 155, T008) contra o Studio em execução.
// Uso: node ui-action-publish.check.mjs [url]
// Cria uma ação v4 com um clipe real e a abre pelo ID. Os endpoints de publicação são simulados por page.route
// (POST .../publish e GET .../publish/:id): nenhum pedido chega à ponte do Unity, então nada é gravado no projeto.
// Casos: (a) feliz: publica com 1 clique e mostra "Publicada: <id> · rev <12>"; (b) needs_input -> planned -> published:
// o painel abre com a sugestão, o 1º Confirmar envia confirm:false, o servidor responde planned com o diff (texto) e o
// painel reabre com os campos desabilitados, o 2º Confirmar envia confirm:true e a publicação conclui. Apaga a ação ao final.
// A chave vem de STUDIO_AGENT_TOKEN ou de .env.studio; nunca é impressa.
import { chromium } from "playwright-core";
import { openDetails } from "./ui-action-panel.mjs";
import { removeTestActions } from "./check-cleanup.mjs";
import { existsSync, readFileSync } from "node:fs";
import { randomUUID } from "node:crypto";

const url = (process.argv[2] ?? "http://127.0.0.1:18009/").replace(/#.*$/, "");
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);
const token = process.env.STUDIO_AGENT_TOKEN ?? readFileSync(".env.studio", "utf8").match(/^STUDIO_AGENT_TOKEN=(.*)$/m)?.[1]?.trim();
const results = [];
const check = (name, ok, detail = "") => { results.push({ ok: Boolean(ok) }); console.log(`${ok ? "ok  " : "FAIL"} ${name}${detail ? " — " + detail : ""}`); };
const api = (path, init = {}) => fetch(new URL(path, url), { ...init, headers: { authorization: "Bearer " + token, ...(init.headers ?? {}) } });
const json = async (path) => (await api(path)).json();

const real = await json("/api/source-catalog");
const model = real.items.find(item => item.type === "model" && item.status === "ready");
const clip = real.items.find(item => item.type === "animation" && item.status === "ready" && item.loop !== true &&
  item.character?.guid === model?.guid && item.character?.localFileId === model?.localFileId && item.rigSignature === model?.rigSignature);
check("catálogo real tem rig e clipe pronto para o check", Boolean(model && clip), model && clip ? "" : "nenhum par rig/clipe encontrado");
if (!model || !clip) process.exit(1);

// Ação v4 mínima com um segmento de clipe real (sem prop), criada pela API e apagada ao fim.
const name = "Publicar 155 check " + randomUUID().slice(0, 8);
const draft = {
  schemaVersion: 4, id: randomUUID(), name, catalogGenerationId: real.generationId,
  rig: { guid: model.guid, localFileId: model.localFileId, signature: model.rigSignature },
  segments: [{ id: randomUUID(), clip: { guid: clip.guid, localFileId: clip.localFileId }, durationSeconds: clip.durationSeconds,
    playback: "once", speed: 1, phase: "execute" }],
  prop: null, events: [], repeat: { mode: "once", count: null, stop: null },
};
const created = await api("/api/actions", { method: "POST", headers: { "content-type": "application/json" }, body: JSON.stringify(draft) });
check("ação de teste criada pela API", created.status === 201, `status ${created.status}`);
if (created.status !== 201) process.exit(1);
const saved = await created.json();
const createdIds = [saved.id];
const activityId = "studio_check_publicar";

const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
await context.addInitScript(value => { sessionStorage.setItem("freyja-studio-authoring", value); }, token);
const page = await context.newPage();
const errors = [];
page.on("pageerror", error => errors.push(error.message));

// Respondedor falso da ponte: POST devolve 202 e grava o corpo; GET consome a fila de respostas do cenário.
const fake = { posts: [], replies: [] };
const publishPath = /^\/api\/actions\/[^/]+\/publish(\/[^/]+)?$/;
await page.route(target => publishPath.test(new URL(target).pathname), async route => {
  const request = route.request();
  if (request.method() === "POST") {
    fake.posts.push(request.postDataJSON());
    return route.fulfill({ status: 202, contentType: "application/json", body: JSON.stringify({ publishId: randomUUID(), actionId: saved.id, revision: saved.revision, stage: "importing" }) });
  }
  const reply = fake.replies.shift() ?? { status: "pending", stage: "importing" };
  return route.fulfill({ status: 200, contentType: "application/json", body: JSON.stringify({ actionId: saved.id, revision: saved.revision, ...reply }) });
});

const openAction = async () => {
  await page.goto(url + "#acao");
  await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "action");
  await openDetails(page, "actionOpen");
  await page.fill("#actionIdInput", saved.id);
  await page.press("#actionIdInput", "Enter");
  await page.waitForFunction(() => document.querySelector("#actionComposerStatus").textContent.startsWith("Ação aberta"), null, { timeout: 20000 });
};
const status = () => page.textContent("#actionComposerStatus");

await openAction();
check("botão Publicar fica habilitado com ação salva", await page.isEnabled("#publishAction"));

// (a) Caso feliz: POST, uma espera, depois publicada. Sem painel.
fake.replies = [{ status: "pending", stage: "importing" }, { status: "published", activityId, stage: "done", revision: saved.revision }];
await page.click("#publishAction");
await page.waitForFunction(() => document.querySelector("#actionComposerStatus").textContent.startsWith("Publicada"), null, { timeout: 20000 }).catch(() => {});
const happy = await status();
check("caso feliz: mensagem com ID e 12 caracteres da revisão", happy === `Publicada: ${activityId} · rev ${saved.revision.slice(0, 12)}`, happy);
check("caso feliz: POST leva só a revisão atual", fake.posts.length === 1 && JSON.stringify(fake.posts[0]) === JSON.stringify({ revision: saved.revision }), JSON.stringify(fake.posts[0]));
check("caso feliz: painel não abre", !(await page.evaluate(() => document.querySelector("#publishDialog").open)));

// (b) needs_input -> planned -> published. O 1º Confirmar envia confirm:false; o diff (texto) aparece com os campos
// desabilitados; o 2º Confirmar envia confirm:true com os mesmos campos.
const diff = `+ Assets/_Project/Studio/Activities/${activityId}.asset\n+ Assets/_Project/Studio/Recipes/${activityId}.json`;
fake.posts.length = 0;
fake.replies = [
  { status: "needs_input", suggestions: { activityId, template: "in_place" } },
  { status: "planned", diff },
  { status: "published", activityId, stage: "done", revision: saved.revision },
];
await page.click("#publishAction");
await page.waitForFunction(() => document.querySelector("#publishDialog").open, null, { timeout: 20000 }).catch(() => {});
check("needs_input abre o painel", await page.evaluate(() => document.querySelector("#publishDialog").open));
check("painel vem com o ID sugerido e campos habilitados", (await page.inputValue("#publishActivityId")) === activityId &&
  !(await page.isDisabled("#publishActivityId")));
await page.click("#publishConfirm");
await page.waitForFunction(() => document.querySelector("#publishDiff").hidden === false, null, { timeout: 20000 }).catch(() => {});
const first = fake.posts[1] ?? {}; // posts[0] é o POST inicial, sem confirm
check("1º confirmar envia confirm:false com os campos", fake.posts.length === 2 && first.confirm === false &&
  first.activityId === activityId && first.template === "in_place" && first.revision === saved.revision, JSON.stringify(first));
check("planned reabre o painel com o diff em texto", await page.evaluate(() => document.querySelector("#publishDialog").open) &&
  (await page.textContent("#publishDiff")) === diff);
check("planned desabilita os campos", await page.isDisabled("#publishActivityId") && await page.isDisabled("#publishTemplate"));
await page.click("#publishConfirm");
await page.waitForFunction(() => document.querySelector("#actionComposerStatus").textContent.startsWith("Publicada"), null, { timeout: 20000 }).catch(() => {});
const confirmed = fake.posts[2] ?? {};
check("2º confirmar envia confirm:true com os mesmos campos", fake.posts.length === 3 && confirmed.confirm === true &&
  confirmed.activityId === activityId && confirmed.template === "in_place" && confirmed.revision === saved.revision, JSON.stringify(confirmed));
check("confirmar fecha o painel e conclui a publicação", !(await page.evaluate(() => document.querySelector("#publishDialog").open)) && (await status()).startsWith("Publicada"), await status());
check("botão Publicar volta a habilitado ao fim", await page.isEnabled("#publishAction"));

check("sem erros de página", errors.length === 0, errors.join(" | "));
await browser.close();

// Limpeza: remove somente a ação criada por esta verificação.
for (const line of await removeTestActions(new URL(url).origin, token, createdIds)) console.log("limpeza:", line);
const failed = results.filter(r => !r.ok).length;
console.log(`\n${results.length - failed}/${results.length} verificações passaram.`);
process.exit(failed ? 1 : 0);
