// Atalho Biblioteca → Encaixe no Studio completo (spec 121): a prévia mostra a combinação escolhida
// no tamanho certo, inclusive quando o atalho é usado logo após abrir a página.
// Uso: node ui-library-shortcut.check.mjs [url] [pastaDeCapturas]
// Env: CLIP (padrão PickUp_Table), PROP (padrão WaterBucket), REPEAT (padrão 5).
import { chromium } from "playwright-core";
import { existsSync } from "node:fs";
import { join } from "node:path";

const base = (process.argv[2] ?? "http://127.0.0.1:18009/").replace(/#.*$/, "").replace(/\/?$/, "/");
const shots = process.argv[3] ?? null;
const clipName = process.env.CLIP ?? "PickUp_Table";
const propName = process.env.PROP ?? "WaterBucket";
const repeat = Number(process.env.REPEAT ?? 5);
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);
const results = [];
const check = (name, ok, detail = "") => results.push({ name, ok: Boolean(ok), detail });

const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
try {
  for (let run = 1; run <= repeat; run++) {
    // Contexto novo a cada rodada: sem cache nem rascunho de rodadas anteriores.
    const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
    const page = await context.newPage();
    const errors = [];
    page.on("pageerror", (error) => errors.push(error.message));
    await page.goto(base + "avancado#biblioteca");
    // Não espera a prévia inicial: usa o atalho assim que a Biblioteca tem opções.
    await page.waitForFunction(() => window.freyjaStudio && document.querySelectorAll("#sourceCharacter option").length > 1,
      null, { timeout: 30000 });
    const pick = async (selector, name) => {
      const value = await page.$$eval(selector + " option", (options, text) =>
        options.find((option) => option.textContent.includes(text))?.value ?? "", name);
      if (value) await page.selectOption(selector, value);
      return value;
    };
    await pick("#sourceCharacter", "IvoBatista");
    const clipId = await pick("#sourceClip", clipName);
    const propId = await pick("#sourceProp", propName);
    check(`[${run}] ${clipName} e ${propName} disponíveis`, clipId && propId);
    await page.click("#useSourcePair");
    await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "attachment", null, { timeout: 30000 });
    await page.waitForFunction((name) => window.freyjaStudio.preview.clip?.exportedName === name &&
      document.querySelector("#loading").hidden, clipName, { timeout: 30000 });
    await page.waitForTimeout(500);
    const scene = await page.evaluate(async () => {
      const THREE = await import("three");
      const { preview } = window.freyjaStudio;
      preview.character.updateMatrixWorld(true);
      const body = new THREE.Box3();
      preview.character.traverse((object) => { if (object.isSkinnedMesh) body.union(new THREE.Box3().setFromObject(object)); });
      const center = body.getCenter(new THREE.Vector3()).project(preview.camera);
      return {
        clip: preview.clip?.exportedName,
        propWorldScale: preview.prop.getWorldScale(new THREE.Vector3()).x,
        height: body.getSize(new THREE.Vector3()).y,
        centerInView: Math.abs(center.x) < 1 && Math.abs(center.y) < 1 && center.z < 1,
        propParent: preview.prop.parent?.name ?? "",
      };
    });
    check(`[${run}] prévia usa ${clipName}`, scene.clip === clipName, scene.clip);
    check(`[${run}] prop preso à mão`, /RightHand|LeftHand/.test(scene.propParent), scene.propParent);
    check(`[${run}] prop no tamanho real (escala de mundo ≈ 1)`, Math.abs(scene.propWorldScale - 1) < 0.05, scene.propWorldScale.toFixed(3));
    check(`[${run}] personagem com altura humana`, scene.height > 1.4 && scene.height < 2.1, scene.height.toFixed(2) + " m");
    check(`[${run}] personagem no quadro`, scene.centerInView);
    check(`[${run}] sem erros de página`, errors.length === 0, errors.join(" | "));
    if (shots && run === 1) await page.locator("#viewport").screenshot({ path: join(shots, "library-shortcut.png") });
    await context.close();
  }
} finally {
  await browser.close();
}
for (const r of results) console.log(`${r.ok ? "ok  " : "FAIL"} ${r.name}${r.detail ? " — " + r.detail : ""}`);
const failed = results.filter((r) => !r.ok).length;
console.log(`\n${results.length - failed}/${results.length} verificações passaram.`);
process.exit(failed ? 1 : 0);
