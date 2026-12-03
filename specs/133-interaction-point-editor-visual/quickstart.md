# Quickstart: Interaction Point Editor 09B (inventário da T001)

**Data**: 2026-12-03 · **Branch**: `133-interaction-point-editor-visual` (contém o commit `918d3a34`, feat 132) · **Fontes**: `spec.md`, `plan.md`, `tasks.md`, `specs/132-interaction-point-fundacao/report.md` e `quickstart.md`

Legenda: **[fato]** = observado por grep/Read/leitura de arquivo; **[divergência]** = difere da spec/plano; **[hipótese]** = a confirmar em teste; **[pendência]** = decisão ou dado faltando.

Caminhos sem prefixo são de `Tools/FreyjaStudioProof/`. Caminhos C# são de `Freyja/Assets/_Project/`. Linhas marcadas com `≈` foram lidas por contexto e não por número exato.

## 0. Gate da 132 (T001)

- [fato] O commit `918d3a34` (feat 132) é ancestral do HEAD desta branch.
- [fato] A branch `132-interaction-point-fundacao` existe localmente. A 132 **ainda não está na `main`** (`git merge-base --is-ancestor 918d3a34 main` falha).
- [fato] Aceite humano da 132 (T011/T012) pendente, conforme `specs/132-interaction-point-fundacao/report.md`.
- [fato] `git status` atual mostra só `plan.md` e `tasks.md` modificados desta spec. `interaction-profile.test.mjs`, citado como não rastreado na 132, não aparece como não rastreado agora.
- **Banco (caso decisivo)**: `npc_world_bench_east` (região `village_square`), par `npc_world_bench_west`. Prefab `Freyja/Assets/_Project/Prefabs/SmartObjects085/BenchProvisional.prefab`, slots `sit_left` e `sit_right`, `activityIds: [sit]`. Overrides de cena em `Ilha_Principal.unity:127945` (leste) e `:97127` (oeste). [fato, 132 quickstart §5]
- **Segundo caso**: recomendação **poço** (`StoneWell_CollectWater.prefab`, `water_source_square`, slot `collect_water`), porque já entra no catálogo de interação da 132. O cais fica fora: é objeto só de cena, sem prefab, e exige leitura da cena. [pendência] A spec (FR-008) aceita "poço — ou cais"; a escolha precisa de confirmação do usuário.
- **Inspector como controle de tempo e passos**: não há código nem procedimento no repositório. [pendência] Definir o procedimento manual (SC-005) antes de T010.

## 1. Shell do Studio: telas, navegação e servidor

### 1.1 Páginas e abas

| Item | Arquivo:linha | Fato |
|---|---|---|
| Studio completo | `index.html` (servido em `/avancado`) | Entrada principal do Composer, Encaixe e Biblioteca. |
| Template | `templates.html` (servido em `/`) | Tela simples de templates. Padrão de página irmã: `templates.html` + `templates.js` + `templates.css`. |
| Rotina | `routine.html` (servido em `/rotina`) | Padrão de página irmã: `routine.html` + `routine.js` + `routine.css`. |
| Captura | `capture-preview.html` + `capture-preview.js` | Página headless usada pelo servidor para renderizar PNG. |
| Abas do workspace | `index.html:34` (`div.workspace-tabs`, `hidden`) | Container `role=tablist`. |
| Aba Biblioteca | `index.html:35` (`#tabLibrary`) | `data-workspace="library"`. |
| Aba Encaixe do prop | `index.html:36` (`#tabAttachment`) | `data-workspace="attachment"`, selecionada por padrão. |
| Aba Ação | `index.html:37` (`#tabAction`) | `data-workspace="action"`. |
| Painéis | `index.html:85` (`#panelLibrary`), `:135` (`#panelAction`), `:257` (`#panelAttachment`) | Cada painel tem `data-workspace` e `hidden` controlado pelo JS. |
| Timeline da ação | `index.html:70` (`#actionTimeline`) | Dentro do workspace de ação. |
| Container ativo | `index.html:39` (`<main data-active-workspace="attachment">`) | Atualizado pelo JS. |
| CSS do shell | `index.html:8-9` (`studio-shell.css`, `animation-picker.css`), `styles.css` | — |
| Script principal | `index.html:427` (`<script type="module" src="./app.js?v=130a">`) | Cache-bust manual por query. |

### 1.2 Roteamento de workspaces

- [fato] Não há SPA nem roteador. Cada tela é um HTML próprio. Dentro do Studio, a troca de aba é estado + hash:
  - `workspace-state.js:3` `WORKSPACES` (tab, painel, hash, título, label).
  - `workspace-state.js:8` `WORKSPACE_ORDER = ["library", "attachment", "action"]`.
  - `workspace-state.js:9` `WORKSPACE_STORAGE_KEY = "freyja-studio-workspace"`.
  - `workspace-state.js:15` `workspaceFromHash`; `:21` `resolveWorkspace` (hash, depois localStorage, depois padrão); `:74` `nextWorkspaceForKey` (teclado).
