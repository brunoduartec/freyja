# Tasks: Interaction Point Editor 09A

**Status**: planejado; não iniciar sem autorização. **Regra de progresso**: marcar cada task `[X]` com evidência curta.

## Phase 1: Gates e inventário

- [ ] T001 Confirmar a `main` (127–131) e reler a revisão: inventário concreto de `SmartObject`, `InteractionSlot`, `SmartObjectRegistry`, `StudioActionPublisher.at_slot`, `FindTargets`, Schedule Editor (símbolos e linhas) em `quickstart.md`; decisão de reaproveitamento; escolher o banco decisivo (`npc_world_bench_east/west`) e o caso de regressão (poço/cais).
- [ ] T002 [P] Teste que reproduz o defeito de contrato: com IDs distintos (instância × região, atividade × capability) a agenda real não escolhe a instância indicada hoje; ele deve falhar antes da correção.

## Phase 2: Contrato e API (Node)

- [ ] T003 [P] Testes Node do contrato (`interaction-profile.test.mjs`): válido, referência ausente, escala não suportada, slot incompleto, capability incompatível, conversão de referencial com duas instâncias transladadas/rotacionadas, IDs estáveis.
- [ ] T004 Implementar `interaction-profile.js` e `interaction-profile-service.mjs` (CRUD, `If-Match`, escrita atômica, dependências) e as rotas `/api/interaction-profiles` no `server.mjs`; conflito 412 e exclusão bloqueada testados.
- [ ] T005 Exportar no catálogo o referencial local e a geometria de preview dos objetos interativos (seleção estreita) — `StudioProofSourceCatalog.cs` + rota de leitura; teste Edit Mode.

## Phase 3: Alvo tipado e capability (Unity)

- [ ] T006 [P] Testes Edit Mode do alvo tipado e da capability derivada (instância × região, receitas legadas inalteradas, diagnósticos).
- [ ] T007 Implementar o alvo tipado em `NpcUnityActivityPorts.FindTargets` e no seletor do Schedule Editor; capability derivada da receita e validada contra `ActivityIds`; T002 passa.

## Phase 4: Aplicação no Unity

- [ ] T008 [P] Testes Edit Mode do importador: dry-run/diff, `noop` na reimportação, edição externa entre diff e apply, rollback com falha injetada, Undo, overrides e slots legados preservados, duas instâncias com tolerâncias de ponto/rotação.
- [ ] T009 Implementar `Editor/InteractionProfiles` (importador, projeção nos slots com `source`, diff, rollback) e a rota/ponte de pedido de aplicação no Studio (um por vez, sem diálogos).

## Phase 5: Prova no jogo

- [ ] T010 [P] Testes Play Mode: banco da ilha (dois bancos na região, instância indicada, chegada/alinhamento/ação/saída/liberação/retomada), cancelamento e desativação em cada fase, troca de rotina, alvo inacessível, 1,35 m, regressões `sit/fish/collect_water`.
- [ ] T011 Prova real: perfil criado por API → dry-run → apply (duas vezes) → Schedule Editor atribui a atividade ao NPC → Play Mode na `Ilha_Principal`; capturas e gates (escala, alinhamento, invalidação de reserva) registrados; se falhar, corrigir o fluxo antes de seguir para a 133.
- [ ] T012 Build do Player com a fixture.

## Phase 6: Polish

- [ ] T013 README, `report.md` (com "Para o plano de testes manuais"), roadmap atualizado, `git diff --check`, `.meta`, cena principal só com o mínimo.

## Dependências

Gate → Phase 2 e Phase 3 em paralelo → Phase 4 → Phase 5 → Phase 6. A spec 133 só começa depois do aceite da 132.
