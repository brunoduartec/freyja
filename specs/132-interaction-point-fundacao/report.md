# Relatório: Interaction Point Editor 09A (spec 132)

**Estado**: implementada e verificada por testes automatizados (03/12/2026); **aguarda a validação humana** (T011 e T012 abaixo) e o aceite antes do merge na `main`.

## O que foi entregue

- **Contrato e API (Node)**: `interaction-profile.js` (schema v1, diagnóstico por campo, conversão Unity↔Three), `interaction-profile-service.mjs` (CRUD em `<dataRoot>/Studio/InteractionProfiles`, `If-Match`/412, escrita atômica, exclusão bloqueada por dependências) e rotas `/api/interaction-profiles` (listar, detalhar, criar, validar, atualizar, exportar, excluir e pedido de aplicação).
- **Catálogo**: `source-catalog.json` ganhou `interactionObjects` (banco `BenchProvisional` e poço, com referencial local, escala, bounds e slots). O cais é objeto só de cena, sem prefab, e ficou fora.
- **Alvo tipado (defeito de contrato corrigido)**: `FindTargets` interpreta `targetId` como `ObjectId` de instância quando existe um `SmartObject` registrado com esse ID; senão continua sendo região (receitas legadas inalteradas). O diagnóstico de `target_unavailable` diz qual interpretação foi usada. O Schedule Editor oferece instâncias além de regiões.
- **Aplicação no Unity**: `Editor/InteractionProfiles` (importador com dry-run/diff, `noop` idempotente, recusa por edição externa, rollback com falha injetada, `RevertLastApply`) e a ponte `InteractionApplyBridge` (pedido → resposta em `Library/FreyjaStudioBridge`, `previews/interaction-applications.json` e `previews/interaction-catalog.json`).
- **Runtime**: `NpcUnityActivityPorts.Release` trata uma reserva já invalidada pelo registro como liberação concluída (necessário para a desativação do alvo durante a caminhada).
- **Campos aditivos** em `InteractionSlot`: `sourceProfileId`, `sourceRevision`, `sourceHash`.

## Evidência (03/12/2026)

| Verificação | Resultado |
|---|---|
| `node --test` (Tools/FreyjaStudioProof) | 366 passam, 0 falham |
| Unity Edit Mode completo | 292 passam, 0 falham |
| Unity Play Mode completo | 72 total, 70 passam, 0 falham, 2 ignorados |
| T002 (defeito de contrato) | falhou antes da correção e passa depois |
| SC-001 (banco leste entre dois na mesma região) | passa em Play Mode |

## Decisões

- Perfil = intenção; Unity = projeção por diff validado (`source.profileId/revision/hash` para idempotência).
- `action.revision` no perfil é o **token texto** publicado pela receita (hash), não um inteiro. A revisão do perfil continua inteira ≥ 1.
- Conversão Unity↔Three por espelhamento do eixo Z (frente +Z vira −Z no Three); round-trip testado em duas instâncias dentro de 5 mm e 1°. **Não comparada ainda com o GLB renderizado no Studio** (gate da spec 133).
- Só `PUT` (sem `PATCH`), como em `/api/actions`. Pedido de aplicação: um por vez (409), pendente se o Unity estiver fechado.

## Limitações e defeito aberto

- **Defeito confirmado, fora do escopo**: desativar o objeto com o NPC já ocupando o slot (fases Loop/Exit) deixa `NpcAnimatorBindings.activeTicket` preso e a limpeza não conclui (`Failed/animation_operation_in_progress`). Dois testes Play Mode estão `[Ignore]` com o motivo; a correção foi proposta como tarefa à parte.
- Capability continua informada pelo autor no publicador (validada contra `ActivityIds` no dry-run/validação, não derivada automaticamente da receita).
- Instância inativa cai na interpretação de região (o diagnóstico diz "região").
- Overrides de instância de cena não são testados no importador (só o prefab); hierarquia aninhada e escala não uniforme são recusadas com diagnóstico.
- "Troca de rotina" foi simulada por `Cancel("intent_replaced")`, sem `ActivityCoordinator`.
- `previews/interaction-applications.json` só existe depois da primeira aplicação; até lá a exclusão de perfil é recusada (503, falha fechada).
- Seleção do catálogo: banco e poço. O cais precisa de leitura da cena.

## Para o plano de testes manuais

**T011 — Prova real na ilha (não executada; altera `BenchProvisional` e a agenda):**
1. Subir o servidor do Studio e criar, por `POST /api/interaction-profiles`, o perfil do banco com os slots `sit_left`/`sit_right` e as poses atuais (veja `interactionObjects` em `source-catalog.json`). Use o token de revisão da ação publicada (`previews/interaction-catalog.json`).
2. Pedir o dry-run (`dryRun: true`) para `Assets/_Project/Prefabs/SmartObjects085/BenchProvisional.prefab` e conferir o diff (esperado: só os campos de origem).
3. Aplicar (`dryRun: false`, com o hash do destino) **duas vezes**: a segunda deve ser `noop`.
4. Girar o `use` (Pose) do slot em 180° pelo perfil, aplicar de novo e, em Play Mode na `Ilha_Principal`, forçar o NPC sentado e conferir a orientação no banco leste e no oeste (frente do NPC para fora do encosto). Registrar capturas pela câmera do jogo.
5. Atribuir a atividade ao NPC pelo Schedule Editor, escolhendo a **instância** `npc_world_bench_east`, rodar até a liberação e a retomada da rotina.
6. Restaurar o prefab (`RevertLastApply` ou `git checkout`) se o valor original deve voltar.

**T012 — Build do Player** com a fixture (não executada).

**Checagens rápidas**: `cd Tools/FreyjaStudioProof && node --test`; Unity Test Runner (Edit Mode e Play Mode); Console sem erros novos.

## Para a spec 133

O editor visual precisa (a) validar o espelhamento do eixo Z contra o GLB renderizado, (b) mostrar a seta de orientação do Pose, e (c) alertar quando o `use` aponta para dentro do encosto. O banco com NPC sentado é o primeiro caso de aceite.