- [fato] `app.js:~283-292`: bloco que troca o workspace. Atualiza `#workspaceTitle`, `document.title` e `history.replaceState` com o hash. `app.js:315`: `keydown` da tablist (setas e foco).
- [fato] `studio-shell.js:41` `mountStudioShell({ active, header, moveIntoConnection })`: barra comum (pastas, preparação, conexão). Funções: `:76` `refresh`, `:119` `prepareAll`, `:147` `waitPreparation`, `:159` `renderConnection`. [pendência] confirmar quais telas o importam antes de T004.

### 1.3 Servidor estático (`server.mjs`)

- [fato] `server.mjs:114-117` `staticFiles`: `Set` allowlist. Inclui `index.html`, `templates.*`, `routine.*`, `capture-preview.*`, `app.js`, `preview-scene.js`, `action-*.js`, `attachment-*.js`, `workspace-state.js`, `studio-shell.js` e outros.
- [fato] `interaction-profile.js` e `interaction-profile-service.mjs` **não** estão na allowlist. O navegador não consegue importar `interaction-profile.js` hoje.
- [fato] `server.mjs:2530-2532`: aliases `/` → `templates.html`, `/avancado` → `index.html`, `/rotina` → `routine.html`. Demais caminhos: `url.pathname.slice(1)`.
- [fato] `server.mjs:2533-2534`: fora da allowlist (e fora de `node_modules/three/(build|examples/jsm)/`) vira `Recurso estático indisponível` → 404.
- [fato] `server.mjs:~2538-2539`: MIME por extensão e `Cache-Control: no-cache`.
- [fato] Porta: `server.mjs:70` `PORT ?? 8009`; `compose.yaml:9` e `:17` (8009). README e checks usam `18009` (ver §5).

**Como registrar `interaction.html`** (o que T004 precisa fazer):
1. Criar `interaction.html`, `interaction.js` e `interaction.css` em `Tools/FreyjaStudioProof/`, no padrão de `routine.html` e `templates.html`.
2. Acrescentar `interaction.html`, `interaction.js`, `interaction.css` e **cada módulo ES importado pela página** em `server.mjs:114-117`. Sem isso, o navegador recebe 404.
3. Opcional: alias curto (ex.: `/interacao`) em `server.mjs:2530-2532`. Sem alias, `/interaction.html` já é servida pela regra genérica.
4. Importmap igual ao das outras páginas: `"three"` e `"three/addons/"` (padrão de `capture-preview.html:6-8` e `templates.html:10`).

## 2. Preview, câmera, Composer e captura

### 2.1 `preview-scene.js` (classe `PreviewScene`)

- `:50` `export class PreviewScene`; `:51` constructor. `:56` `GLTFLoader`.
- Câmera: `:101` `PerspectiveCamera(35, …)`; `:102` posição inicial `(2.1, 1.8, 3.5)`.
- Órbita: `:103` `OrbitControls`; `:104` target `(0, 1, 0)`; damping em `:105`.
- Gizmo: `:106` `TransformControls`; `:107` `setSpace("local")`; `:108` `setSize(1.05)`; `:109` helper adicionado à cena.
- `:122` `loadAssets(characterDefinition, propDefinition)`: carrega GLB de personagem e prop por `previewPath`; `:14` `assetUrl`; descarta carga obsoleta por token (`_assetLoadToken`).
- `:171` `loadSequence(items)`: 1 a 6 segmentos; `gotoStep` sem GLB; clipes via `loader.loadAsync`; cache por chave `:178`.
- `:249` `setSequenceTiming(timings)`: velocidade e trecho por segmento (usa `effectiveDuration`, `action-timing-state.js:45`).
- `:292` `holdForGoto`; `:305` `seekSequence(absoluteTime)`.
- `:339` `setSequenceLifecycle(config)`: ciclo (usa `lifecycleSpan`); `:356` `requestSequenceStop`; `:365` `simulateSequenceCancel`; `:373` `lifecycleCursor`.
- `:394` `setSequenceProp(plans)`: uma instância por prop (v7, `propInstanceStatesAt`); `:428` `clearSequenceProp`; `:446` `applySequencePropState`; `:440` `sequenceBone(nodePath)`.
- `:531` `selectClip`; `:559` `setPlaying`; `:585` `seek(seconds)`.
- `:614` `beginTransformDrag` (pausa o clip durante o gizmo); `:620` `endTransformDrag`; `:626` `setTransformControlsEnabled` (attach/detach do prop); `:633` `setTransformMode` (`pivot` vira `translate`).
- `:637` `setViewPreset("detail" | "context")`; `:815` `frameHand`; `:858` `frameContext`.
- `:644` `capture`; `:670` `captureSequence({ timeSeconds, cameraPreset, width, height })`; `:688` `_renderView` (salva e restaura câmera e clip); `:891` `animate`; `:905` `dispose`.

### 2.2 `app.js`: `loadActionPreview` e preparação de cena do Composer

