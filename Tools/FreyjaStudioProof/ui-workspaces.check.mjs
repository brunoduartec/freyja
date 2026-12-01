// Verificação das áreas do Studio (spec 113) contra um Studio em execução.
// Uso: node ui-workspaces.check.mjs [url] [pastaDeCapturas]
// Chrome: STUDIO_CHROME_PATH ou o Google Chrome do sistema (macOS).
import { chromium } from "playwright-core";
import { existsSync } from "node:fs";
import { join } from "node:path";

const url = process.argv[2] ?? "http://127.0.0.1:18009/";
const shots = process.argv[3] ?? null;
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);

const owners = {
  library: ["#panelLibrary", "#sourcePanel", "#chooseModelFolder", "#prepareSources"],
  attachment: [".transform-toolbar", "#modeTranslate", "#panelAttachment", "#save", "#positionX", "#activitySample"],
  action: ["#panelAction", "#actionComposer", "#addActionClip", "#saveAction"],
};
const shared = ["#viewport", "#playbackToggle", "#authoringButton", ".workspace-tabs"];
const results = [];
const check = (name, ok, detail = "") => { results.push({ name, ok, detail }); };

const browser = await chromium.launch({ executablePath, headless: true });
const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
const page = await context.newPage();
const errors = [];
page.on("pageerror", error => errors.push(error.message));
const visible = selector => page.locator(selector).first().isVisible();
const active = () => page.$eval("main", main => main.dataset.activeWorkspace);

await page.goto(url);
await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace);
check("área inicial resolvida", Boolean(await active()), await active());

for (const area of ["library", "attachment", "action"]) {
  await page.click(`.workspace-tabs [data-workspace="${area}"]`);
  const own = await Promise.all(owners[area].map(visible));
  const foreign = [];
  for (const [other, selectors] of Object.entries(owners)) {
    if (other === area) continue;
    for (const selector of selectors) if (await visible(selector)) foreign.push(selector);
  }
  const sharedOk = (await Promise.all(shared.map(visible))).every(Boolean);
  check(`SC-001 ${area}: só controles da área`, own.every(Boolean) && foreign.length === 0 && sharedOk,
    foreign.length ? "visíveis de outra área: " + foreign.join(", ") : `próprios ${own.filter(Boolean).length}/${own.length}, compartilhados ${sharedOk ? "ok" : "faltando"}`);
  check(`hash ${area}`, (await page.evaluate(() => location.hash)) === { library: "#biblioteca", attachment: "#encaixe", action: "#acao" }[area]);
  check(`título ${area}`, (await page.textContent("#workspaceTitle")).length > 0, await page.textContent("#workspaceTitle"));
  if (shots) await page.screenshot({ path: join(shots, `workspace-${area}.png`) });
}

// Teclado: a partir da Ação, → volta à Biblioteca; End vai à Ação; Home à Biblioteca.
await page.focus("#tabAction");
await page.keyboard.press("ArrowRight");
check("teclado →", await active() === "library" && await page.evaluate(() => document.activeElement.id) === "tabLibrary");
await page.keyboard.press("End");
check("teclado End", await active() === "action");
await page.keyboard.press("Home");
check("teclado Home", await active() === "library");

