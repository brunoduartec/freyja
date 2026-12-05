// Verificação da navegação e das telas do Freyja Studio (spec 124) contra um Studio em execução.
// Cobre: barra comum (Template · Ação), painel de Configurações nas duas telas, rascunho
// da Ação (marcador não salvo, prévia, troca de tela) e os atalhos #acao, #biblioteca, #encaixe.
// Uso: node ui-workspaces.check.mjs [url] [pastaDeCapturas]
//   url padrão: http://127.0.0.1:18009/ (a tela /avancado é derivada da mesma origem).
//   pastaDeCapturas é opcional; se informada, salva as capturas da tela de Ação.
// Chrome: STUDIO_CHROME_PATH ou o Google Chrome do sistema (macOS).
import { chromium } from "playwright-core";
import { openAdd, openDetails } from "./ui-action-panel.mjs";
import { existsSync } from "node:fs";
import { join } from "node:path";

const url = process.argv[2] ?? "http://127.0.0.1:18009/";
const shots = process.argv[3] ?? null;
const origin = new URL(url).origin;
const templatesUrl = origin + "/";
const advancedUrl = origin + "/avancado";
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);

const results = [];
const check = (name, ok, detail = "") => results.push({ name, ok: Boolean(ok), detail });

const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
const page = await context.newPage();
const errors = [];
page.on("pageerror", (error) => errors.push(error.message));

const activeWorkspace = () => page.$eval("main", (main) => main.dataset.activeWorkspace);
const currentLink = () => page.textContent(".studio-nav a[aria-current=page]");
const dialogOpen = () => page.$eval("#studioSettings", (dialog) => dialog.open);
const waitWorkspace = (name) => page.waitForFunction((target) => document.querySelector("main").dataset.activeWorkspace === target, name, { timeout: 15000 })
  .then(() => true, () => false);

// Abre e fecha o painel de Configurações de três jeitos: Escape, botão Fechar e clique no fundo.
async function settingsCycle(label) {
  await page.click("#studioSettingsButton");
  await page.waitForFunction(() => document.getElementById("studioSettings").open, null, { timeout: 5000 }).catch(() => {});
  check(`${label}: ⚙ abre Configurações`, await dialogOpen());

  await page.keyboard.press("Escape");
  await page.waitForTimeout(150);
  check(`${label}: Escape fecha Configurações`, !(await dialogOpen()));

  await page.click("#studioSettingsButton");
  await page.waitForFunction(() => document.getElementById("studioSettings").open, null, { timeout: 5000 }).catch(() => {});
  await page.click("#studioSettingsClose");
  await page.waitForTimeout(150);
  check(`${label}: botão Fechar fecha Configurações`, !(await dialogOpen()));

  await page.click("#studioSettingsButton");
  await page.waitForFunction(() => document.getElementById("studioSettings").open, null, { timeout: 5000 }).catch(() => {});
  // Clique fora do conteúdo (fundo): escolhe um ponto fora da caixa do painel, que fica à direita.
  const box = await page.locator("#studioSettings").boundingBox();
  const outside = box && box.x > 20 ? { x: 10, y: 10 } : { x: 1430, y: 890 };
  await page.mouse.click(outside.x, outside.y);
  await page.waitForTimeout(150);
  check(`${label}: clique no fundo fecha Configurações`, !(await dialogOpen()), `ponto ${outside.x},${outside.y}`);
}

// 1. Barra comum na tela de Templates.
await page.goto(templatesUrl);
await page.waitForFunction(() => document.querySelector("#studioSettingsButton"));
check("Templates: link atual é Template", (await currentLink()) === "Template", await currentLink());

// Rascunho de nome na tela de Templates sobrevive a abrir/fechar Configurações.
await page.fill("#name", "Rascunho de teste");
await settingsCycle("Templates");
check("Templates: rascunho do nome mantido após Configurações", (await page.inputValue("#name")) === "Rascunho de teste",
  await page.inputValue("#name"));

await page.click('.studio-nav a:has-text("Ação")');
const toAction = await page.waitForURL(/\/avancado#acao$/, { timeout: 15000 }).then(() => true, () => false);
check("Templates → Ação: navega para /avancado#acao", toAction, page.url());
check("Ação: workspace action ativo", await waitWorkspace("action"));
check("Ação: link atual é Ação", (await currentLink()) === "Ação", await currentLink());

await page.click('.studio-nav a:has-text("Template")');
const backToTemplates = await page.waitForURL((u) => u.pathname === "/", { timeout: 15000 }).then(() => true, () => false);
check("Ação → Template: volta para /", backToTemplates, page.url());
check("Templates de volta: link atual é Template", (await currentLink()) === "Template", await currentLink());

// 2. Tela avançada: sem hash, #biblioteca e #encaixe.
await page.goto(advancedUrl);
await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace, null, { timeout: 15000 });
check("/avancado sem hash: workspace action", (await activeWorkspace()) === "action", await activeWorkspace());
check("/avancado: link atual é Ação", (await currentLink()) === "Ação", await currentLink());
check("/avancado: Configurações fechadas sem hash", !(await dialogOpen()));