- `:4` `import { PreviewScene } from "./preview-scene.js?v=5"`.
- `:114` `const preview = new PreviewScene($("viewport"), …)`.
- `:99` `modeButtons`; `:150-162` `setTransformMode` (troca textos `.gizmo-hint`); `:163` `setTransformControlsEnabled`; `:171-172` só ativa no workspace `attachment`; `:179` listener `objectChange` (clamp de escala ≥ 0,001, escala uniforme, pivô).
- `:399` `wantsLifecycle(draft)`: `schemaVersion >= 4` ou `lifecycleEdited === true`.
- `:404` `sequenceTimingsOf(draft)`: retorna `null` se não for v5+ (`isV5Plus`); para clipes retorna `{ speed, clipIn, clipOut }`; para goto retorna `null`.
- `:520` `setSegmentTiming`; `:676` `propCatalogItems`; `:680` `propAnchorOptions`; `:749` `renderPropInstances`; `:815` `sequencePropPlan(draft)`; `:890` `wireActionPropControls`.
- `:1039-1090` `loadActionPreview({ quiet })`, na ordem:
  1. Clipes `ready` (`:1041-1048`) e compatibilidade de geração (spec 131, `:1049-1054`).
  2. Mesmo rig (`sequenceRigMatches`, `:1055-1058`).
  3. `:1061` `preview.loadSequence(items)`.
  4. `:1063` `preview.setSequenceTiming(sequenceTimingsOf(draft))`.
  5. `:1064` `preview.setSequenceLifecycle(wantsLifecycle(draft) ? {…} : null)`.
  6. `:1065` `await preview.setSequenceProp(sequencePropPlan(draft))`.
  7. Estado `sequencePreviewActive`, habilita `#time` e `#playbackToggle`, desabilita `#loop`.
- `:1092` `restoreAttachmentPreview`; `:1607` `scheduleActionPreview`.

### 2.3 Lógica pura (reutilizável em Node e no navegador)

- `action-timing-state.js`: `validateSegmentTiming:23`, `effectiveDuration:45`, `effectiveToClipTime:51`, `normalizeTimingDocument:69`, `layoutSequence:94`.
- `action-sequence-state.js`: `sequenceDuration:94`, `mapSequenceTime:99`.
- `action-lifecycle-state.js`: `resolveLifecycle:123`, `lifecycleSpan:194`, `absoluteTimeAt:211`, `lifecycleDocumentOf:235`.
- `action-event-state.js`: `propStateAt:32`, `propInstanceStatesAt:138`, `PROP_MAX_INSTANCES = 3` (`:13`).
- `action-goto.js`: `GOTO_SCHEMA_VERSION = 6` (`:6`), `isGotoSegment:36`, `validateGotoSequence:104`, `gotoSeconds:159`.

### 2.4 Duplicação na captura

- [fato] `capture-preview.js:15-23` `window.renderAction`:
  - `:17` `preview.loadSequence(items)`.
  - `:19-20` `preview.setSequenceLifecycle(action.schemaVersion === 4 ? {…} : null)`: **ciclo só na v4**.
  - **Nenhuma chamada a `setSequenceTiming`** (grep = 0). Trecho e velocidade não são aplicados na captura.
  - `:22` `preview.setSequenceProp(propPlans ?? propPlan)`.
  - `:23` `captureSequence(...)`.
- [fato] Lado do servidor, `server.mjs` ≈`1692-1720`: monta o payload de `renderAction`:
  - `items` são os itens do catálogo, sem trim ou velocidade (≈`1698-1704`).
  - `propPlans` usa `normalizeTimingDocument` só para duração e eventos dos props (≈`1709-1714`).
  - `action` vai inteiro no payload (≈`1718`).
  - `capture-runner.mjs:9` `renderAction(origin, payload)` → `page.goto(…/capture-preview.html)` (`:34`).
- [divergência] O playback aplica ciclo para v≥4 (`wantsLifecycle`) e a captura só para v4 (`=== 4`). O playback aplica timing para v5+ e a captura não aplica. Confirma FR-006 e a divergência declarada na spec.
- [divergência] `plan.md` cita só `capture-preview.js` para a paridade. A correção também exige mudança em `server.mjs` (payload) ou derivar o timing dentro de `capture-preview.js` a partir de `action`.

## 3. Gizmos, histórico e campos (Attachments Editor)

### 3.1 Gizmos

- Instância: `preview-scene.js:106` (`transformControls`), `:626` (`setTransformControlsEnabled`), `:633` (`setTransformMode`), `:614` / `:620` (pausa e retoma animação durante o arraste).
- Modos e dicas: `app.js:99` `modeButtons` (com `aria-pressed`); `app.js:150-162`; `.gizmo-hint` em `index.html:48` e `:304`.
- Controle de escala: `index.html:47` `#uniformScale` (checkbox, `disabled`).
- Reuso previsto: `preview.transformControls`, `setTransformMode`, `setTransformControlsEnabled` e `beginTransformDrag`/`endTransformDrag`. Não criar segundo gizmo.

### 3.2 Campos numéricos

- Encaixe (`panelAttachment`, `index.html:257`):
  - Posição: `#positionX/Y/Z` em `index.html:309-311` (`step 0.0001`).
  - Rotação: `#rotationX/Y/Z` em `index.html:318-320` (`step 0.1`).
  - Escala: `#scaleX/Y/Z` em `index.html:326-328` (`min 0.001`).
