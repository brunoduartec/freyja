// Verificação Salvar → Aplicar no Unity (spec 108 T019 / 112 T033) contra Studio + Unity Editor abertos.
// Uso: node ui-save-apply.check.mjs [url] [pastaDeCapturas]
// Para cada amostra (água e pesca): abre o encaixe na página, salva uma vez, acompanha os estados
// até a confirmação do Unity e salva de novo sem mudanças para confirmar idempotência.
// A aplicação é real e salva a Ilha_Principal: o teste abre uma sessão no Unity (spec 123), que guarda
// uma cópia da cena e a restaura no fim; os documentos criados pelo teste também são apagados.
// Se o processo morrer no meio, use Freyja › Studio › Restaurar cena do teste no Unity.
import { chromium } from "playwright-core";
import { existsSync, readFileSync } from "node:fs";
import { mkdir, readFile, readdir, rename, rm, writeFile } from "node:fs/promises";
import { execFileSync } from "node:child_process";
import { randomUUID } from "node:crypto";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const url = (process.argv[2] ?? "http://127.0.0.1:18009/").replace(/#.*$/, "");
const shots = process.argv[3] ?? null;
// SAMPLES=amostra[:documento],... — sem documento, a página usa o encaixe padrão (cria um novo documento).
const samples = (process.env.SAMPLES ?? "collect_water,fish").split(",").map(entry => entry.split(":"));
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);
const token = process.env.STUDIO_AGENT_TOKEN ?? readFileSync(".env.studio", "utf8").match(/^STUDIO_AGENT_TOKEN=(.*)$/m)?.[1]?.trim();
const results = [];
const check = (name, ok, detail = "") => results.push({ name, ok: Boolean(ok), detail });

// ---- Sessão de teste no Unity (spec 123) ----
const repo = resolve(dirname(fileURLToPath(import.meta.url)), "../..");
const bridge = join(repo, "Freyja/Library/FreyjaStudioBridge");
const attachments = join(repo, "Freyja/Assets/_Project/Studio/Attachments");
const scenePath = "Freyja/Assets/_Project/Scenes/Ilha_Principal.unity";
const createdDocuments = new Set();
async function sessionRequest(action, timeoutMs = 90000) {
  const requestId = randomUUID();
  await mkdir(bridge, { recursive: true });
  const temporary = join(bridge, `test-session-request.${requestId}.tmp`);
  await writeFile(temporary, JSON.stringify({ requestId, action, createdAtUtc: new Date().toISOString() }));
  await rename(temporary, join(bridge, "test-session-request.json"));
  const deadline = Date.now() + timeoutMs;
  while (Date.now() < deadline) {
    const response = await readFile(join(bridge, "test-session-response.json"), "utf8").then(JSON.parse, () => null);
    if (response?.requestId === requestId) return response;
    await new Promise(r => setTimeout(r, 300));
  }
  return { status: "timeout", diagnostic: `O Unity não respondeu ao pedido ${action} em ${timeoutMs / 1000} s (Editor aberto e fora do Play Mode?).` };
}
const listAttachments = async () => (await readdir(attachments).catch(() => [])).filter(file => file.endsWith(".json"));
let attachmentsBefore = new Set();
let cleanedUp = false;
async function cleanup() {
  if (cleanedUp) return;
  cleanedUp = true;
  // Também os documentos que surgiram durante a sessão, caso o teste tenha falhado antes de registrá-los.
  for (const file of await listAttachments()) if (!attachmentsBefore.has(file)) createdDocuments.add(file.replace(/\.json$/, ""));
  for (const id of createdDocuments) {
    await rm(join(attachments, id + ".json"), { force: true });
    await rm(join(attachments, id + ".json.meta"), { force: true });
  }
  const end = await sessionRequest("end");
  check("sessão de teste: cena restaurada", end.status === "ok", end.diagnostic || end.sceneHash);
  const dirty = execFileSync("git", ["status", "--porcelain", "--", scenePath, "Freyja/Assets/_Project/Studio/Attachments"], { cwd: repo, encoding: "utf8" }).trim();
  check("sessão de teste: git sem cena nem documentos de teste", dirty === "", dirty);
}
for (const signal of ["SIGINT", "SIGTERM"]) process.once(signal, () => cleanup().finally(() => process.exit(130)));

const begin = await sessionRequest("begin");
if (begin.status !== "ok") {
  console.log(`FAIL sessão de teste não iniciada — ${begin.diagnostic}`);
  console.log("Nada foi salvo nem aplicado.");
  process.exit(1);
}
check("sessão de teste iniciada (cópia da cena guardada)", true, begin.sceneHash);
attachmentsBefore = new Set(await listAttachments());