await page.goto(advancedUrl + "#biblioteca");
await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "action", null, { timeout: 15000 });
await page.waitForFunction(() => document.getElementById("studioSettings").open, null, { timeout: 10000 }).catch(() => {});
check("/avancado#biblioteca: workspace action e Configurações abertas", (await activeWorkspace()) === "action" && (await dialogOpen()),
  `workspace ${await activeWorkspace()}, dialog ${await dialogOpen()}`);
await page.keyboard.press("Escape");
await page.waitForTimeout(150);

await page.goto(advancedUrl + "#encaixe");
await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "attachment", null, { timeout: 15000 }).catch(() => {});
check("/avancado#encaixe: workspace attachment", (await activeWorkspace()) === "attachment", await activeWorkspace());
const note = page.locator(".studio-advanced-note").first();
check("/avancado#encaixe: aviso .studio-advanced-note visível", await note.isVisible());
const noteLink = await note.locator("a").first().getAttribute("href").catch(() => null);
check("/avancado#encaixe: aviso leva para /", noteLink === "/" || noteLink === origin + "/", String(noteLink));

// Estrutura nova: abas antigas ocultas, biblioteca fora do alcance.
// Atenção: styles.css define display:flex em .workspace-tabs, o que sobrepõe o atributo hidden (ver relatório).
check(".workspace-tabs oculto", await page.locator(".workspace-tabs").first().isHidden(),
  `display ${await page.$eval(".workspace-tabs", (el) => getComputedStyle(el).display)}`);
check("#panelLibrary oculto", await page.locator("#panelLibrary").first().isHidden());
for (const selector of ["#chooseModelFolder", "#sourceCharacter", "#prepareSources"]) {
  check(`${selector} não visível para o usuário`, !(await page.locator(selector).first().isVisible()));
}

// 3. Configurações na tela avançada e autoria dentro do painel.
await settingsCycle("Avançado");
check("#authoringButton dentro de #studioSettings", await page.$eval("#authoringButton", (el) => Boolean(el.closest("#studioSettings"))));

// 4. Rascunho da Ação: marcador não salvo, prévia e troca de tela.
await page.goto(advancedUrl + "#acao");
await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "action", null, { timeout: 15000 });
await page.waitForFunction(() => document.querySelectorAll("#actionClipPicker .clip-option").length > 1, null, { timeout: 20000 }).catch(() => {});
const clipValues = await page.$$eval("#actionClipPicker .clip-option.state-ready", (nodes) => nodes.map((n) => n.dataset.id));
if (clipValues.length) {
  const clipValue = clipValues[0];
  await openAdd(page, "clip");
  await page.click(`#actionClipPicker .clip-option[data-id="${clipValue}"]`);
  await openAdd(page, "clip");
  await page.click("#addActionClip");
  const dotShown = await page.$eval("#tabAction .unsaved-dot", (dot) => !dot.hidden).catch(() => false);
  const segments = await page.$$eval("#sequenceSegments > li", (items) => items.length);
  check("Ação: adicionar clip marca rascunho não salvo", dotShown && segments === 1, `marcador ${dotShown}, segmentos ${segments}`);
  check("Ação: prévia carregada com um segmento (sem botão)", await page.waitForFunction(() => !document.querySelector("#timelinePlay").disabled, null, { timeout: 60000 }).then(() => true, () => false));

  // Sai para o Encaixe e volta pela barra: o rascunho continua.
  await page.click('.studio-nav a:has-text("Ação")');
  await page.waitForTimeout(200);
  // Troca de hash na mesma página (sem recarregar), como a barra faz.
  await page.evaluate(() => { location.hash = "#encaixe"; });
  await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "attachment", null, { timeout: 15000 }).catch(() => {});
  await page.evaluate(() => { location.hash = "#acao"; });
  await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "action", null, { timeout: 15000 }).catch(() => {});
  const segmentsAfter = await page.$$eval("#sequenceSegments > li", (items) => items.length);
  check("Ação: rascunho mantido ao sair e voltar", segmentsAfter === 1, `segmentos ${segmentsAfter}`);
  if (shots) await page.screenshot({ path: join(shots, "workspace-action.png") });
} else {
  check("Ação: rascunho com clip", false, "nenhum clip pronto e habilitado no seletor");
}

check("sem erros de JavaScript", errors.length === 0, errors.join(" | "));
await browser.close();

for (const result of results) console.log(`${result.ok ? "ok  " : "FAIL"} ${result.name}${result.detail ? " — " + result.detail : ""}`);
const failed = results.filter((result) => !result.ok).length;
console.log(`\n${results.length - failed}/${results.length} verificações passaram.`);
process.exit(failed ? 1 : 0);
