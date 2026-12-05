// Auxiliares dos checks da aba Ação (spec 145): o menu "+ Adicionar" e os grupos recolhíveis precisam estar
// abertos antes de preencher ou clicar. Idempotentes: não fecham nada que já esteja aberto.
const ADD = { clip: ["addPanelClip", "addOptionClip"], template: ["addPanelTemplate", "addOptionTemplate"], goto: ["addPanelGoto", "addOptionGoto"] };

/** Abre o painel de uma opção do menu "+ Adicionar" (clip, template ou goto). Um por vez. */
export async function openAdd(page, option) {
  const [panel, button] = ADD[option];
  if (await page.locator(`#${panel}`).isVisible()) return;
  if (await page.locator("#addMenuList").isHidden()) await page.click("#addMenuButton");
  await page.click(`#${button}`);
}

/**
 * Abre um grupo ou detalhe recolhido (ex.: groupProps, groupRepeat, actionOpen, actionAdvanced) pela propriedade `open`.
 * Clicar no summary rola a aba e, no check de ciclo de vida, altera a amostragem da prévia (observado na spec 145, T009; o botão de término depende do redesenho da prévia).
 */
export async function openDetails(page, id) {
  await page.evaluate((target) => { document.getElementById(target).open = true; }, id);
}

/**
 * Abre "Velocidade e trecho" de cada segmento com clique real (spec 145, T008). Numa ação v4, o primeiro clique
 * eleva a ação para v5 sozinho (sem pergunta) e redesenha a lista; a espera garante os campos novos antes do próximo clique.
 */
export async function openTimingDisclosures(page) {
  const total = await page.locator("#sequenceSegments .sequence-segment-disclosure").count();
  for (let index = 0; index < total; index += 1) {
    await page.locator("#sequenceSegments .sequence-segment-disclosure > summary").nth(index).click();
    await page.waitForFunction(() => document.querySelectorAll("#sequenceSegments .sequence-segment-disclosure input").length > 0, null, { timeout: 15000 });
  }
}

/** Abre os grupos e o seletor de ações salvas, para os checks que preenchem campos dentro deles. */
export async function openActionGroups(page) {
  for (const id of ["actionOpen", "actionAdvanced", "groupProps", "groupRepeat"]) await openDetails(page, id);
}
