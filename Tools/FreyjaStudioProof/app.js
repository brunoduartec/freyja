import * as THREE from "three";
import { OrbitControls } from "three/addons/controls/OrbitControls.js";
import { TransformControls } from "three/addons/controls/TransformControls.js";
import { GLTFLoader } from "three/addons/loaders/GLTFLoader.js";
import { previewTransformToUnity, unityPositionToPreview, unityQuaternionToPreview } from "./attachment-transform.js";

const $ = (id) => document.getElementById(id);
const fields = {
  position: ["positionX", "positionY", "positionZ"],
  rotation: ["rotationX", "rotationY", "rotationZ"],
  scale: ["scaleX", "scaleY", "scaleZ"],
};
const state = {
  manifest: null,
  document: null,
  etag: null,
  character: null,
  characterAnimations: [],
  prop: null,
  mixer: null,
  action: null,
  boneObject: null,
  playing: false,
  draggingTransform: false,
  actionPausedBeforeTransform: null,
  orbitEnabledBeforeTransform: null,
  timeDisabledBeforeTransform: null,
  playbackDisabledBeforeTransform: null,
};

const renderer = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
renderer.outputColorSpace = THREE.SRGBColorSpace;
renderer.shadowMap.enabled = true;
renderer.shadowMap.type = THREE.PCFSoftShadowMap;
$("viewport").append(renderer.domElement);

const scene = new THREE.Scene();
scene.background = new THREE.Color(0x202a2c);
scene.add(new THREE.HemisphereLight(0xd7e6e5, 0x303b39, 2.2));
const keyLight = new THREE.DirectionalLight(0xfff1d7, 2.5);
keyLight.position.set(-3, 5, 4);
scene.add(keyLight);
const ground = new THREE.GridHelper(5, 20, 0x71807e, 0x485654);
ground.position.y = -0.01;
scene.add(ground);

const camera = new THREE.PerspectiveCamera(35, 1, 0.01, 100);
camera.position.set(2.1, 1.8, 3.5);
const controls = new OrbitControls(camera, renderer.domElement);
controls.target.set(0, 1, 0);
controls.enableDamping = true;
const transformControls = new TransformControls(camera, renderer.domElement);
transformControls.setSpace("local");
transformControls.setSize(0.7);
scene.add(transformControls.getHelper());

const modeButtons = {
  translate: $("modeTranslate"),
  rotate: $("modeRotate"),
  scale: $("modeScale"),
};

function setTransformMode(mode) {
  transformControls.setMode(mode);
  for (const [buttonMode, button] of Object.entries(modeButtons)) {
    button.setAttribute("aria-pressed", String(buttonMode === mode));
  }
}

function setTransformControlsEnabled(enabled) {
  for (const button of Object.values(modeButtons)) button.disabled = !enabled;
}

for (const [mode, button] of Object.entries(modeButtons)) {
  button.addEventListener("click", () => setTransformMode(mode));
}

transformControls.addEventListener("objectChange", () => {
  if (!state.prop) return;
  for (const axis of ["x", "y", "z"]) {
    if (!Number.isFinite(state.prop.scale[axis]) || state.prop.scale[axis] < 0.001) {
      state.prop.scale[axis] = 0.001;
    }
  }
  const transform = previewTransformToUnity(state.prop.position, state.prop.quaternion, state.prop.scale);
  fields.position.forEach((id, index) => { $(id).value = transform.position[index].toFixed(4); });
  fields.rotation.forEach((id, index) => { $(id).value = transform.rotationDegrees[index].toFixed(3); });
  fields.scale.forEach((id, index) => { $(id).value = transform.scale[index].toFixed(4); });
  showError(null);
});

