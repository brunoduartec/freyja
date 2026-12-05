// Verificação da tela "Pontos de interação" (spec 133, T007) no navegador.
// Sem argumentos: sobe um servidor próprio (porta 18131, ou STUDIO_CHECK_PORT) com dados temporários de fixture
// (catálogo de interação, objeto com limites, personagem e perfil criados pelo teste). Nada é gravado em Assets/
// nem em previews/ reais: todas as raízes apontam para uma pasta temporária que é apagada no fim.
// Com URL: só as verificações de página (modo antigo, T004). Uso: node ui-interaction-editor.check.mjs [url] [pastaDeCapturas]
// Cobre: criação e salvamento pela UI, estados, teclado (setas), desfazer, alerta de autoria da frente, duplicar/excluir slot,
// capacidade, troca de personagem sem mudar o perfil, reprodução sem ação publicada, conflito 412 com rascunho mantido.
// Não cobre (plano manual): arrasto do gizmo, reprodução e scrub com a ação real, malha GLB real, captura Unity.
// Chrome: STUDIO_CHROME_PATH ou o Google Chrome do sistema (macOS).
import { chromium } from "playwright-core";
import { spawn } from "node:child_process";
import { existsSync } from "node:fs";
import { mkdtemp, realpath, rm, writeFile, mkdir } from "node:fs/promises";
import { tmpdir } from "node:os";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const here = dirname(fileURLToPath(import.meta.url));
const externalUrl = process.argv[2] ?? null;
const shots = process.argv[3] ?? null;
const port = process.env.STUDIO_CHECK_PORT ?? "18131";
const url = externalUrl ?? `http://127.0.0.1:${port}/interacao`;
const origin = new URL(url).origin;
const TOKEN = "check-133-" + Math.random().toString(16).slice(2);
const OBJECT = { prefabGuid: "a".repeat(32), fileId: "100100000", displayPath: "Assets/_Project/Props/Banco.prefab" };
const CHARACTER_ID = "b".repeat(32) + ":5";
const ACTION_ID = "7d3b0c2e-1f4a-4b8e-9c1d-2a5e6f7a8b9c";
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);

const results = [];
const check = (name, ok, detail = "") => { results.push({ name, ok: Boolean(ok), detail }); };

// GLB mínimo (glTF 2.0 com um nó vazio): basta para o carregador e a rota de malha do objeto (T005b).
const VISUAL_GLB = "interaction/banco-visual.glb";
function minimalGlb() {
  const json = Buffer.from(JSON.stringify({ asset: { version: "2.0" }, scene: 0, scenes: [{ nodes: [0] }], nodes: [{ name: "BancoVisual" }] }));
  const body = Buffer.concat([json, Buffer.alloc((4 - (json.length % 4)) % 4, 0x20)]);
  const header = Buffer.alloc(12);
  header.write("glTF", 0, "ascii");
  header.writeUInt32LE(2, 4);
  header.writeUInt32LE(12 + 8 + body.length, 8);
  const chunkHeader = Buffer.alloc(8);
  chunkHeader.writeUInt32LE(body.length, 0);
  chunkHeader.write("JSON", 4, "ascii");
  return Buffer.concat([header, chunkHeader, body]);
}

