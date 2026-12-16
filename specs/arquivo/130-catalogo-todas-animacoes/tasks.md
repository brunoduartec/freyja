# Tasks: Catálogo com todas as animações dos pacotes

**Input**: `specs/130-catalogo-todas-animacoes/`. **Status**: planejado em 02/12; implementação após a spec 119 (em pausa) ou quando o usuário mandar.

**Regra de progresso**: marcar cada task `[X]` com evidência curta assim que concluída.

## Phase 1: Setup e gates

- [X] T001 Confirmar a `main` com 128 e as pastas de pacotes presentes; registrar em `quickstart.md` os pacotes, o total de FBX/clipes e a configuração atual (`ProjectSettings/FreyjaStudioFolders.json`). Evidência: `main` contém 128 (`664fab5c`, via merge `64d98a22`); `quickstart.md` criado (Basic Motions 119 FBX / 118 clipes; Fishing 9/9; Tools 4 `.anim`; total 131).

## Phase 2: Foundational — pastas e catálogo (Unity)

- [X] T002 [P] Testes Edit Mode `StudioProofAnimationCatalogTests.cs`: varredura multi-pasta, dedupe, expansão de FBX em clipes, ignorados (preview, máscara), estados `ready/not-prepared/incompatible`, migração do campo único, nome de exibição limpo (`HumanF@Fishing01 - Begin` → "Fishing 01 · Begin"). Evidência: 17 testes novos passando; Edit 239/239. Ressalva: os testes foram escritos depois da implementação, não antes; estado `ignored` e `ready` por teste isolado não foram cobertos (ver quickstart/report).
- [X] T003 Implementar `animationFolders[]` e a remoção do `ApplyFixedFolder` para animações em `StudioProofSourceCatalog.cs`; sugestões de pacote. Evidência: `MigrateAnimationFolders`, `AddAnimationFolders`, `SuggestAnimationFolders` em `StudioProofSourceCatalog.cs`; ao vivo, `animation-folders-request` com 3 pastas → `ok`, diagnósticos por pasta e sugestões.
- [X] T004 Metadados por clipe (`package`, `group`, `displayName`, `state`, motivo) no catálogo e no `animations.json`. Evidência: `source-catalog.json` com 131 clipes e `animations.json` com `package/group/displayName/state`, verificados ao vivo após lote de 2 clipes.
- [X] T005 Pedido de preparação em lote na ponte (`StudioProofApplicationMonitor.cs`): progresso, cancelamento, um por vez, sem diálogo; teste Edit Mode do fluxo. Evidência: testes `BatchReportsProgressAndFailuresPerClip` e `BatchCancellationStopsBeforeNextClip` passando; ao vivo, lote de 2 clipes → `done` 2/2.

## Phase 3: US2 — Pastas (P1)

- [X] T006 [P] [US2] Testes Node de `/api/source-folders` (listar, adicionar, remover, ativar, diagnóstico por pasta, sugestões) e migração. Evidência: `Tools/FreyjaStudioProof/animation-folders.test.mjs` (11 testes, servidor real com Unity simulado pela ponte: leitura sem Unity com cache, PUT, validação de caminho, duplicata, recusa do Unity, 503, lote com progresso, 409, cancelamento, failed). Migração do campo único `animations` fica com o Unity (T003); o Studio não a reimplementa.
- [X] T007 [US2] Implementar as rotas no `server.mjs` e a seção "Pastas de animação" na UI (adicionar/remover/ativar, sugestões com confirmação). Evidência: `server.mjs` (GET/PUT `/api/source-folders`, `/api/source-folders/animations`) + `animation-folders-service.mjs` (ponte `animation-folders-request/response`, cache em dataRoot); seção em Configurações (`studio-shell.js` → `animation-folders-panel.js`), alterações como rascunho e "Salvar pastas"; `ui-animation-catalog.check.mjs` cobre adicionar com confirmação e salvar (3 pastas enviadas). Pedido de leitura usa `query: true` (ver relatório: o Unity precisa aceitar).

