import { createServer } from "node:http";
import { mkdir, readFile, rename, writeFile } from "node:fs/promises";
import { createHash, randomUUID } from "node:crypto";
import { dirname, extname, join, normalize, resolve, sep } from "node:path";
import { fileURLToPath } from "node:url";

const root = dirname(fileURLToPath(import.meta.url));
const previewRoot = resolve(root, "previews");
const documentPath = resolve(root, "data/attachment.json");
const unityReportPath = resolve(previewRoot, "attachment-report.json");
const browserReportPath = resolve(root, "data/browser-comparison.json");
const port = Number(process.env.PORT ?? 8009);
let documentWriteQueue = Promise.resolve();

function response(res, status, value, headers = {}) {
  res.writeHead(status, { "Content-Type": "application/json; charset=utf-8", ...headers });
  res.end(JSON.stringify(value));
}

function manifestFailure(res, error) {
  if (error.code === "ENOENT") response(res, 404, { error: "Manifesto de preview ainda não foi exportado." });
  else response(res, 422, { error: "Manifesto inválido: " + error.message });
}

function containedPath(base, requested) {
  const candidate = resolve(base, normalize(requested));
  if (!candidate.startsWith(base + sep)) throw new Error("Caminho fora da raiz permitida.");
  return candidate;
}

async function readBody(req) {
  let body = "";
  for await (const chunk of req) {
    body += chunk;
    if (body.length > 64_000) throw new Error("Documento excede o limite de 64 KB.");
  }
  return JSON.parse(body);
}


function validateDocument(document) {
  if (document?.schemaVersion !== 1 || typeof document.id !== "string" || typeof document.generationId !== "string") {
    throw new Error("schemaVersion, id e generationId são obrigatórios.");
  }
  for (const key of ["character", "clip", "prop"]) {
    if (!/^[0-9a-f]{32}$/i.test(document[key]?.guid ?? "") || !/^-?[0-9]+$/.test(document[key]?.localFileId ?? "")) {
      throw new Error("GUID e localFileId devem ser preservados como texto decimal.");
    }
  }
  if (!["RightHand", "LeftHand"].includes(document.bone?.semanticId) ||
      typeof document.bone?.nodePath !== "string" || !document.bone.nodePath.trim()) {
    throw new Error("A mão deve ser RightHand ou LeftHand e incluir o caminho do osso.");
  }
  const vectors = [document.localPosition, document.localRotation, document.localScale];
  if (vectors.some((vector) => !Array.isArray(vector) || vector.some((value) => !Number.isFinite(value)))) {
    throw new Error("As transformações devem conter números finitos.");
  }
  if (document.localPosition.length !== 3 || document.localRotation.length !== 4 || document.localScale.length !== 3 ||
      document.localScale.some((value) => value <= 0)) {
    throw new Error("Comprimentos de vetor ou escala inválidos.");
  }
  const quaternionLength = Math.hypot(...document.localRotation);
  if (quaternionLength < 1e-8) throw new Error("Quaternion nulo.");
  document.localRotation = document.localRotation.map((value) => value / quaternionLength);

  const baseline = document.baselineTransform;
  if (!baseline || [baseline.localPosition, baseline.localRotation, baseline.localScale].some((vector) =>
    !Array.isArray(vector) || vector.some((value) => !Number.isFinite(value)))) {
    throw new Error("A transformação de referência deve conter vetores numéricos finitos.");
  }
  if (baseline.localPosition.length !== 3 || baseline.localRotation.length !== 4 || baseline.localScale.length !== 3 ||
      baseline.localScale.some((value) => value <= 0)) throw new Error("A transformação de referência tem dimensões inválidas.");
  const baselineQuaternionLength = Math.hypot(...baseline.localRotation);
  if (baselineQuaternionLength < 1e-8) throw new Error("Quaternion de referência nulo.");
  baseline.localRotation = baseline.localRotation.map((value) => value / baselineQuaternionLength);
}