- Ajuste de template (`panelAction`, `index.html:135`): `#fitPositionX/Y/Z`, `#fitScale`, `#fitRotationX/Y/Z/W` em `index.html:228-235`.
- Scrub e loop: `index.html:65` `#time` (range), `:68` `#loop`.
- Sincronização: `app.js:2721` `syncTransformFields(document)`; `app.js:3864` `finishNumericEdit()`.

### 3.3 Histórico (undo/redo)

- `authoring-state.js:60` `class AuthoringState`. Métodos: `:82` `acceptExternal`, `:93` `rebaseOn`, `:104` `beginEdit`, `:109` `updateDraft(patch)`, `:124` `replaceDraft`, `:137` `commitEdit`, `:147` `cancelEdit`, `:154` `edit(label, update)`, `:166` `resetToBaseline`, `:175` `undo`, `:182` `redo`, `:189` `markSaved`.
- Validação: `authoring-state.js:24` `validateTransform`; `:3` `AuthoringValidationError`.
- `app.js:3900-3911` `applyHistory(direction)`: chama `state.authoring[direction]()`, `refreshDraft`, `syncTransformFields`, `loadScene`. Ligado em `app.js:3913-3914` (`#undo`, `#redo`). Habilitação em `app.js:2852-2853` (`canUndo`/`canRedo`).
- Testes: `authoring-state.test.mjs`.
- Reuso previsto: `AuthoringState` para o rascunho do editor de pontos. [pendência] decidir em T002 se `interaction-editor-state.js` compõe `AuthoringState` ou tem undo próprio. Não duplicar sem motivo.

### 3.4 Teclado e acessibilidade

- [fato] Handlers de teclado existentes: tablist (`app.js:315`), `#actionIdInput` (`app.js:1280`), timeline (`app.js:1655`), clip com setas (`app.js:2101-2102`).
- [divergência] **Não existe atalho de teclado para mover o gizmo nem para os campos** (grep de `keydown` em `app.js` retorna só esses quatro). Teclado para gizmo é trabalho novo, não reuso (FR-002, T004).
- [hipótese] O `TransformControls` do three.js é só mouse por padrão. Confirmar em T004.

## 4. Personagem, GLB, anchor e conversão Unity ↔ Three

### 4.1 Personagem, prop e rig

- `preview-scene.js:122` `loadAssets` carrega GLB por `previewPath`. Caminhos vêm de `previews/`.
- GLBs hoje em `previews/`: `ivo.glb` (2,1 MB) e `bucket.glb` (1,1 MB). **Não há GLB de banco ou poço.**
- `previews/` é ignorado pelo Git: `Tools/FreyjaStudioProof/.gitignore:6`.
- Osso e nó: `preview-scene.js:34` `findSkeletonBone(root, nodePath)`; `:440` `sequenceBone(nodePath)`; `attachment-preview.js:12` `findNode(root, path)`.
- Handscale: `preview-scene.js:12` importa `handScaleOf` de `template-fit.js`.

### 4.2 Anchor

- [fato] O conceito de anchor existe **só para prop** (`propPlan.anchor.nodePath`, `preview-scene.js:409`, `:418`, `:467`).
- [divergência] **Não há grupo de anchor do NPC fora do rig animado** (FR-002). Criar em T004/T005.

### 4.3 Conversão de eixos (ponto crítico)

| Função | Arquivo:linha | Convenção |
|---|---|---|
| `unityPositionToPreview` | `attachment-transform.js:3` | `[-x, y, z]` (espelha **X**) |
| `unityVectorToPreview` / `previewVectorToUnity` | `attachment-transform.js:7`, `:11` | `[-x, y, z]` (espelha **X**) |
| `unityQuaternionToPreview` | `attachment-transform.js:15` | `(x, -y, -z, w)` (espelha **X**) |
| `previewTransformToUnity` | `attachment-transform.js:19` | inverso, com pivô |
| `unityToThreePosition` | `interaction-profile.js:182` | `[x, y, -z]` (espelha **Z**) |
| `unityToThreeRotation` | `interaction-profile.js:186` | `[-x, -y, z, w]` (espelha **Z**) |
| `convertTransform` | `interaction-profile.js:191` | aplica as duas acima |
| `quaternionMultiply` / `rotateVector` / `transformPoint` | `interaction-profile.js:196`, `:208`, `:215` | álgebra de pose |
| `quaternionAngleDegrees` | `interaction-profile.js:221` | ângulo entre rotações (q e -q iguais) |
| `newSlotId` | `interaction-profile.js:227` | ID de slot |

