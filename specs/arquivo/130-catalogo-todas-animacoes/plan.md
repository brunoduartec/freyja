# Implementation Plan: Catálogo com todas as animações dos pacotes

**Branch**: `130-catalogo-todas-animacoes` | **Date**: 2026-12-02 | **Spec**: [spec.md](spec.md)

## Summary

Transformar a pasta única e fixa de animações numa **lista de pastas** (padrão: `_Project/Art/Animations/Tools` + pacotes sugeridos), fazer o catálogo do Unity varrer todas expandindo FBX em clipes com metadados de pacote/grupo, e trocar o `<select>` por um **seletor pesquisável e agrupado** usado pelo Template Editor, pelo Composer e pelo MCP. A preparação (prévia GLB) passa a ter modo em **lote** com progresso e cancelamento pela ponte de arquivos existente.

## Technical Context

**Language/Version**: C# Unity 6000.3.25f1 (catálogo e preparação); Node.js 22 / JS (servidor, páginas, MCP).

**Storage**: `ProjectSettings/FreyjaStudioFolders.json` (lista `animationFolders[]`, migração do campo único `animations`); `previews/source-catalog.json` e `Studio/Prepared/Animations/animations.json` (novos campos por item: `package`, `group`, `displayName`, `state`).

**Testing**: Edit Mode (varredura multi-pasta, dedupe, expansão de FBX, classificação por estado/rig, migração de configuração); `node --test` (busca/filtro/agrupamento puros, API de pastas, `toolLibrary` com 150 itens, compatibilidade de templates e ações); navegador (`ui-animation-catalog.check.mjs`: busca < 100 ms, seleção persistente, preparação em lote); Play Mode curto (clipe de pacote usado numa ação executa).

**Constraints**: nenhum template/ação existente muda de identidade ou revisão; humanoide apenas; sem carregar todas as prévias de uma vez; Unity fechado mostra a última geração.

## Constitution Check

| Princípio | Decisão |
|---|---|
| Unity como autoridade | O Unity enumera, classifica e prepara; o Studio só exibe e pede. |
| API-first | Mesmo catálogo para UI e MCP (`list_animations` com busca/filtros), pastas por API. |
| Simplicidade | Reusa a ponte e o formato do catálogo; só acrescenta campos e o modo lote. |

## Architecture Decisions

1. **Lista de pastas**: `animationFolders: [{ path, guid, enabled, label, diagnostic }]`; leitura mantém `animations` (campo único) como migração para a primeira entrada; `ApplyFixedFolder` deixa de forçar animações. Sugestões de pacote: pastas que contenham FBX com Avatar humanoide fora de `_Project` (detectadas por varredura rasa) e as duas pastas Kevin Iglesias conhecidas.
2. **Varredura**: `AddFolder` já percorre recursivo e carrega todos os sub-assets de `AnimationClip`; acrescenta `package` (pasta raiz configurada), `group` (caminho relativo sem arquivo) e `displayName` (remove `Human@`/`HumanF@`, separa `Begin/Loop/Stop`); dedupe por GUID+fileID mantido; FBX sem clipe/ máscara ignorados com contagem.
3. **Estados**: `ready` (preparado), `not-prepared`, `incompatible` (Avatar/rig não humanoide ou assinatura diferente do personagem de referência) com motivo, `ignored`.
4. **Preparação em lote**: novo pedido `animation-prepare-batch-request.json` (lista de ids + modo), resposta com progresso por item e `cancelRequested`; um pedido por vez; reutiliza o pipeline de preparar um clipe; limite de concorrência 1 (Editor) com atualização do catálogo a cada N clipes.
5. **Seletor**: módulo puro `animation-catalog-state.js` (normalização, busca por nome/pacote/grupo sem acentos, filtros, ordenação estável, agrupamento, janela de itens); componente de lista com busca, filtros e grupos recolhíveis no Template Editor e no Composer; o item selecionado fica pinado; teclado e leitor de tela.
6. **MCP**: `list_source_catalog`/`list_animations` (a ferramenta existente de catálogo) ganha parâmetros `query`, `group`, `state`, `limit`, `cursor`; sem ferramenta nova.
7. **Compatibilidade**: identidade continua GUID+fileID; o servidor já valida o clipe contra o rig do personagem; nada muda em v1–v7.

## Project Structure

```text
Freyja/Assets/_Project/Editor/FreyjaStudioProof/
├── StudioProofSourceCatalog.cs            # lista de pastas, metadados, estados
├── StudioProofApplicationMonitor.cs       # pedido de preparação em lote
└── Tests/EditMode/StudioProofAnimationCatalogTests.cs

Tools/FreyjaStudioProof/
├── animation-catalog-state.js (+ .test.mjs)   # busca, filtros, grupos (puro)
├── server.mjs / server.test.mjs               # /api/source-folders, lote, toolLibrary
├── tool-templates.mjs                         # toolLibrary com metadados
├── templates.js / templates.html / app.js / index.html / styles.css  # seletor
├── mcp-server.mjs                             # filtros no catálogo
└── ui-animation-catalog.check.mjs
```

## Complexity Tracking

O modo lote acrescenta um segundo tipo de pedido de preparação; a alternativa (um pedido por clipe) torna 130 clipes impraticáveis.
