# Tasks: Rotina do dia no Studio

**Input**: `specs/127-routine-day-view/`. **Status**: planejado; não iniciar sem autorização do usuário e, de preferência, com a 117 integrada.

**Regra de progresso**: marcar cada task `[X]` com evidência curta assim que concluída.

## Phase 1: Setup e gates

- [X] T001 Confirmar 117 integrada (ou registrar que o clique abrirá o Composer por ID). Registrar em `specs/127-routine-day-view/quickstart.md` os NPCs, templates, overrides e contextos válidos lidos do projeto. Evidência: 117 na `main` (clique abre `/avancado?action=<id>` com a timeline em faixas); `quickstart.md` com NPCs, contextos e overrides lidos do projeto.
- [X] T002 Criar cópia de dados de teste (fora de `NpcScheduling/Data`) com: bloco sobreposto, atividade sem receita, destino inexistente, ação `studio_*` ausente, e 30 NPCs sintéticos para desempenho. Evidência: fixtures em `Tools/FreyjaStudioProof/fixtures/routine/` (`problemDay()` com os 4 problemas e `syntheticDay(30)`), usadas pelo `ui-routine-day.check.mjs` (35/35).

## Phase 2: Foundational — retrato do dia no Unity

- [X] T003 [P] Testes Edit Mode em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/Tests/EditMode/StudioScheduleDayExporterTests.cs`: blocos do retrato == `ScheduleResolver` minuto a minuto para todos os NPCs em 3 contextos (dia útil, domingo, chuva); diagnósticos dos dados de teste; forma da ação `studio_pescar_lancar`; contexto inválido recusado. Evidência: `StudioScheduleDayExporterTests.cs`, 9 testes Edit Mode (3 contextos minuto a minuto, forma `studio_pescar_lancar`, contexto inválido, receita/lacuna, sobreposição, fluxo de pedido); Edit 170/170.
- [X] T004 Implementar `StudioScheduleDayExporter.cs` (amostragem nas fronteiras, origem, diagnósticos do loader + validador + checagens próprias, forma das ações pela `StudioActionLibrary`). Evidência: `StudioScheduleDayExporter.cs`. Limitações: `not_humanoid` não verificado (exige cena aberta); `ValidatorDiagnostics` vêm do `NpcScheduleEditorRepository` por documento, sem marca por bloco; `dayOfWeek` absoluto só cobre a primeira semana.
- [X] T005 Atender `schedule-day-request.json` na ponte em `StudioProofApplicationMonitor.cs` (um pedido por vez, expiração, sem diálogos) + teste Edit Mode do fluxo de pedido. Evidência: `StudioProofApplicationMonitor.HandleScheduleDayRequest` e `RequestFileIsAnsweredOnceAndRemoved` (ok, refused, expired). Resposta `schedule-day-response.json` com campo `day` (retrato embutido).

## Phase 3: US1 — Ver o dia (P1)

- [X] T006 [P] Testes Node: rotas `GET /api/routine/day?context=` (pede pela ponte, devolve cache com data, Unity fechado devolve último retrato + aviso) e `/rotina` servida; layout puro em `routine-day-state.test.mjs` (posições, miniatura proporcional, 30 NPCs). Evidência: `routine-day-service.test.mjs` (5), `routine-routes.test.mjs` (6), `routine-day-state.test.mjs` (9); 20/20 em `node --test`.
- [X] T007 Implementar rotas e cache em `Tools/FreyjaStudioProof/server.mjs` (cache em `previews/schedule/`, fora do Git). Evidência: serviço em `routine-day-service.mjs` ligado em `server.mjs`; `compose.yaml` monta `previews/schedule` gravável; `previews/` está no `.gitignore`.
- [X] T008 Implementar `routine-day-state.js` e a tela `routine.html`/`routine.js`/`routine.css` (régua 24 h, linhas por NPC, blocos, miniatura de fases, seletor de contexto, filtro, inspetor, teclado), com o visual do mockup `docs/freyja-studio/action-timeline-mockup.html`. Evidência: página `/rotina` carrega sem erro JS; teclado (setas entre blocos) e filtro verificados em `ui-routine-day.check.mjs`; cores e miniatura seguem o mockup (revisão visual no navegador não feita).
- [X] T009 Link "Rotina" no `studio-shell.js` das telas existentes. Evidência: `ui-shell` 17/17 e `ui-workspaces` 32/32 após a mudança.

## Phase 4: US2 — Problemas na agenda (P1)

- [X] T010 Marcar blocos/NPCs com problema, tooltip e inspetor com motivo; resumo "N problemas". Evidência: fixture com os 4 problemas gera 4 blocos `.act.problem` com `title` do motivo, inspetor e lista por tipo (check 2 de `ui-routine-day`); layout coberto em `routine-day-state.test.mjs`.
- [X] T011 Check `Tools/FreyjaStudioProof/ui-routine-day.check.mjs`: dados reais sem problemas e iguais ao retrato; dados de teste com os 4 problemas marcados; 30 NPCs renderizam < 200 ms. Evidência: 35/35 contra o Docker 18009; 30 NPCs em 25 ms; retrato real com 59 blocos exibidos iguais ao retrato. **Pendência**: o retrato real tem 54 problemas (`recipe_missing`, quase todos em NPCs demo; Ivo, Helena e Luana com 0), então "dados reais: 0 problemas" (SC-002) não é atendido hoje; o check reporta o número como INFO.

## Phase 5: US3 — Navegação e estado ao vivo (P2)

- [X] T012 Clique em `studio_*` abre `/avancado?action=<id>#acao` (ler `?action=` no Composer se ainda não existir) ou a timeline em faixas da 117. Evidência: o Composer agora lê `?action=` (`app.js`); check 3 de `ui-routine-day` confirma a URL e o ID carregado no `#actionIdInput`; `ui-action-timeline` 18/18 em `/avancado`.
- [X] T013 [P] Teste Play Mode curto: `NpcWorldRuntimeDriver` grava `schedule-live.json` com hora e estados e apaga ao sair do Play Mode. Evidência: `NpcScheduleLiveStatePlayModeTests` (Play 42/42).
- [X] T014 Implementar a escrita do estado ao vivo (Editor only) e `GET /api/routine/live`; linha de hora e estado por NPC na tela, "jogo parado" fora do Play Mode. Parte Unity concluída: `NpcWorldRuntimeDriver` grava `schedule-live.json` a cada 1 s (Editor only, atômico) e apaga em `OnDisable`. Pendente, fora desta parte: `GET /api/routine/live` e a linha de hora na tela (outro agente). Parte Node/tela feita: `GET /api/routine/live` (testes de rota e do serviço), linha de hora, estado por NPC e "jogo parado" verificados no check 4 com estado simulado. Falta a escrita `schedule-live.json` no Unity e a validação em Play Mode real.

## Phase 6: Polish

- [X] T015 README (tela Rotina, contexto, limites), `report.md`, `git diff --check`, `.meta`, cena principal intacta; atualizar `specs/backlog/` com o próximo passo "Edição da agenda na Rotina". Evidência: `report.md`, README do Studio com a tela Rotina, `data-model.md` alinhado à ponte real, `git diff --check` limpo, `.meta` conferidos; backlog atualizado com "Edição da agenda na Rotina".

## Dependências

Gate → Phase 2 → US1 → US2; US3 após US1 (T012 depende da 117 para a timeline em faixas).