- Teste do Encaixe: `attachment-transform.test.mjs:6` (ida e volta e TRS).
- [fato] `interaction-profile.js:3-5` documenta: "frente +Z no Unity vira -Z no preview". O `INTERACTION_REFERENTIAL` do serviço é `"unity-left-handed-z-forward"` (`interaction-profile-service.mjs:12`).
- [divergência crítica] **O Studio já usa outro espelhamento** (X, em `attachment-transform.js`) para o Encaixe. Os dois espelhamentos diferem por uma rotação de 180° em torno de Y: `S_z = Rot_y(180°) · S_x`. Na prática, a escolha X × Z equivale a girar a pose inteira (NPC + ponto de uso) 180° em Y em relação ao objeto. Com o quaternion de pose `(0, 1, 0, ~0)` do banco, esse é exatamente o caso do NPC sentado invertido (spec 137). [hipótese forte, derivada da álgebra; confirmar contra o GLB renderizado e o Unity em T005a.] Nenhum dos dois é validado contra o GLB hoje.
- [fato] Os testes da 132 (`interaction-profile.test.mjs`) provam **involução e consistência interna** da conversão Z. Não provam que o NPC aparece com a frente certa no GLB.

### 4.4 Reuso no navegador

- [divergência] `interaction-profile.js:6` importa `randomBytes` de `node:crypto`. **Não roda no navegador** e não está na allowlist (§1.3).
- Caminho sugerido: extrair as funções puras (`unityToThree*`, `convertTransform`, `transformPoint`, `quaternionAngleDegrees`) para um módulo browser-safe (ex.: `interaction-transform.js`), incluí-lo em `staticFiles` e fazer `interaction-profile.js` reexportá-lo. Assim a conversão do editor e a do servidor usam o mesmo código.

## 5. Testes

### 5.1 Node (`node --test`)

- `package.json:6-8`: `"test": "node --test"`, `"test:authoring": "node --test authoring-state.test.mjs"`.
- Focado: `cd Tools/FreyjaStudioProof && node --test <arquivo>.test.mjs`.
- Relacionados à 133, verificados por `ls`:
  - `attachment-transform.test.mjs` (2,5 KB)
  - `interaction-profile.test.mjs` (214 linhas), `interaction-profile-service.test.mjs` (241 linhas)
  - `action-timing-state.test.mjs`, `action-lifecycle-state.test.mjs`, `action-sequence-state.test.mjs`, `action-event-state.test.mjs`, `action-goto.test.mjs`, `action-prop-instances.test.mjs`
  - `authoring-state.test.mjs`, `template-fit.test.mjs`
  - `server.test.mjs` (catálogo com `interactionObjects`: `:959-982`), `routine-routes.test.mjs`
- Novos previstos (não existem hoje): `interaction-editor-state.test.mjs`, `action-scene-prep.test.mjs`.

### 5.2 Navegador (`ui-*.check.mjs`)

- [fato] Há 16 checks `ui-*.check.mjs`. Padrão observado em `ui-shell.check.mjs`, `ui-action-goto.check.mjs:2,11` e `ui-segment-timing.check.mjs:13`:
  - Recebem a URL como argumento, padrão `http://127.0.0.1:18009/…`.
  - **Não sobem o servidor.** Ele precisa estar rodando antes.
  - Usam `playwright-core` (`import { chromium } from "playwright-core"`) com o Chrome do sistema: `STUDIO_CHROME_PATH` ou `/Applications/Google Chrome.app`.
  - Lançamento: `headless: true` com `--use-angle=swiftshader` e `--enable-unsafe-swiftshader`.
  - Saída por `check(name, ok, detail)`, com resumo no final.
- [pendência] Porta: README e checks usam `18009`, mas `server.mjs:70` escuta `8009` por padrão e o Docker publica `8009`. Antes de T007, confirmar como subir com `18009` (provavelmente `PORT=18009`).
- [fato] `ui-save-apply.check.mjs` aplica encaixes de verdade na `Ilha_Principal` pelo Unity e restaura a cena no fim. Referência para os estados aplicado e comprovado (T007).
- [fato] `gate-118-equivalence.check.mjs` compara o preview (`/avancado?probe=118`) com o Unity (`StudioActionEquivalenceSampler`) em 5 instantes. Modelo para a prova Studio × Unity do NPC sentado (T005a).
- Novos previstos: `ui-interaction-editor.check.mjs` (T007) e `ui-capture-parity.check.mjs` (T003). Não existem hoje.

### 5.3 Unity

- Testes de referência (132 quickstart §6): `SmartObjects085/Tests/PlayMode/SmartObjectLifecycleTests.cs`, `NpcAnimation091/Tests/PlayMode/StudioActionPlaybackTests.cs`, `Editor/InteractionProfiles/Tests/EditMode/InteractionApplyBridgeTests.cs`.
- [pendência] `NpcAnimation091/Tests/PlayMode/InteractionSlotsConcurrencyTests.cs` (T008) é novo. Confirmar a pasta antes de criar.

## 6. API da 132 e formato do catálogo

### 6.1 Rotas de perfil

- `server.mjs:2310-2315`: prefixo `/api/interaction-profiles`. Exige `authorized(req)` (403 sem credencial local). Erros via `sendInteractionProfileError`.
- `server.mjs:1305` `handleInteractionProfiles`:
  - `:1316` `GET ""` → lista (`{ items }`).
  - `:1317-1318` `POST ""` → cria, 201 com `ETag` = revisão.
  - `:1321-1325` `POST /validate` → 200 ou 422 com `errors` (não grava).
  - `:1327+` `POST /{id}/apply-request` (valida `PROFILE_ID_PATTERN`).
  - `route.match(/^\/([^/]+)(\/export)?$/)` (≈`:1338`) → detalhe, atualização, exclusão e exportação. [pendência] confirmar os métodos em `:1338-1360` antes de T004.
