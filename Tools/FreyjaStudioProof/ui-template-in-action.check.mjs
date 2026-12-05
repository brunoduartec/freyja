// Verificação de template na aba Ação (spec 129, T005/T005a/T009) contra um Studio em execução.
// Uso: node ui-template-in-action.check.mjs [url]
// Usa os templates do autor "Pescar com vara" (clip em loop) e "Pegar balde" somente para leitura.
// Compõe a ação, salva, reabre e confere origem, encaixe somente leitura e recusas. Apaga a ação de teste ao fim.
import { chromium } from "playwright-core";
import { openAdd, openDetails } from "./ui-action-panel.mjs";
import { existsSync, readFileSync } from "node:fs";
import { unlink } from "node:fs/promises";

const url = (process.argv[2] ?? "http://127.0.0.1:18009/avancado").replace(/#.*$/, "");
const origin = new URL(url).origin;
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);
const results = [];
const check = (name, ok, detail = "") => { results.push({ name, ok: Boolean(ok), detail }); console.log(`${ok ? "ok  " : "FAIL"} ${name}${detail ? " — " + detail : ""}`); };

const catalog = await (await fetch(new URL("/api/source-catalog", origin))).json();
const templates = (await (await fetch(new URL("/api/templates", origin))).json()).templates ?? [];
const fishing = templates.find(item => item.file === "Pescar_com_vara.tooluse");
const bucket = templates.find(item => item.file === "Pegar_balde.tooluse");
if (!fishing || !bucket) {
  console.log("BLOQUEIO: faltam os templates Pescar_com_vara.tooluse e/ou Pegar_balde.tooluse em /api/templates.");
  process.exit(2);
}

const token = process.env.STUDIO_AGENT_TOKEN ?? readFileSync(new URL("./.env.studio", import.meta.url), "utf8").match(/^STUDIO_AGENT_TOKEN=(.*)$/m)?.[1]?.trim();
const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
await context.addInitScript(value => { sessionStorage.setItem("freyja-studio-authoring", value); }, token);
const page = await context.newPage();
const errors = [];
page.on("pageerror", error => errors.push(error.message));
const created = [];
let savedId = null, savedRevision = null;