try {
const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
await context.addInitScript(value => { sessionStorage.setItem("freyja-studio-authoring", value); }, token);
const page = await context.newPage();
const errors = [];
page.on("pageerror", error => errors.push(error.message));

for (const [sample, documentId] of samples) {
  await page.goto(url + `?sample=${sample}${documentId ? `&document=${documentId}` : ""}#encaixe`);
  await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "attachment");
  await page.waitForFunction(() => !document.querySelector("#save").disabled, null, { timeout: 30000 });
  if ((await page.$eval("#activitySample", el => el.value)) !== sample) {
    await page.selectOption("#activitySample", sample);
    await page.waitForFunction(() => !document.querySelector("#save").disabled, null, { timeout: 30000 });
  }
  const docSelect = await page.$eval("#attachmentDocument", el => [...el.options].map(o => `${o.value}=${o.textContent}`).join(" ; "));
  // Registra a sequência de estados exibidos pela página.
  await page.evaluate(() => {
    window.__statusLog = [];
    const push = () => { const t = document.querySelector("#applicationStatus").textContent; if (window.__statusLog.at(-1) !== t) window.__statusLog.push(t); };
    new MutationObserver(push).observe(document.querySelector("#applicationStatus"), { childList: true, characterData: true, subtree: true });
    push();
  });
  const runSave = async label => {
    await page.evaluate(() => { window.__statusLog = []; });
    await page.click("#save");
    // Espera o novo envio antes de aceitar um estado final (o texto anterior pode já ser "Aplicado").
    const done = await page.waitForFunction(() => {
      const log = window.__statusLog;
      const sent = log.findIndex(t => /^(Enviando|Aplicando)/.test(t));
      return sent >= 0 && /^(Aplicado no Unity|Conflito|Não aplicado|Falha|Configuração do Unity mantida)/.test(log.at(-1)) &&
        log.length - 1 > sent;
    }, null, { timeout: 200000 }).then(() => true, () => false);
    const log = await page.evaluate(() => window.__statusLog);
    const save = await page.textContent("#saveStatus");
    check(`${sample} · ${label}: termina em Aplicado`, done && log.at(-1).startsWith("Aplicado no Unity"), log.join(" → "));
    return { log, save };
  };
  const first = await runSave("1º salvar");
  const order = ["Enviando", "Aplicando|Aplicado"].every(p => first.log.some(t => new RegExp("^(" + p + ")").test(t)));
  check(`${sample} · estados em ordem (enviando → aplicando/aplicado)`, order, `documentos: ${docSelect}`);
  check(`${sample} · status de salvamento`, /Salvo e aplicado/.test(first.save), first.save);
  if (shots) await page.screenshot({ path: join(shots, `save-apply-${sample}.png`) });
  const appliedRev = first.save.split("· ").at(-1);
  const docRev = () => fetch(new URL(`/api/authoring/documents/${documentIdFor()}`, url), { headers: { authorization: "Bearer " + token } })
    .then(r => r.json()).then(d => d.revision);
  const documentIdFor = () => new URL(page.url()).searchParams.get("document");
  if (documentIdFor()) createdDocuments.add(documentIdFor());
  check(`${sample} · revisão salva = revisão exibida`, (await docRev()) === appliedRev, `${appliedRev}`);
  const second = await runSave("2º salvar sem mudança");
  const secondRev = second.save.split("· ").at(-1);
  check(`${sample} · 2º salvar: revisão salva = exibida`, (await docRev()) === secondRev, secondRev);
  check(`${sample} · idempotência (mesma revisão)`, secondRev === appliedRev, `${appliedRev} → ${secondRev}`);
  // A sondagem posterior deve confirmar a cena salva.
  const settled = await page.waitForFunction(() => /^Unity aplicado/.test(document.querySelector("#applicationStatus").textContent),
    null, { timeout: 15000 }).then(() => true, () => false);
  check(`${sample} · sondagem confirma`, settled, await page.textContent("#applicationStatus"));
}
check("sem erros de página", errors.length === 0, errors.join(" | "));
await browser.close();
} finally {
  await cleanup();
}
for (const r of results) console.log(`${r.ok ? "ok  " : "FAIL"} ${r.name}${r.detail ? " — " + r.detail : ""}`);
const failed = results.filter(r => !r.ok).length;
console.log(`\n${results.length - failed}/${results.length} verificações passaram.`);
process.exit(failed ? 1 : 0);