- Atualização exige `If-Match` (`:1308-1313`): 428 sem o header, 400 se o formato não for `"n"`. Conflito de revisão → 412.
- Persistência: `<dataRoot>/Studio/InteractionProfiles` (132 report). Serviço: `interaction-profile-service.mjs:27` `class InteractionProfileService`; `:18` `InteractionProfileError`.
- Schema v1: `interaction-profile.js:8` `INTERACTION_PROFILE_SCHEMA_VERSION = 1`; `:10-11` tolerâncias (5 mm e 1°); `:15` `PROFILE_ID_PATTERN`; `:18` `SLOT_ID_PATTERN`.

### 6.2 `GET /api/source-catalog` e `interactionObjects`

- `server.mjs:2418-2425`: `GET /api/source-catalog` com `Cache-Control: no-store`.
- `server.mjs:256-270` `readSourceCatalog()`: valida `schemaVersion === 1`, `generationId` (32 hex) e `items`. Chama `normalizeInteractionObjects` no fim.
- `server.mjs:271-286` `normalizeInteractionObjects(catalog)`:
  - `interactionObjects` ausente → `[]`.
  - Malformado → `[]` e `interactionObjectsDiagnostic` (não derruba animações nem props).
  - Item válido: `prefabGuid` (32 hex), `fileId` (inteiro em string), `displayPath` (string), `status` ∈ `ok | unsupported | failed`, `slots` (array).
- Produção no Unity:
  - `StudioProofSourceCatalog.cs:526` classe `InteractionObject` com `prefabGuid, fileId, displayPath, name, status, reason, objectId, regionId, scale, bounds, slots`.
  - `:562` `DescribeSmartObject(...)`: lê `ObjectId`, `RegionId`, escala, `bounds` (via renderers) e slots.
  - `StudioProofSourceCatalog.cs:522-523` `InteractionPose { position, rotation }` e `InteractionSlotEntry { slotId, activityIds, approach, pose }`.
  - `StudioProofExporter.cs:377` grava `interactionObjects` no manifesto.
- [divergência] `previews/source-catalog.json` local **não tem** a chave `interactionObjects` (só `schemaVersion, generationId, referenceCharacterHeightMeters, folders, items`). É um export anterior à 132. O editor vai ver lista vazia até reexportar no Unity.
- [fato] O catálogo traz **bounds**, mas nenhuma malha nem GLB. A geometria do banco para o preview não existe. Exigir export novo (T005a).

### 6.3 `previews/interaction-catalog.json` (gerado pelo Unity)

- [fato] Não existe localmente (`ls previews`).
- Produção: `Freyja/Assets/_Project/Editor/InteractionProfiles/InteractionApplyBridge.cs:21` (`CatalogFileName`), `:84` `TryRecord(… WriteCatalog(…, buildCatalog()))`, `:105` `WriteAtomically`.
- Caminho: `server.mjs:38` (`STUDIO_INTERACTION_CATALOG_PATH`, default `previews/interaction-catalog.json`).
- Leitura: `server.mjs:1226-1235` `readInteractionCatalog()`:
  - Ausente (ENOENT) → `null`. A criação de perfil só valida a forma (132 quickstart: "sem catálogo, só a forma é checada").
  - Malformado → 503.
  - Exige `prefabGuids` (array), `actions` (objeto) e `activityCapabilities` (objeto).
- `actions[ação]` traz o `revision` token (texto, não inteiro), que o perfil usa para `reference_stale` (132 report, "Decisões").

### 6.4 `previews/interaction-applications.json`

- `server.mjs:39` (`STUDIO_INTERACTION_APPLICATIONS_PATH`).
- Escrita: `InteractionApplyBridge.cs:91-99` `RecordApplication` (`profileId, revision, prefab, appliedUtc`).
- Leitura: `server.mjs:1237-1245` `readInteractionDependencies(id)`. Ausente → 503 na exclusão (falha fechada).
- Útil para o estado "aplicado" da UI (FR-005).

### 6.5 Ponte de pedido de aplicação

- `InteractionApplyBridge.cs:20` `ApplicationsFileName = "interaction-applications.json"`.
- Pedido via `apply-request`; um por vez (409); pendente se o Unity estiver fechado (132 report).

## 7. Decisão de reaproveitamento

**Reusar sem alteração de comportamento**
- `PreviewScene` (`preview-scene.js`): carga, sequência, timing, ciclo, props, câmera, órbita, gizmo e captura. Nenhum segundo renderer.
- Lógica pura de timing, ciclo, props e goto (§2.3).
- `preview.transformControls` e `setTransformMode`/`setTransformControlsEnabled` (§3.1).
- `AuthoringState` para undo/redo do rascunho (§3.3), salvo decisão diferente na T002.
- API 132 (`/api/interaction-profiles`, `If-Match`, `apply-request`), sem nova gravação.
- `readSourceCatalog` e `interactionObjects`; `interaction-catalog.json` para ações e capabilities.
- Padrão de página irmã (`routine.*`) e `mountStudioShell` (§1).