transformControls.addEventListener("dragging-changed", (event) => {
  if (event.value) {
    state.draggingTransform = true;
    state.actionPausedBeforeTransform = state.action?.paused ?? null;
    state.orbitEnabledBeforeTransform = controls.enabled;
    state.timeDisabledBeforeTransform = $("time").disabled;
    state.playbackDisabledBeforeTransform = $("playbackToggle").disabled;
    if (state.action) state.action.paused = true;
    controls.enabled = false;
    $("time").disabled = true;
    $("playbackToggle").disabled = true;
    return;
  }
  state.draggingTransform = false;
  if (state.action && state.actionPausedBeforeTransform !== null) {
    state.action.paused = state.actionPausedBeforeTransform;
  }
  if (state.orbitEnabledBeforeTransform !== null) controls.enabled = state.orbitEnabledBeforeTransform;
  if (state.timeDisabledBeforeTransform !== null) $("time").disabled = state.timeDisabledBeforeTransform;
  if (state.playbackDisabledBeforeTransform !== null) $("playbackToggle").disabled = state.playbackDisabledBeforeTransform;
  state.actionPausedBeforeTransform = null;
  state.orbitEnabledBeforeTransform = null;
  state.timeDisabledBeforeTransform = null;
  state.playbackDisabledBeforeTransform = null;
});

const loader = new GLTFLoader();
const clock = new THREE.Clock();

function showError(message) {
  $("error").hidden = !message;
  $("error").textContent = message ?? "";
}

function assetUrl(path) {
  return "/api/preview/" + path.split("/").map(encodeURIComponent).join("/");
}

function fillSelect(select, values, label, selectedId) {
  select.replaceChildren(...values.map((item) => {
    const option = document.createElement("option");
    option.value = item.id;
    option.textContent = item[label] ?? item.name ?? item.id;
    return option;
  }));
  if (selectedId && values.some((item) => item.id === selectedId)) select.value = selectedId;
}

function findNode(root, path) {
  if (!path) return null;
  const exact = root.getObjectByName(path);
  if (exact) return exact;
  // GLTFLoader strips ':' from names such as the Unity Humanoid bone
  // "mixamorig:RightHand" while the manifest preserves the Unity path.
  const segments = path.split("/").filter(Boolean).map((segment) => segment.replaceAll(":", ""));
  const matches = [];
  const sameNameCandidates = [];
  const handLikeCandidates = [];
  root.traverse((candidate) => {
    if (/right|hand/i.test(candidate.name)) handLikeCandidates.push(candidate.name);
    if (candidate.name.replaceAll(":", "") !== segments.at(-1)) return;
    const chain = [];
    for (let current = candidate; current && current !== root; current = current.parent) {
      chain.unshift(current.name);
    }
    sameNameCandidates.push(chain.join("/"));
    const offset = chain.length - segments.length;
    if (offset < 0) return;
    if (segments.every((segment, index) => chain[offset + index] === segment)) matches.push(candidate);
  });
  if (matches.length > 1) throw new Error("O caminho do osso é ambíguo no GLB: " + path);
  if (matches.length === 0 && sameNameCandidates.length) {
    throw new Error("O osso não corresponde ao caminho registrado. Encontrado: " + sameNameCandidates.join(" | "));
  }
  if (matches.length === 0 && handLikeCandidates.length) {
    throw new Error("O caminho do osso não corresponde. Nós de mão encontrados: " + handLikeCandidates.slice(0, 8).join(" | "));
  }
  return matches[0] ?? null;
}

function readTransforms() {
  const position = fields.position.map((id) => Number($(id).value));
  const rotationDegrees = fields.rotation.map((id) => Number($(id).value));
  const rotation = new THREE.Quaternion().setFromEuler(new THREE.Euler(
    THREE.MathUtils.degToRad(rotationDegrees[0]),
    THREE.MathUtils.degToRad(rotationDegrees[1]),
    THREE.MathUtils.degToRad(rotationDegrees[2]),
    "XYZ",
  ));
  return { position, rotation, rotationDegrees };
}