async function readManifest() {
  const manifestContent = await readFile(join(previewRoot, "manifest.json"), "utf8");
  const manifest = JSON.parse(manifestContent);
  const integrity = manifest.integrity;
  if (integrity?.algorithm !== "SHA-256") throw new Error("O manifesto não contém o contrato de integridade SHA-256.");
  const unsignedPayload = manifestContent.replace(/,\s*"integrity"\s*:\s*\{[^{}]*\}\s*(?=\})/s, "");
  const payloadHash = sha256(Buffer.from(unsignedPayload));
  const characterHash = sha256(await readFile(containedPath(previewRoot, manifest.character.previewPath)));
  const propHash = sha256(await readFile(containedPath(previewRoot, manifest.props[0].previewPath)));
  const generationHash = sha256(Buffer.from(
    manifest.generationId + "\n" + characterHash + "\n" + propHash + "\n" + payloadHash,
  ));
  if (integrity.manifestPayload !== payloadHash || integrity.characterGlb !== characterHash ||
      integrity.propGlb !== propHash || integrity.generation !== generationHash) {
    throw new Error("O hash do manifesto, dos GLBs ou da geração não corresponde ao preview atual.");
  }
  return manifest;
}

async function readUnityReport() {
  return JSON.parse(await readFile(unityReportPath, "utf8"));
}

function sha256(data) {
  return createHash("sha256").update(data).digest("hex");
}

function assertDocumentMatchesManifest(document, manifest) {
  if (document.generationId !== manifest.generationId) throw staleDocumentError("O documento pertence a outra geração de preview. Recrie ou recarregue o documento.");
  const sameAsset = (reference, asset) => reference?.guid === asset?.guid && reference?.localFileId === asset?.localFileId;
  if (!sameAsset(document.character, manifest.character?.sourceAsset)) throw staleDocumentError("A identidade de personagem não corresponde ao manifesto atual.");
  const clip = manifest.clips?.find((item) => item.id === document.clip?.id);
  if (!clip || !sameAsset(document.clip, clip.sourceAsset)) throw staleDocumentError("A identidade de clip não corresponde ao manifesto atual.");
  const prop = manifest.props?.find((item) => item.id === document.prop?.id);
  if (!prop || !sameAsset(document.prop, prop.sourceAsset)) throw staleDocumentError("A identidade de prop não corresponde ao manifesto atual.");
  if (!manifest.bones?.some((bone) => bone.semanticId === document.bone?.semanticId && bone.nodePath === document.bone?.nodePath)) {
    throw staleDocumentError("O osso não corresponde ao manifesto atual.");
  }
}

function staleDocumentError(message) {
  const error = new Error(message);
  error.status = 409;
  return error;
}

function serializeDocumentWrite(update) {
  const result = documentWriteQueue.then(update, update);
  documentWriteQueue = result.then(() => undefined, () => undefined);
  return result;
}

