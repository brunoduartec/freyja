// Perfis de interação no Studio (spec 132, FR-003): CRUD em <raiz>/Studio/InteractionProfiles/<id>.json.
// Regras: validação antes de qualquer escrita; revisão condicional (If-Match) → 412; escrita atômica (tmp + rename);
// um escritor por raiz (fila em memória + trava .write.lock entre processos, ex.: servidor HTTP e MCP);
// exclusão bloqueada quando há dependências (lista injetada pelo chamador: aplicações no Unity).
import { randomUUID } from "node:crypto";
import { mkdir, readFile, readdir, rename, rm, stat, writeFile } from "node:fs/promises";
import { join, resolve } from "node:path";
import {
  INTERACTION_PROFILE_SCHEMA_VERSION, PROFILE_ID_PATTERN, unityToThreePosition, unityToThreeRotation, validateInteractionProfile,
} from "./interaction-profile.js";

export const INTERACTION_REFERENTIAL = "unity-left-handed-z-forward";
const LOCK_NAME = ".write.lock";
const LOCK_STALE_MS = 10_000;
// Fila de escrita por diretório: escritores da mesma raiz no mesmo processo rodam um depois do outro.
const writerQueues = new Map();

export class InteractionProfileError extends Error {
  constructor(status, message, code = "error", extra = {}) {
    super(message);
    this.status = status;
    this.code = code;
    Object.assign(this, extra);
  }
}

export class InteractionProfileService {
  /**
   * root: raiz do Studio (dados em Studio/InteractionProfiles). catalog: função que devolve o catálogo de referências
   * ({ prefabGuids, actions, activityCapabilities }) ou null. dependencyLookup(id): lista de dependências (ex.: aplicações no Unity).
   */
  constructor({ root, catalog = async () => null, dependencyLookup = async () => [] }) {
    this.dir = resolve(join(root, "Studio", "InteractionProfiles"));
    this.lockPath = join(this.dir, LOCK_NAME);
    this.catalogSource = catalog;
    this.dependencyLookup = dependencyLookup;
  }

  filePath(id) {
    return join(this.dir, `${id}.json`);
  }

  assertId(id) {
    if (typeof id !== "string" || !PROFILE_ID_PATTERN.test(id)) {
      throw new InteractionProfileError(422, "id inválido: minúsculas, números, _ ou -, 2 a 64 caracteres.", "invalid_profile",
        { errors: [{ path: "id", code: "invalid_id", message: "id inválido." }] });
    }
  }

  async validate(input) {
    return validateInteractionProfile(input, { catalog: (await this.catalogSource()) ?? null });
  }

  async assertValid(input) {
    const result = await this.validate(input);
    if (!result.valid) throw new InteractionProfileError(422, "Perfil inválido: corrija os campos indicados.", "invalid_profile", { errors: result.errors });
  }

  async read(id) {
    try {
      return JSON.parse(await readFile(this.filePath(id), "utf8"));
    } catch (error) {
      if (error.code === "ENOENT") return null;
      throw error;
    }
  }

  async get(id) {
    this.assertId(id);
    const doc = await this.read(id);
    if (!doc) throw new InteractionProfileError(404, `Perfil "${id}" não encontrado.`, "not_found");
    return doc;
  }

  /** Resumos ordenados por id. Arquivos fora do padrão (temporários, trava, JSON ilegível) ficam de fora. */
  async list() {
    const names = await readdir(this.dir).catch((error) => (error.code === "ENOENT" ? [] : Promise.reject(error)));
    const summaries = [];
    for (const name of names.filter((item) => item.endsWith(".json") && !item.startsWith("."))) {
      try {
        const doc = JSON.parse(await readFile(join(this.dir, name), "utf8"));
        summaries.push({
          id: doc.id, name: doc.name, revision: doc.revision,
          objectDisplayPath: doc.object?.displayPath ?? null,
          slotCount: Array.isArray(doc.slots) ? doc.slots.length : 0,
        });
      } catch {
        // arquivo ilegível: não entra na lista
      }
    }
    return summaries.sort((a, b) => String(a.id).localeCompare(String(b.id)));
  }

  async create(input) {
    const id = input?.id;
    this.assertId(id);
    const doc = { ...input, schemaVersion: INTERACTION_PROFILE_SCHEMA_VERSION, revision: 1 };
    await this.assertValid(doc);
    return this.withWriter(async () => {
      if (await this.read(id)) throw new InteractionProfileError(409, `Já existe um perfil "${id}".`, "already_exists");
      await this.writeAtomic(id, doc);
      return doc;
    });
  }