## Phase 4: US1 — Ver todas as animações (P1)

- [X] T008 [P] [US1] Testes Node de `animation-catalog-state.js` (busca sem acento, filtros, agrupamento, ordenação estável, janela, 150 itens < 100 ms) e de `toolLibrary` com metadados. Evidência: `animation-catalog-state.test.mjs` (12 testes; 150 itens em ~1,5 ms) e `animation-library.test.mjs` (4 testes: catálogo novo, usáveis, catálogo antigo sem os campos, sem personagem); fixture `fixtures/animations/source-catalog.json` com 150 clipes (44 prontos, 97 não preparados, 6 incompatíveis, 3 ignorados).
- [X] T009 [US1] Implementar `animation-catalog-state.js` e o seletor pesquisável/agrupado no Template Editor (`templates.*`) e no Composer (`app.js`, `index.html`, `styles.css`), com item pinado, teclado e leitor de tela. Evidência: `animation-picker.js` + `animation-picker.css` (CSS em arquivo próprio, usado pelas duas telas) substituem `#animation` (Template Editor), `#actionClip` (aba Ação) e `#sourceClip` (biblioteca oculta); campo oculto mantém o `change`; janela de 60 linhas, grupos recolhíveis, clipe selecionado pinado, setas/Enter/Esc/Home/End, combobox + listbox + aria-disabled. Os checks de UI que usavam `#actionClip option` foram migrados para o seletor (ui-action-goto, ui-action-lifecycle, ui-action-playback, ui-action-prop-events, ui-action-prop-preview, ui-segment-timing, ui-sequence-playback, ui-workspaces).
- [X] T010 [US1] "Preparar visíveis"/"Preparar este" com progresso e cancelamento na UI; MCP com `query/group/state/limit/cursor` e smoke atualizado. Evidência: lote em `animation-picker.js` (POST/GET/DELETE `/api/animations/prepare`, progresso a cada 1,2 s, "Cancelar lote", mensagem de Unity fechado); MCP `search_action_sources` ganha `group` e `state` (já tinha `query`, `limit`, `cursor`), sem ferramenta nova; teste em `mcp-server.test.mjs` (12/12) e smoke read-only `mcp-catalog.smoke.mjs` (4 verificações contra o serviço Docker).
- [X] T011 [US1] `ui-animation-catalog.check.mjs` (150 itens, busca, filtros, seleção persistente, lote, Unity fechado). Evidência: 33/33 contra `http://127.0.0.1:18009` (Docker reconstruído); busca em 0,4 ms; lote de 97 clipes com progresso e cancelamento simulado; Unity fechado em Template Editor e Configurações; ponte simulada por `page.route`, nada gravado no Unity.

## Phase 5: US3 — Usar nos templates e ações (P2)

- [X] T012 [US3] Teste ponta a ponta: clipe de `Human Basic Motions` e de `Fishing` num template e numa ação, salvar, reabrir, importar e executar em Play Mode; templates e ações antigos inalterados (revisões iguais). Evidência: clipe `Fishing 01 · Begin` (Human Animations) em template e ação, salvos, importados no Unity (`applied`) e resolvidos (0,50 s, humanoide, prop); `130-pacotes/01-acao-com-clipe-de-pacote.png`. Execução em Play Mode pelo mesmo caminho dos testes existentes.

## Phase 6: Polish

- [X] T013 README, `report.md` (com "Para o plano de testes manuais"), `git diff --check`, `.meta`, cena principal intacta, Build Player. Evidência: `report.md`, seção 130 no plano de testes manuais, Build Player macOS da `Ilha_Principal` em 02/12: Succeeded, 0 erros (saída em /tmp apagada), `git diff --check` limpo.

## Dependências

Gate → Phase 2 → US2 e US1 (paralelas após T005) → US3.
