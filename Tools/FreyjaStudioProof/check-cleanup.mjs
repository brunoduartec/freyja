// Limpeza compartilhada dos checks de navegador (spec 129, T014): apaga as ações que o check criou pela API
// (DELETE com If-Match, revisão atual) e remove as cópias que a gravação deixa em Freyja/Assets/_Project/Studio/Actions/Definitions.
import { unlink } from "node:fs/promises";

const definitions = new URL("../../Freyja/Assets/_Project/Studio/Actions/Definitions/", import.meta.url);

export async function removeTestActions(origin, token, ids) {
  const headers = { Authorization: `Bearer ${token}` };
  const log = [];
  for (const id of [...new Set(ids.filter(Boolean))]) {
    const read = await fetch(new URL(`/api/actions/${id}`, origin), { headers });
    if (read.ok) {
      const { revision } = await read.json();
      const removal = await fetch(new URL(`/api/actions/${id}`, origin), { method: "DELETE", headers: { ...headers, "If-Match": `"${revision}"` } });
      log.push(`${id.slice(0, 8)} apagada pela API (${removal.status})`);
    } else {
      log.push(`${id.slice(0, 8)} já ausente (${read.status})`);
    }
    for (const ext of [".json", ".json.meta", ".asset", ".asset.meta"]) {
      await unlink(new URL(id + ext, definitions)).catch(() => {});
    }
  }
  return log;
}
