# Plan: Templates de uso de ferramenta

**Spec**: `specs/120-tool-use-templates/spec.md` · **Branch**: `120-tool-use-templates` (criada a partir de `119-multiple-props`, que contém toda a `main` e mais 19 commits de correções do Studio).

## Unity (6000.3.25f1, Built-in)

- **Assets**: mover `StudioProof/WaterBucket.prefab` para `Art/Props/Tools/WaterBucket.prefab` e `Fishing/StudioFishingRod.prefab` para `Art/Props/Tools/FishingRod.prefab` com `AssetDatabase.MoveAsset` (GUIDs preservados; cena e testes seguem válidos). Remover as duplicatas sem referência: `CollectWater/WaterBucket.prefab` e `StudioProof/WaterBucket.fbx`. Copiar `PickUp_Table`, `Interact` (Quaternius), `Fishing01_Loop` e `FishingThrow01` (Kevin Iglesias) para `Art/Animations/Tools/*.anim`.
- **Pastas fixas**: em `StudioProofSourceCatalog.LoadFolders`, as origens passam a ser fixas (`ApplyFixedFolder`); os destinos preparados seguem iguais.
- **Runtime** (`Studio/ToolUse`, asmdef `Freyja.Studio.ToolUse`): `ToolUseTemplate` (ScriptableObject + `AttachProp`, com compensação da escala do osso) e `ToolUseTemplatePlayer` (Playables `PlayClip`; estado só no componente).
- **Editor**: `ToolUseTemplateImporter` (ScriptedImporter `.tooluse`) e `ToolUseAutoPrepare` (AssetPostprocessor nas pastas `Tools` mais os menus **Preparar** e **Repreparar**), reaproveitando `StudioProofExporter.PrepareSelectedSources`.

## Studio (Node + three.js)

- `tool-templates.mjs`: biblioteca filtrada (`toolLibrary`), validação, nome de arquivo e `TemplateStore` (gravação atômica, ETag, fila serial).
- `server.mjs`: rotas `/api/tools`, `/api/templates`, `/api/templates/:file`; `/` serve `templates.html`, e o Studio anterior fica em `/avancado`. Raiz `STUDIO_TEMPLATES_ROOT`.
- `compose.yaml`: bind de `Assets/_Project/Studio/Templates` em `/studio-templates`.
- `templates.html/.css/.js` e `tool-template-state.js` (estado puro: rascunho, alteração pendente, conversão metros ↔ osso).
- Correções: `attachment-preview.js#findNode` aceita o sufixo `_N` do GLTFLoader; `app.js#pollDocument` para de consultar documento inexistente até a primeira gravação.

## Verificação

`node --test` (suíte completa), compilação e Console do Unity, importação do `.tooluse` via script, navegador (criar, salvar e reabrir) e Play Mode na `Ilha_Principal` com uma humanoide diferente do Ivo, capturado pela câmera real.

## Riscos

- Rigs com eixos de mão diferentes dos do Mixamo: a posição pode precisar de ajuste por rig. Fica registrado na spec.
- `Studio/Prepared/*` (catálogos gerados) continua sem versionamento, como na 119.