function applyTransform() {
  if (!state.prop || !state.boneObject) return;
  const transform = readTransforms();
  const scale = fields.scale.map((id) => Number($(id).value));
  if (transform.position.some((value) => !Number.isFinite(value)) ||
      transform.rotationDegrees.some((value) => !Number.isFinite(value)) ||
      scale.some((value) => !Number.isFinite(value) || value <= 0)) {
    showError("Posição e rotação precisam ser finitas; escala precisa ser positiva.");
    return;
  }
  showError(null);
  // UnityGLTF exports this rig with the X axis reflected into glTF's basis.
  // Apply the same basis change to attachment position and orientation.
  state.prop.position.fromArray(unityPositionToPreview(transform.position));
  state.prop.quaternion.copy(unityQuaternionToPreview(transform.rotation.toArray()));
  state.prop.scale.fromArray(scale);
}

function assertDocumentMatchesManifest(document, manifest) {
  if (document.generationId !== manifest.generationId) {
    throw new Error("O documento salvo pertence a outra geração. Recarregue ou recrie a amostra.");
  }
  const sameAsset = (reference, asset) => reference?.guid === asset?.guid && reference?.localFileId === asset?.localFileId;
  if (!sameAsset(document.character, manifest.character?.sourceAsset)) throw new Error("A identidade do personagem não corresponde ao manifesto.");
  const clip = manifest.clips.find((item) => item.id === document.clip?.id);
  if (!clip || !sameAsset(document.clip, clip.sourceAsset)) throw new Error("A identidade do clip não corresponde ao manifesto.");
  const prop = manifest.props.find((item) => item.id === document.prop?.id);
  if (!prop || !sameAsset(document.prop, prop.sourceAsset)) throw new Error("A identidade do prop não corresponde ao manifesto.");
  if (!manifest.bones.some((bone) => bone.semanticId === document.bone?.semanticId && bone.nodePath === document.bone?.nodePath)) {
    throw new Error("O osso não corresponde ao manifesto.");
  }
}

function showDocument(document, etag) {
  state.document = document;
  state.etag = etag;
  if (state.manifest) {
    const selectedBone = state.manifest.bones.find((bone) =>
      bone.semanticId === document.bone?.semanticId && bone.nodePath === document.bone?.nodePath);
    if (selectedBone) $("bone").value = selectedBone.id;
  }
  for (let index = 0; index < 3; index += 1) {
    $(fields.position[index]).value = document.localPosition[index];
    $(fields.scale[index]).value = document.localScale[index];
  }
  const rotation = new THREE.Euler().setFromQuaternion(
    new THREE.Quaternion(...document.localRotation),
    "XYZ",
  );
  [rotation.x, rotation.y, rotation.z].forEach((radians, index) => {
    $(fields.rotation[index]).value = THREE.MathUtils.radToDeg(radians).toFixed(3);
  });
  $("saveStatus").textContent = document.revision ? "Documento salvo · " + document.revision : "Novo documento de teste.";
}

async function loadDocument() {
  const response = await fetch("/api/document");
  if (response.status === 404) return null;
  if (response.status === 409) {
    state.etag = response.headers.get("ETag");
    $("saveStatus").textContent = "Documento antigo detectado; a próxima gravação o substituirá pela geração atual.";
    return null;
  }
  const document = await response.json();
  if (!response.ok) throw new Error(document.error);
  showDocument(document, response.headers.get("ETag"));
  return document;
}

async function loadManifest() {
  const response = await fetch("/api/manifest");
  const manifest = await response.json();
  if (!response.ok) throw new Error(manifest.error);
  if (manifest.schemaVersion !== 1 || !manifest.generationId || !manifest.character || !Array.isArray(manifest.clips) ||
      !Array.isArray(manifest.bones) || !Array.isArray(manifest.props)) {
    throw new Error("O manifesto não corresponde ao contrato de preview da R1.");
  }
  state.manifest = manifest;
  if (state.document) assertDocumentMatchesManifest(state.document, manifest);
  fillSelect($("character"), [manifest.character], "name", manifest.character.id);
  fillSelect($("clip"), manifest.clips, "name", state.document?.clip?.id);
  const savedBone = manifest.bones.find((bone) =>
    bone.semanticId === state.document?.bone?.semanticId && bone.nodePath === state.document?.bone?.nodePath);
  fillSelect($("bone"), manifest.bones, "name", savedBone?.id ?? manifest.bones[0]?.id);
  fillSelect($("prop"), manifest.props, "name", state.document?.prop?.id);
  $("assetStatus").textContent = "Geração " + manifest.generationId + " · " + manifest.exporter.name + " " + manifest.exporter.version;
  $("playbackToggle").disabled = false;
  $("time").disabled = false;
  $("save").disabled = false;
  $("compare").disabled = false;
}