// Fixture: raízes temporárias. Só leitura do que o servidor precisa; a gravação fica nesta pasta.
async function fixtureRoot() {
  // realpath: o servidor compara caminhos reais (em macOS, /var é link para /private/var).
  const root = await mkdtemp(join(await realpath(tmpdir()), "freyja-133-check-"));
  const previews = join(root, "previews");
  await mkdir(previews, { recursive: true });
  await mkdir(join(previews, "interaction"), { recursive: true });
  await writeFile(join(previews, VISUAL_GLB), minimalGlb());
  await writeFile(join(previews, "source-catalog.json"), JSON.stringify({
    schemaVersion: 1, generationId: "0".repeat(32), referenceCharacterHeightMeters: 1.77, folders: {},
    items: [{
      id: CHARACTER_ID, guid: "b".repeat(32), localFileId: "5", name: "Ivo", path: "Assets/Ivo.prefab", type: "model",
      status: "ready", diagnostic: "", previewPath: "generations/ivo.glb", hash: "c".repeat(64),
    }],
    interactionObjects: [{
      ...OBJECT, status: "ok", slots: [], bounds: { min: [-1, 0, -1], max: [1, 1, 1] },
      visual: { glb: VISUAL_GLB, localPosition: [0, 0, 0], localRotation: [0, 0, 0, 1] },
    }],
  }));
  await writeFile(join(previews, "interaction-catalog.json"), JSON.stringify({
    prefabGuids: ["a".repeat(32)],
    actions: { [ACTION_ID]: { revision: "1", capability: "sit" } },
    activityCapabilities: { sentar: "sit" },
  }));
  return { root, env: {
    PORT: port,
    STUDIO_AGENT_TOKEN: TOKEN,
    STUDIO_WORKSPACE: root,
    STUDIO_PREVIEW_ROOT: previews,
    STUDIO_DATA_ROOT: join(root, "data"),
    STUDIO_ACTIONS_ROOT: join(root, "actions"),
    STUDIO_IMPORTED_ACTIONS_ROOT: join(root, "imported-actions"),
    STUDIO_BRIDGE_ROOT: join(root, "bridge"),
    STUDIO_TEMPLATES_ROOT: join(root, "templates"),
    STUDIO_INTERACTION_CATALOG_PATH: join(previews, "interaction-catalog.json"),
    STUDIO_INTERACTION_APPLICATIONS_PATH: join(previews, "interaction-applications.json"),
  } };
}

async function startServer(env) {
  const child = spawn(process.execPath, [join(here, "server.mjs")], { cwd: here, env: { ...process.env, ...env }, stdio: ["ignore", "pipe", "pipe"] });
  let log = "";
  child.stdout.on("data", (chunk) => { log += chunk; });
  child.stderr.on("data", (chunk) => { log += chunk; });
  for (let attempt = 0; attempt < 100; attempt += 1) {
    if (child.exitCode !== null) throw new Error("Servidor não subiu: " + log.slice(0, 400));
    try {
      const response = await fetch(`http://127.0.0.1:${port}/api/source-catalog`, { headers: { Authorization: "Bearer " + TOKEN } });
      if (response.ok) return child;
    } catch { /* ainda subindo */ }
    await new Promise((resolve) => setTimeout(resolve, 100));
  }
  child.kill();
  throw new Error("Servidor de verificação não respondeu: " + log.slice(0, 400));
}

const apiFetch = (path, init = {}, token = TOKEN) => fetch(new URL(path, origin), {
  ...init,
  body: init.body === undefined ? undefined : JSON.stringify(init.body),
  headers: { ...(init.headers ?? {}), Authorization: "Bearer " + token, ...(init.body === undefined ? {} : { "Content-Type": "application/json" }) },
});

const profileBody = (revisionName = "Banco leste") => ({
  schemaVersion: 1, id: "banco-leste", name: revisionName, object: { ...OBJECT },
  slots: [{
    slotId: "slot_a1", activityIds: ["sentar"], action: { id: ACTION_ID, revision: "1" },
    approach: { position: [0, 0, 1], rotation: [0, 0, 0, 1] }, use: { position: [0, 0, 0.5], rotation: [0, 0, 0, 1] },
    label: "Assento leste",
  }],
});

