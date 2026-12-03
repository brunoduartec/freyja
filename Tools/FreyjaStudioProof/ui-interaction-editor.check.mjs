// Verificação mínima da tela "Pontos de interação" (spec 133, T004/T007 parcial): abre interaction.html contra um
// servidor local e confere título, link no menu do shell, canvas do preview e ausência de erros de console/página.
// Não grava nada: só lê a página. A lógica do editor está nos testes Node (interaction-editor-*.test.mjs).
// Uso: node ui-interaction-editor.check.mjs [url] [pastaDeCapturas]
//   url padrão: http://127.0.0.1:18123/interacao (não usar a porta 18009 do Studio principal)
//   pastaDeCapturas opcional: salva interacao.png.
// Chrome: STUDIO_CHROME_PATH ou o Google Chrome do sistema (macOS).
import { chromium } from "playwright-core";
import { existsSync } from "node:fs";
import { join } from "node:path";

const url = process.argv[2] ?? "http://127.0.0.1:18123/interacao";
const shots = process.argv[3] ?? null;
const origin = new URL(url).origin;
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);
const results = [];
const check = (name, ok, detail = "") => results.push({ name, ok: Boolean(ok), detail });

const consoleErrors = [];
const pageErrors = [];
const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-gl=swiftshader", "--enable-unsafe-swiftshader"] });
try {
  const page = await browser.newPage({ viewport: { width: 1360, height: 860 } });
  page.on("console", (message) => {
    if (message.type() !== "error") return;
    // 404 de favicon não é falha da tela.
    if (/favicon/i.test(message.location().url ?? "") || /favicon/i.test(message.text())) return;
    consoleErrors.push(message.text());
  });
  page.on("pageerror", (error) => pageErrors.push(error.message));

  const response = await page.goto(url, { waitUntil: "networkidle" });
  check("resposta HTTP 200", response?.status() === 200, `status ${response?.status()}`);
  check("título da página", /Pontos de interação/.test(await page.title()), await page.title());
  check("link no menu do shell", await page.locator('.studio-nav a[href="/interacao"]').count() === 1);
  check("link marcado como página atual", await page.locator('.studio-nav a[href="/interacao"][aria-current="page"]').count() === 1);
  check("menu com Template, Ação, Rotina e Pontos", await page.locator('.studio-nav a').count() === 4);
  check("preview com canvas WebGL", await page.locator("#viewport canvas").count() === 1);
  check("lista de slots presente", await page.locator("#slotList").count() === 1);
  await page.waitForFunction(() => document.querySelector("#connection")?.textContent?.trim().length > 0, null, { timeout: 15000 })
    .catch(() => {});
  check("estado de conexão preenchido", (await page.textContent("#connection"))?.trim().length > 0);
  check("sem texto de depuração no painel", !/undefined|NaN/.test(await page.textContent("main")));
  if (shots) await page.screenshot({ path: join(shots, "interacao.png"), fullPage: true });
} finally {
  await browser.close();
}

check("sem erros de console", consoleErrors.length === 0, consoleErrors.join(" | "));
check("sem exceções de página", pageErrors.length === 0, pageErrors.join(" | "));

for (const result of results) console.log(`${result.ok ? "ok  " : "FAIL"} ${result.name}${result.detail && !result.ok ? ` · ${result.detail}` : ""}`);
const failed = results.filter((result) => !result.ok);
console.log(`${origin} · ${results.length - failed.length}/${results.length} verificações`);
process.exit(failed.length ? 1 : 0);
