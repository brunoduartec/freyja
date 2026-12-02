// Ferramentas compartilhadas da validação manual (não commitar). Credencial lida de .env.studio, nunca impressa.
import { chromium } from "playwright-core";
import { readFileSync, mkdirSync, writeFileSync, appendFileSync, existsSync } from "node:fs";
import { randomUUID } from "node:crypto";

export const ORIGIN = "http://127.0.0.1:18009";
export const ROOT = "/Users/bruno.duartec/Documents/Projects/Freyja";
export const ART = (spec) => `${ROOT}/Artifacts/validacao-manual/${spec}`;
export const TOKEN = readFileSync(new URL("../.env.studio", import.meta.url), "utf8").match(/^STUDIO_AGENT_TOKEN=(.*)$/m)[1].trim();

export async function api(method, path, body, ifMatch) {
  const headers = { authorization: "Bearer " + TOKEN, "content-type": "application/json" };
  if (ifMatch) headers["if-match"] = ifMatch;
  const res = await fetch(ORIGIN + path, { method, headers, body: body === undefined ? undefined : JSON.stringify(body) });
  let json = null; try { json = await res.json(); } catch {}
  return { status: res.status, etag: res.headers.get("etag"), json };
}

export async function openBrowser() {
  const browser = await chromium.launch({ executablePath: "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
  return browser;
}
export async function newPage(browser, width = 1440, height = 900) {
  const ctx = await browser.newContext({ viewport: { width, height }, deviceScaleFactor: 1 });
  await ctx.addInitScript(v => sessionStorage.setItem("freyja-studio-authoring", v), TOKEN);
  const page = await ctx.newPage();
  page.errors = [];
  page.on("pageerror", e => page.errors.push(e.message));
  return page;
}
export async function openAction(page, path = "/avancado#acao") {
  await page.goto(ORIGIN + path);
  await page.waitForFunction(() => document.querySelector("main")?.dataset.activeWorkspace === "action", null, { timeout: 20000 });
  await page.waitForFunction(() => document.querySelectorAll("#actionClip option").length > 1, null, { timeout: 20000 });
}

export class Log {
  constructor(spec) {
    this.spec = spec; this.dir = ART(spec); mkdirSync(this.dir, { recursive: true });
    this.file = `${this.dir}/resultados.md`; this.items = [];
    if (!existsSync(this.file) || process.env.RESET_RESULTS === "1") writeFileSync(this.file, `# Resultados · ${spec}\n\nExecução: ${new Date().toISOString()}\n\n`);
    else appendFileSync(this.file, `\n## Nova parte · ${new Date().toISOString()}\n\n`);
  }
  // status: PASSOU | FALHOU | NÃO EXECUTÁVEL
  item(id, title, status, obs = "", images = []) {
    this.items.push({ id, title, status });
    const imgs = images.length ? `\n  - Imagens: ${images.map(i => `\`${i}\``).join(", ")}` : "";
    appendFileSync(this.file, `- **${id}** ${title}: **${status}**\n  - ${obs.replace(/\n/g, "\n  ")}${imgs}\n`);
    console.log(`[${this.spec}] ${id} ${status} — ${title}${obs ? " · " + obs.slice(0, 160) : ""}`);
  }
  note(text) { appendFileSync(this.file, `\n${text}\n`); console.log(text); }
}

export async function shot(page, spec, name, opts = {}) {
  const path = `${ART(spec)}/${name}.png`;
  await page.screenshot({ path, fullPage: opts.fullPage ?? false, ...(opts.clip ? { clip: opts.clip } : {}) });
  return `${name}.png`;
}
export const sleep = ms => new Promise(r => setTimeout(r, ms));
export { randomUUID };
