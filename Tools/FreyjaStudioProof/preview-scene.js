import * as THREE from "three";
import { OrbitControls } from "three/addons/controls/OrbitControls.js";
import { TransformControls } from "three/addons/controls/TransformControls.js";
import { GLTFLoader } from "three/addons/loaders/GLTFLoader.js";
import { mapSequenceTime, sequenceDuration } from "./action-sequence-state.js";
// Deslocamento "Ir até" (spec 128): entrada com `gotoStep` (sem clip); a prévia segura o último quadro do trecho anterior.
import { findNode } from "./attachment-preview.js";
import { propInstanceStatesAt } from "./action-event-state.js";
import { unityPositionToPreview, unityQuaternionToPreview, unityVectorToPreview } from "./attachment-transform.js";
import { lifecycleSpan, resolveLifecycle } from "./action-lifecycle-state.js";
import { effectiveDuration, effectiveToClipTime, validateSegmentTiming } from "./action-timing-state.js";
import { handScaleOf } from "./template-fit.js";

const PERSPECTIVE_FOV = 35;
// Vistas quase sem perspectiva: lente bem fechada e câmera longe, sem trocar de câmera nem de controles.
const FLAT_FOV = 4;
// Direção do alvo até a câmera. O personagem olha para +Z, então o lado direito dele é -X.
// O Z mínimo em "top" mantém o personagem de frente para a base da tela.
const VIEW_DIRECTIONS = {
  perspective: [1.6, 0.55, 2.4], front: [0, 0, 1], top: [0, 1, 0.0001], right: [-1, 0, 0], left: [1, 0, 0],
};

function assetUrl(path) {
  return "/api/preview/" + path.split("/").map(encodeURIComponent).join("/");
}

// Encaixe de uma instância no grupo dela (spec 119): mesma conta de applyAttachmentTransform, sem o estado único do
// modo encaixe. O modelo é deslocado pelo negativo do pivô; a posição do grupo compensa o pivô já escalado e girado.
function applyFitToGroup(group, model, fit) {
  const pivot = unityVectorToPreview(fit.localPivot ?? [0, 0, 0]);
  group.quaternion.copy(unityQuaternionToPreview(fit.localRotation));
  group.scale.fromArray(fit.localScale);
  model.position.fromArray(pivot).negate();
  group.updateMatrix();
  const effective = new THREE.Vector3(...unityPositionToPreview(fit.localPosition));
  const pivotOffset = new THREE.Vector3(...pivot).multiply(group.scale).applyQuaternion(group.quaternion);
  group.position.copy(effective).add(pivotOffset);
  group.updateMatrix();
}

// O GLB de cada clip tem uma raiz própria (ex.: "IvoBatista_1"), então o caminho do catálogo não casa inteiro.
// O trecho esquelético (a partir de "mixamorig*") é o mesmo nos dois; a busca exige correspondência exata nele.
function findSkeletonBone(root, nodePath) {
  const parts = nodePath.split("/").filter(Boolean).map((part) => part.replaceAll(":", ""));
  const start = parts.findIndex((part) => part.startsWith("mixamorig"));
  const skeleton = start >= 0 ? parts.slice(start) : parts.slice(-1);
  const matches = [];
  root.traverse((candidate) => {
    const chain = [];
    for (let current = candidate; current && current !== root; current = current.parent) chain.unshift(current.name.replaceAll(":", ""));
    if (chain.length < skeleton.length) return;
    const offset = chain.length - skeleton.length;
    if (skeleton.every((part, index) => chain[offset + index] === part)) matches.push(candidate);
  });
  if (matches.length !== 1) throw new Error("A âncora do prop não corresponde a um único osso no GLB da sequência: " + nodePath);
  return matches[0];
}

