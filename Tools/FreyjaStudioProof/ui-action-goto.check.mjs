// Verificação do passo "Ir até" (spec 128, T009) contra um Studio em execução (Docker).
// Uso: node ui-action-goto.check.mjs [url]   (padrão: http://127.0.0.1:18009/avancado)
// Requer a fixture de locais no serviço: STUDIO_LOCATIONS_PATH=/app/fixtures/locations/locations.json (compose).
// Cria duas ações pela API (base v5 e "Buscar água" v6), compõe e salva "Ir ao cais e pescar" pela UI, reabre,
// confere recusas (gotos seguidos, loop até o término, pose sem aproximação, local inexistente e região), edição,
// teclado na timeline e captura num instante do deslocamento. Apaga as ações de teste ao final.
import { chromium } from "playwright-core";
import { openAdd, openDetails } from "./ui-action-panel.mjs";
import { existsSync, readFileSync } from "node:fs";
import { randomUUID } from "node:crypto";

const url = (process.argv[2] ?? "http://127.0.0.1:18009/avancado").replace(/#.*$/, "");
const executablePath = process.env.STUDIO_CHROME_PATH ??
  ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome", "/usr/bin/chromium", "/usr/bin/google-chrome"].find(existsSync);
const token = process.env.STUDIO_AGENT_TOKEN ?? readFileSync(".env.studio", "utf8").match(/^STUDIO_AGENT_TOKEN=(.*)$/m)?.[1]?.trim();
const results = [];
const check = (name, ok, detail = "") => { results.push({ name, ok: Boolean(ok) }); console.log(`${ok ? "ok  " : "FAIL"} ${name}${detail ? " — " + detail : ""}`); };
const api = (path, options = {}) => fetch(new URL("/api/actions" + path, url), { ...options,
  headers: { authorization: "Bearer " + token, "content-type": "application/json", ...(options.headers ?? {}) } });

const catalog = await (await fetch(new URL("/api/source-catalog", url))).json();
const clipNamed = (name) => catalog.items.find(item => item.type === "animation" && item.name === name && item.status === "ready");
const lancar = clipNamed("FishingThrow01"), pescar = clipNamed("Interact"), balde = clipNamed("PickUp_Table");
if (!lancar || !pescar || !balde) {
  console.log("BLOQUEIO: faltam os clips FishingThrow01, Interact ou PickUp_Table prontos na geração atual.");
  process.exit(2);
}
const locations = await fetch(new URL("/api/locations", url));
if (!locations.ok) {
  console.log("BLOQUEIO: /api/locations indisponível; suba o Studio com STUDIO_LOCATIONS_PATH da fixture.");
  process.exit(2);
}

const rig = (clip) => ({ ...clip.character, signature: clip.rigSignature });
const clipSegment = (clip, phase) => ({ id: randomUUID(), clip: { guid: clip.sourceAsset.guid, localFileId: clip.sourceAsset.localFileId },
  durationSeconds: clip.durationSeconds, playback: "once", speed: 1, phase, clipIn: 0, clipOut: clip.durationSeconds, transitionIn: { kind: "cut" } });
const gotoStep = (destination, previewSeconds = 3) => ({ id: randomUUID(), kind: "goto", phase: "execute", destination, previewSeconds });
const once = { mode: "once", count: null, stop: null };
const base = { schemaVersion: 5, id: randomUUID(), name: "Ir ao cais e pescar (teste 128)", catalogGenerationId: catalog.generationId,
  rig: rig(lancar), segments: [clipSegment(lancar, "execute")], prop: null, events: [], repeat: once };
const water = { schemaVersion: 6, id: randomUUID(), name: "Buscar água (teste 128)", catalogGenerationId: catalog.generationId,
  rig: rig(balde), prop: null, events: [], repeat: once,
  segments: [clipSegment(balde, "execute"), gotoStep({ role: "delivery_target" }), clipSegment(pescar, "execute")] };
const created = [];
for (const document of [base, water]) {
  const response = await api("", { method: "POST", body: JSON.stringify(document) });
  if (response.status !== 201) {
    console.log("FALHA ao criar a ação de teste pela API: " + response.status + " " + await response.text());
    process.exit(1);
  }
  created.push(await response.json());
}
const [baseAction, waterAction] = created;
let savedRevision = baseAction.revision;

const browser = await chromium.launch({ executablePath, headless: true, args: ["--use-angle=swiftshader", "--enable-unsafe-swiftshader"] });
const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
await context.addInitScript(value => { sessionStorage.setItem("freyja-studio-authoring", value); }, token);
const page = await context.newPage();
const errors = [];
page.on("pageerror", error => errors.push(error.stack ?? error.message));

const status = () => page.textContent("#actionComposerStatus");
const waitStatus = (prefix) => page.waitForFunction(text => document.querySelector("#actionComposerStatus").textContent.startsWith(text), prefix, { timeout: 15000 });
const listCount = () => page.locator("#sequenceSegments > li").count();
const listText = () => page.locator("#sequenceSegments > li").allTextContents();
const openAction = async (action) => {
  await openDetails(page, "actionOpen");
  await page.fill("#actionLibraryQuery", action.name);
  const row = page.locator(".action-library-item", { hasText: action.name }).first();
  await row.waitFor({ timeout: 15000 });
  await row.getByRole("button", { name: `Abrir ${action.name}` }).click();
  await page.waitForFunction(name => document.querySelector("#actionName")?.value === name, action.name, { timeout: 15000 });
};
const gotoApi = (id) => api("/" + id).then(r => r.json());

try {
  await page.goto(url + "#acao");
  await page.waitForFunction(() => document.querySelector("main")?.dataset.activeWorkspace === "action", null, { timeout: 20000 }).catch(() => {});
  await page.waitForSelector("#actionClipPicker .clip-option", { state: "attached", timeout: 20000 });
  await openAction(baseAction);
  check("ação v5 abre e o painel Ir até fica disponível", await page.isEnabled("#addActionGoto"), await status());

  // Destinos: papéis e locais agrupados por região (fixture de locais).
  const groups = await page.$$eval("#gotoDestination optgroup", els => els.map(el => el.label));
  check("seletor de destino agrupa papéis e locais por região", groups.includes("Papel na atividade") && groups.includes("Local · beach") && groups.includes("Local · pier"), groups.join(" | "));

  // Inserção direta em ação v5 (spec 145, FR-007): sem confirmação de versão; o rodapé mostra a v6.
  // Ir até ao cais no início, depois Lançar a vara (já existente) e Pescar.
  await openAdd(page, "goto");
  await page.selectOption("#gotoDestination", "location:pier_fishing_point");
  await openAdd(page, "goto");
  await page.selectOption("#gotoAfter", "-1");
  await openAdd(page, "goto");
  await page.click("#addActionGoto");
  await waitStatus('"Ir até');
  check("inserir em ação v5 é direto (sem aviso de upgrade) e o rodapé mostra v6",
    (await page.locator("#gotoUpgradeNotice").count()) === 0 && (await page.textContent("#actionVersion")) === "Documento v6" && (await listCount()) === 2,
    `${await page.textContent("#actionVersion")} · itens=${await listCount()}`);
  await openAdd(page, "clip");
  await page.fill("#actionClipPicker .clip-picker-search", pescar.displayName ?? pescar.name); await page.click(`#actionClipPicker .clip-option[data-id="${pescar.id}"]`);
  await openAdd(page, "clip");
  await page.click("#addActionClip");
  await page.waitForFunction(() => document.querySelectorAll("#sequenceSegments > li").length === 3, null, { timeout: 15000 });
  const composed = await listText();
  check("Ir ao cais e pescar: lista tem Ir até · Cais, Lançar e Pescar", composed[0].includes("Ir até · Cais · ponto de pesca") && composed.length === 3, composed.map(t => t.slice(0, 40)).join(" | "));
  check("duração estimada do deslocamento aparece como prévia", composed[0].includes("estimados (prévia)"));

  // Salvar, conferir o documento e reabrir.
  await page.click("#saveAction");
  await waitStatus("Salvo");
  const saved = await gotoApi(baseAction.id);
  savedRevision = saved.revision;
  check("salvo como v6 com goto no início e destino de local", saved.schemaVersion === 6 && saved.segments[0].kind === "goto" &&
    saved.segments[0].destination.location === "pier_fishing_point" && saved.segments.length === 3, `v${saved.schemaVersion}`);
  await page.reload();
  await page.waitForSelector("#actionClipPicker .clip-option", { state: "attached", timeout: 20000 });
  await openAction(baseAction);
  check("reabre com o mesmo destino, ordem e prévia", (await listCount()) === 3 && (await listText())[0].includes("Cais · ponto de pesca"));
  check("timeline mostra o bloco tracejado Ir até", (await page.locator("#timelineLanes .timeline-clip.goto").count()) === 1);

  // Recusas: nada muda e a lista segue com 3 segmentos.
  await openAdd(page, "goto");
  await page.selectOption("#gotoDestination", "role:target");
  await openAdd(page, "goto");
  await page.selectOption("#gotoAfter", "0");
  await openAdd(page, "goto");
  await page.click("#addActionGoto");
  check("dois deslocamentos seguidos são recusados pela UI com motivo", (await status()).includes("Dois deslocamentos seguidos") && (await listCount()) === 3);

  await openDetails(page, "groupRepeat");
  await page.selectOption("#repeatMode", "until_stop");
  await openAdd(page, "goto");
  await page.selectOption("#gotoDestination", "role:target");
  await openAdd(page, "goto");
  await page.selectOption("#gotoAfter", "1");
  await openAdd(page, "goto");
  await page.click("#addActionGoto");
  check("deslocamento em loop até o término é recusado com motivo", (await status()).includes("só pode ficar na Entrada") && (await listCount()) === 3, await status());
  await openDetails(page, "groupRepeat");
  await page.selectOption("#repeatMode", "once");

  await openAdd(page, "goto");
  await page.selectOption("#gotoDestination", "role:pose");
  await openAdd(page, "goto");
  await page.selectOption("#gotoAfter", "2");
  await openAdd(page, "goto");
  await page.click("#addActionGoto");
  check("pose sem aproximação antes é recusada", (await status()).includes("Pose do slot exige") && (await listCount()) === 3);

  // Edição: prévia fora da faixa é recusada e o valor volta ao anterior.
  const previewInput = page.locator('#sequenceSegments > li.goto input[type="number"]').first();
  await previewInput.fill("40");
  await previewInput.dispatchEvent("change");
  await waitStatus("Duração de prévia");
  check("prévia fora de 0,5–30 s é recusada e o valor anterior volta", (await previewInput.inputValue()) === "3", await status());

  // Local e região pela API (o seletor só oferece pontos): mesmas regras do servidor.
  const current = await gotoApi(baseAction.id);
  const withDestination = (location) => api("/validate", { method: "POST", body: JSON.stringify({ ...current,
    segments: [{ ...current.segments[0], destination: { location } }, current.segments[1], current.segments[2]] }) });
  const region = await withDestination("village_square");
  check("região não é destino de deslocamento (API recusa)", region.status === 422 && (await region.json()).field?.includes("destination.location"), `status ${region.status}`);
  const missing = await withDestination("nao_existe");
  check("local inexistente é recusado pela API", missing.status === 422, `status ${missing.status}`);

  // Teclado na timeline: o bloco Ir até recebe o foco e anda com as setas (mesma operação da lista).
  const gotoBlock = '.timeline-track[data-lane="animation"] .timeline-clip.goto';
  await page.focus(gotoBlock);
  await page.keyboard.press("ArrowRight");
  await page.waitForTimeout(300);
  const moved = await listText();
  check("teclado move o Ir até para depois do primeiro clip", moved[1].includes("Ir até"), moved.map(t => t.slice(0, 22)).join(" | "));
  await page.focus(gotoBlock);
  await page.keyboard.press("ArrowLeft");
  await page.waitForTimeout(300);
  check("setas devolvem o Ir até ao início", (await listText())[0].includes("Ir até"));

  // Captura: instante dentro do deslocamento (primeiros 3 s).
  const capture = await api("/" + baseAction.id + "/capture", { method: "POST", body: JSON.stringify({ revision: savedRevision,
    point: { phase: "execute", localTime: 1 }, cameraPreset: "context", width: 320, height: 320 }) });
  check("captura aceita instante dentro do deslocamento", capture.status === 201, `status ${capture.status}`);

  // Buscar água (v6 criada pela API): clip, entrega, clip.
  await page.reload();
  await page.waitForSelector("#actionClipPicker .clip-option", { state: "attached", timeout: 20000 });
  await openAction(waterAction);
  const waterList = await listText();
  check("Buscar água abre com Ir até · Entrega entre dois clips", waterList.length === 3 && waterList[1].includes("Ir até · Entrega"), waterList.map(t => t.slice(0, 26)).join(" | "));
  check("timeline de Buscar água tem o bloco tracejado", (await page.locator(gotoBlock).count()) === 1);
  check("nenhum erro de página durante o check", errors.length === 0, errors[0]?.split("\n")[0] ?? "");
} catch (error) {
  check("check executou sem exceção", false, error.message.split("\n")[0]);
} finally {
  // Limpeza: apaga as ações de teste pela API com a revisão atual.
  for (const action of created) {
    const current = await gotoApi(action.id);
    if (current.revision) await api("/" + action.id, { method: "DELETE", headers: { "if-match": '"' + current.revision + '"' } });
  }
  await browser.close();
}

const failed = results.filter(result => !result.ok).length;
console.log(`${results.length - failed}/${results.length} verificações ok`);
process.exit(failed ? 1 : 0);