// Persistência e hash.
await page.click("#tabAction");
await page.reload();
await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace);
check("recarregar mantém a área", await active() === "action");
await page.goto(url.replace(/#.*$/, "") + "#encaixe");
await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "attachment");
check("#encaixe abre o Encaixe", true);
await page.evaluate(() => { location.hash = "#biblioteca"; });
await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "library");
check("hashchange troca a área", true);
await page.goto(url.replace(/#.*$/, "") + "#nada");
await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace);
check("hash inválido cai no salvo/padrão", ["library", "attachment", "action"].includes(await active()), await active());

// Não salvo: adicionar um clip marca a aba Ação e sobrevive à troca de área.
await page.click("#tabAction");
await page.waitForFunction(() => document.querySelectorAll("#actionClip option").length > 1, null, { timeout: 10000 }).catch(() => {});
const clipOptions = await page.$$eval("#actionClip option", options => options.filter(option => !option.disabled).map(option => option.value).filter(Boolean));
if (clipOptions.length) {
  await page.selectOption("#actionClip", clipOptions[0]);
  await page.click("#addActionClip");
  const dotAfterAdd = await page.isVisible("#tabAction .unsaved-dot");
  await page.click("#previewSequence");
  await page.waitForFunction(() => !document.getElementById("restoreActionPreview").hidden, null, { timeout: 10000 }).catch(() => {});
  const previewing = await page.isVisible("#restoreActionPreview");
  await page.click("#tabAttachment");
  await page.waitForFunction(() => document.getElementById("restoreActionPreview").hidden, null, { timeout: 10000 }).catch(() => {});
  const restored = await page.$eval("#restoreActionPreview", button => button.hidden);
  await page.click("#tabAction");
  const segments = await page.$$eval("#sequenceSegments li", items => items.length);
  check("SC-003 marcador e rascunho da ação", dotAfterAdd && segments === 1 && await page.isVisible("#tabAction .unsaved-dot"), `marcador ${dotAfterAdd}, segmentos ${segments}`);
  check("US2-2 prévia volta ao encaixe ao sair da Ação", previewing && restored, `pré-visualizando ${previewing}, restaurado ${restored}`);
  await page.fill("#actionName", "Verificação de área");
  await page.click("#saveAction");
  const dialogOpened = await page.waitForFunction(() => document.getElementById("authoringDialog").open, null, { timeout: 5000 }).then(() => true).catch(() => false);
  if (dialogOpened) await page.click("#cancelAuthoring");
  check("T015 diálogo de credencial mantém a área", await active() === "action",
    dialogOpened ? "diálogo aberto e cancelado na Ação" : "autoria já conectada; sem diálogo");
} else {
  check("SC-003 marcador e rascunho da ação", false, "nenhum clip pronto para testar");
}

// US3: atalhos da Biblioteca.
await page.click("#tabLibrary");
await page.waitForFunction(() => document.querySelectorAll("#sourceCharacter option").length > 1, null, { timeout: 10000 }).catch(() => {});
const profileValue = await page.$$eval("#sourceCharacter option", options => options.map(option => option.value).find(Boolean) ?? "");
if (profileValue) {
  await page.selectOption("#sourceCharacter", profileValue);
  const composeEnabled = await page.isEnabled("#composeWithProfile");
  if (composeEnabled) {
    await page.click("#composeWithProfile");
    const clips = await page.$$eval("#actionClip option", options => options.filter(option => option.value).length);
    check("US3 Compor ação com este modelo abre a Ação filtrada", await active() === "action" && clips > 0, `clips ${clips}`);
  } else check("US3 Compor ação com este modelo abre a Ação filtrada", false, "botão desabilitado com perfil escolhido");
  await page.click("#tabLibrary");
  const clipValue = await page.$$eval("#sourceClip option", options => options.map(option => option.value).find(Boolean) ?? "");
  const propValue = await page.$$eval("#sourceProp option", options => options.map(option => option.value).find(Boolean) ?? "");
  if (clipValue && propValue) {
    await page.selectOption("#sourceClip", clipValue);
    await page.selectOption("#sourceProp", propValue);
    page.once("dialog", dialog => dialog.dismiss());
    await page.click("#useSourcePair");
    await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "attachment", null, { timeout: 15000 }).catch(() => {});
    const leaveOpen = await page.$eval("#leaveDialog", dialog => dialog.open);
    if (leaveOpen) {
      await page.click('#leaveDialog [data-choice="discard"]');
      await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "attachment", null, { timeout: 15000 }).catch(() => {});
    }
    check("US3 Encaixar prop nesta combinação abre o Encaixe", await active() === "attachment", leaveOpen ? "após descartar rascunho" : "");
  } else check("US3 Encaixar prop nesta combinação abre o Encaixe", false, "sem animação e prop prontos para o perfil");
} else check("US3 atalhos da Biblioteca", false, "nenhum perfil disponível");

// Tela estreita.
await page.setViewportSize({ width: 800, height: 900 });
await page.click("#tabAttachment");
const narrowOk = await visible(".workspace-tabs") && await visible("#viewport") && await visible("#tabAction");
const overflow = await page.evaluate(() => document.documentElement.scrollWidth > window.innerWidth + 1);
check("≤ 900 px: abas e prévia visíveis, sem rolagem horizontal", narrowOk && !overflow, `overflow ${overflow}`);
if (shots) await page.screenshot({ path: join(shots, "workspace-narrow.png"), fullPage: false });

check("sem erros de JavaScript", errors.length === 0, errors.join(" | "));
await browser.close();

for (const result of results) console.log(`${result.ok ? "ok  " : "FAIL"} ${result.name}${result.detail ? " — " + result.detail : ""}`);
const failed = results.filter(result => !result.ok).length;
console.log(`\n${results.length - failed}/${results.length} verificações passaram`);
process.exit(failed ? 1 : 0);