function selectPreviewHand() {
  if (!state.character || !state.prop || !state.manifest) return;
  const selectedBone = state.manifest.bones.find((bone) => bone.id === $("bone").value);
  if (!selectedBone) return;
  const nextBone = findNode(state.character, selectedBone.nodePath);
  if (!nextBone) {
    showError("A mão " + selectedBone.name + " não foi encontrada no GLB exportado.");
    $("save").disabled = true;
    return;
  }
  nextBone.add(state.prop);
  state.boneObject = nextBone;
  transformControls.attach(state.prop);
  state.document.bone = { semanticId: selectedBone.semanticId, nodePath: selectedBone.nodePath };
  $("save").disabled = false;
  applyTransform();
  $("saveStatus").textContent = "Prévia em " + selectedBone.name + " · salve para gravar a mão escolhida.";
}

async function loadScene() {
  const manifest = state.manifest;
  if (!manifest) return;
  const character = manifest.character;
  const clip = manifest.clips.find((item) => item.id === $("clip").value) ?? manifest.clips[0];
  const bone = manifest.bones.find((item) => item.id === $("bone").value) ?? manifest.bones[0];
  const propDefinition = manifest.props.find((item) => item.id === $("prop").value) ?? manifest.props[0];
  if (!clip || !bone || !propDefinition) throw new Error("Selecione um clip, osso e prop válidos.");
  $("loading").hidden = false;
  const characterGltf = await loader.loadAsync(assetUrl(character.previewPath));
  transformControls.detach();
  setTransformControlsEnabled(false);
  if (state.character) scene.remove(state.character);
  if (state.prop) scene.remove(state.prop);
  if (state.mixer) state.mixer.stopAllAction();
  state.character = characterGltf.scene;
  state.characterAnimations = characterGltf.animations;
  scene.add(state.character);
  const clipIndex = characterGltf.animations.findIndex((item) => item.name === clip.exportedName);
  if (clipIndex < 0) throw new Error("O GLB não contém o clip " + clip.exportedName + ".");
  state.mixer = new THREE.AnimationMixer(state.character);
  state.action = state.mixer.clipAction(characterGltf.animations[clipIndex]);
  state.action.setLoop($("loop").checked ? THREE.LoopRepeat : THREE.LoopOnce, Infinity);
  state.action.play();
  $("time").max = String(characterGltf.animations[clipIndex].duration);
  $("time").value = "0";
  $("timeLabel").textContent = "0.000 s";

  state.boneObject = findNode(state.character, bone.nodePath);
  if (!state.boneObject) throw new Error("O osso não foi encontrado no GLB: " + bone.nodePath);
  const propGltf = await loader.loadAsync(assetUrl(propDefinition.previewPath));
  state.prop = propGltf.scene;
  state.boneObject.add(state.prop);
  transformControls.attach(state.prop);
  setTransformControlsEnabled(true);
  applyTransform();
  state.mixer.setTime(0);
  state.action.paused = !state.playing;
  const bounds = new THREE.Box3().setFromObject(state.character);
  const size = bounds.getSize(new THREE.Vector3());
  const center = bounds.getCenter(new THREE.Vector3());
  controls.target.copy(center);
  camera.position.set(center.x + size.y * 1.6, center.y + size.y * 0.55, center.z + size.y * 2.4);
  $("loading").hidden = true;
}