**Criar**
- `action-scene-prep.js` (+ teste): preparação compartilhada, extraída de `app.js:399-420` e `:1039-1065` e de `capture-preview.js:15-23`. Mudança de comportamento zero no Composer.
- `interaction-editor-state.js` (+ teste): slots, seleção, rascunho por slot e campo, duplicar com ID novo, renomear, excluir bloqueado.
- `interaction.html`, `interaction.js`, `interaction.css`.
- Grupos de cena do objeto (referência, pivô, eixos, piso) e do anchor do NPC: no `preview-scene.js` ou em módulo novo. Spec/plano não fixam o nome.
- Módulo browser-safe de conversão (§4.4).
- Teclado para gizmo e campos (§3.4).
- Malha ou GLB do banco para o preview (§6.2): exportador, fora do plano atual.
- Checks `ui-interaction-editor.check.mjs` e `ui-capture-parity.check.mjs`.

## 8. Riscos

1. **Orientação do NPC sentado (principal)**: os espelhamentos X (Encaixe) e Z (132) divergem por uma rotação de 180° em Y (§4.3). Só o GLB renderizado e o Unity decidem. Escolher o Z sem essa prova é o erro que a spec 133 quer evitar.
2. **Não existe malha do banco**: o catálogo traz só bounds. Para T005a, é preciso exportar um GLB do banco (Unity ou pipeline em `Source/Blender/`). O plano não lista esse arquivo.
3. **Catálogo local desatualizado**: `previews/source-catalog.json` não tem `interactionObjects`. Reexportar no Unity antes de T004.
4. **Paridade de captura**: a correção não cabe só em `capture-preview.js`. O payload do servidor (`server.mjs` ≈`1692-1720`) também precisa do timing, ou ele deve ser derivado de `action` na página (§2.4).
5. **Teclado para gizmo**: não existe. É trabalho novo em T004, não reuso.
6. **Import no navegador**: `interaction-profile.js` usa `node:crypto` e não está na allowlist (§4.4).
7. **Porta dos checks**: README e checks em 18009, servidor em 8009 (§5.2).
8. **Métrica de Inspector**: sem procedimento definido (§0). Bloqueia a evidência de SC-005.
9. **Desativação em Loop/Exit**: defeito de animação já documentado na 132. Fica fora do critério de US3 até a correção.
10. **Ilha de teste**: `previews/` é ignorado pelo Git. Os artefatos de catálogo e aplicação não são versionados, então a evidência precisa registrar a geração usada.

## 9. Arquivos que cada task tende a tocar

- **T002**: novos `interaction-editor-state.js` e `interaction-editor-state.test.mjs`; novos `action-scene-prep.js` e `action-scene-prep.test.mjs`. Leitura: `action-timing-state.js`, `action-lifecycle-state.js`, `authoring-state.js`.
- **T003**: `action-scene-prep.js`; `app.js` (`:399-420`, `:1039-1065`); `capture-preview.js` (`:15-23`); `server.mjs` (payload ≈`1692-1720`; `staticFiles` `:114-117`); `capture-runner.mjs` (`:9`); novo `ui-capture-parity.check.mjs`; possivelmente `server.test.mjs`.
- **T004**: novos `interaction.html`, `interaction.js`, `interaction.css`; `server.mjs` (`:114-117`, `:2530-2532`); `studio-shell.js` (`:41`); `preview-scene.js` (grupos de cena, `:106-109`, `:626-636`); `interaction-editor-state.js`; módulo browser-safe de conversão; `interaction-profile.js` (reexport, se houver).
- **T005**: `preview-scene.js` (`:122`, `:171`, `:249`, `:339`, `:394`, `:670`); `interaction.js`; `attachment-preview.js:12`; `template-fit.js` (`handScaleOf`); `action-*-state.js` (somente leitura).
- **T006**: `interaction-editor-state.js`; `interaction.js`; `interaction.css`; `interaction-profile-service.mjs` (validação); `server.mjs` (`:1305-1360`).
- **T007**: novo `ui-interaction-editor.check.mjs` (padrão de `ui-action-goto.check.mjs`); `server.mjs` rodando; Unity para o caso de 412 e aplicado.
- **T005a** (fora do escopo deste quickstart, mas afetada pela §4.3): módulo de conversão e `interaction-profile.test.mjs`; `interaction.js` (seta e alerta); `preview-scene.js` (seta e frente); exportador de GLB do banco (a definir); Unity: `Editor/InteractionProfiles/` e o componente de edição de SmartObject citado na spec (localização não verificada).

## 10. Divergências e pendências