async function runChecks(page, errors, pageErrors, { fixture }) {
  await page.waitForFunction(() => document.querySelector("#connection")?.textContent?.trim().length > 0, null, { timeout: 15000 })
    .catch(() => {});
  check("estado de conexão preenchido", (await page.textContent("#connection"))?.trim().length > 0);
  check("sem texto de depuração no painel", !/undefined|NaN/.test(await page.textContent("main")));
  if (!fixture) return;

  // Catálogo e criação: o objeto da fixture aparece; o rascunho começa com um slot.
  await page.waitForSelector("#connection:has-text('Autoria conectada')", { timeout: 15000 });
  check("autoria conectada com a chave da fixture", /Autoria conectada/.test(await page.textContent("#connection")));
  check("objeto interativo da fixture na lista", (await page.locator("#objectSelect option").count()) === 1);
  check("ação publicada e atividade no catálogo", (await page.locator("#actionSelect option").count()) >= 2 &&
    (await page.locator("#activitySelect option").count()) === 1);
  // Spec 152: a fixture não tem documento da ação no Studio, então o rótulo cai para o id curto; o tooltip traz o id completo.
  const actionOption = page.locator("#actionSelect option", { hasText: ACTION_ID.slice(0, 8) });
  check("seletor mostra id curto quando a ação não tem nome", (await actionOption.count()) === 1 &&
    (await actionOption.textContent()).trim() === `${ACTION_ID.slice(0, 8)}… · sit`, await actionOption.count() ? await actionOption.textContent() : "sem opção");
  check("tooltip da opção traz o id completo", (await actionOption.getAttribute("title")) === ACTION_ID);
  check("linha de ajuda explica a origem da lista", /publicadas como atividade no Unity/.test(await page.textContent("#actionHelp")));
  check("sem aviso de catálogo ausente", await page.locator("#catalogNotice").isHidden());
  check("dica de próximo passo antes de editar", /Editar este objeto/.test(await page.textContent("#nextStep")));
  const suggestedId = await page.getAttribute("#profileId", "placeholder");
  check("Id sugerido válido no campo", /^[a-z0-9][a-z0-9_-]{1,63}$/.test(suggestedId ?? ""), String(suggestedId));
  await page.click("#createProfile");
  await page.waitForSelector("#slotList button[data-slot]");
  check("um clique cria o rascunho com o Id sugerido, sem digitar", (await page.textContent("#notice")).includes(`"${suggestedId}"`), await page.textContent("#notice"));
  check("dica pede a ação do slot", /ação/.test(await page.textContent("#nextStep")));
  // Id digitado vence a sugestão (o rascunho sugerido ainda não foi alterado: sem confirmação de descarte pendente).
  page.once("dialog", (dialog) => dialog.accept());
  await page.fill("#profileId", "banco-leste");
  await page.fill("#profileName", "Banco leste");
  await page.click("#createProfile");
  await page.waitForSelector("#slotList button[data-slot]");
  check("rascunho criado com um slot", (await page.locator("#slotList button[data-slot]").count()) === 1);

  // Slot completo pela UI: ação, atividade e pontos (aproximação e uso) em campos numéricos.
  await page.selectOption("#actionSelect", ACTION_ID);
  await page.selectOption("#activitySelect", "sentar");
  const setPose = (pose, kind, values) => Promise.all(values.map((value, index) => page.locator(
    `#poseFields input[data-pose="${pose}"][data-kind="${kind}"][data-index="${index}"]`).evaluate((element, text) => {
    element.value = text;
    element.dispatchEvent(new Event("change", { bubbles: true }));
  }, String(value))));
  // Sequencial: cada change grava um passo no histórico.
  await setPose("approach", "position", [0, 0, 1]);
  await setPose("approach", "rotation", [0, 0, 0, 1]);
  await setPose("use", "position", [0, 0, -0.5]);
  await setPose("use", "rotation", [0, 0, 0, 1]);
  const statusChip = () => page.locator('#stateChips li[aria-current="step"]').textContent();
  check("slot completo: capacidade 1 de 1", /1 slot reservável de 1/.test(await page.textContent("#capacityText")));
  check("estado rascunho antes de salvar", /Rascunho/.test(await statusChip()));
  check("alerta de autoria: uso no encosto apontando para o banco", await page.locator("#facingAlert").isVisible());
  check("texto da frente com a seta do uso", /Frente do uso/.test(await page.textContent("#facingText")));
  await page.waitForFunction((glb) => document.querySelector("#sceneNote")?.textContent?.includes(glb), VISUAL_GLB, { timeout: 15000 })
    .catch(() => {});
  check("malha do objeto carregada a partir do visual.glb do catálogo", (await page.textContent("#sceneNote")).includes(VISUAL_GLB),
    await page.textContent("#sceneNote"));
  const visualResponse = await fetch(new URL(`/api/preview/${VISUAL_GLB}`, origin));
  check("rota de prévia serve o GLB declarado", visualResponse.ok && /model\/gltf-binary/.test(visualResponse.headers.get("content-type") ?? ""), String(visualResponse.status));
  const undeclared = await fetch(new URL("/api/preview/interaction/outro.glb", origin));
  check("rota de prévia recusa GLB não declarado no catálogo", undeclared.status === 404, String(undeclared.status));

  // Giro de 180° do uso (campos de rotação): a frente passa a apontar para fora; o alerta some.
  await setPose("use", "rotation", [0, 1, 0, 0]);
  check("giro de 180° do uso remove o alerta de autoria", await page.locator("#facingAlert").isHidden());
  await setPose("use", "rotation", [0, 0, 0, 1]);
  check("volta ao uso original: alerta volta", await page.locator("#facingAlert").isVisible());

  // Teclado no preview: seta move a aproximação (ponto ativo) e Ctrl+Z desfaz o passo.
  const zInput = page.locator('#poseFields input[data-pose="approach"][data-kind="position"][data-index="2"]');
  const zBefore = Number(await zInput.inputValue());
  await page.click("#viewport");
  await page.keyboard.press("ArrowUp");
  const zAfterKey = Number(await zInput.inputValue());
  check("seta do teclado move a aproximação 1 cm", Math.abs(zAfterKey - (zBefore + 0.01)) < 1e-6, `${zBefore} -> ${zAfterKey}`);
  await page.click("body", { position: { x: 5, y: 5 } });
  await page.keyboard.press("Control+z");
  check("Ctrl+Z desfaz o passo do teclado", Math.abs(Number(await zInput.inputValue()) - zBefore) < 1e-6);
  check("botão Desfazer habilitado após edição", await page.locator("#undo").isEnabled());

  // Salvar (POST): revisão 1 no servidor e estado Salvo.
  await page.click("#viewport");
  await page.keyboard.press("Control+s");
  await page.waitForFunction(() => /Perfil salvo na revisão/.test(document.querySelector("#notice")?.textContent ?? ""), null, { timeout: 15000 })
    .catch(() => {});
  check("salvar cria o perfil na revisão 1", /revisão 1/.test(await page.textContent("#notice")));
  check("estado Salvo após salvar", /Salvo/.test(await statusChip()));
  const savedDoc = await (await apiFetch("/api/interaction-profiles/banco-leste")).json();
  check("servidor tem o slot com o ponto de uso gravado", savedDoc.slots?.[0]?.use?.position?.[2] === -0.5, JSON.stringify(savedDoc.slots?.[0]?.use));

  // Troca de personagem: alerta aparece (sem ação publicada carregada) e o perfil não muda.
  const profileBeforeSwitch = JSON.stringify(await (await apiFetch("/api/interaction-profiles/banco-leste")).json());
  await page.selectOption("#characterSelect", CHARACTER_ID);
  await page.waitForFunction(() => !document.querySelector("#characterNotice")?.hidden, null, { timeout: 15000 }).catch(() => {});
  check("troca de personagem mostra alerta de proporção/aproximação", /Sem ação carregada|proporção e aproximação/.test(await page.textContent("#characterNotice")));
  const profileAfterSwitch = JSON.stringify(await (await apiFetch("/api/interaction-profiles/banco-leste")).json());
  check("troca de personagem não altera o perfil salvo", profileBeforeSwitch === profileAfterSwitch);
  check("troca de personagem não suja o rascunho", /Salvo/.test(await statusChip()));

  // Reprodução sem ação publicada legível: erro na mensagem, sem exceção de página.
  await page.click("#loadPlayback");
  await page.waitForTimeout(300);
  check("reprodução sem ação legível mostra erro", await page.locator("#notice.error").count() === 1);
  check("botão Reproduzir continua desabilitado sem reprodução", await page.locator("#playbackToggle").isDisabled());

  // Duplicar: ID novo; excluir o duplicado: volta a um slot (o original segue salvo).
  await page.click("#slotDuplicate");
  const ids = await page.locator("#slotList button[data-slot]").evaluateAll((nodes) => nodes.map((node) => node.dataset.slot));
  check("duplicar gera um slot com ID novo", ids.length === 2 && new Set(ids).size === 2, ids.join(","));
  await page.click("#slotDelete");
  check("excluir o duplicado volta a um slot", (await page.locator("#slotList button[data-slot]").count()) === 1);

  // Conflito 412: outra aba grava a revisão 2; o rascunho desta tela é mantido com mensagem clara.
  const current = await (await apiFetch("/api/interaction-profiles/banco-leste")).json();
  const { schemaVersion, id, object, slots } = current;
  const bump = await apiFetch("/api/interaction-profiles/banco-leste", {
    method: "PUT", body: { schemaVersion, id, name: "Banco leste (outra aba)", object, slots }, headers: { "If-Match": `"${current.revision}"` },
  });
  const bumpText = bump.ok ? "" : await bump.text();
  check("outra aba grava a revisão 2 no servidor", bump.ok, `${bump.status} ${bumpText.slice(0, 300)}`);
  await setPose("approach", "position", [0.25, 0, 1]);
  await page.click("#saveProfile");
  await page.waitForFunction(() => /rascunho foi mantido/.test(document.querySelector("#notice")?.textContent ?? ""), null, { timeout: 15000 })
    .catch(() => {});
  check("412: mensagem de conflito com rascunho mantido", /rascunho foi mantido/.test(await page.textContent("#notice")));
  const editedValue = await page.locator('#poseFields input[data-pose="approach"][data-kind="position"][data-index="0"]').inputValue();
  check("412: valor editado continua no campo", Number(editedValue) === 0.25, `campo=${editedValue}`);
  const chip = await statusChip();
  check("412: rascunho continua sujo (Rascunho)", /Rascunho/.test(chip), `chip=${chip}`);

  // Editar este objeto com um perfil já salvo: abre o perfil (sem Id digitado), descartando o rascunho em conflito.
  await page.fill("#profileId", "");
  page.once("dialog", (dialog) => dialog.accept());
  await page.click("#createProfile");
  await page.waitForFunction(() => /Perfil "banco-leste" aberto/.test(document.querySelector("#notice")?.textContent ?? ""), null, { timeout: 15000 })
    .catch(() => {});
  check("Editar este objeto abre o perfil existente", /Perfil "banco-leste" aberto/.test(await page.textContent("#notice")), await page.textContent("#notice"));

  if (shots) await page.screenshot({ path: join(shots, "interacao.png"), fullPage: true });
  check("sem erros de console", errors.length === 0, errors.join(" | "));
  check("sem exceções de página", pageErrors.length === 0, pageErrors.join(" | "));
}