function asVector(values) {
  return new THREE.Vector3(values[0], values[1], values[2]);
}

function vectorError(actual, expected) {
  const delta = asVector(actual).sub(asVector(expected));
  return { length: delta.length(), perAxis: delta.toArray().map(Math.abs) };
}

function scaleError(actual, expected) {
  const delta = vectorError(actual, expected).perAxis;
  return {
    deltaPerAxis: delta,
    relativeErrorPerAxis: delta.map((value, index) => value / (Math.abs(expected[index]) || 1)),
  };
}

function quaternionToUnity(quaternion) {
  return [quaternion.x, -quaternion.y, -quaternion.z, quaternion.w];
}

function quaternionAngleDegrees(actual, expected) {
  const first = new THREE.Quaternion(...actual).normalize();
  const second = new THREE.Quaternion(...expected).normalize();
  return 2 * Math.acos(Math.min(1, Math.abs(first.dot(second)))) * THREE.MathUtils.RAD2DEG;
}

function relativeUnityPosition(object) {
  const point = state.character.worldToLocal(object.getWorldPosition(new THREE.Vector3()));
  point.x = -point.x;
  return point.toArray();
}

function relativeUnityRotation(object) {
  const rootRotation = state.character.getWorldQuaternion(new THREE.Quaternion());
  const objectRotation = object.getWorldQuaternion(new THREE.Quaternion());
  return quaternionToUnity(rootRotation.invert().multiply(objectRotation));
}

function relativeScale(object) {
  const objectScale = object.getWorldScale(new THREE.Vector3());
  const rootScale = state.character.getWorldScale(new THREE.Vector3());
  return objectScale.toArray().map((value, index) => value / (rootScale.getComponent(index) || 1));
}

function relativeUnityBucketBounds() {
  let mesh = null;
  state.prop.traverse((candidate) => {
    if (!mesh && candidate.isMesh && candidate.geometry) mesh = candidate;
  });
  if (!mesh) throw new Error("O GLB do balde não contém uma malha para comparar a AABB.");
  mesh.geometry.computeBoundingBox();
  const bounds = mesh.geometry.boundingBox;
  const center = bounds.getCenter(new THREE.Vector3());
  const makePoint = (y) => {
    const worldPoint = new THREE.Vector3(center.x, y, center.z).applyMatrix4(mesh.matrixWorld);
    const characterPoint = state.character.worldToLocal(worldPoint);
    characterPoint.x = -characterPoint.x;
    return characterPoint.toArray();
  };
  return { pointA: makePoint(bounds.min.y), pointB: makePoint(bounds.max.y) };
}

