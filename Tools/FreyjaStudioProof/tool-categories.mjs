// Categorias de pega (spec 219). Um arquivo <id>.toolcategory ao lado dos templates; cada combinação
// template × objeto vira um .tooluse comum, então Unity e ações não mudam.
import { createHash, randomUUID } from "node:crypto";
import { mkdir, readdir, readFile, rename, rm, writeFile } from "node:fs/promises";
import { join } from "node:path";
import { composeFit } from "./category-fit.js";
import { TemplateError, buildTemplate, templateEtag, templateFileName } from "./tool-templates.mjs";

export const CATEGORY_KIND = "freyja.toolcategory";
const ID_PATTERN = /^[a-z][a-z0-9_-]{1,31}$/;

const fail = (message, field) => { throw new TemplateError(422, message, field); };
const numbers = (value, length, field) => {
  if (!Array.isArray(value) || value.length !== length || !value.every(Number.isFinite)) fail(`${field} precisa de ${length} números.`, field);
  return value.map((item) => Math.round(item * 1e6) / 1e6);
};
const quaternion = (value, field) => {
  const q = numbers(value, 4, field);
  if (Math.hypot(...q) < 1e-6) fail("Rotação inválida.", field);
  return q;
};
const text = (value, field) => {
  const result = String(value ?? "").trim();
  if (!result || result.length > 30) fail(`${field}: informe um texto de até 30 caracteres.`, field);
  return result;
};
const unique = (items, key, field) => {
  if (new Set(items.map((item) => item[key])).size !== items.length) fail(`${field} repetido.`, field);
  return items;
};

/** ID fixo por combinação, para o Unity e o Studio reconhecerem o mesmo template depois de regenerado. */
function fixedId(...parts) {
  const hex = createHash("sha256").update(parts.join("|")).digest("hex");
  return `${hex.slice(0, 8)}-${hex.slice(8, 12)}-4${hex.slice(13, 16)}-8${hex.slice(17, 20)}-${hex.slice(20, 32)}`;
}

export function buildCategory(id, input) {
  if (!input || typeof input !== "object") throw new TemplateError(400, "Corpo inválido.");
  if (!["RightHand", "LeftHand"].includes(input.hand)) fail("Escolha a mão.", "hand");
  if (!Array.isArray(input.templates) || !input.templates.length) fail("Informe ao menos um template.", "templates");
  if (!Array.isArray(input.objects) || !input.objects.length) fail("Informe ao menos um objeto.", "objects");
  return {
    schemaVersion: 1,
    kind: CATEGORY_KIND,
    id,
    name: text(input.name, "name"),
    hand: input.hand,
    position: numbers(input.position, 3, "position"),
    rotation: quaternion(input.rotation, "rotation"),
    templates: unique(input.templates.map((item) => ({ key: text(item.key, "key"), label: text(item.label, "label"), animationId: String(item.animationId) })), "key", "templates"),
    objects: unique(input.objects.map((item) => {
      if (!Number.isFinite(item.scale) || item.scale <= 0) fail("Tamanho precisa ser positivo.", "scale");
      return { propId: String(item.propId), label: text(item.label, "label"), point: numbers(item.point, 3, "point"),
        rotation: quaternion(item.rotation, "rotation"), scale: item.scale };
    }), "propId", "objects"),
  };
}

export class CategoryStore {
  /** `templates` é o TemplateStore: mesma pasta e mesma fila de escrita. */
  constructor(templates) { this.templates = templates; }

  path(id) {
    if (!ID_PATTERN.test(id ?? "")) throw new TemplateError(400, "ID de categoria inválido.", "id");
    return join(this.templates.root, id + ".toolcategory");
  }

  async read(id) {
    const content = await readFile(this.path(id), "utf8").catch((error) => {
      if (error.code === "ENOENT") throw new TemplateError(404, "Categoria não encontrada.", "id");
      throw error;
    });
    return { document: JSON.parse(content), etag: templateEtag(content) };
  }

  async list() {
    const entries = await readdir(this.templates.root).catch(() => []);
    const result = [];
    for (const file of entries.filter((entry) => entry.endsWith(".toolcategory")).sort()) {
      const { document } = await this.read(file.slice(0, -".toolcategory".length));
      result.push({ id: document.id, name: document.name, propIds: document.objects.map((item) => item.propId) });
    }
    return result;
  }

  /** Valida e monta tudo antes de escrever: se um template falhar, nada muda no disco. */
  save(id, input, library, { ifMatch = null } = {}) {
    const run = async () => {
      const target = this.path(id);
      const current = await this.read(id).catch((error) => { if (error.status === 404) return null; throw error; });
      if (current && ifMatch !== current.etag) throw new TemplateError(409, "A categoria mudou desde que foi aberta. Reabra antes de salvar.", "file");
      const category = buildCategory(id, input);

      const root = this.templates.root;
      await mkdir(root, { recursive: true });
      const owned = new Map();
      const others = new Set();
      for (const file of (await readdir(root)).filter((entry) => entry.endsWith(".tooluse"))) {
        let document = null;
        try { document = JSON.parse(await readFile(join(root, file), "utf8")); } catch { /* ilegível: não é nosso */ }
        if (document?.category === id) owned.set(file, document); else others.add(file);
      }

      const generated = new Map();
      for (const template of category.templates) {
        for (const object of category.objects) {
          const name = `${category.name} · ${template.label} · ${object.label}`;
          const file = templateFileName(name);
          if (others.has(file)) fail(`Já existe um template feito à mão chamado ${file}.`, "name");
          if (generated.has(file)) fail(`Dois templates gerariam o arquivo ${file}.`, "name");
          const document = { ...buildTemplate({ name, animationId: template.animationId, propId: object.propId, hand: category.hand,
            ...composeFit(category, object) }, library, { id: fixedId(id, template.key, object.propId) }), category: id };
          // Sem mudança de conteúdo, mantém a revisão (ações criadas a partir dele não aparecem como desatualizadas).
          const previous = owned.get(file);
          if (previous && JSON.stringify({ ...previous, revision: 0 }) === JSON.stringify({ ...document, revision: 0 })) document.revision = previous.revision;
          generated.set(file, JSON.stringify(document, null, 2) + "\n");
        }
      }

      const write = async (path, content) => {
        const temporary = join(root, `.${randomUUID()}.tmp`);
        try { await writeFile(temporary, content, { flag: "wx" }); await rename(temporary, path); }
        finally { await rm(temporary, { force: true }); }
      };
      for (const [file, content] of generated) await write(join(root, file), content);
      for (const file of owned.keys()) {
        if (generated.has(file)) continue;
        await rm(join(root, file), { force: true });
        await rm(join(root, file + ".meta"), { force: true });
      }
      const content = JSON.stringify(category, null, 2) + "\n";
      await write(target, content);
      return { document: category, etag: templateEtag(content), generated: [...generated.keys()] };
    };
    const result = this.templates.tail.then(run, run);
    this.templates.tail = result.catch(() => {});
    return result;
  }
}
