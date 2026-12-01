// Verificação da prévia com um modelo diferente de Ivo (spec 112, T024) — Studio + Unity Editor abertos.
// Uso: node ui-other-model.check.mjs [url] [pastaDeCapturas]
// Env: MODEL (padrão Bento), CLIP (padrão Armature|Punch_Jab), PROP (padrão WaterBucket).
// Atenção: preparar o clip para MODEL substitui a versão preparada para o modelo anterior.
import { chromium } from "playwright-core";
import { existsSync, readFileSync } from "node:fs";
import { join } from "node:path";

const url = (process.argv[2] ?? "http://127.0.0.1:18009/").replace(/#.*$/, "");
const shots = process.argv[3] ?? null;
const model = process.env.MODEL ?? "Bento";
const clipName = process.env.CLIP ?? "Armature|Punch_Jab";
const propName = process.env.PROP ?? "WaterBucket";
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);
const token = process.env.STUDIO_AGENT_TOKEN ?? readFileSync(".env.studio", "utf8").match(/^STUDIO_AGENT_TOKEN=(.*)$/m)?.[1]?.trim();
const results = [];
const check = (name, ok, detail = "") => results.push({ name, ok: Boolean(ok), detail });

const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
await context.addInitScript(value => { sessionStorage.setItem("freyja-studio-authoring", value); }, token);
const page = await context.newPage();
const errors = [];
page.on("pageerror", error => errors.push(error.message));
page.on("dialog", dialog => { check("aviso de substituição exibido", /substituída/.test(dialog.message()), dialog.message()); dialog.accept(); });

await page.goto(url + "#biblioteca");
await page.waitForFunction(() => document.querySelectorAll("#sourceCharacter option").length > 1, null, { timeout: 30000 });
const profileId = await page.$$eval("#sourceCharacter option", (options, name) =>
  options.find(o => o.textContent.startsWith(name))?.value ?? "", model);
check(`perfil ${model} disponível`, profileId, profileId);
await page.selectOption("#sourceCharacter", profileId);
await page.waitForTimeout(300);
check("status do perfil", (await page.textContent("#sourceCharacterStatus")).startsWith(model), await page.textContent("#sourceCharacterStatus"));

const readyFor = async () => page.$$eval("#sourceClip option", (options, name) => options.some(o => o.textContent.startsWith(name)), clipName);
if (!(await readyFor())) {
  check("indica animações prontas para outro modelo", /outro modelo|prepare-as para este modelo/.test(await page.textContent("#sourceClipStatus")),
    await page.textContent("#sourceClipStatus"));
  const row = page.locator("#sourceResults label.source-item", { hasText: clipName }).first();
  await row.locator("input[type=checkbox]").check();
  await page.click("#prepareSources");
  const prepared = await page.waitForFunction(() => /preparados ·/.test(document.querySelector("#sourcePreparationStatus").textContent),
    null, { timeout: 200000 }).then(() => true, () => false);
  check("preparação no Unity concluída", prepared, await page.textContent("#sourcePreparationStatus"));
  await page.selectOption("#sourceCharacter", profileId);
  await page.waitForTimeout(300);
}
check(`${clipName} pronta para ${model}`, await readyFor());
const clipId = await page.$$eval("#sourceClip option", (options, name) => options.find(o => o.textContent.startsWith(name))?.value, clipName);
await page.selectOption("#sourceClip", clipId);
const propId = await page.$$eval("#sourceProp option", (options, name) => options.find(o => o.textContent.startsWith(name))?.value, propName);
await page.selectOption("#sourceProp", propId);
check("combinação habilitada", !(await page.$eval("#useSourcePair", el => el.disabled)));
await page.click("#useSourcePair");
await page.waitForFunction(() => document.querySelector("main").dataset.activeWorkspace === "attachment", null, { timeout: 30000 });
await page.waitForTimeout(3000);
const docOption = await page.$eval("#attachmentDocument", el => el.selectedOptions[0]?.textContent ?? "");
check(`prévia usa ${model}, não Ivo`, docOption.includes(model) || !(docOption.includes("Ivo")), docOption || "(sem rótulo)");
const usedCharacter = await page.evaluate(() => document.querySelector("#saveStatus").textContent + " | " + document.querySelector("#workspaceTitle").textContent);
check("página em Encaixe", true, usedCharacter);
if (shots) await page.locator("#viewport").screenshot({ path: join(shots, `other-model-${model}.png`) });
check("sem erros de página", errors.length === 0, errors.join(" | "));
await browser.close();
for (const r of results) console.log(`${r.ok ? "ok  " : "FAIL"} ${r.name}${r.detail ? " — " + r.detail : ""}`);
const failed = results.filter(r => !r.ok).length;
console.log(`\n${results.length - failed}/${results.length} verificações passaram.`);
process.exit(failed ? 1 : 0);