async function compareSamples() {
  const button = $("compare");
  button.disabled = true;
  $("compareStatus").textContent = "Lendo amostras Unity…";
  let temporaryMixer = null;
  const original = {
    clipId: $("clip").value,
    time: Number($("time").value),
    timeLabel: $("timeLabel").textContent,
    playing: state.playing,
    actionPaused: state.action?.paused,
  };

  try {
    const unityResponse = await fetch("/api/unity-report");
    const unityReport = await unityResponse.json();
    if (!unityResponse.ok) throw new Error(unityReport.error ?? "Relatório Unity indisponível.");
    if (unityReport.generationId !== state.manifest.generationId ||
        unityReport.clips.reduce((count, clip) => count + clip.samples.length, 0) !== 10) {
      throw new Error("O relatório Unity precisa corresponder à geração atual e conter 10 amostras.");
    }

    state.playing = false;
    if (state.action) state.action.paused = true;
    const samples = [];
    for (const clipReport of unityReport.clips) {
      const clip = state.manifest.clips.find((candidate) => candidate.id === clipReport.id);
      if (!clip) throw new Error("O relatório inclui um clip ausente do manifesto: " + clipReport.id);
      const animation = state.characterAnimations.find((candidate) => candidate.name === clip.exportedName);
      if (!animation) throw new Error("O GLB não contém a animação: " + clip.exportedName);

      temporaryMixer = new THREE.AnimationMixer(state.character);
      const action = temporaryMixer.clipAction(animation);
      action.setLoop(clip.loop ? THREE.LoopRepeat : THREE.LoopOnce, Infinity);
      action.play();

      for (const unitySample of clipReport.samples) {
        temporaryMixer.setTime(unitySample.timeSeconds);
        state.character.updateMatrixWorld(true);
        const reference = unitySample.characterSpace;
        const bounds = relativeUnityBucketBounds();
        const browserValues = {
          handPosition: relativeUnityPosition(state.boneObject),
          handRotation: relativeUnityRotation(state.boneObject),
          handScaleRelativeToRoot: relativeScale(state.boneObject),
          propPosition: relativeUnityPosition(state.prop),
          propRotation: relativeUnityRotation(state.prop),
          propScaleRelativeToRoot: relativeScale(state.prop),
          propAnchorA: bounds.pointA,
          propAnchorB: bounds.pointB,
        };
        const handPosition = vectorError(browserValues.handPosition, reference.handPosition);
        const propPosition = vectorError(browserValues.propPosition, reference.propPosition);
        const handScale = scaleError(browserValues.handScaleRelativeToRoot, reference.handScaleRelativeToRoot);
        const propScale = scaleError(browserValues.propScaleRelativeToRoot, reference.propScaleRelativeToRoot);
        samples.push({
          clipId: clipReport.id,
          clipName: clipReport.name,
          label: unitySample.label,
          timeSeconds: unitySample.timeSeconds,
          browserUnitySpace: browserValues,
          unityReference: reference,
          deltas: {
            handPositionMeters: handPosition.length,
            handPositionPerAxisMeters: handPosition.perAxis,
            handRotationDegrees: quaternionAngleDegrees(browserValues.handRotation, reference.handRotation),
            handScalePerAxis: handScale.deltaPerAxis,
            handScaleRelativeErrorPerAxis: handScale.relativeErrorPerAxis,
            propPositionMeters: propPosition.length,
            propPositionPerAxisMeters: propPosition.perAxis,
            propRotationDegrees: quaternionAngleDegrees(browserValues.propRotation, reference.propRotation),
            propScalePerAxis: propScale.deltaPerAxis,
            propScaleRelativeErrorPerAxis: propScale.relativeErrorPerAxis,
            propAnchorAMeters: vectorError(browserValues.propAnchorA, reference.propAnchorA).length,
            propAnchorBMeters: vectorError(browserValues.propAnchorB, reference.propAnchorB).length,
          },
        });
      }
      temporaryMixer.stopAllAction();
      temporaryMixer = null;
    }

    const maxima = {
      handPositionMeters: Math.max(...samples.map((sample) => sample.deltas.handPositionMeters)),
      handRotationDegrees: Math.max(...samples.map((sample) => sample.deltas.handRotationDegrees)),
      handScaleRelativeError: Math.max(...samples.flatMap((sample) => sample.deltas.handScaleRelativeErrorPerAxis)),
      propPositionMeters: Math.max(...samples.map((sample) => sample.deltas.propPositionMeters)),
      propRotationDegrees: Math.max(...samples.map((sample) => sample.deltas.propRotationDegrees)),
      propScaleRelativeError: Math.max(...samples.flatMap((sample) => sample.deltas.propScaleRelativeErrorPerAxis)),
      propAnchorAMeters: Math.max(...samples.map((sample) => sample.deltas.propAnchorAMeters)),
      propAnchorBMeters: Math.max(...samples.map((sample) => sample.deltas.propAnchorBMeters)),
    };
    const browserReport = {
      schemaVersion: 1,
      generatedAtUtc: new Date().toISOString(),
      generationId: state.manifest.generationId,
      unityReportGeneratedAtUtc: unityReport.generatedAtUtc,
      attachmentTransformUnity: {
        localPosition: fields.position.map((id) => Number($(id).value)),
        localRotation: readTransforms().rotation.toArray(),
        localScale: fields.scale.map((id) => Number($(id).value)),
      },
      sampleCount: samples.length,
      tolerances: { positionMeters: 0.005, rotationDegrees: 1, relativeScale: 0.01 },
      coordinateMapping: {
        basis: "UnityGLTF 2.25.1 generation 71ffd0b6998747ef88ada08f27d76e00",
        unityFromGltfPositionAxisSigns: [-1, 1, 1],
        unityFromGltfQuaternionComponentSigns: [1, -1, -1, 1],
        alsoAppliedToUnityAttachmentBeforeGLBParenting: true,
        evidence: "hand transforms align across both clips after this mapping",
      },
      bucketPointsSource: "first GLB mesh local AABB bottom/top centers; not verified handle landmarks",
      maxima,
      decision: "partial",
      limitation: "AABB points are not verified handle landmarks; this comparison does not establish CS-02 PASS.",
      samples,
    };
    const saveResponse = await fetch("/api/browser-comparison", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(browserReport),
    });
    const saved = await saveResponse.json();
    if (!saveResponse.ok) throw new Error(saved.error ?? "Não foi possível guardar a comparação local.");
    $("compareStatus").textContent =
      "10/10 amostras · máx. mão " + maxima.handPositionMeters.toFixed(4) +
      " m / " + maxima.handRotationDegrees.toFixed(2) + "° · prop " +
      maxima.propPositionMeters.toFixed(4) + " m / " + maxima.propRotationDegrees.toFixed(2) +
      "° · AABB " + Math.max(maxima.propAnchorAMeters, maxima.propAnchorBMeters).toFixed(4) +
      " m · escala máx. " +
      (100 * Math.max(maxima.handScaleRelativeError, maxima.propScaleRelativeError)).toFixed(2) +
      "% · guardado em data/browser-comparison.json · CS-02 parcial";
  } catch (error) {
    $("compareStatus").textContent = error.message;
  } finally {
    if (temporaryMixer) temporaryMixer.stopAllAction();
    if (state.mixer && state.action) {
      state.action.paused = false;
      state.mixer.setTime(original.time);
      state.action.paused = original.actionPaused;
    }
    state.playing = original.playing;
    $("clip").value = original.clipId;
    $("time").value = String(original.time);
    $("timeLabel").textContent = original.timeLabel;
    button.disabled = false;
  }
}

