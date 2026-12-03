import { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import { StdioServerTransport } from "@modelcontextprotocol/sdk/server/stdio.js";
import { StreamableHTTPServerTransport } from "@modelcontextprotocol/sdk/server/streamableHttp.js";
import { createServer as createHttpServer } from "node:http";
import { randomUUID, timingSafeEqual } from "node:crypto";
import { z } from "zod";
import { ANIMATION_STATES, filter, foldText, normalize, search, stateOf } from "./animation-catalog-state.js";

const origin = new URL(process.env.STUDIO_URL ?? "http://127.0.0.1:8009");
const dockerInternal = process.env.STUDIO_DOCKER_INTERNAL === "1" && origin.hostname === "studio";
if (origin.protocol !== "http:" || (origin.hostname !== "127.0.0.1" && !dockerInternal) ||
    origin.pathname !== "/" || origin.username || origin.password || origin.search || origin.hash) {
  throw new Error("STUDIO_URL deve apontar para o serviço IPv4 local.");
}
const token = process.env.STUDIO_AGENT_TOKEN;
if (!token) throw new Error("Defina STUDIO_AGENT_TOKEN no serviço e no adaptador.");

const sampleId = z.enum(["collect_water", "fish"]);
const id = z.string().uuid();
const revision = z.string().uuid();
const vector = z.array(z.number()).length(3);
const quaternion = z.array(z.number()).length(4);
const transform = {
  localPosition: vector.optional(),
  localRotation: quaternion.optional(),
  localScale: vector.optional(),
};
const selection = {
  clipId: z.string().min(1).max(128),
  propId: z.string().min(1).max(128),
  hand: z.enum(["RightHand", "LeftHand"]),
};
const composeInput = { sampleId, generationId: z.string().max(128), sourceCatalog: z.boolean().optional(), ...selection, ...transform };
const encode = encodeURIComponent;
const asText = value => ({ type: "text", text: JSON.stringify(value) });
// Ações (spec 116) usam a mesma credencial e o mesmo serviço; o documento é validado só pelo Studio.
const actionRevision = z.string().regex(/^[a-f0-9]{64}$/);
const actionDocument = z.looseObject({});
const actionPoint = z.object({
  phase: z.enum(["enter", "execute", "exit"]),
  iteration: z.number().int().min(0).max(99).optional(),
  localTime: z.number().min(0).max(120),
});
// Cursor opaco devolvido pelo servidor (base64url de nome e id).
const pageInput = { limit: z.number().int().min(1).max(50).default(20), cursor: z.string().regex(/^[A-Za-z0-9_-]{1,400}$/).optional() };
const etagInput = z.string().regex(/^"?[a-f0-9]{64}"?$/);

async function request(route, { method = "GET", body, etag, base = "/api/authoring/" } = {}) {
  const response = await fetch(new URL(base + route, origin), {
    method,
    redirect: "error",
    signal: AbortSignal.timeout(45_000),
    headers: {
      authorization: "Bearer " + token,
      ...(etag ? { "if-match": etag } : {}),
      ...(body ? { "content-type": "application/json" } : {}),
    },
    ...(body ? { body: JSON.stringify(body) } : {}),
  });
  return { status: response.status, etag: response.headers.get("etag"), result: await response.json() };
}

// Perfis de interação (spec 134): o MCP só delega a /api/interaction-profiles; revisão é inteira e o ETag é "<revisão>".
const profileId = z.string().regex(/^[a-z0-9][a-z0-9_-]{1,63}$/);
const profileRevision = z.number().int().min(1);
const profileEtag = z.string().regex(/^"?\d+"?$/);
const profileDocument = z.looseObject({});
const quoted = value => value.startsWith('"') ? value : '"' + value + '"';
const readOnly = new Set(["search_interaction_objects", "get_interaction_catalog", "list_interaction_profiles", "get_interaction_profile",
  "validate_interaction_profile", "export_interaction_profile", "get_interaction_apply", "search_assets", "search_catalog", "inspect_sample", "get_attachment", "validate_attachment", "export_attachment",
  "search_action_sources", "list_actions", "get_action", "validate_action", "export_action", "get_action_import"]);
const destructive = new Set(["delete_action"]);
const errors = { 400: "invalid_input", 403: "access_denied", 404: "not_found", 409: "stale_revision_or_generation",
  412: "stale_etag", 413: "payload_limit", 422: "invalid_reference", 428: "etag_required", 429: "capture_busy", 503: "render_unavailable" };

// Uma instância de McpServer por conexão: stdio usa uma; HTTP cria uma por sessão.
function createServer() {
  const server = new McpServer({ name: "freyja-studio", version: "1.0.0" });
  function tool(name, description, inputSchema, handler) {
    server.registerTool(name, { description, inputSchema, annotations: { readOnlyHint: readOnly.has(name),
      destructiveHint: destructive.has(name), openWorldHint: false } }, async input => {
      try {
        const answer = await handler(input);
        const { pngBase64, ...value } = answer.result;
        const failed = answer.status >= 400;
        console.error(JSON.stringify({ tool: name, status: answer.status,
          id: value.id ?? value.document?.id ?? input.id,
          revision: value.revision ?? value.document?.revision ?? input.revision }));
        // "status" é o HTTP; um status do próprio corpo (ex.: importação pending/applied) vai para "resultStatus".
        const { status: bodyStatus, ...rest } = value;
        return { isError: failed, content: [
          ...(pngBase64 ? [{ type: "image", mimeType: "image/png", data: pngBase64 }] : []),
          asText({ status: answer.status, etag: answer.etag, ...rest,
            ...(bodyStatus !== undefined ? { resultStatus: bodyStatus } : {}),
            ...(failed ? { code: errors[answer.status] ?? "studio_error" } : {}) }),
        ] };
      } catch (error) {
        console.error(JSON.stringify({ tool: name, status: "unavailable" }));
        return { isError: true, content: [asText({ code: "studio_unavailable", message: error.message })] };
      }
    });
  }

  tool("search_catalog", "Busca amostras publicadas por personagem, clip, prop ou mão.", {
    query: z.string().max(120).default(""),
    sampleId: sampleId.optional(),
  }, async input => {
    const answer = await request("catalog");
    if (answer.status !== 200) return answer;
    const query = input.query.trim().toLocaleLowerCase("pt-BR");
    answer.result.samples = answer.result.samples.filter(sample =>
      (!input.sampleId || sample.id === input.sampleId) &&
      JSON.stringify(sample).toLocaleLowerCase("pt-BR").includes(query));
    return answer;
  });
  tool("search_assets", "Busca animações e objetos descobertos nas pastas do projeto.", {
    query: z.string().max(120).default(""),
    type: z.enum(["animation", "prop"]).optional(),
  }, async input => {
    const answer = await request("sources");
    if (answer.status !== 200) return answer;
    const query = input.query.trim().toLocaleLowerCase("pt-BR");
    answer.result.items = answer.result.items.filter(item =>
      (!input.type || item.type === input.type) &&
      (item.name + " " + item.path).toLocaleLowerCase("pt-BR").includes(query));
    return answer;
  });
  tool("inspect_sample", "Lê a geração e as referências necessárias para montar um encaixe.", { sampleId }, async input => {
    const answer = await request("catalog");
    if (answer.status !== 200) return answer;
    const entry = answer.result.samples.find(sample => sample.id === input.sampleId);
    return entry?.manifest ? { ...answer, result: entry } :
      { status: 404, result: { error: entry?.error ?? "Amostra indisponível." } };
  });
  tool("get_attachment", "Lê definição salva e ETag.", { id }, input => request("documents/" + encode(input.id)));
  function applyTransformEdits(input, base) {
    return Object.fromEntries(Object.keys(transform).map(key => [key, input[key] ?? base[key]]));
  }

  async function compose(input, route, options = {}) {
    let manifest;
    if (input.sourceCatalog) {
      const result = await request("source-manifest?clip=" + encode(input.clipId) + "&prop=" + encode(input.propId));
      if (result.status !== 200) return result;
      manifest = result.result;
    } else {
      const catalog = await request("catalog");
      if (catalog.status !== 200) return catalog;
      manifest = catalog.result.samples.find(sample => sample.id === input.sampleId)?.manifest;
    }
    if (!manifest) return { status: 404, result: { error: "Amostra indisponível." } };
    if (manifest.generationId !== input.generationId) {
      return { status: 409, result: { error: "A geração da amostra mudou.", generationId: manifest.generationId } };
    }
    const clip = manifest.clips.find(value => value.id === input.clipId);
    const prop = manifest.props.find(value => value.id === input.propId);
    const bone = manifest.bones.find(value => value.semanticId === input.hand);
    if (!clip || !prop || !bone) {
      return { status: 422, result: { error: "Clip, prop ou mão incompatível com a amostra." } };
    }
    const baselineTransform = prop.baselineTransform;
    const document = {
      schemaVersion: 1,
      generationId: manifest.generationId,
      ...(input.sourceCatalog ? { sourceCatalog: true, rigSignature: manifest.character.rigSignature } : {}),
      character: manifest.character.sourceAsset,
      clip: { ...clip.sourceAsset, id: clip.id },
      prop: { ...prop.sourceAsset, id: prop.id },
      bone: { semanticId: bone.semanticId, nodePath: bone.nodePath },
      baselineTransform,
      ...applyTransformEdits(input, baselineTransform),
    };
    return request(route, { method: "POST", body: { ...options, sampleId: input.sampleId, document } });
  }

  tool("validate_attachment", "Valida seleção e transformação local sem gravar.", composeInput, input => compose(input, "validate"));
  tool("create_attachment", "Cria encaixe a partir dos IDs publicados. TRS omitido usa a referência do prop.",
    composeInput, input => compose(input, "documents"));
  tool("update_attachment", "Atualiza a transformação local ou a mão se a ETag ainda for a atual.", {
    id, etag: z.string().max(90_000), hand: selection.hand.optional(), ...transform,
  }, async input => {
    const path = "documents/" + encode(input.id);
    const current = await request(path);
    if (current.status !== 200) return current;
    const document = { ...current.result, ...applyTransformEdits(input, current.result) };
    if (input.hand) {
      let manifest;
      if (document.sourceCatalog) {
        const source = await request("source-manifest?clip=" + encode(document.clip.id) + "&prop=" + encode(document.prop.id));
        if (source.status !== 200) return source;
        manifest = source.result;
      } else {
        const catalog = await request("catalog");
        if (catalog.status !== 200) return catalog;
        manifest = catalog.result.samples.find(sample => sample.id === document.sampleId)?.manifest;
      }
      const bone = manifest?.bones.find(value => value.semanticId === input.hand);
      if (!bone || manifest.generationId !== document.generationId) {
        return { status: 409, result: { error: "A mão não corresponde à geração atual." } };
      }
      document.bone = { semanticId: bone.semanticId, nodePath: bone.nodePath };
    }
    return request(path, { method: "PUT", etag: input.etag, body: document });
  });
  tool("export_attachment", "Retorna o JSON de uma revisão para entrega ao importador Unity.", { id, revision },
    input => request("documents/" + encode(input.id) + "/export?revision=" + encode(input.revision)));
  tool("capture_attachment", "Renderiza o mesmo preview do Studio e retorna um PNG para inspeção.", {
    origin: z.enum(["saved", "draft"]),
    id: id.optional(),
    revision: revision.optional(),
    sampleId: sampleId.optional(),
    draft: z.object({ ...selection, ...transform }).optional(),
    generationId: z.string().max(128),
    clipId: z.string().max(128),
    timeSeconds: z.number().min(0),
    cameraPreset: z.enum(["detail", "context"]),
    width: z.number().int().min(320).max(1920),
    height: z.number().int().min(320).max(1080),
  }, async body => {
    if (body.origin === "draft") {
      if (!body.draft || !body.sampleId) return { status: 400, result: { error: "Informe a amostra e o rascunho." } };
      return compose({ ...body.draft, sampleId: body.sampleId, generationId: body.generationId }, "capture", body);
    }
    return request("capture", { method: "POST", body });
  });

  // Ferramentas de ação (spec 116): adaptador fino sobre /api/actions. Nenhuma regra de validação aqui.
  const actionRoute = (id = "") => "/" + encode(id);
  // Lista de fontes para composição: clips e props publicados, com o rig e a âncora que a ação precisa.
  function sourceSummary(item) {
    return { id: item.id, type: item.type, name: item.name, path: item.path, status: item.status,
      durationSeconds: item.durationSeconds ?? null, rigSignature: item.rigSignature ?? null,
      sourceAsset: item.sourceAsset, character: item.character ?? null,
      ...(item.type === "animation" ? { bones: item.bones ?? [], package: item.package ?? "", group: item.group ?? "",
        displayName: item.displayName ?? item.name, state: item.state ?? stateOf(item), diagnostic: item.diagnostic ?? "" } : {}) };
  }
  // Spec 130: busca sem acento por nome/pacote/grupo, filtro de grupo e de estado; padrão = só prontos (como antes).
  tool("search_action_sources", "Lista clips e props publicados para compor ações, paginados. Filtre por tipo, texto (sem acento, em nome, pacote e grupo), grupo (ex.: Work/Fishing) e estado (ready, not-prepared, incompatible, ignored; padrão ready).", {
    query: z.string().max(120).default(""), type: z.enum(["animation", "prop"]).optional(),
    group: z.string().max(200).default(""), state: z.enum(ANIMATION_STATES).optional(), ...pageInput,
  }, async input => {
    const answer = await request("sources");
    if (answer.status !== 200) return answer;
    const wanted = input.state ?? "ready";
    const candidates = answer.result.items.filter(item => !input.type || item.type === input.type);
    const animations = normalize(candidates.filter(item => item.type === "animation"));
    const animationIds = new Set(animations.map(item => item.id));
    const matchingAnimations = filter(search(animations, input.query), { state: wanted, group: input.group });
    const matchingProps = candidates.filter(item => item.type === "prop" && item.status === "ready" && wanted === "ready" && !input.group &&
      foldText(item.name + " " + item.path).includes(foldText(input.query)));
    const matching = [...matchingAnimations, ...matchingProps.filter(item => !animationIds.has(item.id))];
    const offset = Number(input.cursor ?? 0);
    return { ...answer, result: { generationId: answer.result.generationId, items: matching.slice(offset, offset + input.limit).map(sourceSummary),
      nextCursor: offset + input.limit < matching.length ? String(offset + input.limit) : null, total: matching.length } };
  });
  tool("list_actions", "Lista ações salvas (id, nome, revisão, versão, segmentos, rig, modo de repetição, data e obsolescência), filtradas por nome e paginadas.", {
    query: z.string().max(120).default(""), ...pageInput,
  }, input => {
    const params = new URLSearchParams({ query: input.query, limit: String(input.limit) });
    if (input.cursor) params.set("cursor", input.cursor);
    return request("?" + params, { base: "/api/actions" });
  });
  tool("get_action", "Lê uma ação salva e a ETag da revisão atual.", { id }, input => request(actionRoute(input.id), { base: "/api/actions" }));
  tool("validate_action", "Valida uma ação sem gravar. Recusas trazem código e campo.", { document: actionDocument }, input =>
    request("/validate", { method: "POST", body: input.document, base: "/api/actions" }));
  tool("create_action", "Cria uma ação a partir do JSON do Studio. Sem id, o Studio gera um. Deslocamento \"Ir até\" (spec 128): segmento com kind \"goto\", phase, destination ({role} ou {location}, exatamente um) e previewSeconds (0,5–30); exige schemaVersion 6 e não pode ficar seguido de outro deslocamento nem na Execução com repetição até o término ou contagem. Vários props (spec 119): schemaVersion 7 com \"props\" de 2 a 3 instâncias (uma por mão) e eventos com propInstanceId; transfer é recusado enquanto a capacidade estiver desabilitada.", { document: actionDocument }, input =>
    request("", { method: "POST", body: input.document, base: "/api/actions" }));
  tool("update_action", "Atualiza uma ação se a ETag ainda for a atual (If-Match). Conflito volta com a revisão atual. Aceita deslocamentos (kind \"goto\", schema v6) no mesmo formato de create_action.", {
    id, etag: etagInput, document: actionDocument,
  }, input => request(actionRoute(input.id), { method: "PUT", etag: input.etag.startsWith('"') ? input.etag : '"' + input.etag + '"',
    body: input.document, base: "/api/actions" }));
  // Spec 129 (T007): mesma regra da aba Ação (planTemplateAddition + applyTemplateAddition), pela rota da API.
  tool("add_template_to_action", "Adiciona um template .tooluse à ação (v5): clip e prop (mode clip-prop) ou só o prop (mode prop). " +
    "Exige a ETag atual. O clip do template precisa estar pronto na geração; clip em loop só na fase execute; prop diferente do existente é recusado.", {
    id, etag: etagInput, template: z.string().regex(/^[A-Za-z0-9][A-Za-z0-9_-]{0,63}\.tooluse$/),
    mode: z.enum(["clip-prop", "prop", "clip"]).default("clip-prop"), phase: z.enum(["enter", "execute", "exit"]).optional(),
  }, input => request(actionRoute(input.id) + "/templates", { method: "POST", etag: input.etag.startsWith('"') ? input.etag : '"' + input.etag + '"',
    body: { template: input.template, mode: input.mode, phase: input.phase ?? null }, base: "/api/actions" }));
  tool("duplicate_action", "Cria uma cópia com nova identidade a partir da revisão atual.", { id }, input =>
    request(actionRoute(input.id) + "/duplicate", { method: "POST", body: {}, base: "/api/actions" }));
  // Mesma regra da rota DELETE: exige a revisão atual (If-Match) e recusa ação publicada ou importada (409).
  tool("delete_action", "Exclui uma ação salva se a ETag ainda for a atual (If-Match). Recusa (409) ação publicada como atividade ou importada no Unity.", {
    id, etag: etagInput,
  }, input => request(actionRoute(input.id), { method: "DELETE", etag: input.etag.startsWith('"') ? input.etag : '"' + input.etag + '"',
    base: "/api/actions" }));
  tool("export_action", "Retorna o JSON de uma revisão de ação para o importador Unity.", { id, revision: actionRevision }, input =>
    request(actionRoute(input.id) + "/export?revision=" + encode(input.revision), { base: "/api/actions" }));
  tool("capture_action", "Renderiza a ação salva num instante (fase, iteração, tempo local) e câmera; devolve PNG e metadados. O instante pode cair dentro de um deslocamento (a prévia segura o último quadro do clip anterior).", {
    id, revision: actionRevision, point: actionPoint.optional(), timeSeconds: z.number().min(0).max(600).optional(),
    iterationLimit: z.number().int().min(1).max(10).optional(),
    cameraPreset: z.enum(["detail", "context"]), width: z.number().int().min(320).max(1920), height: z.number().int().min(320).max(1080),
  }, input => {
    const { id: actionId, ...body } = input;
    return request(actionRoute(actionId) + "/capture", { method: "POST", body, base: "/api/actions" });
  });
  tool("request_action_import", "Pede ao Unity a importação da revisão atual pela ponte (só em Edit Mode, sem diálogos).", {
    id, revision: actionRevision, destinationPath: z.string().max(200).optional(),
  }, input => {
    const { id: actionId, ...body } = input;
    return request(actionRoute(actionId) + "/import", { method: "POST", body, base: "/api/actions" });
  });
  tool("get_action_import", "Consulta o resultado de um pedido de importação.", { id, requestId: z.string().uuid() }, input =>
    request(actionRoute(input.id) + "/import/" + encode(input.requestId), { base: "/api/actions" }));

  // Spec 134: perfis de interação. Nenhuma regra de validação aqui; a API devolve erros por campo e revisões.
  const profileRoute = (id = "") => "/" + encode(id);
  const profileApi = { base: "/api/interaction-profiles" };
  tool("search_interaction_objects", "Lista os objetos interativos exportados pelo Unity (prefab, fileId, slots, limites, visual) e os perfis já salvos de cada um, filtrados por texto e paginados. Sem objetos, o diagnóstico diz que é preciso exportar pelo Unity.", {
    query: z.string().max(120).default(""), ...pageInput,
  }, async input => {
    const [sources, profiles] = await Promise.all([request("sources"), request("", { ...profileApi })]);
    if (sources.status !== 200) return sources;
    if (profiles.status !== 200) return profiles;
    const query = foldText(input.query);
    const objects = (sources.result.interactionObjects ?? []).filter(object => foldText(`${object.name ?? ""} ${object.displayPath ?? ""}`).includes(query));
    const offset = Number(input.cursor ?? 0);
    const items = objects.slice(offset, offset + input.limit).map(object => ({
      prefabGuid: object.prefabGuid, fileId: object.fileId, name: object.name, displayPath: object.displayPath, status: object.status,
      reason: object.reason || null, slots: (object.slots ?? []).map(slot => slot.slotId), hasVisual: Boolean(object.visual?.glb),
      profiles: (profiles.result.items ?? []).filter(profile => profile.objectDisplayPath === object.displayPath).map(profile => ({ id: profile.id, revision: profile.revision })),
    }));
    return { status: 200, result: { generationId: sources.result.generationId, items, total: objects.length,
      nextCursor: offset + input.limit < objects.length ? String(offset + input.limit) : null,
      ...(sources.result.interactionObjectsDiagnostic ? { diagnostic: sources.result.interactionObjectsDiagnostic } : {}),
      ...(objects.length === 0 ? { diagnostic: sources.result.interactionObjectsDiagnostic ?? "Sem objetos interativos no catálogo local: exporte pelo Unity." } : {}) } };
  });
  tool("get_interaction_catalog", "Lê as ações publicadas (id, revisão texto e capability) e a capability de cada atividade; é o contrato para preencher slot.action e slot.activityIds.", {},
    () => request("", { base: "/api/interaction-catalog" }));
  tool("list_interaction_profiles", "Lista perfis de interação salvos (id, nome, revisão, objeto, quantidade de slots), filtrados por texto e paginados.", {
    query: z.string().max(120).default(""), ...pageInput,
  }, async input => {
    const answer = await request("", { ...profileApi });
    if (answer.status !== 200) return answer;
    const query = foldText(input.query);
    const matching = (answer.result.items ?? []).filter(item => foldText(`${item.id} ${item.name ?? ""} ${item.objectDisplayPath ?? ""}`).includes(query));
    const offset = Number(input.cursor ?? 0);
    return { ...answer, result: { items: matching.slice(offset, offset + input.limit), total: matching.length,
      nextCursor: offset + input.limit < matching.length ? String(offset + input.limit) : null } };
  });
  tool("get_interaction_profile", "Lê um perfil de interação e o ETag (a revisão atual).", { id: profileId }, input => request(profileRoute(input.id), profileApi));
  tool("validate_interaction_profile", "Valida um perfil como a criação gravaria, sem gravar. Recusas trazem caminho, código e mensagem por campo.", { document: profileDocument }, input =>
    request("/validate", { method: "POST", body: input.document, ...profileApi }));
  tool("create_interaction_profile", "Cria um perfil de interação (revisão 1). Poses em coordenadas Unity locais ao objeto (frente +Z); ações vêm de get_interaction_catalog, com revision texto. O Unity não é alterado: aplicar é pedido à parte.", { document: profileDocument }, input =>
    request("", { method: "POST", body: input.document, ...profileApi }));
  tool("update_interaction_profile", "Atualiza um perfil se o ETag (revisão) ainda for o atual. Conflito (412) volta com a revisão e o documento atuais; releia, refaça a mudança e envie de novo.", {
    id: profileId, etag: profileEtag, document: profileDocument,
  }, input => request(profileRoute(input.id), { method: "PUT", etag: quoted(input.etag), body: input.document, ...profileApi }));
  tool("export_interaction_profile", "Retorna o JSON de uma revisão do perfil para o importador Unity.", { id: profileId, revision: profileRevision }, input =>
    request(profileRoute(input.id) + "/export?revision=" + encode(input.revision), profileApi));
  tool("capture_interaction_profile", "Renderiza o objeto, os marcadores (seta azul = frente do uso) e a ação no ponto de uso do slot; devolve PNG e metadados com revisão do perfil, geração do catálogo, slot e instante. Vistas: context (objeto e todos os pontos) ou slot (aproximação).", {
    id: profileId, revision: profileRevision, slotId: z.string().min(1).max(64), timeSeconds: z.number().min(0).max(600).default(0),
    cameraPreset: z.enum(["context", "slot"]).default("context"), width: z.number().int().min(320).max(1920), height: z.number().int().min(320).max(1080),
  }, input => {
    const { id: id1, ...body } = input;
    return request(profileRoute(id1) + "/capture", { method: "POST", body, ...profileApi });
  });
  // Aplicação no Unity: só pede pela ponte (dry-run primeiro). Não importa nada sozinho; o Unity recusa em Play Mode.
  tool("request_interaction_apply", "Pede ao Unity a aplicação da revisão do perfil no prefab destino, pela ponte. Use dryRun true primeiro (devolve o diff); aplicar (dryRun false) exige o hash do destino lido no dry-run. Um pedido por vez (409); pendente se o Unity estiver fechado.", {
    id: profileId, etag: profileEtag, dryRun: z.boolean(), destinationPath: z.string().max(200),
    expectedDestinationHash: z.string().regex(/^[a-f0-9]{64}$/).optional(),
  }, input => {
    const { id: id2, etag, ...body } = input;
    return request(profileRoute(id2) + "/apply-request", { method: "POST", etag: quoted(etag), body, ...profileApi });
  });
  tool("get_interaction_apply", "Consulta o estado do último pedido de aplicação do perfil (pendente ou resultado do Unity).", { id: profileId }, input =>
    request(profileRoute(input.id) + "/apply-request", profileApi));
  return server;
}


const httpPort = Number(process.env.MCP_PORT ?? 8010);
const httpBind = process.env.MCP_BIND ?? "127.0.0.1";
const maxSessions = Number(process.env.MCP_MAX_SESSIONS ?? 8);
const sessionIdleMs = Number(process.env.MCP_SESSION_IDLE_MS ?? 30 * 60_000);
const sessions = new Map();
const loopbackNames = new Set(["127.0.0.1", "localhost"]);
const expectedAuthorization = Buffer.from("Bearer " + token);

function authorized(header) {
  const given = Buffer.from(header ?? "");
  return given.length === expectedAuthorization.length && timingSafeEqual(given, expectedAuthorization);
}

// Proteção contra DNS rebinding: só nomes de loopback no Host e, quando houver, no Origin.
function loopbackRequest(req) {
  const hostname = (req.headers.host ?? "").split(":")[0];
  if (!loopbackNames.has(hostname)) return false;
  if (req.headers.origin === undefined) return true;
  try {
    const origin = new URL(req.headers.origin);
    return origin.protocol === "http:" && loopbackNames.has(origin.hostname);
  } catch {
    return false;
  }
}

function reply(res, status, value, headers = {}) {
  res.writeHead(status, { "content-type": "application/json; charset=utf-8", "cache-control": "no-store", ...headers });
  res.end(JSON.stringify(value));
}

async function readJson(req, limit = 1_000_000) {
  let size = 0;
  const chunks = [];
  for await (const chunk of req) {
    size += chunk.length;
    if (size > limit) throw Object.assign(new Error("Corpo grande demais."), { status: 413 });
    chunks.push(chunk);
  }
  return chunks.length ? JSON.parse(Buffer.concat(chunks).toString("utf8")) : undefined;
}

async function handleMcp(req, res) {
  if (!authorized(req.headers.authorization)) return reply(res, 401, { error: "Credencial ausente ou inválida." }, { "www-authenticate": "Bearer" });
  if (!loopbackRequest(req)) return reply(res, 403, { error: "Host ou Origin fora do loopback." });
  let body;
  if (req.method === "POST") {
    try { body = await readJson(req); }
    catch (error) { return reply(res, error.status ?? 400, { error: error.status === 413 ? error.message : "JSON inválido." }); }
  }
  const sessionId = req.headers["mcp-session-id"];
  if (sessionId) {
    const entry = sessions.get(sessionId);
    if (!entry) return reply(res, 404, { error: "Sessão desconhecida." });
    entry.lastSeen = Date.now();
    return entry.transport.handleRequest(req, res, body);
  }
  if (req.method !== "POST" || body?.method !== "initialize") {
    return reply(res, 400, { error: "Sessão MCP ausente: envie initialize primeiro." });
  }
  if (sessions.size >= maxSessions) return reply(res, 503, { error: "Limite de sessões MCP atingido." }, { "retry-after": "60" });
  const server = createServer();
  const transport = new StreamableHTTPServerTransport({
    sessionIdGenerator: () => randomUUID(),
    onsessioninitialized: id => sessions.set(id, { transport, server, lastSeen: Date.now() }),
  });
  transport.onclose = () => { if (transport.sessionId) sessions.delete(transport.sessionId); };
  await server.connect(transport);
  return transport.handleRequest(req, res, body);
}

function startHttp() {
  const httpServer = createHttpServer(async (req, res) => {
    try {
      const path = new URL(req.url, "http://localhost").pathname;
      if (req.method === "GET" && path === "/health") return reply(res, 200, { status: "ok" });
      if (path !== "/mcp") return reply(res, 404, { error: "Rota desconhecida." });
      await handleMcp(req, res);
    } catch (error) {
      console.error(JSON.stringify({ transport: "http", status: "error", message: error.message }));
      if (!res.headersSent) reply(res, 500, { error: "Falha interna do adaptador MCP." });
    }
  });
  // Sessões ociosas são encerradas para não acumular estado em memória.
  setInterval(() => {
    for (const [id, entry] of sessions) {
      if (Date.now() - entry.lastSeen > sessionIdleMs) { entry.transport.close(); sessions.delete(id); }
    }
  }, 60_000).unref();
  httpServer.listen(httpPort, httpBind, () => console.error(JSON.stringify({ transport: "http", port: httpPort })));
}

// Transporte: stdio (uso por `docker compose run -T mcp`) ou Streamable HTTP (serviço permanente do compose).
const transportMode = process.env.MCP_TRANSPORT ?? "stdio";
if (transportMode === "stdio") {
  await createServer().connect(new StdioServerTransport());
} else if (transportMode === "http") {
  startHttp();
} else {
  throw new Error("MCP_TRANSPORT deve ser stdio ou http.");
}
