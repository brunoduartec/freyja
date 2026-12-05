// Gate de equivalência da spec 118 (T010/T011), com critério relativo (decisão do usuário, 01/12/2026).
// Mão direita, preview × Unity, em três configurações: base (velocidade 1, sem trecho), speed (Interact a 2×)
// e trim (saída com início em 0,2 s). Cada instante de speed/trim é comparado com o instante base de mesmo
// ponto do clip. Critério:
//   - acréscimo de erro (capacidade − base) ≤ 2 mm e ≤ 0,5° em todo instante;
//   - nos instantes em que o erro-base também está dentro de 5 mm e 1°, o erro com a capacidade também precisa estar;
//   - fronteira: tempo total da prévia igual ao efetivo esperado, a menos de 1 quadro (1/30 s).
// Pré-requisito: /tmp/freyja-evidence/118-unity-{base,speed,trim}.json (teste Unity StudioActionEquivalenceSampler).
// Grava /tmp/freyja-evidence/118-gate-result.json (fora do Git). Apaga a ação de teste ao final.
// Uso: node gate-118-equivalence.check.mjs [url]
import { chromium } from "playwright-core";
import { openTimingDisclosures } from "./ui-action-panel.mjs";
import { existsSync, readFileSync, writeFileSync } from "node:fs";
import { randomUUID } from "node:crypto";

