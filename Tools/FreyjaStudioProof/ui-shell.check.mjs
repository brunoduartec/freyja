// Verificação da barra comum e do painel de Configurações do Freyja Studio (spec 124).
// Confere as pastas fixas, os itens listados (contra GET /api/source-catalog), o estado de preparação
// e o link para o Encaixe antigo, nas duas telas (/ e /avancado).
// Uso: node ui-shell.check.mjs [url] [pastaDeCapturas]
//   url padrão: http://127.0.0.1:18009/
//   pastaDeCapturas opcional: salva templates.png (/), acao.png (/avancado) e painel.png (Configurações em /).
// Chrome: STUDIO_CHROME_PATH ou o Google Chrome do sistema (macOS).
import { chromium } from "playwright-core";
import { existsSync } from "node:fs";
import { join } from "node:path";

const url = process.argv[2] ?? "http://127.0.0.1:18009/";
const shots = process.argv[3] ?? null;
const origin = new URL(url).origin;
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);
const results = [];
const check = (name, ok, detail = "") => results.push({ name, ok: Boolean(ok), detail });

// Pastas fixas e itens esperados, tirados do próprio catálogo do serviço.
const catalog = await (await fetch(new URL("/api/source-catalog", origin))).json();
const folderPaths = {
  animations: catalog.folders?.animations?.path,
  props: catalog.folders?.props?.path,
  ivo: "Assets/_Project/Art/Characters/Residents/Moradores060/IvoBatista",
};
const inFolder = (item, folder) => typeof item.path === "string" && item.path.startsWith(folder + "/");
const expected = catalog.items.filter((item) =>
  (item.type === "animation" && inFolder(item, folderPaths.animations)) ||
  (item.type === "prop" && inFolder(item, folderPaths.props)));
const expectedPending = expected.filter((item) => item.status !== "ready").length;

const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
const page = await context.newPage();
const errors = [];
page.on("pageerror", (error) => errors.push(error.message));

const openSettings = async () => {
  await page.click("#studioSettingsButton");
  await page.waitForFunction(() => document.getElementById("studioSettings").open, null, { timeout: 10000 });
  // Espera a lista chegar do catálogo.
  await page.waitForFunction(() => document.querySelector("#studioFolders dd code") !== null, null, { timeout: 10000 }).catch(() => {});
  await page.waitForTimeout(300);
};

async function checkSettingsPanel(label) {
  await openSettings();
  const foldersText = await page.textContent("#studioFolders");
  for (const [name, path] of Object.entries(folderPaths)) {
    check(`${label}: pasta ${name} listada`, path && foldersText.includes(path), path ?? "(sem caminho)");
  }

  const rows = await page.$$eval("#studioItems li[data-status]", (items) => items.map((li) => li.dataset.status));
  check(`${label}: ${expected.length} itens nas pastas fixas`, rows.length === expected.length, `painel ${rows.length}, catálogo ${expected.length}`);
  const validStatus = rows.every((status) => ["ready", "failed", "not-prepared"].includes(status));
  check(`${label}: cada item tem data-status válido`, validStatus && rows.length > 0, rows.join(", "));

  const prepareHidden = await page.$eval("#studioPrepare", (button) => button.hidden);
  if (expectedPending === 0) {
    check(`${label}: tudo pronto, botão Preparar oculto`, prepareHidden);
  } else {
    // Este check roda sem chave de autoria: com pendentes, o botão fica oculto e o aviso pede para conectar.
    const hint = await page.textContent("#studioPrepareHint");
    check(`${label}: pendentes (${expectedPending}) sem autoria — botão oculto e aviso para conectar`,
      prepareHidden && /Conecte a autoria/.test(hint), `oculto ${prepareHidden} · ${hint}`);
  }

  const href = await page.getAttribute("#studioAttachmentLink", "href");
  check(`${label}: link do Encaixe aponta para /avancado#encaixe`, typeof href === "string" && href.endsWith("/avancado#encaixe"), String(href));

  // Só a tela avançada tem os controles de autoria antigos; a de Templates usa o campo da seção Conexão.
  if (label === "Avançado") {
    const inside = await page.$eval("#authoringButton", (el) => Boolean(el.closest("#studioSettings")));
    check(`${label}: #authoringButton dentro de Configurações`, inside);
  } else {
    check(`${label}: seção Conexão dentro de Configurações`, await page.locator("#studioSettings #studioConnection").count() === 1);
  }

  await page.keyboard.press("Escape");
  await page.waitForTimeout(150);
}

// Tela de Templates.
await page.goto(origin + "/");
await page.waitForFunction(() => document.querySelector("#studioSettingsButton"));
await checkSettingsPanel("Templates");
if (shots) {
  await page.screenshot({ path: join(shots, "templates.png") });
  await openSettings();
  await page.screenshot({ path: join(shots, "painel.png") });
  await page.keyboard.press("Escape");
}

// Tela avançada.
await page.goto(origin + "/avancado");
await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace, null, { timeout: 15000 });
await checkSettingsPanel("Avançado");
if (shots) await page.screenshot({ path: join(shots, "acao.png") });

check("sem erros de JavaScript", errors.length === 0, errors.join(" | "));
await browser.close();

for (const result of results) console.log(`${result.ok ? "ok  " : "FAIL"} ${result.name}${result.detail ? " — " + result.detail : ""}`);
const failed = results.filter((result) => !result.ok).length;
console.log(`\n${results.length - failed}/${results.length} verificações passaram.`);
process.exit(failed ? 1 : 0);
