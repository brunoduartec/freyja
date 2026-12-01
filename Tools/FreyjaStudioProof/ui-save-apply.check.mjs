// Verificação Salvar → Aplicar no Unity (spec 108 T019 / 112 T033) contra Studio + Unity Editor abertos.
// Uso: node ui-save-apply.check.mjs [url] [pastaDeCapturas]
// Para cada amostra (água e pesca): abre o encaixe na página, salva uma vez, acompanha os estados
// até a confirmação do Unity e salva de novo sem mudanças para confirmar idempotência.
import { chromium } from "playwright-core";
import { existsSync, readFileSync } from "node:fs";
import { join } from "node:path";

const url = (process.argv[2] ?? "http://127.0.0.1:18009/").replace(/#.*$/, "");
const shots = process.argv[3] ?? null;
// SAMPLES=amostra[:documento],... — sem documento, a página usa o encaixe padrão (cria um novo documento).
const samples = (process.env.SAMPLES ?? "collect_water,fish").split(",").map(entry => entry.split(":"));
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);
const token = process.env.STUDIO_AGENT_TOKEN ?? readFileSync(".env.studio", "utf8").match(/^STUDIO_AGENT_TOKEN=(.*)$/m)?.[1]?.trim();
const results = [];
const check = (name, ok, detail = "") => results.push({ name, ok: Boolean(ok), detail });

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
for (const r of results) console.log(`${r.ok ? "ok  " : "FAIL"} ${r.name}${r.detail ? " — " + r.detail : ""}`);
const failed = results.filter(r => !r.ok).length;
console.log(`\n${results.length - failed}/${results.length} verificações passaram.`);
process.exit(failed ? 1 : 0);
