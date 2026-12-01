// Gate de equivalência da spec 118 (T010/T011): mão direita, preview × Unity, em 5 instantes por caso.
// Pré-requisito: /tmp/freyja-evidence/118-unity-{speed,trim}.json gerados pelo teste Unity
// `StudioActionEquivalenceSampler` (include-explicit). Este script mede o preview, compara e grava a evidência
// em /tmp/freyja-evidence/118-gate-result.json (fora do Git). Apaga a ação de teste ao final.
// Uso: node gate-118-equivalence.check.mjs [url]
import { chromium } from "playwright-core";
import { existsSync, readFileSync, writeFileSync } from "node:fs";
import { randomUUID } from "node:crypto";

const url = (process.argv[2] ?? "http://127.0.0.1:18009/avancado?probe=118").replace(/#.*$/, "");
const evidenceDir = "/tmp/freyja-evidence";
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);
const token = process.env.STUDIO_AGENT_TOKEN ?? readFileSync(".env.studio", "utf8").match(/^STUDIO_AGENT_TOKEN=(.*)$/m)?.[1]?.trim();
const TOL_MM = 5, TOL_DEG = 1, FRAME = 1 / 30;
const api = (base, path, options = {}) => fetch(new URL("/api/actions" + path, base), { ...options,
  headers: { authorization: "Bearer " + token, "content-type": "application/json", ...(options.headers ?? {}) } });

const catalog = await (await fetch(new URL("/api/source-catalog", url))).json();
const clipNamed = (name) => catalog.items.find(item => item.type === "animation" && item.name === name && item.status === "ready");
const pick = clipNamed("PickUp_Table"), interact = clipNamed("Interact"), throwing = clipNamed("FishingThrow01");
if (!pick || !interact || !throwing) { console.log("BLOQUEIO: clips do caso real ausentes na geração atual."); process.exit(2); }
const handPath = interact.bones.find(bone => bone.semanticId === "RightHand")?.nodePath;
if (!handPath) { console.log("BLOQUEIO: osso RightHand ausente no catálogo."); process.exit(2); }
const segment = (clip, phase) => ({ id: randomUUID(), clip: { guid: clip.sourceAsset.guid, localFileId: clip.sourceAsset.localFileId },
  durationSeconds: clip.durationSeconds, playback: "once", speed: 1, phase });
const document = {
  schemaVersion: 4, id: randomUUID(), name: "Gate 118 teste", catalogGenerationId: catalog.generationId,
  rig: { ...interact.character, signature: interact.rigSignature },
  segments: [segment(pick, "enter"), segment(interact, "execute"), segment(throwing, "exit")],
  prop: null, events: [], repeat: { mode: "once", count: null, stop: null },
};
const createdResponse = await api(url, "", { method: "POST", body: JSON.stringify(document) });
if (createdResponse.status !== 201) { console.log("FALHA ao criar a ação de teste: " + createdResponse.status); process.exit(1); }
const created = await createdResponse.json();

// Instantes fixados antes da medição (iguais aos do sampler Unity).
const CASES = { speed: [0.3, 0.9, 1.5, 2.2, 3.0], trim: [0.3, 0.9, 2.0, 3.0, 3.8] };
const unity = Object.fromEntries(Object.keys(CASES).map(name => [name, JSON.parse(readFileSync(`${evidenceDir}/118-unity-${name}.json`, "utf8"))]));

const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
await context.addInitScript(value => { sessionStorage.setItem("freyja-studio-authoring", value); }, token);
const page = await context.newPage();
const errors = [];
page.on("pageerror", error => errors.push(error.message));
page.on("dialog", dialog => dialog.accept());
const waitStatus = (prefix) => page.waitForFunction(text => document.querySelector("#actionComposerStatus").textContent.startsWith(text), prefix, { timeout: 15000 });
const setField = (label, value) => page.$eval(`input[aria-label="${label}"]`, (el, v) => { el.value = String(v); el.dispatchEvent(new Event("change")); }, value);
let currentTimes = [];
const preview = async (expectedTotal) => {
  await page.click("#previewSequence");
  await page.waitForFunction(total => Math.abs(Number(document.querySelector("#time").max) - total) < 0.002, expectedTotal, { timeout: 30000 });
  return page.evaluate(([times, path]) => window.freyja118Probe.sample(times, path), [currentTimes, handPath]);
};