try {
  await page.goto(url + "#acao");
  await page.waitForFunction(() => document.querySelector("main")?.dataset.activeWorkspace === "action", null, { timeout: 20000 });
  await page.waitForFunction(() => document.querySelectorAll("#actionTemplate option").length > 1, null, { timeout: 20000 });
  check("botão de adicionar template começa desabilitado sem template escolhido", await page.$eval("#addActionTemplate", el => el.disabled));

  // Pescar com vara: clip em loop. Na Entrada deve ser recusado com motivo; na Execução aceito.
  await openAdd(page, "template");
  await page.selectOption("#actionTemplate", fishing.file);
  await page.waitForFunction(() => !document.querySelector("#addActionTemplate").disabled, null, { timeout: 60000 });
  await page.fill("#actionName", "Pescar e lançar 129");
  await openAdd(page, "template");
  await page.selectOption("#actionTemplatePhase", "enter");
  await openAdd(page, "template");
  await page.click("#addActionTemplate");
  await page.waitForFunction(() => document.querySelector("#actionTemplateStatus").dataset.state === "warning", null, { timeout: 20000 });
  const loopRefusal = await page.textContent("#actionTemplateStatus");
  check("clip em loop recusado na Entrada com motivo", /Execução/.test(loopRefusal), loopRefusal);
  check("nenhum segmento criado na recusa", (await page.$$("#sequenceSegments li")).length === 0);

  await openAdd(page, "template");
  await page.selectOption("#actionTemplatePhase", "execute");
  await openAdd(page, "template");
  await page.click("#addActionTemplate");
  await page.waitForFunction(() => document.querySelector("#actionTemplateStatus").dataset.state === "success", null, { timeout: 20000 });
  check("clip e prop do template adicionados na Execução", (await page.$$("#sequenceSegments li")).length === 1);
  // Spec 129 (T007): a escala exportada pelo catálogo do Unity coincide com a medida na prévia (handScaleAt), ≤ 1e-3.
  const measuredScale = Number(await page.getAttribute("#actionTemplateStatus", "data-hand-scale-measured"));
  const exportedScale = catalog.items.find(item => item.type === "model" && item.status === "ready")?.handScale;
  check("escala da mão do catálogo coincide com a medida no navegador (≤ 1e-3)", Number.isFinite(measuredScale) && Number.isFinite(exportedScale) &&
    Math.abs(measuredScale - exportedScale) <= 1e-3, `catálogo ${exportedScale} · navegador ${measuredScale}`);
  check("encaixe vindo de template fica somente leitura", await page.$eval("#actionProp", el => el.disabled) &&
    await page.$eval("#fitScale", el => el.disabled) && await page.$eval("#fitPositionX", el => el.disabled));
  check("nota e link 'Editar no Template' visíveis", !(await page.$eval("#templateLockNote", el => el.hidden)) &&
    (await page.getAttribute("#editTemplateLink", "href")) === "/?template=" + encodeURIComponent(fishing.file));

  // Spec 119: o segundo prop em outra mão (Pegar balde) vira nova instância v7 e é coberto por ui-action-multiprop.check.mjs; aqui a ação segue só com a vara.
  const segmentLabels = await page.$$eval("#sequenceSegments li", items => items.map(item => item.textContent));
  check("a ação guarda só o clip da vara na Execução", segmentLabels.length === 1 &&
    /de template: Pescar com vara/.test(segmentLabels[0]), segmentLabels.join(" | "));

  // Salvar, reabrir e conferir a origem.
  await page.click("#saveAction");
  try {
    await page.waitForFunction(() => document.querySelector("#actionComposerStatus").textContent.startsWith("Salvo"), null, { timeout: 20000 });
  } catch {
    throw new Error("salvar não confirmou: " + await page.textContent("#actionComposerStatus"));
  }
  savedId = await page.inputValue("#actionIdInput");
  const saved = await (await fetch(new URL(`/api/actions/${savedId}`, origin), { headers: { Authorization: `Bearer ${token}` } })).json();
  savedRevision = saved.revision;
  created.push({ id: savedId, revision: savedRevision });
  check("ação salva guarda origem nos segmentos e no prop", saved.segments.every(segment => segment.source?.kind === "tooluse") &&
    saved.prop?.source?.templateId === fishing.id, `schemaVersion ${saved.schemaVersion}`);
  await page.reload();
  await page.waitForFunction(() => document.querySelector("main")?.dataset.activeWorkspace === "action", null, { timeout: 20000 });
  await openDetails(page, "actionOpen"); await openDetails(page, "actionAdvanced");
  await openDetails(page, "actionOpen"); await openDetails(page, "actionAdvanced");
  await page.fill("#actionIdInput", savedId);
  await openDetails(page, "actionOpen"); await openDetails(page, "actionAdvanced");
  await page.click("#loadAction");
  await page.waitForFunction(() => document.querySelectorAll("#sequenceSegments li").length === 1, null, { timeout: 30000 });
  check("ação reaberta mantém o encaixe somente leitura", await page.$eval("#fitScale", el => el.disabled));

  // T006: template de teste (criado e apagado pelo check) muda de revisão; a ação mostra o aviso e Atualizar aplica a nova.
  const testFile = "Teste_129_aviso.tooluse";
  const templatesDir = new URL("../../Freyja/Assets/_Project/Studio/Templates/", import.meta.url);
  const { existsSync: exists } = await import("node:fs");
  const testPath = new URL(testFile, templatesDir);
  const base = (await (await fetch(new URL("/api/templates/" + encodeURIComponent(fishing.file), origin))).json()).document;
  const input = (overrides = {}) => ({ name: "Teste 129 aviso", animationId: `${base.animation.guid}:${base.animation.localFileId}`,
    propId: `${base.prop.guid}:${base.prop.localFileId}`, hand: "RightHand", localPosition: base.localPosition, localRotation: base.localRotation,
    localScale: base.localScale, localPivot: base.localPivot, ...overrides });
  if (exists(testPath)) await unlink(testPath);
  const createdTemplate = await fetch(new URL("/api/templates", origin), { method: "POST", headers: { "Content-Type": "application/json", Authorization: `Bearer ${token}` }, body: JSON.stringify(input()) });
  check("template de teste criado para o aviso", createdTemplate.status === 201, `status ${createdTemplate.status}`);
  const createdBody = await createdTemplate.json();
  try {
    await page.reload();
    await page.waitForFunction(() => document.querySelector("main")?.dataset.activeWorkspace === "action", null, { timeout: 20000 });
    await page.waitForFunction(() => document.querySelectorAll("#actionTemplate option").length > 1, null, { timeout: 20000 });
    await openAdd(page, "template");
    await page.selectOption("#actionTemplate", testFile);
    await page.waitForFunction(() => !document.querySelector("#addActionTemplate").disabled, null, { timeout: 60000 });
    await openAdd(page, "template");
    await page.selectOption("#actionTemplatePhase", "execute");
    await openAdd(page, "template");
    await page.click("#addActionTemplate");
    await page.waitForFunction(() => document.querySelector("#actionTemplateStatus").dataset.state === "success", null, { timeout: 20000 });
    await page.click("#saveAction");
    await page.waitForFunction(() => document.querySelector("#actionComposerStatus").textContent.startsWith("Salvo"), null, { timeout: 20000 });
    const reopenedId = await page.inputValue("#actionIdInput");
    savedId = reopenedId;
    savedRevision = (await (await fetch(new URL(`/api/actions/${reopenedId}`, origin), { headers: { Authorization: `Bearer ${token}` } })).json()).revision;
    created.push({ id: reopenedId, revision: savedRevision });
    // Muda o template: nova revisão, ajuste diferente.
    const changed = await fetch(new URL("/api/templates/" + encodeURIComponent(testFile), origin), { method: "PUT",
      headers: { "Content-Type": "application/json", "If-Match": createdBody.etag, Authorization: `Bearer ${token}` },
      body: JSON.stringify(input({ localPosition: base.localPosition.map((value, index) => (index === 0 ? value + 0.05 : value)) })) });
    check("template de teste alterado (nova revisão)", changed.status === 200, `status ${changed.status}`);
    await page.reload();
    await page.waitForFunction(() => document.querySelector("main")?.dataset.activeWorkspace === "action", null, { timeout: 20000 });
    await openDetails(page, "actionOpen"); await openDetails(page, "actionAdvanced");
    await page.fill("#actionIdInput", reopenedId);
    await openDetails(page, "actionOpen"); await openDetails(page, "actionAdvanced");
    await page.click("#loadAction");
    await page.waitForFunction(() => document.querySelectorAll("#templateNotices li").length === 1, null, { timeout: 30000 });
    const notice = await page.textContent("#templateNotices");
    check("aviso de template mudou com Atualizar e Manter", /mudou desde que foi usado/.test(notice) &&
      await page.$("#templateNotices button[data-template-action=update]") !== null, notice.slice(0, 80));
    const fitBefore = await page.inputValue("#fitPositionX");
    await openAdd(page, "template");
    await page.click("#templateNotices button[data-template-action=update]");
    await page.waitForFunction(() => document.querySelector("#actionTemplateStatus").dataset.state === "success" || document.querySelector("#actionTemplateStatus").dataset.state === "warning" || document.querySelector("#actionTemplateStatus").dataset.state === "error", null, { timeout: 60000 });
    check("atualizar aplica o ajuste da revisão nova", await page.$eval("#templateNotices", el => el.children.length) === 0 &&
      (await page.inputValue("#fitPositionX")) !== fitBefore, `${fitBefore} → ${await page.inputValue("#fitPositionX")}`);
  } finally {
    await unlink(testPath).catch(() => {});
  }

  check("nenhum erro de página", errors.length === 0, errors.join(" | "));
} catch (error) {
  check("execução do check", false, error.message);
} finally {
  for (const { id, revision } of created) {
    const removal = await fetch(new URL(`/api/actions/${id}`, origin), { method: "DELETE", headers: { "If-Match": `"${revision}"`, Authorization: `Bearer ${token}` } });
    console.log(`limpeza: ação de teste removida (${removal.status})`);
    // A gravação também escreve a definição na pasta de ações do Unity; remove a cópia de teste.
    for (const ext of [".json", ".json.meta"]) {
      await unlink(new URL(`../../Freyja/Assets/_Project/Studio/Actions/Definitions/${id}${ext}`, import.meta.url)).catch(() => {});
    }
  }
  await browser.close();
}

const failed = results.filter(item => !item.ok).length;
console.log(`\n${results.length - failed}/${results.length} verificações passaram`);
process.exit(failed ? 1 : 0);