async function handle(req, res) {
  const url = new URL(req.url, "http://127.0.0.1");
  if (req.method === "GET" && url.pathname === "/api/unity-report") {
    try {
      const report = await readUnityReport();
      response(res, 200, report);
    } catch (error) {
      response(res, error.code === "ENOENT" ? 404 : 422, { error: "Relatório Unity indisponível: " + error.message });
    }
    return;
  }
  if (req.method === "POST" && url.pathname === "/api/browser-comparison") {
    try {
      const remote = req.socket.remoteAddress;
      if (!["127.0.0.1", "::1", "::ffff:127.0.0.1"].includes(remote)) {
        response(res, 403, { error: "A comparação só pode ser gravada por loopback." });
        return;
      }
      const comparison = await readBody(req);
      const [manifest, unityReport] = await Promise.all([readManifest(), readUnityReport()]);
      if (comparison?.schemaVersion !== 1 || comparison.generationId !== manifest.generationId ||
          comparison.generationId !== unityReport.generationId || !Array.isArray(comparison.samples) ||
          comparison.samples.length !== 10) {
        throw new Error("Geração ou quantidade de amostras incompatível com o relatório Unity.");
      }
      const expectedSamples = new Set(unityReport.clips.flatMap((clip) =>
        clip.samples.map((sample) => clip.id + "|" + sample.timeSeconds)));
      const seenSamples = new Set();
      for (const sample of comparison.samples) {
        const key = sample.clipId + "|" + sample.timeSeconds;
        if (!expectedSamples.has(key) || seenSamples.has(key)) {
          throw new Error("Amostra não pertence aos dez pares clip/instante do relatório Unity.");
        }
        seenSamples.add(key);
      }
      if (seenSamples.size !== expectedSamples.size) {
        throw new Error("A comparação não contém todos os pares clip/instante do relatório Unity.");
      }
      const serialized = JSON.stringify(comparison, null, 2) + "\n";
      await mkdir(dirname(browserReportPath), { recursive: true });
      const temporary = browserReportPath + "." + randomUUID() + ".tmp";
      await writeFile(temporary, serialized, { flag: "wx" });
      await rename(temporary, browserReportPath);
      response(res, 201, { saved: true, path: "data/browser-comparison.json", generationId: comparison.generationId });
    } catch (error) {
      response(res, error.status ?? 400, { error: error.message });
    }
    return;
  }
  if (req.method === "GET" && url.pathname === "/api/manifest") {
    try {
      response(res, 200, await readManifest());
    } catch (error) {
      manifestFailure(res, error);
    }
    return;
  }
  if (url.pathname.startsWith("/api/preview/") && req.method === "GET") {
    try {
      const requested = decodeURIComponent(url.pathname.slice("/api/preview/".length));
      const path = containedPath(previewRoot, requested);
      const body = await readFile(path);
      res.writeHead(200, { "Content-Type": extname(path) === ".glb" ? "model/gltf-binary" : "application/octet-stream" });
      res.end(body);
    } catch (error) {
      response(res, 404, { error: error.message });
    }
    return;
  }
  if (req.method === "GET" && url.pathname === "/api/document") {
    let content;
    try {
      content = await readFile(documentPath, "utf8");
    } catch {
      response(res, 404, { error: "Documento de teste ainda não existe." });
      return;
    }
    const document = JSON.parse(content);
    const etag = '"' + Buffer.from(content).toString("base64url") + '"';
    try {
      assertDocumentMatchesManifest(document, await readManifest());
      response(res, 200, document, { ETag: etag });
    } catch (error) {
      if (error.status === 409) {
        response(res, 409, { error: error.message, staleDocument: true }, { ETag: etag });
        return;
      }
      manifestFailure(res, error);
    }
    return;
  }
  if (req.method === "PUT" && url.pathname === "/api/document") {
    try {
      const document = await readBody(req);
      validateDocument(document);
      assertDocumentMatchesManifest(document, await readManifest());
      const result = await serializeDocumentWrite(async () => {
        const current = await readFile(documentPath, "utf8").catch(() => null);
        const expected = current === null ? "*" : '"' + Buffer.from(current).toString("base64url") + '"';
        if ((current === null && req.headers["if-none-match"] !== "*") ||
            (current !== null && req.headers["if-match"] !== expected)) return null;
        document.revision = randomUUID();
        const serialized = JSON.stringify(document, null, 2) + "\n";
        await mkdir(dirname(documentPath), { recursive: true });
        const temporary = documentPath + "." + randomUUID() + ".tmp";
        await writeFile(temporary, serialized, { flag: "wx" });
        await rename(temporary, documentPath);
        return { serialized, etag: '"' + Buffer.from(serialized).toString("base64url") + '"' };
      });
      if (!result) {
        response(res, 409, { error: "Conflito. Releia o documento antes de gravar." });
        return;
      }
      response(res, 200, document, { ETag: result.etag });
    } catch (error) {
      response(res, error.status ?? 400, { error: error.message });
    }
    return;
  }
  if (req.method === "GET") {
    const requested = url.pathname === "/" ? "index.html" : url.pathname.slice(1);
    try {
      const path = containedPath(root, requested);
      const body = await readFile(path);
      const types = { ".html": "text/html; charset=utf-8", ".css": "text/css; charset=utf-8", ".js": "text/javascript; charset=utf-8", ".json": "application/json; charset=utf-8" };
      res.writeHead(200, { "Content-Type": types[extname(path)] ?? "application/octet-stream" });
      res.end(body);
    } catch {
      response(res, 404, { error: "Arquivo não encontrado." });
    }
    return;
  }
  response(res, 404, { error: "Rota não encontrada." });
}

createServer((req, res) => {
  handle(req, res).catch((error) => response(res, 500, { error: error.message }));
}).listen(port, "127.0.0.1", () => {
  console.log("Freyja Studio Proof em http://127.0.0.1:" + port);
});