const { root, env } = externalUrl ? { root: null, env: null } : await fixtureRoot();
const server = env ? await startServer(env) : null;
const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-gl=swiftshader", "--enable-unsafe-swiftshader"] });
const consoleErrors = [];
const pageErrors = [];
try {
  const context = await browser.newContext({ viewport: { width: 1360, height: 860 } });
  if (env) await context.addInitScript((value) => { sessionStorage.setItem("freyja-studio-authoring", value); }, TOKEN);
  const page = await context.newPage();
  page.on("console", (message) => {
    if (message.type() !== "error") return;
    // 404 de favicon não é falha da tela; 404 (ação inexistente) e 412 (conflito provocado) são esperados e aparecem na mensagem.
    if (/favicon/i.test(message.location().url ?? "") || /favicon/i.test(message.text())) return;
    if (/status of (404|412)/.test(message.text())) return;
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
  await runChecks(page, consoleErrors, pageErrors, { fixture: Boolean(env) });
} finally {
  await browser.close();
  server?.kill();
  if (root) await rm(root, { recursive: true, force: true });
}

for (const result of results) console.log(`${result.ok ? "ok  " : "FAIL"} ${result.name}${result.detail && !result.ok ? ` · ${result.detail}` : ""}`);
const failed = results.filter((result) => !result.ok);
console.log(`${origin} · ${results.length - failed.length}/${results.length} verificações`);
process.exit(failed.length ? 1 : 0);