export class PreviewScene {
  constructor(viewport, { onFrame = () => {}, onPlayingChange = () => {}, onContextLost = () => {} } = {}) {
    this.viewport = viewport;
    this.onFrame = onFrame;
    this.onPlayingChange = onPlayingChange;
    this.onContextLost = onContextLost;
    this.loader = new GLTFLoader();
    this.clock = new THREE.Clock();
    this.character = null;
    this.characterAnimations = [];
    this.prop = null;
    this.propModel = null;
    this.localPivot = new THREE.Vector3();
    this.boneObject = null;
    this.mixer = null;
    this.action = null;
    this.animation = null;
    this.clip = null;
    this.duration = 0;
    this.loop = false;
    this.playing = false;
    this.transformDragging = false;
    this._loopEndPinned = false;
    this.viewPreset = "context";
    this._assetKey = null;
    this._assetLoadToken = 0;
    this.sequenceMode = false;
    this.sequenceEntries = null;
    this.sequenceTime = 0;
    this.sequenceIndex = -1;
    // Ciclo de vida v4 (spec 114): configuração do preview; null para v1–v3 e para clips soltos.
    this.sequenceLifecycle = null;
    this.lastLifecycleState = null;

    this.renderer = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true });
    this.renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
    this.renderer.outputColorSpace = THREE.SRGBColorSpace;
    this.renderer.shadowMap.enabled = true;
    this.renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    this.viewport.append(this.renderer.domElement);

    this.scene = new THREE.Scene();
    this.scene.background = new THREE.Color(0x202a2c);
    this.scene.add(new THREE.HemisphereLight(0xd7e6e5, 0x303b39, 2.2));
    const keyLight = new THREE.DirectionalLight(0xfff1d7, 2.5);
    keyLight.position.set(-3, 5, 4);
    this.scene.add(keyLight);
    const ground = new THREE.GridHelper(5, 20, 0x71807e, 0x485654);
    ground.position.y = -0.01;
    this.scene.add(ground);

    this.camera = new THREE.PerspectiveCamera(35, 1, 0.01, 100);
    this.camera.position.set(2.1, 1.8, 3.5);
    this.controls = new OrbitControls(this.camera, this.renderer.domElement);
    this.controls.target.set(0, 1, 0);
    this.controls.enableDamping = true;
    this.transformControls = new TransformControls(this.camera, this.renderer.domElement);
    this.transformControls.setSpace("local");
    this.transformControls.setSize(1.05);
    this.scene.add(this.transformControls.getHelper());

    this.resizeObserver = new ResizeObserver(() => this.resize());
    this.resizeObserver.observe(this.viewport);
    this.resize();
    this.renderer.domElement.addEventListener("webglcontextlost", (event) => {
      event.preventDefault();
      this.onContextLost(event);
    });
    this.animate = this.animate.bind(this);
    this.frameId = requestAnimationFrame(this.animate);
  }

  async loadAssets(characterDefinition, propDefinition) {
    const assetKey = `${characterDefinition.previewPath}\u0000${propDefinition.previewPath}`;
    if (assetKey === this._assetKey) return false;

    const loadToken = ++this._assetLoadToken;
    const [characterGltf, propGltf] = await Promise.all([
      this.loader.loadAsync(assetUrl(characterDefinition.previewPath)),
      this.loader.loadAsync(assetUrl(propDefinition.previewPath)),
    ]);
    if (loadToken !== this._assetLoadToken) {
      this.disposeObject(characterGltf.scene);
      this.disposeObject(propGltf.scene);
      return false;
    }
    this.transformControls.detach();
    this.mixer?.stopAllAction();
    this.mixer?.uncacheRoot(this.character);
    if (this.character) {
      this.scene.remove(this.character);
      this.disposeObject(this.character);
    }
    if (this.prop) {
      this.scene.remove(this.prop);
      this.disposeObject(this.prop);
    }

    this.character = characterGltf.scene;
    this.characterAnimations = characterGltf.animations;
    this.prop = new THREE.Group();
    this.prop.name = "FreyjaStudioAttachmentPivot";
    this.propModel = propGltf.scene;
    this.prop.add(this.propModel);
    this.scene.add(this.character);
    this.mixer = new THREE.AnimationMixer(this.character);
    this.action = null;
    this.animation = null;
    this.clip = null;
    this.duration = 0;
    this.boneObject = null;
    this.sequenceMode = false;
    this.sequenceEntries = null;
    this.sequenceTime = 0;
    this.sequenceIndex = -1;
    this._assetKey = assetKey;
    this.frameContext();
    return true;
  }

  // items: um por segmento da ação. Clip = item de catálogo; deslocamento = { gotoStep: true, id, previewSeconds }.
  async loadSequence(items) {
    if (!Array.isArray(items) || items.length < 1 || items.length > 6) {
      throw new TypeError("A sequência precisa ter de um a seis segmentos.");
    }
    const clips = items.filter((item) => !item.gotoStep);
    if (clips.length < 1) throw new TypeError("A sequência precisa de ao menos um clip.");
    const key = "sequence:" + items.map((item) => item.gotoStep ? `goto@${item.id}@${item.previewSeconds}` : `${item.id}@${item.previewPath}`).join("|");
    if (key === this._assetKey && this.sequenceMode) return false;
    const loadToken = ++this._assetLoadToken;
    const settled = await Promise.allSettled(clips.map((item) => this.loader.loadAsync(assetUrl(item.previewPath))));
    const gltfs = settled.filter((result) => result.status === "fulfilled").map((result) => result.value);
    const loadError = settled.find((result) => result.status === "rejected");
    if (loadError) {
      for (const gltf of gltfs) this.disposeObject(gltf.scene);
      throw loadError.reason;
    }
    if (loadToken !== this._assetLoadToken) {
      for (const gltf of gltfs) this.disposeObject(gltf.scene);
      return false;
    }
    let entries;
    try {
      let clipIndex = 0;
      entries = items.map((item) => {
        if (item.gotoStep) return { goto: true, id: item.id, previewSeconds: item.previewSeconds, item: null, animation: null };
        const gltf = gltfs[clipIndex];
        clipIndex += 1;
        const animation = gltf.animations.find((candidate) => candidate.name === item.exportedName);
        if (!animation) throw new Error("O GLB não contém o clip " + item.exportedName + ".");
        return { item, animation };
      });
    } catch (error) {
      for (const gltf of gltfs) this.disposeObject(gltf.scene);
      throw error;
    }
    const character = gltfs[0].scene;
    for (const gltf of gltfs.slice(1)) this.disposeObject(gltf.scene);

    this.transformControls.detach();
    this.mixer?.stopAllAction();
    this.mixer?.uncacheRoot(this.character);
    if (this.character) {
      this.scene.remove(this.character);
      this.disposeObject(this.character);
    }
    if (this.prop) {
      this.scene.remove(this.prop);
      this.disposeObject(this.prop);
    }
    this.character = character;
    this.characterAnimations = gltfs[0].animations;
    this.prop = null;
    this.propModel = null;
    this.boneObject = null;
    this.sequenceProp = null;
    this.scene.add(this.character);
    this.mixer = new THREE.AnimationMixer(this.character);
    this.action = null;
    this.animation = null;
    this.clip = null;
    this.loop = false;
    this.sequenceMode = true;
    this.sequenceEntries = entries;
    this.sequenceTiming = null;
    this.sequenceTime = 0;
    this.sequenceIndex = -1;
    this.sequenceLifecycle = null;
    this.lastLifecycleState = null;
    this.duration = sequenceDuration(this.sequenceSegments());
    this._assetKey = key;
    this.frameContext();
    this.seekSequence(0);
    this.setPlaying(false);
    return true;
  }

  // Trecho e velocidade por segmento (spec 118, v5). `timings[i]` = { speed, clipIn, clipOut } do segmento i,
  // ou null para tocar o clip inteiro. Duração efetiva e tempo do clip vêm de action-timing-state.js.
  setSequenceTiming(timings) {
    if (!this.sequenceMode || !this.sequenceEntries) throw new Error("Carregue a sequência antes de definir o trecho.");
    if (timings === null) this.sequenceTiming = null;
    else {
      if (!Array.isArray(timings) || timings.length !== this.sequenceEntries.length) throw new RangeError("Um trecho por segmento.");
      this.sequenceTiming = timings.map((timing, index) => {
        if (this.sequenceEntries[index].goto) return null;
        const clipDuration = this.sequenceEntries[index].item.durationSeconds;
        const value = timing ?? { speed: 1, clipIn: 0, clipOut: clipDuration };
        validateSegmentTiming(value, clipDuration);
        return value;
      });
    }
    this.duration = sequenceDuration(this.sequenceSegments());
    this.seekSequence(Math.min(this.sequenceTime, this.duration));
    return this.duration;
  }

  // Diagnóstico do gate da spec 118: posição e rotação de um osso em espaço do personagem, no tempo absoluto
  // da sequência. Não altera o estado de jogo; só posiciona a pose como o playback faria.
  sampleSequenceBone(absoluteTime, nodePath) {
    this.seekSequence(absoluteTime);
    const bone = findNode(this.character, nodePath);
    if (!bone) throw new Error("Osso ausente na prévia: " + nodePath);
    this.character.updateMatrixWorld(true);
    const position = this.character.worldToLocal(bone.getWorldPosition(new THREE.Vector3()));
    const rotation = this.character.getWorldQuaternion(new THREE.Quaternion()).invert().multiply(bone.getWorldQuaternion(new THREE.Quaternion()));
    return { t: this.sequenceTime, pos: position.toArray(), rot: rotation.toArray() };
  }

  // Segmentos da sequência com duração efetiva (ou a do clip inteiro, sem trecho).
  sequenceSegments() {
    return this.sequenceEntries.map((entry, index) => {
      if (entry.goto) return { id: entry.id, durationSeconds: entry.previewSeconds };
      return {
        id: entry.item.id,
        durationSeconds: this.sequenceTiming ? effectiveDuration(this.sequenceTiming[index]) : entry.item.durationSeconds,
      };
    });
  }

  // Deslocamento (spec 128): o personagem fica no último quadro do trecho anterior (ou no primeiro do seguinte,
  // se o deslocamento abre a ação). O prop continua anexado porque o estado vem só do tempo global.
  holdForGoto(mapped) {
    const entries = this.sequenceEntries;
    if (!entries[mapped.index]?.goto) return mapped;
    const segments = this.sequenceSegments();
    let previous = mapped.index - 1;
    while (previous >= 0 && entries[previous].goto) previous -= 1;
    if (previous >= 0) return { ...mapped, index: previous, localTime: segments[previous].durationSeconds, goto: true, gotoIndex: mapped.index };
    let next = mapped.index + 1;
    while (next < entries.length && entries[next].goto) next += 1;
    if (next < entries.length) return { ...mapped, index: next, localTime: 0, goto: true, gotoIndex: mapped.index };
    return mapped;
  }

  seekSequence(absoluteTime) {
    if (!this.sequenceMode || !this.sequenceEntries || !Number.isFinite(absoluteTime)) return 0;
    const segments = this.sequenceSegments();
    const mapped = this.holdForGoto(this.sequenceLifecycle
      ? this.lifecycleCursor(absoluteTime)
      : mapSequenceTime(segments, absoluteTime));
    if (mapped.index !== this.sequenceIndex) {
      this.mixer.stopAllAction();
      if (this.animation) this.mixer.uncacheClip(this.animation);
      this.animation = this.sequenceEntries[mapped.index].animation;
      this.clip = this.sequenceEntries[mapped.index].item;
      this.action = this.mixer.clipAction(this.animation);
      this.action.clampWhenFinished = true;
      this.action.setLoop(THREE.LoopOnce, 1);
      this.action.reset().play();
      this.sequenceIndex = mapped.index;
    }
    const wasPaused = this.action.paused;
    this.action.paused = false;
    // Tempo efetivo do segmento -> tempo do clip: clipIn + t · speed (spec 118). Sem trecho, é o próprio tempo.
    const timing = this.sequenceTiming?.[mapped.index];
    const clipTime = timing ? effectiveToClipTime(timing, mapped.localTime) : mapped.localTime;
    this.mixer.setTime(0);
    this.mixer.setTime(clipTime);
    this.action.paused = wasPaused || !this.playing || this.transformDragging;
    this.sequenceTime = Math.min(Math.max(absoluteTime, 0), this.duration);
    if (this.sequenceProp) this.applySequencePropState(this.sequenceTime);
    this.character.updateMatrixWorld(true);
    if (!this._captureInProgress) this.onFrame(this.sequenceTime, this.duration, mapped);
    return this.sequenceTime;
  }

  // Ciclo v4 (spec 114): fase, iteração e término derivados só do tempo e do pedido; sem efeito de jogo.
  // config: { document, iterationLimit, stopRequestedAt, cancelledAt } (tempos em segundos da janela).
  setSequenceLifecycle(config) {
    if (!this.sequenceMode || !this.sequenceEntries) throw new Error("Carregue a sequência antes de definir o ciclo.");
    if (!config) {
      this.sequenceLifecycle = null;
      this.lastLifecycleState = null;
      this.duration = sequenceDuration(this.sequenceSegments());
      this.seekSequence(Math.min(this.sequenceTime, this.duration));
      return null;
    }
    const span = lifecycleSpan(config.document, { iterationLimit: config.iterationLimit });
    this.sequenceLifecycle = { document: config.document, iterationLimit: config.iterationLimit, stopRequestedAt: null, cancelledAt: null };
    this.duration = span.totalSeconds;
    this.seekSequence(Math.min(this.sequenceTime, this.duration));
    return span;
  }

  // Primeiro pedido de término vale; repetido é no-op. Não tem efeito depois de cancelado ou fora de until_stop.
  requestSequenceStop() {
    const lifecycle = this.sequenceLifecycle;
    if (!lifecycle || lifecycle.cancelledAt !== null || lifecycle.document.repeat?.mode !== "until_stop") return false;
    if (lifecycle.stopRequestedAt === null) lifecycle.stopRequestedAt = this.sequenceTime;
    this.seekSequence(this.sequenceTime);
    return true;
  }

  // Cancelamento simulado: a partir do instante, prop oculto e pose inicial da sequência (sem animação de saída).
  simulateSequenceCancel() {
    const lifecycle = this.sequenceLifecycle;
    if (!lifecycle || lifecycle.cancelledAt !== null) return false;
    lifecycle.cancelledAt = this.sequenceTime;
    this.seekSequence(this.sequenceTime);
    return true;
  }

  lifecycleCursor(absoluteTime) {
    const { document, cancelledAt, stopRequestedAt, iterationLimit } = this.sequenceLifecycle;
    const duration = this.duration;
    const time = Math.min(Math.max(absoluteTime, 0), duration);
    if (cancelledAt !== null && time >= cancelledAt - 1e-9) {
      this.lastLifecycleState = { cancelled: true, phase: null, iteration: null, segmentId: null, localTime: 0, propAttached: false, finished: false };
      return { index: 0, segmentId: null, localTime: 0, totalDuration: duration, lifecycle: this.lastLifecycleState };
    }
    const state = resolveLifecycle(document, time, { stopRequestedAt, iterationLimit });
    this.lastLifecycleState = { ...state, cancelled: false };
    let index = document.segments.findIndex((segment) => segment.id === state.segmentId);
    let localTime = state.localTime;
    if (index < 0) {
      index = document.segments.length - 1;
      localTime = document.segments[index].durationSeconds;
    }
    return { index, segmentId: state.segmentId, localTime, totalDuration: duration, lifecycle: this.lastLifecycleState };
  }

  // Props da sequência (spec 109; spec 119: uma entrada de `plans` por instância). O estado vem só do tempo global
  // (propInstanceStatesAt); cada instância tem um único objeto, criado nesta carga: buscar ou repetir não acumula.
  async setSequenceProp(plans) {
    if (!this.sequenceMode || !this.character) throw new Error("Carregue a sequência antes de definir o prop.");
    this.clearSequenceProp();
    const list = Array.isArray(plans) ? plans : plans ? [plans] : [];
    if (!list.length) {
      this.seekSequence(this.sequenceTime);
      return false;
    }
    const instances = [];
    const disposeAll = () => instances.forEach((entry) => this.disposeObject(entry.group));
    for (const plan of list) {
      const gltf = await this.loader.loadAsync(assetUrl(plan.previewPath));
      const group = new THREE.Group();
      group.name = "FreyjaSequenceProp";
      group.add(gltf.scene);
      instances.push({ id: plan.instanceId ?? "single", group, model: gltf.scene, anchor: plan.anchor, fit: plan.fit, appliedKey: null });
      if (!this.sequenceMode || !this.character) {
        disposeAll();
        return false;
      }
    }
    // Eventos das instâncias numa lista só (cada plano pode trazer só os seus); segmentos vêm do primeiro.
    const events = [...new Map(list.flatMap((plan) => plan.events ?? []).map((event) => [event.id, event])).values()];
    try {
      for (const entry of instances) findSkeletonBone(this.character, entry.anchor.nodePath);
    } catch (error) {
      disposeAll();
      throw error;
    }
    this.sequenceProp = { instances, segments: list[0].segments, events, boneCache: new Map() };
    this.seekSequence(this.sequenceTime);
    return true;
  }

  clearSequenceProp() {
    for (const entry of this.sequenceProp?.instances ?? []) {
      entry.group.removeFromParent();
      this.disposeObject(entry.group);
    }
    this.prop = null;
    this.propModel = null;
    this.boneObject = null;
    this.sequenceProp = null;
  }

  // Osso de uma âncora, lido uma vez por carga (o transfer troca de âncora sem recarregar o modelo).
  sequenceBone(nodePath) {
    const cache = this.sequenceProp.boneCache;
    if (!cache.has(nodePath)) cache.set(nodePath, findSkeletonBone(this.character, nodePath));
    return cache.get(nodePath);
  }

  applySequencePropState(absoluteTime) {
    const { instances, segments, events } = this.sequenceProp;
    const lifecycle = this.lastLifecycleState;
    const lifecycleAttached = Boolean(lifecycle?.propAttached);
    const descriptors = instances.map((entry) => ({ id: entry.id, anchor: entry.anchor, fit: entry.fit }));
    // Ciclo com várias instâncias: cada uma tem o próprio estado. A posição do ciclo cai no tempo da primeira
    // iteração (o mesmo em qualquer iteração, pela regra 1 da spec 119); corte no prazo solta todas.
    let states = null;
    if (!this.sequenceLifecycle) {
      states = propInstanceStatesAt(segments, descriptors, events, absoluteTime);
    } else if (instances.length > 1 && lifecycle && !lifecycle.cancelled && segments.some((segment) => segment.id === lifecycle.segmentId)) {
      const index = segments.findIndex((segment) => segment.id === lifecycle.segmentId);
      const offset = segments.slice(0, index).reduce((total, segment) => total + segment.durationSeconds, 0);
      states = propInstanceStatesAt(segments, descriptors, events, offset + (lifecycle.localTime ?? 0));
      if (lifecycle.cutByDeadline) for (const state of states.values()) state.attached = false;
    }
    let attachedCount = 0, lastEventId = null, firstBone = null;
    for (const entry of instances) {
      const state = states ? states.get(entry.id) : { attached: lifecycleAttached, anchor: entry.anchor, fit: entry.fit, lastEventId: null };
      if (state.attached) {
        attachedCount += 1;
        const bone = this.sequenceBone(state.anchor.nodePath);
        if (entry.group.parent !== bone) bone.add(entry.group);
        const key = JSON.stringify(state.fit);
        if (entry.appliedKey !== key) {
          applyFitToGroup(entry.group, entry.model, state.fit);
          entry.appliedKey = key;
        }
        firstBone ??= bone;
      } else if (entry.group.parent) {
        entry.group.removeFromParent();
      }
      if (state.lastEventId) lastEventId = state.lastEventId;
    }
    // A vista de detalhe enquadra a primeira mão com prop anexado neste instante.
    this.boneObject = firstBone;
    const state = { attached: attachedCount > 0, attachedCount, total: instances.length, lastEventId, time: absoluteTime };
    this.sequenceProp.state = state;
    return state;
  }

  disposeObject(root) {
    const geometries = new Set();
    const materials = new Set();
    const textures = new Set();
    root.traverse((object) => {
      if (object.geometry) geometries.add(object.geometry);
      const assigned = Array.isArray(object.material) ? object.material : [object.material];
      for (const material of assigned) {
        if (!material) continue;
        materials.add(material);
        for (const value of Object.values(material)) {
          if (value?.isTexture) textures.add(value);
        }
      }
    });
    for (const texture of textures) texture.dispose();
    for (const material of materials) material.dispose();
    for (const geometry of geometries) geometry.dispose();
  }

  /** Escala relativa da mão (osso ÷ corpo) no personagem carregado; null antes do personagem (spec 129). */
  handScaleAt(nodePath) {
    if (!this.character) return null;
    this.character.updateMatrixWorld(true);
    const bone = findSkeletonBone(this.character, nodePath);
    return handScaleOf(bone.getWorldScale(new THREE.Vector3()).x, this.character.getWorldScale(new THREE.Vector3()).x);
  }

  setBone(boneObject) {
    if (!boneObject || !this.prop) throw new Error("A mão e o prop precisam estar carregados.");
    if (this.prop.parent) this.prop.parent.remove(this.prop);
    boneObject.add(this.prop);
    this.boneObject = boneObject;
    this.transformControls.attach(this.prop);
    return boneObject;
  }

  setPivot(localPivot) {
    if (!this.prop || !this.propModel) return;
    this.localPivot.fromArray(localPivot);
    this.propModel.position.copy(this.localPivot).negate();
    this.prop.updateMatrix();
  }

  selectClip(clip, loop = clip.loop) {
    if (!this.character || !this.mixer) throw new Error("Carregue o personagem antes de selecionar uma animação.");
    const animation = this.characterAnimations.find((item) => item.name === clip.exportedName);
    if (!animation) throw new Error("O GLB não contém o clip " + clip.exportedName + ".");
    this.mixer.stopAllAction();
    if (this.animation) this.mixer.uncacheClip(this.animation);
    this.animation = animation;
    this.clip = clip;
    this.duration = animation.duration;
    this.sequenceMode = false;
    this.sequenceEntries = null;
    this.sequenceIndex = -1;
    this.sequenceTime = 0;
    this.action = this.mixer.clipAction(animation);
    this.action.clampWhenFinished = true;
    this.setLoop(loop);
    this.action.play();
    this.seek(0);
    this.action.paused = !this.playing || this.transformDragging;
    if (!this._captureInProgress) this.onFrame(0, this.duration);
    return this.duration;
  }

  setLoop(loop) {
    this.loop = Boolean(loop);
    if (this.action) this.action.setLoop(this.loop ? THREE.LoopRepeat : THREE.LoopOnce, Infinity);
  }

  setPlaying(playing) {
    const next = Boolean(playing);
    if (this.sequenceMode) {
      if (next && this.sequenceTime >= this.duration - 1e-6) this.seekSequence(0);
      this.playing = next;
      if (this.action) this.action.paused = !this.playing || this.transformDragging;
      this.onPlayingChange(this.playing);
      return;
    }
    if (next && this._loopEndPinned) {
      this._loopEndPinned = false;
      this.action.setLoop(this.loop ? THREE.LoopRepeat : THREE.LoopOnce, Infinity);
      this.action.reset().play();
      this.mixer.setTime(0);
    } else if (next && !this.loop && this.duration > 0 && this.time >= this.duration - 1e-6) {
      this.seek(0);
    }
    this.playing = next;
    if (this.action) this.action.paused = !this.playing || this.transformDragging;
    this.onPlayingChange(this.playing);
  }

  togglePlaying() {
    this.setPlaying(!this.playing);
  }

  seek(seconds) {
    if (!this.mixer || !this.action || !Number.isFinite(seconds)) return 0;
    const target = THREE.MathUtils.clamp(seconds, 0, this.duration);
    const pinLoopEnd = this.loop && target >= this.duration - 1e-6 && (!this.playing || this.transformDragging);
    const wasPaused = this.action.paused;
    this._loopEndPinned = false;
    if (pinLoopEnd) this.action.setLoop(THREE.LoopOnce, Infinity);
    this.action.paused = false;
    this.mixer.setTime(target);
    if (pinLoopEnd) {
      this.action.paused = true;
      this._loopEndPinned = true;
      this.action.setLoop(THREE.LoopRepeat, Infinity);
    } else {
      this.action.paused = wasPaused || !this.playing || this.transformDragging;
    }
    this.character.updateMatrixWorld(true);
    if (!this._captureInProgress) this.onFrame(this.time, this.duration);
    return target;
  }

  get time() {
    if (this.sequenceMode) return this.sequenceTime;
    if (!this.action || !this.duration) return 0;
    if (this._loopEndPinned) return this.duration;
    const current = Math.max(0, this.action.time);
    return this.loop ? current % this.duration : Math.min(current, this.duration);
  }

  beginTransformDrag() {
    if (this.transformDragging) return;
    this.transformDragging = true;
    if (this.action) this.action.paused = true;
  }

  endTransformDrag() {
    if (!this.transformDragging) return;
    this.transformDragging = false;
    if (this.action) this.action.paused = !this.playing;
  }

  setTransformControlsEnabled(enabled) {
    const helper = this.transformControls.getHelper();
    helper.visible = Boolean(enabled);
    if (enabled && this.prop) this.transformControls.attach(this.prop);
    else this.transformControls.detach();
  }

  setTransformMode(mode) {
    this.transformControls.setMode(mode === "pivot" ? "translate" : mode);
  }

  setViewPreset(preset) {
    if (preset !== "detail" && preset !== "context") throw new TypeError("A vista precisa ser detail ou context.");
    this.viewPreset = preset;
    this.camera.fov = PERSPECTIVE_FOV;
    if (preset === "detail") this.frameHand();
    else this.frameContext();
  }

  /** Muda o ângulo sem mudar o alvo nem o tamanho do que está em quadro. */
  setViewAngle(angle) {
    if (!Object.hasOwn(VIEW_DIRECTIONS, angle)) throw new TypeError("Vista desconhecida: " + angle);
    this.placeCamera(new THREE.Vector3(...VIEW_DIRECTIONS[angle]).normalize(), angle !== "perspective");
    this.viewAngle = angle;
  }

  placeCamera(direction, flat) {
    const halfTan = (fov) => Math.tan(THREE.MathUtils.degToRad(fov) * 0.5);
    const target = this.controls.target;
    const size = this.camera.position.distanceTo(target) * halfTan(this.camera.fov);
    this.camera.fov = flat ? FLAT_FOV : PERSPECTIVE_FOV;
    const distance = size / halfTan(this.camera.fov);
    this.camera.position.copy(target).addScaledVector(direction, distance);
    this.camera.near = flat ? distance * 0.02 : 0.005;
    this.camera.far = Math.max(50, distance * 4);
    this.camera.updateProjectionMatrix();
    // Nas vistas fixas as alças seguem os eixos da tela; em perspectiva, os do objeto.
    this.transformControls.setSpace(flat ? "world" : "local");
    this.controls.update();
  }

  /** Depois de um gesto de câmera: se o usuário girou para fora de uma vista fixa, volta à perspectiva. */
  releaseViewAngle() {
    if (!this.viewAngle || this.viewAngle === "perspective") return false;
    const direction = this.camera.position.clone().sub(this.controls.target).normalize();
    if (direction.angleTo(new THREE.Vector3(...VIEW_DIRECTIONS[this.viewAngle]).normalize()) < 0.01) return false;
    this.placeCamera(direction, false);
    this.viewAngle = "perspective";
    return true;
  }

  async capture({ clip, timeSeconds, cameraPreset, width, height }) {
    if (!this.character || !this.prop || !this.mixer || !this.action) {
      throw new Error("Carregue a amostra antes de capturar.");
    }
    if (!Number.isInteger(width) || !Number.isInteger(height) || width < 320 || height < 320 ||
        width > 1920 || height > 1080 || width * height > 2_000_000) {
      throw new Error("A resolução precisa ficar entre 320×320 e 1920×1080, com até 2 megapixels.");
    }
    if (!Number.isFinite(timeSeconds) || timeSeconds < 0 ||
        timeSeconds > Number(clip?.durationSeconds ?? Infinity)) {
      throw new Error("O instante da captura está fora do intervalo do clip.");
    }
    if (cameraPreset !== "detail" && cameraPreset !== "context") {
      throw new TypeError("A vista precisa ser detail ou context.");
    }
    const animation = this.characterAnimations.find((item) => item.name === clip?.exportedName);
    if (!animation) throw new Error("O GLB não contém o clip " + clip?.exportedName + ".");
    if (timeSeconds > animation.duration) {
      throw new Error("O instante da captura excede a duração do clip carregado.");
    }

    return this._renderView({ width, height, cameraPreset, restoreClip: true,
      prepare: () => { this.selectClip(clip, clip.loop); this.setPlaying(false); this.seek(timeSeconds); } });
  }

  // Captura de sequência de ação (spec 116): mesmo núcleo de render, com o tempo absoluto da sequência.
  async captureSequence({ timeSeconds, cameraPreset, width, height }) {
    if (!this.sequenceMode || !this.character || !this.mixer || !this.action) {
      throw new Error("Carregue a sequência antes de capturar.");
    }
    if (!Number.isInteger(width) || !Number.isInteger(height) || width < 320 || height < 320 ||
        width > 1920 || height > 1080 || width * height > 2_000_000) {
      throw new Error("A resolução precisa ficar entre 320×320 e 1920×1080, com até 2 megapixels.");
    }
    if (!Number.isFinite(timeSeconds) || timeSeconds < 0 || timeSeconds > this.duration + 1e-9) {
      throw new Error("O instante da captura está fora da janela da ação.");
    }
    if (cameraPreset !== "detail" && cameraPreset !== "context") throw new TypeError("A vista precisa ser detail ou context.");
    if (cameraPreset === "detail" && !this.boneObject) throw new Error("A vista de detalhe exige um prop anexado.");
    return this._renderView({ width, height, cameraPreset, restoreClip: false,
      prepare: () => { this.seekSequence(timeSeconds); } });
  }

  // Captura da cena de interação (spec 134): a sequência da ação com personagem alinhado e o enquadramento vem de `frame`
  // (a página monta a vista do objeto e dos pontos). `prepare` roda depois do seek; não altera o estado de reprodução.
  async captureInteraction({ timeSeconds, width, height, prepare = () => {}, frame }) {
    if (!this.sequenceMode || !this.character || !this.mixer || !this.action) throw new Error("Carregue a sequência antes de capturar.");
    if (!Number.isInteger(width) || !Number.isInteger(height) || width < 320 || height < 320 ||
        width > 1920 || height > 1080 || width * height > 2_000_000) {
      throw new Error("A resolução precisa ficar entre 320×320 e 1920×1080, com até 2 megapixels.");
    }
    if (!Number.isFinite(timeSeconds) || timeSeconds < 0 || timeSeconds > this.duration + 1e-9) {
      throw new Error("O instante da captura está fora da janela da ação.");
    }
    if (typeof frame !== "function") throw new TypeError("Informe o enquadramento da captura.");
    return this._renderView({ width, height, cameraPreset: this.viewPreset, restoreClip: false, frame,
      prepare: () => { this.seekSequence(timeSeconds); prepare(); } });
  }

  // Núcleo de render compartilhado por encaixe e ação: snapshot, preparo do instante, PNG e restauração.
  async _renderView({ width, height, cameraPreset, restoreClip, prepare, frame = null }) {
    const original = {
      clip: this.clip,
      loop: this.loop,
      time: this.time,
      playing: this.playing,
      actionPaused: this.action.paused,
      loopEndPinned: this._loopEndPinned,
      viewPreset: this.viewPreset,
      position: this.camera.position.clone(),
      quaternion: this.camera.quaternion.clone(),
      up: this.camera.up.clone(),
      target: this.controls.target.clone(),
      fov: this.camera.fov,
      aspect: this.camera.aspect,
      near: this.camera.near,
      far: this.camera.far,
      zoom: this.camera.zoom,
      controlsEnabled: this.controls.enabled,
      controlsEnableDamping: this.controls.enableDamping,
      controlsAutoRotate: this.controls.autoRotate,
      helperVisible: this.transformControls.getHelper().visible,
      renderTarget: this.renderer.getRenderTarget(),
      pixelRatio: this.renderer.getPixelRatio(),
      viewport: this.renderer.getViewport(new THREE.Vector4()),
      scissor: this.renderer.getScissor(new THREE.Vector4()),
      scissorTest: this.renderer.getScissorTest(),
      clearColor: this.renderer.getClearColor(new THREE.Color()),
      clearAlpha: this.renderer.getClearAlpha(),
    };
    let renderTarget = null;
    this._captureInProgress = true;
    try {
      // Keep OrbitControls from carrying damping or auto-rotation across the
      // temporary capture framing.
      this.controls.enableDamping = false;
      this.controls.autoRotate = false;
      this.controls.update();
      this.setPlaying(false);
      prepare();
      if (frame) frame();
      else this.setViewPreset(cameraPreset);
      this.camera.aspect = width / height;
      this.camera.updateProjectionMatrix();
      this.controls.update();
      const camera = {
        position: this.camera.position.toArray(),
        target: this.controls.target.toArray(),
        fov: this.camera.fov,
      };
      renderTarget = new THREE.WebGLRenderTarget(width, height, {
        format: THREE.RGBAFormat,
        type: THREE.UnsignedByteType,
        minFilter: THREE.LinearFilter,
        magFilter: THREE.LinearFilter,
        depthBuffer: true,
        stencilBuffer: false,
      });
      renderTarget.texture.colorSpace = THREE.SRGBColorSpace;
      this.transformControls.getHelper().visible = false;
      // WebGLRenderer scales setViewport by its pixel ratio. A render target
      // uses physical pixels already, so keep its viewport in a 1:1 space.
      this.renderer.setPixelRatio(1);
      this.renderer.setRenderTarget(renderTarget);
      this.renderer.setViewport(0, 0, width, height);
      this.renderer.setScissorTest(false);
      this.renderer.clear(true, true, true);
      this.renderer.render(this.scene, this.camera);

      const pixels = new Uint8Array(width * height * 4);
      this.renderer.readRenderTargetPixels(renderTarget, 0, 0, width, height, pixels);
      const canvas = this.viewport.ownerDocument.createElement("canvas");
      canvas.width = width;
      canvas.height = height;
      const context = canvas.getContext("2d");
      if (!context) throw new Error("Não foi possível criar a imagem da captura.");
      const image = context.createImageData(width, height);
      const rowBytes = width * 4;
      for (let row = 0; row < height; row += 1) {
        const sourceStart = (height - row - 1) * rowBytes;
        image.data.set(pixels.subarray(sourceStart, sourceStart + rowBytes), row * rowBytes);
      }
      context.putImageData(image, 0, 0);
      const dataUrl = canvas.toDataURL("image/png");
      const prefix = "data:image/png;base64,";
      if (!dataUrl.startsWith(prefix)) throw new Error("O navegador não conseguiu codificar o PNG.");
      return { pngBase64: dataUrl.slice(prefix.length), camera };
    } finally {
      renderTarget?.dispose();
      this.renderer.setRenderTarget(original.renderTarget);
      this.renderer.setPixelRatio(original.pixelRatio);
      this.renderer.setViewport(original.viewport);
      this.renderer.setScissor(original.scissor);
      this.renderer.setScissorTest(original.scissorTest);
      this.renderer.setClearColor(original.clearColor, original.clearAlpha);
      this.transformControls.getHelper().visible = original.helperVisible;
      this._captureInProgress = false;

      this.playing = false;
      if (restoreClip && original.clip) {
        this.selectClip(original.clip, original.loop);
        this.seek(original.time);
        this.setPlaying(original.playing);
        if (original.loopEndPinned) this._loopEndPinned = true;
        if (this.action && original.actionPaused !== undefined) this.action.paused = original.actionPaused;
      }
      this.viewPreset = original.viewPreset;
      this.controls.target.copy(original.target);
      this.camera.position.copy(original.position);
      this.camera.quaternion.copy(original.quaternion);
      this.camera.up.copy(original.up);
      this.camera.fov = original.fov;
      this.camera.aspect = original.aspect;
      this.camera.near = original.near;
      this.camera.far = original.far;
      this.camera.zoom = original.zoom;
      this.camera.updateProjectionMatrix();
      this.controls.update();
      this.camera.position.copy(original.position);
      this.camera.quaternion.copy(original.quaternion);
      this.controls.enabled = original.controlsEnabled;
      this.controls.enableDamping = original.controlsEnableDamping;
      this.controls.autoRotate = original.controlsAutoRotate;
      this.onFrame(this.time, this.duration);
      this.onPlayingChange(this.playing);
    }
  }

  frameHand() {
    if (!this.character || !this.boneObject) return false;
    this.character.updateMatrixWorld(true);
    const handPosition = this.boneObject.getWorldPosition(new THREE.Vector3());
    const framingBounds = new THREE.Box3().expandByPoint(handPosition);
    // Enquadra a mão e os props presentes neste instante (um por instância da sequência, spec 119).
    const mounted = [this.prop, ...(this.sequenceProp?.instances ?? []).map((entry) => entry.group)].filter((object) => object?.parent);
    for (const object of mounted) {
      const propBounds = new THREE.Box3().setFromObject(object);
      if (!propBounds.isEmpty()) framingBounds.union(propBounds);
    }
    const target = framingBounds.getCenter(new THREE.Vector3());
    const characterBounds = new THREE.Box3().setFromObject(this.character);
    const characterCenter = characterBounds.getCenter(new THREE.Vector3());
    const direction = this.camera.position.clone().sub(this.controls.target).normalize();
    if (direction.lengthSq() < 1e-6) direction.set(0.35, 0.2, 1).normalize();
    const handSide = handPosition.clone().sub(characterCenter);
    handSide.y = 0;
    const cameraFront = direction.clone();
    cameraFront.y = 0;
    if (handSide.lengthSq() > 1e-5) {
      handSide.normalize();
      if (cameraFront.lengthSq() < 1e-5) cameraFront.set(0, 0, 1);
      cameraFront.normalize();
      direction.copy(handSide.multiplyScalar(0.8).add(cameraFront.multiplyScalar(0.2)));
      direction.y = 0.15;
      direction.normalize();
    }
    const height = Math.max(characterBounds.getSize(new THREE.Vector3()).y, 0.5);
    const radius = Math.max(framingBounds.getSize(new THREE.Vector3()).length() * 0.5, height * 0.025);
    const verticalHalfFov = THREE.MathUtils.degToRad(this.camera.fov) * 0.5;
    const horizontalHalfFov = Math.atan(Math.tan(verticalHalfFov) * Math.max(this.camera.aspect, 0.01));
    const fittingHalfFov = Math.min(verticalHalfFov, horizontalHalfFov);
    const distance = Math.max(radius / Math.sin(fittingHalfFov) * 1.1, height * 0.06);
    this.controls.target.copy(target);
    this.camera.position.copy(target).addScaledVector(direction, distance);
    this.camera.near = Math.max(0.005, height * 0.002);
    this.camera.far = Math.max(50, height * 10);
    this.camera.updateProjectionMatrix();
    this.controls.update();
    return true;
  }

  frameContext() {
    if (!this.character) return false;
    this.character.updateMatrixWorld(true);
    const bounds = new THREE.Box3();
    const includeCharacterBounds = (object) => {
      if (object === this.prop || (this.sequenceProp?.instances ?? []).some((entry) => entry.group === object)) return;
      if (object.isMesh || object.isLine || object.isPoints) {
        bounds.expandByObject(object);
        return;
      }
      for (const child of object.children) includeCharacterBounds(child);
    };
    includeCharacterBounds(this.character);
    const size = bounds.getSize(new THREE.Vector3());
    const center = bounds.getCenter(new THREE.Vector3());
    const height = Math.max(size.y, 0.5);
    this.controls.target.copy(center);
    this.camera.position.set(center.x + height * 1.6, center.y + height * 0.55, center.z + height * 2.4);
    this.camera.near = Math.max(0.005, height * 0.002);
    this.camera.far = Math.max(50, height * 10);
    this.camera.updateProjectionMatrix();
    this.controls.update();
    return true;
  }

  resize() {
    const width = Math.max(1, this.viewport.clientWidth);
    const height = Math.max(1, this.viewport.clientHeight);
    this.renderer.setSize(width, height, false);
    this.camera.aspect = width / height;
    this.camera.updateProjectionMatrix();
  }

  animate() {
    this.frameId = requestAnimationFrame(this.animate);
    const delta = this.clock.getDelta();
    if (this.sequenceMode && this.playing && !this.transformDragging) {
      this.seekSequence(Math.min(this.sequenceTime + delta, this.duration));
      if (this.sequenceTime >= this.duration - 1e-6) this.setPlaying(false);
    } else if (this.mixer && this.playing && !this.transformDragging) {
      this.mixer.update(Math.min(delta, 0.1));
      if (!this._captureInProgress) this.onFrame(this.time, this.duration);
    }
    this.controls.update();
    this.renderer.render(this.scene, this.camera);
  }

  dispose() {
    cancelAnimationFrame(this.frameId);
    this.resizeObserver.disconnect();
    this.mixer?.stopAllAction();
    this.transformControls.detach();
    this.controls.dispose();
    this.renderer.dispose();
    this.renderer.domElement.remove();
  }
}