async function saveDocument() {
  if (!state.document || !state.manifest) return;
  const transform = readTransforms();
  const selectedClip = state.manifest.clips.find((item) => item.id === $("clip").value);
  const selectedBone = state.manifest.bones.find((item) => item.id === $("bone").value);
  const selectedProp = state.manifest.props.find((item) => item.id === $("prop").value);
  const document = {
    ...state.document,
    schemaVersion: 1,
    generationId: state.manifest.generationId,
    clip: { ...selectedClip.sourceAsset, id: selectedClip.id },
    bone: { semanticId: selectedBone.semanticId, nodePath: selectedBone.nodePath },
    prop: { ...selectedProp.sourceAsset, id: selectedProp.id },
    localPosition: transform.position,
    localRotation: transform.rotation.toArray(),
    localScale: fields.scale.map((id) => Number($(id).value)),
  };
  const headers = { "Content-Type": "application/json" };
  if (state.etag) headers["If-Match"] = state.etag;
  else headers["If-None-Match"] = "*";
  const response = await fetch("/api/document", { method: "PUT", headers, body: JSON.stringify(document) });
  const result = await response.json();
  if (response.status === 409) throw new Error("O documento mudou desde a última leitura. Recarregue antes de salvar.");
  if (!response.ok) throw new Error(result.error);
  showDocument(result, response.headers.get("ETag"));
}


function resize() {
  const width = $("viewport").clientWidth;
  const height = $("viewport").clientHeight;
  renderer.setSize(width, height, false);
  camera.aspect = width / height;
  camera.updateProjectionMatrix();
}

