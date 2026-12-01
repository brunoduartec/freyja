# Tasks: Rotina do dia no Studio

**Input**: `specs/127-routine-day-view/`. **Status**: planejado; não iniciar sem autorização do usuário e, de preferência, com a 117 integrada.

**Regra de progresso**: marcar cada task `[X]` com evidência curta assim que concluída.

## Phase 1: Setup e gates

- [ ] T001 Confirmar 117 integrada (ou registrar que o clique abrirá o Composer por ID). Registrar em `specs/127-routine-day-view/quickstart.md` os NPCs, templates, overrides e contextos válidos lidos do projeto.
- [ ] T002 Criar cópia de dados de teste (fora de `NpcScheduling/Data`) com: bloco sobreposto, atividade sem receita, destino inexistente, ação `studio_*` ausente, e 30 NPCs sintéticos para desempenho.

## Phase 2: Foundational — retrato do dia no Unity

- [ ] T003 [P] Testes Edit Mode em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/Tests/EditMode/StudioScheduleDayExporterTests.cs`: blocos do retrato == `ScheduleResolver` minuto a minuto para todos os NPCs em 3 contextos (dia útil, domingo, chuva); diagnósticos dos dados de teste; forma da ação `studio_pescar_lancar`; contexto inválido recusado.
- [ ] T004 Implementar `StudioScheduleDayExporter.cs` (amostragem nas fronteiras, origem, diagnósticos do loader + validador + checagens próprias, forma das ações pela `StudioActionLibrary`).
- [ ] T005 Atender `schedule-day-request.json` na ponte em `StudioProofApplicationMonitor.cs` (um pedido por vez, expiração, sem diálogos) + teste Edit Mode do fluxo de pedido.

## Phase 3: US1 — Ver o dia (P1)

- [ ] T006 [P] Testes Node: rotas `GET /api/routine/day?context=` (pede pela ponte, devolve cache com data, Unity fechado devolve último retrato + aviso) e `/rotina` servida; layout puro em `routine-day-state.test.mjs` (posições, miniatura proporcional, 30 NPCs).
- [ ] T007 Implementar rotas e cache em `Tools/FreyjaStudioProof/server.mjs` (cache em `previews/schedule/`, fora do Git).
- [ ] T008 Implementar `routine-day-state.js` e a tela `routine.html`/`routine.js`/`routine.css` (régua 24 h, linhas por NPC, blocos, miniatura de fases, seletor de contexto, filtro, inspetor, teclado), com o visual do mockup `docs/freyja-studio/action-timeline-mockup.html`.
- [ ] T009 Link "Rotina" no `studio-shell.js` das telas existentes.

## Phase 4: US2 — Problemas na agenda (P1)

- [ ] T010 Marcar blocos/NPCs com problema, tooltip e inspetor com motivo; resumo "N problemas".
- [ ] T011 Check `Tools/FreyjaStudioProof/ui-routine-day.check.mjs`: dados reais sem problemas e iguais ao retrato; dados de teste com os 4 problemas marcados; 30 NPCs renderizam < 200 ms.

## Phase 5: US3 — Navegação e estado ao vivo (P2)

- [ ] T012 Clique em `studio_*` abre `/avancado?action=<id>#acao` (ler `?action=` no Composer se ainda não existir) ou a timeline em faixas da 117.
- [ ] T013 [P] Teste Play Mode curto: `NpcWorldRuntimeDriver` grava `schedule-live.json` com hora e estados e apaga ao sair do Play Mode.
- [ ] T014 Implementar a escrita do estado ao vivo (Editor only) e `GET /api/routine/live`; linha de hora e estado por NPC na tela, "jogo parado" fora do Play Mode.

## Phase 6: Polish

- [ ] T015 README (tela Rotina, contexto, limites), `report.md`, `git diff --check`, `.meta`, cena principal intacta; atualizar `specs/backlog/` com o próximo passo "Edição da agenda na Rotina".

## Dependências

Gate → Phase 2 → US1 → US2; US3 após US1 (T012 depende da 117 para a timeline em faixas).