// Matrizes e quaternions para comparar rotação sob espelhamento.
const quatToMat = ([x, y, z, w]) => [
  [1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
  [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
  [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]];
const mul = (a, b) => a.map((row, i) => b[0].map((_, j) => row.reduce((acc, _v, k) => acc + a[i][k] * b[k][j], 0)));
const transpose = (m) => m[0].map((_, j) => m.map(row => row[j]));
const angleDeg = (a, b) => { const r = mul(transpose(a), b); const tr = r[0][0] + r[1][1] + r[2][2]; return Math.acos(Math.min(1, Math.max(-1, (tr - 1) / 2))) * 180 / Math.PI; };
const MIRRORS = { identidade: [1, 1, 1], "espelho x": [-1, 1, 1], "espelho y": [1, -1, 1], "espelho z": [1, 1, -1] };
const applyPos = (s, p) => [p[0] * s[0], p[1] * s[1], p[2] * s[2]];
const applyRot = (s, q) => { const m = quatToMat(q); const d = [[s[0], 0, 0], [0, s[1], 0], [0, 0, s[2]]]; return mul(mul(d, m), d); };
const dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]);

const result = { ruler: { tolMm: TOL_MM, tolDeg: TOL_DEG, frameSeconds: FRAME }, cases: {} };
try {
  await page.goto(url + "#acao");
  await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "action");
  await page.fill("#actionLibraryQuery", created.name);
  await page.locator(".action-library-item", { hasText: created.name }).first().getByRole("button", { name: `Abrir ${created.name}` }).click();
  await waitStatus("Ação aberta");
  await page.click("#convertActionV5");
  await page.waitForSelector('input[aria-label^="Velocidade de"]', { timeout: 15000 });

  // Caso speed: Interact a 2× (exit inteiro). Caso trim: Interact a 1× e saída com trecho 0,2–1,3 s.
  const interactLabel = `Velocidade de ${interact.name}`;
  currentTimes = CASES.speed;
  await setField(interactLabel, 2);
  const speedSamples = await preview(3.1333);
  currentTimes = CASES.trim;
  await setField(interactLabel, 1);
  await setField(`Início do trecho (s) de ${throwing.name}`, 0.2);
  const trimSamples = await preview(3.9333);
  result.previewSamples = { speed: speedSamples, trim: trimSamples };

  // Calibração de convenção de eixos: escolhe o espelho que melhor casa a pose de repouso (t = 0,3 s) em ambos os casos.
  const calib = Object.entries(MIRRORS).map(([label, s]) => ({ label, s,
    err: dist(applyPos(s, unity.speed.samples[0].pos), result.previewSamples.speed[0].pos) * 1000 }))
    .sort((a, b) => a.err - b.err)[0];
  result.calibration = { mapping: calib.label, restPositionErrorMm: Number(calib.err.toFixed(3)) };

  for (const name of Object.keys(CASES)) {
    const rows = unity[name].samples.map((u, i) => {
      const p = result.previewSamples[name][i];
      const posMm = dist(applyPos(calib.s, u.pos), p.pos) * 1000;
      const rotDeg = angleDeg(applyRot(calib.s, u.rot), quatToMat(p.rot));
      return { t: u.t, posMm: Number(posMm.toFixed(3)), rotDeg: Number(rotDeg.toFixed(3)), ok: posMm <= TOL_MM && rotDeg <= TOL_DEG };
    });
    result.cases[name] = { rows, maxPosMm: Math.max(...rows.map(r => r.posMm)), maxRotDeg: Math.max(...rows.map(r => r.rotDeg)), pass: rows.every(r => r.ok) };
  }
  result.errors = errors;
} catch (error) {
  result.error = error.message;
} finally {
  await browser.close();
  const current = await (await api(url, "/" + created.id)).json();
  await api(url, "/" + created.id, { method: "DELETE", headers: { "if-match": `"${current.revision}"` } });
  writeFileSync(`${evidenceDir}/118-gate-result.json`, JSON.stringify(result, null, 2));
}
console.log(JSON.stringify({ calibration: result.calibration, cases: Object.fromEntries(Object.entries(result.cases ?? {}).map(([k, v]) => [k, { maxPosMm: v.maxPosMm, maxRotDeg: v.maxRotDeg, pass: v.pass }])), error: result.error, errors: errors.length }, null, 2));
