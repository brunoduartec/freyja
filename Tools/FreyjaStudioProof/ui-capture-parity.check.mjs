// Verificação da paridade da captura (spec 133, FR-006 e SC-003) contra um Studio em execução.
// Uso: node ui-capture-parity.check.mjs [url] [actionId ...]   (padrão: http://127.0.0.1:18009; ids também em STUDIO_PARITY_ACTIONS)
// Precisa de uma ação salva em cada versão 5, 6 e 7 (ids informados). Para cada uma, pede captura pela API no mesmo
// instante, confere 201, dimensões do PNG, revisão e o ponto resolvido, e abre capture-preview.html para provar que o
// módulo compartilhado (action-scene-prep.js) carrega sem erro de módulo ou de página.
// Não compara pixels com a prévia do Studio: essa comparação exige o Editor/Studio aberto e fica como verificação manual.
// Token: STUDIO_AGENT_TOKEN ou .env.studio. Chrome: STUDIO_CHROME_PATH ou o do sistema.
import { chromium } from "playwright-core";
import { existsSync, readFileSync } from "node:fs";

const url = (process.argv[2] ?? "http://127.0.0.1:18009").replace(/\/$/, "");
const ids = process.argv.slice(3).concat((process.env.STUDIO_PARITY_ACTIONS ?? "").split(/[\s,]+/)).filter(Boolean);
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);
const token = process.env.STUDIO_AGENT_TOKEN ?? readFileSync(".env.studio", "utf8").match(/^STUDIO_AGENT_TOKEN=(.*)$/m)?.[1]?.trim();
const results = [];
const check = (name, ok, detail = "") => { results.push({ name, ok: Boolean(ok) }); console.log(`${ok ? "ok  " : "FAIL"} ${name}${detail ? " — " + detail : ""}`); };
const api = (path, options = {}) => fetch(new URL("/api/actions" + path, url), { ...options,
  headers: { authorization: "Bearer " + token, "content-type": "application/json", ...(options.headers ?? {}) } });

const actions = [];
for (const id of ids) {
  const response = await api("/" + id);
  if (!response.ok) { console.log(`BLOQUEIO: ação ${id} indisponível (${response.status}).`); process.exit(2); }
  actions.push(await response.json());
}
const versions = new Set(actions.map(action => action.schemaVersion));
if (![5, 6, 7].every(version => versions.has(version))) {
  console.log(`BLOQUEIO: faltam ações salvas nas versões 5, 6 e 7 (encontradas: ${[...versions].sort().join(", ") || "nenhuma"}).`);
  process.exit(2);
}

const TIME_SECONDS = 0.5;
for (const action of actions) {
  const response = await api(`/${action.id}/capture`, { method: "POST", body: JSON.stringify({
    revision: action.revision, timeSeconds: TIME_SECONDS, iterationLimit: 3, cameraPreset: "context", width: 480, height: 360 }) });
  const body = await response.json().catch(() => ({}));
  check(`v${action.schemaVersion}: captura pela API aceita (201)`, response.status === 201, `status ${response.status} ${body.message ?? ""}`.trim());
  if (response.status !== 201) continue;
  check(`v${action.schemaVersion}: revisão e instante gravados na captura`,
    body.revision === action.revision && body.timeSeconds === TIME_SECONDS, `t=${body.timeSeconds}`);
  // IHDR do PNG: largura e altura em bytes 16–23 (big-endian).
  const png = Buffer.from(body.pngBase64 ?? "", "base64");
  const width = png.length >= 24 ? png.readUInt32BE(16) : 0, height = png.length >= 24 ? png.readUInt32BE(20) : 0;
  check(`v${action.schemaVersion}: PNG com o tamanho pedido (480×360)`, width === 480 && height === 360, `${width}x${height}`);
}

const browser = await chromium.launch({ headless: true, executablePath, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
try {
  const page = await browser.newPage({ viewport: { width: 640, height: 480 } });
  const errors = [];
  page.on("pageerror", error => errors.push(error.message));
  page.on("console", message => { if (message.type() === "error") errors.push(message.text()); });
  await page.goto(new URL("/capture-preview.html", url).href, { waitUntil: "domcontentloaded" });
  const loaded = await page.waitForFunction(() => typeof window.renderAction === "function", null, { timeout: 15000 }).then(() => true, () => false);
  check("capture-preview.html carrega renderAction (módulos e allowlist do servidor)", loaded);
  check("nenhum erro de módulo ou de página na captura", errors.length === 0, errors.join(" | "));
} finally {
  await browser.close();
}

const failed = results.filter(result => !result.ok).length;
console.log(`\n${results.length - failed}/${results.length} verificações ok`);
process.exit(failed ? 1 : 0);