| # | Tipo | Descrição |
|---|---|---|
| D1 | divergência crítica | Espelhamento X (`attachment-transform.js`) × Z (`interaction-profile.js`). Ver §4.3. |
| D2 | divergência | Spec FR-001 pede "nova aba/workspace do shell existente". Plano pede página separada `interaction.html`. Decisão pendente. |
| D3 | divergência | `previews/source-catalog.json` local sem `interactionObjects` (export anterior à 132). |
| D4 | divergência | Plano cita só `capture-preview.js` para paridade. A correção também toca `server.mjs` (§2.4). |
| D5 | lacuna | Sem malha ou GLB do banco; catálogo só com bounds (§6.2). Plano não lista o exportador. |
| D6 | lacuna | Sem grupo de anchor do NPC (só para prop) e sem teclado para gizmo (§3.4, §4.2). |
| D7 | divergência | `interaction-profile.js` usa `node:crypto` e não está na allowlist do servidor (§4.4). |
| D8 | pendência | Segundo caso: poço (recomendado) ou cais. Cais fora do catálogo (§0). |
| D9 | pendência | Procedimento do Inspector para SC-005 (§0). |
| D10 | pendência | Porta dos checks (18009 × 8009) (§5.2). |
| D11 | pendência | Métodos das rotas `/{id}` e `/{id}/export` em `server.mjs:1338-1360` (§6.1). |

## 11. Evidência e limitações desta T001

- Nenhum arquivo de código foi alterado. Só este `quickstart.md` e a marcação de T001 em `tasks.md`.
- Verificação por leitura e grep. Não rodei `node --test`, não subi o servidor, não rodei Playwright nem o Unity. Nada disso é necessário para o inventário, mas as hipóteses em §4.3 e §5.2 ainda precisam de teste.
- Consultas `node -e` foram usadas só para ler o `previews/source-catalog.json` local.

## 12. Atualização de estado (03/12/2026, após T002–T011)

As seções §0–§11 são o inventário da T001 e foram mantidas como registro. O estado atual, verificado por leitura de código e `node --test` (471/471), é este:

| Item do inventário | Estado atual |
|---|---|
| §0 segundo caso (D8) | Banco e poço entram no catálogo (`interactionObjects`). Cais fica fora. |
| §1.3 allowlist (D7) | `interaction-frame.js` (browser-safe) está na allowlist. `interaction.html/js/css` e os módulos de editor, playback e visual também (`server.mjs`, `staticFiles`). `interaction-profile.js` (com `node:crypto`) segue fora do navegador. |
| §1 página (D2) | Tela feita como página `interaction.html`, como no plano. A aba do shell pedida pelo FR-001 não foi feita (divergência registrada no report). |
| §3.4 teclado | Implementado: setas (1 cm), PageUp/PageDown, R e Ctrl+Z/Shift+Ctrl+Z (`interaction.js`, handlers de `keydown`). |
| §4.2 anchor (D6) | Anchor do NPC é marcador. O rig animado entra no preview da ação. Pendência de T005. |
| §4.3 conversão (D1) | Resolvido no código: espelho em X em `interaction-frame.js` (T003a). O espelho em Z da 132 foi substituído. A hipótese de 180° em Y segue a validar pela prova visual SC-001b (manual). |
| §4.4 browser-safe (D7) | Resolvido pelo módulo `interaction-frame.js`. |
| §5.1 testes novos | Existem: `interaction-editor-state`, `action-scene-prep`, `interaction-frame`, `interaction-orientation`, `interaction-playback`, `interaction-visual`, `interaction-editor-view`. |
| §5.2 checks (D10) | `ui-interaction-editor.check.mjs` sobe servidor próprio (porta 18131 ou `STUDIO_CHECK_PORT`). `ui-capture-parity.check.mjs` recebe URL e IDs de ação (padrão 18009). Não executado: sem ações v6/v7 salvas. |
| §5.3 teste Unity | `NpcAnimation091/Tests/PlayMode/InteractionSlotsConcurrencyTests.cs` existe (com `.meta`). 8 passam e 2 estão ignorados (defeito de desativação). |
| §6.2 malha (D5) | Parcial. O Unity exporta `visual` (`StudioProofSourceCatalog.DescribeVisual`), e o Studio serve o GLB só quando declarado. O banco exporta FBX sem GLB servível, então a malha não aparece até conversão. |
| §6.2 catálogo local (D3) | Aberto. `previews/source-catalog.json` local continua sem `interactionObjects` até reexportar no Unity. |
| §8 riscos 1 e 5 | Orientação: validada só por testes matemáticos e de alerta; prova visual pendente. Teclado para gizmo: feito. |
| §8 riscos 2, 3, 4, 6 e 7 | Riscos 2 e 3 abertos (GLB do banco e catálogo local). Risco 4 (paridade) resolvido no código, paridade de pixels não executada. Risco 6 resolvido. Risco 7 (porta) resolvido nos checks novos. |
| §8 risco 8 (D9) | Procedimento de Inspector definido no report (plano manual, caso 2). Não executado. |
| §10 | D1, D2 (parcial), D4, D6 (parcial), D7, D8, D10: tratados conforme a tabela acima. D3, D5, D9 e D11 seguem abertos. |

Fora deste inventário: o gate de T001 (§0) permanece válido. O commit `918d3a34` é ancestral da branch, e a 132 ainda não está na `main`. A evidência de execução está em `report.md` desta spec.