  /** ifMatch: revisão lida pelo cliente (o chamador converte o cabeçalho If-Match). Ausente → 428. */
  async update(id, input, ifMatch) {
    this.assertId(id);
    if (!Number.isInteger(ifMatch)) throw new InteractionProfileError(428, "Envie If-Match com a revisão lida do perfil.", "precondition_required");
    if (input?.id !== undefined && input.id !== id) {
      throw new InteractionProfileError(422, "O id do perfil não muda depois de criado.", "invalid_profile",
        { errors: [{ path: "id", code: "id_immutable", message: "O id não pode ser alterado." }] });
    }
    await this.assertValid({ ...input, id, schemaVersion: INTERACTION_PROFILE_SCHEMA_VERSION, revision: ifMatch + 1 });
    return this.withWriter(async () => {
      const current = await this.read(id);
      if (!current) throw new InteractionProfileError(404, `Perfil "${id}" não encontrado.`, "not_found");
      if (current.revision !== ifMatch) {
        // document: perfil atual do servidor, para o cliente reconciliar sem reler (paridade com /api/actions).
        throw new InteractionProfileError(412, `Revisão ${ifMatch} desatualizada; a atual é ${current.revision}. Releia o perfil.`,
          "revision_conflict", { currentRevision: current.revision, document: current });
      }
      const doc = { ...input, id, schemaVersion: INTERACTION_PROFILE_SCHEMA_VERSION, revision: current.revision + 1 };
      await this.writeAtomic(id, doc);
      return doc;
    });
  }

  /** ifMatch opcional: revisão lida pelo cliente; diferente da atual → 412 (conferido dentro da trava de escrita). */
  async remove(id, ifMatch) {
    this.assertId(id);
    return this.withWriter(async () => {
      const current = await this.read(id);
      if (!current) throw new InteractionProfileError(404, `Perfil "${id}" não encontrado.`, "not_found");
      if (ifMatch !== undefined && current.revision !== ifMatch) {
        throw new InteractionProfileError(412, `Revisão ${ifMatch} desatualizada; a atual é ${current.revision}. Releia o perfil.`,
          "revision_conflict", { currentRevision: current.revision });
      }
      const dependencies = await this.dependencyLookup(id);
      if (dependencies.length > 0) {
        throw new InteractionProfileError(409, "Perfil usado por aplicações no Unity. Remova a aplicação antes de excluir.",
          "has_dependencies", { dependencies });
      }
      await rm(this.filePath(id), { force: true });
      return { id, removed: true };
    });
  }

  /** Perfil validado mais os pontos convertidos para o referencial Three.js (preview). */
  async export(id) {
    const doc = await this.get(id);
    await this.assertValid(doc);
    const pose = (value) => ({ position: unityToThreePosition(value.position), rotation: unityToThreeRotation(value.rotation) });
    return {
      referential: INTERACTION_REFERENTIAL,
      revision: doc.revision,
      profile: doc,
      threePreview: {
        object: { displayPath: doc.object.displayPath, scale: doc.object.scale ?? [1, 1, 1] },
        slots: doc.slots.map((slot) => ({ slotId: slot.slotId, approach: pose(slot.approach), use: pose(slot.use) })),
      },
    };
  }

  /** Um escritor por raiz: fila em memória + trava de arquivo para outros processos. */
  withWriter(action) {
    const previous = writerQueues.get(this.dir) ?? Promise.resolve();
    const run = previous.then(() => this.locked(action));
    writerQueues.set(this.dir, run.catch(() => {}));
    return run;
  }

  async locked(action) {
    await mkdir(this.dir, { recursive: true });
    await this.acquireLock();
    try {
      return await action();
    } finally {
      await rm(this.lockPath, { force: true });
    }
  }

  async acquireLock() {
    for (let attempt = 0; attempt < 2; attempt += 1) {
      try {
        await writeFile(this.lockPath, String(process.pid), { flag: "wx" });
        return;
      } catch (error) {
        if (error.code !== "EEXIST") throw error;
      }
      const info = await stat(this.lockPath).catch(() => null);
      if (info && Date.now() - info.mtimeMs < LOCK_STALE_MS) break;
      await rm(this.lockPath, { force: true });
    }
    throw new InteractionProfileError(423, "Outro escritor está gravando os perfis desta raiz. Tente de novo.", "writer_busy");
  }

  /** Grava em arquivo temporário do mesmo diretório e troca por rename; falha remove o temporário. */
  async writeAtomic(id, doc) {
    const target = this.filePath(id);
    const temporary = `${target}.${randomUUID()}.tmp`;
    try {
      await writeFile(temporary, JSON.stringify(doc, null, 2) + "\n");
      await rename(temporary, target);
    } catch (error) {
      await rm(temporary, { force: true });
      throw error;
    }
  }
}
