# Implementation Plan: Seletores de pasta para modelos, animações e props no Freyja Studio

**Branch**: `112-studio-folder-pickers` | **Date**: 2026-11-30 | **Spec**: [spec.md](spec.md)
**Input**: Feature specification from `specs/112-studio-folder-pickers/spec.md`

## Summary

Adicionar à "Biblioteca do projeto" uma origem de **modelos** (personagens humanoides), com preparação própria, perfis independentes de animação e filtro de animações por modelo. A preparação de animações passa a usar o modelo escolhido, em vez do prefab fixo de Ivo. Os botões de pasta ganham estado, contagem e erro por linha, além do cancelamento da espera pelo Unity. Abordagem: estender os pontos existentes (`Folders`, `Discover`, ponte de seleção/preparação, `readSourceManifest`, UI da biblioteca), sem novo formato de prévia (ver [research.md](research.md) R1–R2).

## Technical Context

**Language/Version**: C# (Unity 6000.3.25f1, Built-in RP, Editor scripts); JavaScript ES modules (Node ≥ 20, navegador)
**Primary Dependencies**: UnityGLTF 2.25.1 (export), three 0.181.2 (prévia), `node:test`
**Storage**: `Freyja/ProjectSettings/FreyjaStudioFolders.json`; `Tools/FreyjaStudioProof/previews/source-catalog.json`; arquivos da ponte em `Freyja/Library/FreyjaStudioBridge/`
**Testing**: `npm test` (`server.test.mjs`, `authoring-state.test.mjs`); Unity EditMode (`Freyja.StudioProof.EditModeTests`); validação manual no Editor e no Studio
**Target Platform**: macOS, com Unity Editor e Studio local (localhost)
**Project Type**: ferramenta de autoria (servidor local + UI web + Editor Unity)
**Performance Goals**: descoberta de pasta < 2 s para ~200 assets; seleção completa ≤ 3 min (SC-001)
**Constraints**: sem novas dependências; identidade `guid:localFileId` preservada; até 8 itens por preparação; GUIDs e `.meta` intactos
**Scale/Scope**: ~5 arquivos C#, 3 arquivos JS/HTML/CSS, testes associados

## Constitution Check

| Princípio | Situação |
|---|---|
| 1. Spec como entrega verificável; propostas identificadas | ✅ Decisões novas (R2: uma preparação ativa por animação) registradas como proposta em research.md |
| 2. Unity via MCP para implementar e testar | ✅ Compilação, Console, EditMode e checagem no Editor via MCP/CLI (quickstart) |
| 3. Direção visual low poly | N/A (ferramenta de autoria; a prévia não muda de estilo) |
| 4. Pistas e narrativa | N/A |
| 5. Tarefa aponta para arquivo/evidência | ✅ tasks.md cita arquivos; report.md recebe evidências |

**Pós-design**: sem violações; nenhuma entrada em Complexity Tracking.

## Project Structure

### Documentation (this feature)

```text
specs/112-studio-folder-pickers/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/folder-and-preparation-api.md
├── checklists/requirements.md
└── tasks.md
```

### Source Code (repository root)

```text
Freyja/Assets/_Project/Editor/FreyjaStudioProof/
├── StudioProofSourceCatalog.cs        # Folders.models, Discover("model"), heightMeters
├── StudioProofExporter.cs             # PrepareSourceModel, PrepareSourceAnimation(model), janela do Editor
├── StudioProofApplicationMonitor.cs   # categoria "models", characterId, descarte após cancelamento
└── Tests/EditMode/StudioProofSourceCatalogTests.cs

Tools/FreyjaStudioProof/
├── index.html      # linha "Origem dos modelos", estados por linha, cancelar espera
├── app.js          # perfis por modelo, filtro de animações, estado por linha, characterId
├── styles.css      # grupos origem/saída e estados
├── server.mjs      # categorias, DELETE de seleção, characterId, manifest com personagem real
└── server.test.mjs
```

**Structure Decision**: manter a estrutura atual do Studio e do Editor; sem novos módulos.

## Fases de implementação

1. **Fundação (catálogo e ponte)**: `Folders.models`, a categoria `models` no servidor e no monitor, e o tipo `model` no `Discover` e na validação de preparação.
2. **US1**: preparação de modelo (assinatura, mãos, altura, GLB de bind), botão e linha no Studio e perfis a partir de modelos.
3. **US2**: `characterId` na preparação de animações, exportação com o modelo escolhido, repreparação, filtro e manifest com o personagem real.
4. **US3**: estado por linha, agrupamento, cancelamento (`DELETE`) e descarte tardio no Unity.
5. **Polimento**: README, regressão de encaixes e sequências, e evidências no `report.md`.

## Riscos

- **Substituição de preparação (R2)** pode invalidar uma prévia aberta com outro modelo → aviso explícito e checagem de `generationId` existente.
- **Painel modal do Unity** continua aberto após o cancelamento → o resultado é descartado; documentado na UI.
- **Referências de Ivo hardcoded** em fluxos de amostra (pesca, balde) → fora de escopo; só o fluxo de catálogo muda.

## Complexity Tracking

Sem violações.
