# Implementation Plan: Sequência simples de ações

**Branch**: `107-action-sequence-authoring` | **Date**: 2026-11-30 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification in `specs/107-action-sequence-authoring/spec.md`.

## Summary

Acrescentar composição e revisão de sequências de até três clips na página existente do Freyja Studio e executar a mesma definição importada no Unity. A lista, o preview e o cliente programático compartilham documento e revisão. Clips completos tocam em ordem, em cortes secos e à velocidade normal. A fase estende a fundação 106 sem criar scheduler, serviço ou editor separado.

## Technical Context

**Language/Version**: Node.js ESM usado pelo serviço local; JavaScript ES modules no navegador; C# em Unity 6000.3.25f1.

**Primary Dependencies**: Dependências já instaladas: Node.js built-ins, Three.js 0.181.2 e Newtonsoft.Json do projeto Unity. Nenhum pacote novo previsto.

**Storage**: JSON versionado por ação na raiz local de autoria já configurada; asset Unity serializado com referências diretas a cada `AnimationClip`. Revisões e ordem dos segmentos fazem parte do documento persistido.

**Testing**: `node --test` para contrato, revisão e mapeamento de tempo; Unity Edit Mode para importação/referências; Play Mode para fronteiras, cancelamento e regressão; build Player para inclusão das referências; revisão no navegador da página existente.

**Target Platform**: Página local de autoria em navegador compatível com WebGL; Editor e Player Unity do Freyja, Built-in Render Pipeline. Não alterar a cena principal para fixtures de teste.

**Project Type**: Serviço local/API-first e página web existente, com integração Unity Editor/runtime.

**Performance Goals**: Manter o ritmo de reprodução do preview existente com três clips. A troca entre segmentos deve ocorrer no primeiro frame após a fronteira de duração, sem sobreposição, repetição ou pausa introduzida pela troca.

**Constraints**: Um a três clips completos, sem sobreposição, transição, trim, loop ou velocidade variável. Todos pertencem à geração publicada e ao mesmo rig. Documento v1 e ações de um segmento permanecem válidos. Nenhum estado de execução fica no asset compartilhado; agenda continua no jogo.

**Scale/Scope**: Uma definição contém até três segmentos; uma execução por NPC segue a propriedade já implementada na 106. Esta entrega adiciona controles de lista e playback à página atual, não cria uma nova página nem drag-and-drop.

## Constitution Check

| Princípio | Decisão e verificação |
|---|---|
| API-first e reutilização em outros jogos | A API e o documento são a fronteira de autoria; a página usa a mesma validação e revisão. Contrato não guarda estado mutável de execução nem semântica específica do scheduler. |
| Autoria humana e por agentes | Lista acessível e cliente programático editam a mesma definição; conflitos mantêm o rascunho visível. |
| Integração com Unity | Importador resolve GUID/local file ID no Editor e serializa referências diretas. Runtime não chama `AssetDatabase`; Play Mode e build validam a cadeia. |
| Simplicidade operacional e economia | Estender Node/Three e Playables existentes; sem novo serviço, banco, pacote ou MCP específico. Limitar a três segmentos. |
| Evidência e preservação | Cada gate aponta para teste/artefato; fixtures usam cópia/cena isolada, sem gravar a `Ilha_Principal` do usuário. |

**Gate**: aprovado. Nenhum princípio requer exceção ou dependência adicional.

## Architecture Decisions

1. **Documento v2 para sequências**: v1 especifica exatamente um segmento. Preservar leitura, validação, exportação e importação de v1; sequências novas usam v2, com um a três segmentos. Evita reinterpretar silenciosamente contratos v1.
2. **Ordem explícita no array**: a ordem persistida é a ordem de reprodução. Cada segmento retém seu ID ao mover de posição; uma adição cria ID, uma remoção exclui apenas aquele segmento.
3. **Um relógio de sequência**: tempo global é mapeado para um único segmento e seu tempo local. Em limites exatos entra o próximo segmento em zero; no fim total, mantém o último no fim. A busca remonta o estado do preview diretamente do tempo absoluto, sem simular eventos.
4. **Uma operação por NPC**: sequência inicia, troca segmentos, termina e cancela sob a mesma identidade de execução da 106. Não criar uma operação de agenda por clip nem um segundo scheduler.
5. **Página atual como editor**: incluir uma lista com adicionar/remover e controles acessíveis de mover para cima/baixo. Reusar seleção, player, câmera e estado do serviço local. Não adicionar framework frontend.
6. **Gate de clips**: antes de implementar, publicar/consultar uma geração com três clips não loop, disponíveis e compatíveis com o mesmo rig. Sem três fontes válidas, parar antes de reduzir o critério de aceite.

## Project Structure

### Documentation (this feature)

```text
specs/107-action-sequence-authoring/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/action-api.md
└── tasks.md
```

### Source Code

```text
Tools/FreyjaStudioProof/
├── server.mjs                         # schema, ETag, catalog validation, export
├── server.test.mjs                    # API v1 compatibility and v2 sequence contract
├── index.html / styles.css             # editor list, playback and timeline controls
├── app.js                              # UI, API calls and sequence/revision status
├── preview-scene.js                    # playback and seek over source clips
├── action-sequence-state.js            # deterministic order/time mapping (new)
└── action-sequence-state.test.mjs      # boundary and reorder tests (new)

Freyja/Assets/_Project/
├── Studio/Actions/StudioAction.cs      # v1/v2 serialized definition and segments
├── Editor/FreyjaStudioProof/
│   ├── StudioProofActionImporter.cs    # resolve and serialize every source clip
│   └── Tests/EditMode/                 # v1 compatibility, v2 references and rollback
├── Scripts/NpcScheduling/Unity/
│   ├── NpcAnimatorBindings.cs          # one owned sequence operation and clip cuts
│   └── NpcUnityActivityPorts.cs        # preserve existing scheduler contract
└── NpcAnimation091/Tests/PlayMode/     # sequence boundary/cancel/legacy coverage
```

**Structure Decision**: Increment the existing local service and page, plus the existing Unity Action asset/importer/runtime. Add only a small pure sequence-time module if it isolates deterministic seek and can run in the current Node test suite. Keep Unity fixtures outside the main scene and use existing assembly/test folders.

## Phase 0 — Research

- Record the current route, v1 shape, ETag/revision rules and exact compatibility expectations from feature 106.
- Inspect the published source catalog and choose three available, non-looping clips for the same rig; record GUID, local file ID, generation, duration and license. This is a blocking entry gate, not a reason to change the three-clip criterion silently.
- Confirm the current page controls and `PreviewScene` behavior before adding sequence state; preserve single-clip playback and attachment editing.
- Compare schema-v1 reinterpretation with explicit v2. Keep v1 unchanged and use v2 for sequences.
- Confirm all runtime clip references can be resolved in Editor and packed in a Player, as in 106; no runtime GUID lookup.

Research decisions and alternatives are in [research.md](research.md).

## Phase 1 — Design

- Define v2 document and segment identity/ordering in [data-model.md](data-model.md).
- Specify conditional create, read, update/reorder, validate and export behavior in [contracts/action-api.md](contracts/action-api.md), preserving existing ETag semantics.
- Define the sequence-time mapping and browser/Unity validation path in [quickstart.md](quickstart.md).
- Recheck the constitution gate after the design. No new external package or game-scene modification is planned.

## Complexity Tracking

No constitution violations. The additional v2 contract is needed because v1 explicitly fixes a one-segment list; the list editor and sequence runtime are required user-visible capabilities of 08.2. A larger timeline, new service, framework, database, MCP server or generalized event system is not justified in this scope.
