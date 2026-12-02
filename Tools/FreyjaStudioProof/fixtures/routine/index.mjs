// Fixtures da Rotina do dia (spec 127). Os dados reais de segunda-feira ficam em day-monday-clear.json (Ivo, Helena,
// Luana). A partir deles: a versão com os 4 problemas de teste (T002) e 30 NPCs sintéticos para desempenho.
import { readFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const here = dirname(fileURLToPath(import.meta.url));

export function realMondayDay() {
  return JSON.parse(readFileSync(join(here, "day-monday-clear.json"), "utf8"));
}

/**
 * Dados de teste com os quatro problemas de US2: bloco sobreposto, atividade sem receita, destino inexistente
 * e ação studio_* ausente da biblioteca. Nenhum outro problema é introduzido.
 */
export function problemDay() {
  const day = realMondayDay();
  const [ivo, helena, luana] = day.npcs;
  // Sobreposição: "Oficina" entra das 700 às 760, dentro de square_sit (660–780).
  ivo.blocks.splice(3, 0, { entryId: "workshop_test", start: 700, end: 760, activityId: "sit", targetId: "village_square", origin: "npc" });
  ivo.diagnostics.push({ entryId: "workshop_test", code: "overlap", message: "Sobrepõe square_sit (660–780)." });
  // Ação Studio ausente: a biblioteca não tem a ação publicada nesse bloco.
  ivo.blocks[1].studioAction.status = "missing_action";
  // Atividade sem receita: cook_test não existe em recipes.json.
  luana.blocks[3].activityId = "cook_test";
  luana.diagnostics.push({ entryId: "beach_afternoon", code: "recipe_missing", message: "Atividade cook_test sem receita em recipes.json." });
  // Destino inexistente: beach_unknown não está no mapa de destinos.
  helena.blocks[3].targetId = "beach_unknown";
  helena.diagnostics.push({ entryId: "beach_afternoon", code: "target_unresolved", message: "Destino beach_unknown não resolvido." });
  return day;
}

/** N NPCs sintéticos (com um bloco studio_* cada), para medir renderização. Horários preenchem o dia sem buracos. */
export function syntheticDay(count = 30) {
  const day = realMondayDay();
  const template = day.npcs[0];
  day.npcs = Array.from({ length: count }, (_, index) => {
    const offset = (index * 37) % 120;
    const blocks = [
      { entryId: "s_home_a", start: 0, end: 360 + offset, activityId: "idle", targetId: "home", origin: "template" },
      { entryId: "s_fish", start: 360 + offset, end: 540 + offset, activityId: "studio_pescar_lancar", targetId: "pier", origin: "npc",
        studioAction: { actionId: "a6d89b19-3c1e-4a2b-9f0d-5e7c2a4b1d01", revision: "d48c9e1f0a7b", enterSeconds: 0.833,
          iterationSeconds: 2.0, exitSeconds: 0.867, repeat: "until_stop", status: "ok" } },
      { entryId: "s_sit", start: 540 + offset, end: 780, activityId: "sit", targetId: "village_square", origin: "template" },
      { entryId: "s_wander", start: 780, end: 1020, activityId: "wander", targetId: "beach", origin: "template" },
      { entryId: "s_home_b", start: 1020, end: 1440, activityId: "idle", targetId: "home", origin: "template" },
    ];
    return { ...template, npcId: "npc_test_" + String(index + 1).padStart(2, "0"), name: "NPC de teste " + (index + 1), blocks, diagnostics: [] };
  });
  return day;
}