const resizeObserver = new ResizeObserver(resize);
resizeObserver.observe($("viewport"));
resize();

for (const id of [...fields.position, ...fields.rotation, ...fields.scale]) {
  $(id).addEventListener("input", applyTransform);
}
$("bone").addEventListener("change", selectPreviewHand);
$("reset").addEventListener("click", () => {
  if (!state.manifest) return;
  const selectedProp = state.manifest.props.find((item) => item.id === $("prop").value);
  const baseline = state.document.baselineTransform ?? selectedProp.baselineTransform;
  showDocument({
    ...state.document,
    localPosition: [...baseline.localPosition],
    localRotation: [...baseline.localRotation],
    localScale: [...baseline.localScale],
  }, state.etag);
  applyTransform();
});
$("playbackToggle").addEventListener("click", () => {
  state.playing = !state.playing;
  if (state.action) state.action.paused = state.draggingTransform || !state.playing;
  $("playbackToggle").textContent = state.playing ? "Pausar" : "Reproduzir";
});
$("time").addEventListener("input", () => {
  const time = Number($("time").value);
  if (state.action) state.action.paused = false;
  state.mixer?.setTime(time);
  if (state.action) state.action.paused = state.draggingTransform || !state.playing;
  $("timeLabel").textContent = time.toFixed(3) + " s";
});
$("loop").addEventListener("change", () => {
  if (state.action) state.action.setLoop($("loop").checked ? THREE.LoopRepeat : THREE.LoopOnce, Infinity);
});
$("save").addEventListener("click", async () => {
  try {
    await saveDocument();
    $("saveStatus").textContent = "Encaixe salvo e validado.";
    showError(null);
  } catch (error) {
    showError(error.message);
  }
});
$("compare").addEventListener("click", compareSamples);
for (const id of ["clip", "prop"]) {
  $(id).addEventListener("change", () => loadScene().catch((error) => showError(error.message)));
}

function animate() {
  requestAnimationFrame(animate);
  const delta = Math.min(clock.getDelta(), 0.1);
  if (state.mixer && state.playing && !state.draggingTransform) {
    state.mixer.update(delta);
    $("time").value = String(state.mixer.time % Number($("time").max));
    $("timeLabel").textContent = Number($("time").value).toFixed(3) + " s";
  }
  controls.update();
  renderer.render(scene, camera);
}
animate();

try {
  $("connection").textContent = "Serviço local conectado";
  state.document = await loadDocument();
  const manifest = await loadManifest();
  if (!state.document) {
    const firstClip = manifest.clips[0];
    const firstProp = manifest.props[0];
    state.document = {
      schemaVersion: 1,
      id: "ivo-water-bucket-proof",
      revision: "",
      generationId: manifest.generationId,
      character: manifest.character.sourceAsset,
      clip: { ...firstClip.sourceAsset, id: firstClip.id },
      prop: { ...firstProp.sourceAsset, id: firstProp.id },
      bone: { semanticId: "RightHand", nodePath: manifest.bones[0].nodePath },
      baselineTransform: structuredClone(firstProp.baselineTransform ?? {
        localPosition: [0, 0, 0], localRotation: [0, 0, 0, 1], localScale: firstProp.localScale,
      }),
      localPosition: [...(firstProp.baselineTransform?.localPosition ?? [0, 0, 0])],
      localRotation: [...(firstProp.baselineTransform?.localRotation ?? [0, 0, 0, 1])],
      localScale: [...(firstProp.baselineTransform?.localScale ?? firstProp.localScale)],
    };
    showDocument(state.document, state.etag);
  }
  await loadScene();
} catch (error) {
  $("loading").textContent = error.message;
  $("assetStatus").textContent = error.message;
}

renderer.domElement.addEventListener("webglcontextlost", (event) => {
  event.preventDefault();
  showError("O preview perdeu o contexto WebGL. Recarregue a página.");
});