const url = (process.argv[2] ?? "http://127.0.0.1:18009/avancado?probe=118").replace(/#.*$/, "");
const evidenceDir = "/tmp/freyja-evidence";
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);
const token = process.env.STUDIO_AGENT_TOKEN ?? readFileSync(".env.studio", "utf8").match(/^STUDIO_AGENT_TOKEN=(.*)$/m)?.[1]?.trim();
const TOL_MM = 5, TOL_DEG = 1, INC_MM = 2, INC_DEG = 0.5, FRAME = 1 / 30;
const api = (path, options = {}) => fetch(new URL("/api/actions" + path, url), { ...options,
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
const createdResponse = await api("", { method: "POST", body: JSON.stringify(document) });
if (createdResponse.status !== 201) { console.log("FALHA ao criar a ação de teste: " + createdResponse.status); process.exit(1); }
const created = await createdResponse.json();

// Instantes fixados antes da medição; os do caso speed e trim apontam para o instante base de mesmo ponto do clip.
const TIMES = {
  base: [0.3, 0.9, 0.9667, 2.0, 2.1667, 3.2, 4.0],
  speed: [0.3, 0.9, 1.5, 2.2, 3.0],
  trim: [0.3, 0.9, 2.0, 3.0, 3.8],
};
const BASE_OF = {
  speed: { 0.3: 0.3, 0.9: 0.9667, 1.5: 2.1667, 2.2: 3.2, 3.0: 4.0 },
  trim: { 0.3: 0.3, 0.9: 0.9, 2.0: 2.0, 3.0: 3.2, 3.8: 4.0 },
};
const TOTAL = { base: 4.1333, speed: 3.1333, trim: 3.9333 };
const unity = Object.fromEntries(Object.keys(TIMES).map(name => [name, JSON.parse(readFileSync(`${evidenceDir}/118-unity-${name}.json`, "utf8"))]));

const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
await context.addInitScript(value => { sessionStorage.setItem("freyja-studio-authoring", value); }, token);
const page = await context.newPage();
const errors = [];
page.on("pageerror", error => errors.push(error.message));
page.on("dialog", dialog => dialog.accept());
const waitStatus = (prefix) => page.waitForFunction(text => document.querySelector("#actionComposerStatus").textContent.startsWith(text), prefix, { timeout: 15000 });
const setField = (label, value) => page.$eval(`input[aria-label="${label}"]`, (el, v) => { el.value = String(v); el.dispatchEvent(new Event("change")); }, value);
const previewAt = async (name) => {
  await page.waitForFunction(() => !document.querySelector("#timelinePlay").disabled, null, { timeout: 60000 });
  await page.waitForFunction(total => Math.abs(Number(document.querySelector("#time").max) - total) < 0.002, TOTAL[name], { timeout: 30000 });
  const max = Number(await page.$eval("#time", el => el.max));
  const samples = await page.evaluate(([times, path]) => window.freyja118Probe.sample(times, path), [TIMES[name], handPath]);
  return { max, samples };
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
const r4 = (v) => Number(v.toFixed(3));

const result = { criterion: { incrementMm: INC_MM, incrementDeg: INC_DEG, toleranceMm: TOL_MM, toleranceDeg: TOL_DEG, frameSeconds: FRAME }, configs: {}, cases: {} };
try {
  await page.goto(url + "#acao");
  await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "action");
  await page.fill("#actionLibraryQuery", created.name);
  await page.locator(".action-library-item", { hasText: created.name }).first().getByRole("button", { name: `Abrir ${created.name}` }).click();
  await waitStatus("Ação aberta");
  await openTimingDisclosures(page);
  await page.waitForSelector('input[aria-label^="Velocidade de"]', { timeout: 15000 });
  const interactLabel = `Velocidade de ${interact.name}`;

  // base: convertido e sem edições (velocidade 1, trecho inteiro).
  result.configs.base = await previewAt("base");
  // speed: Interact a 2×.
  await setField(interactLabel, 2);
  result.configs.speed = await previewAt("speed");
  // trim: Interact volta a 1× e a saída começa em 0,2 s.
  await setField(interactLabel, 1);
  await setField(`Início do trecho (s) de ${throwing.name}`, 0.2);
  result.configs.trim = await previewAt("trim");

  // Calibração de eixos pelo repouso (t = 0,3 s, base): o espelho com menor erro vale para tudo.
  const calib = Object.entries(MIRRORS).map(([label, s]) => ({ label, s,
    err: dist(applyPos(s, unity.base.samples[0].pos), result.configs.base.samples[0].pos) * 1000 }))
    .sort((a, b) => a.err - b.err)[0];
  result.calibration = { mapping: calib.label, restPositionErrorMm: r4(calib.err) };

  const errorOf = (name, i) => {
    const u = unity[name].samples[i], p = result.configs[name].samples[i];
    return { t: u.t, posMm: dist(applyPos(calib.s, u.pos), p.pos) * 1000, rotDeg: angleDeg(applyRot(calib.s, u.rot), quatToMat(p.rot)) };
  };
  const baseError = Object.fromEntries(unity.base.samples.map((u, i) => [u.t, errorOf("base", i)]));

  for (const name of ["speed", "trim"]) {
    const rows = unity[name].samples.map((u, i) => {
      const cap = errorOf(name, i);
      const base = baseError[BASE_OF[name][u.t]];
      const incPos = cap.posMm - base.posMm, incRot = cap.rotDeg - base.rotDeg;
      const incOk = incPos <= INC_MM && incRot <= INC_DEG;
      const absOk = base.posMm > TOL_MM || base.rotDeg > TOL_DEG || (cap.posMm <= TOL_MM && cap.rotDeg <= TOL_DEG);
      return { t: u.t, baseT: BASE_OF[name][u.t], capPosMm: r4(cap.posMm), capRotDeg: r4(cap.rotDeg), basePosMm: r4(base.posMm), baseRotDeg: r4(base.rotDeg),
        incPosMm: r4(incPos), incRotDeg: r4(incRot), incOk, absOk, ok: incOk && absOk };
    });
    const boundaryMs = Math.abs(result.configs[name].max - TOTAL[name]) * 1000;
    result.cases[name] = { rows, boundaryDiffMs: r4(boundaryMs), boundaryOk: boundaryMs <= FRAME * 1000,
      maxIncPosMm: r4(Math.max(...rows.map(r => r.incPosMm))), maxIncRotDeg: r4(Math.max(...rows.map(r => r.incRotDeg))),
      pass: rows.every(r => r.ok) && boundaryMs <= FRAME * 1000 };
  }
  result.baseErrors = unity.base.samples.map(u => ({ t: u.t, ...Object.fromEntries(Object.entries(baseError[u.t]).map(([k, v]) => [k, r4(v)])) }));
  result.errors = errors;
} catch (error) {
  result.error = error.message;
} finally {
  await browser.close();
  const current = await (await api("/" + created.id)).json();
  await api("/" + created.id, { method: "DELETE", headers: { "if-match": `"${current.revision}"` } });
  writeFileSync(`${evidenceDir}/118-gate-result.json`, JSON.stringify(result, null, 2));
}
console.log(JSON.stringify({ calibration: result.calibration, cases: Object.fromEntries(Object.entries(result.cases ?? {}).map(([k, v]) => [k, { pass: v.pass, boundaryDiffMs: v.boundaryDiffMs, maxIncPosMm: v.maxIncPosMm, maxIncRotDeg: v.maxIncRotDeg }])), error: result.error ?? null, pageErrors: errors.length }, null, 2));
