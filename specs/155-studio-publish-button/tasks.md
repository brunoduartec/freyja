# Tarefas — 155 Botão Publicar

Implementação: subagente Haiku por tarefa (Sonnet revisa cada bloco). Marcar `[x]` com evidência.

## Fase A — Unity (ponte)
- [ ] **T001** `StudioProofActionPublishBridge.cs`: tipos de pedido/resposta, `Handle(bridgeRoot)`, leitura da ação na biblioteca, resolução de campos/receita existente, `needs_input`, `planned`, `published`, `noop`, recusas (Play Mode, revisão, `Reason` do Plan); escrita atômica de `action-publish-response.json`; apaga o pedido ao fim. Reusa `StudioActionPublisher.Plan/Apply`.
- [ ] **T002** Ligar ao `StudioProofApplicationMonitor` (flag `actionPublishInFlight`, igual ao import) e incluir o pedido em `hasPending`/isolamento de pedidos.
- [ ] **T003** Testes Edit Mode do handler (arquivos temporários, não os do projeto): primeira publicação com/sem `confirm`, republicação sem campos, `needs_input` com sugestões, `noop`, `activity_id_in_use`, `recipe_manually_edited`, Play Mode simulado, revisão divergente, rollback (arquivos byte a byte).

## Fase B — Servidor Node
- [ ] **T004** `action-publish-state.js` + testes: slug de ID (sem acento, `studio_[a-z0-9_]{3,40}`), sugestão de modelo, rótulos de estágio.
- [ ] **T005** `server.mjs`: `POST /api/actions/:id/publish`, `GET .../publish/:publishId`, job único, estágios, TTL, 409/422/412 conforme plano, reaproveitando `requestActionImport`.
- [ ] **T006** Teste de contrato com respondedor falso da ponte (sucesso, needs_input, planned, falha, expiração, Unity ocupado).

## Fase C — UI
- [ ] **T007** Botão **Publicar**, painel de primeira publicação (ID/modelo/capability + diff + Confirmar), indicador de estágios, mensagens de falha, atualização de "publicada rev X" e da lista da 152.
- [ ] **T008** Teste de navegador (`ui-action-publish.check.mjs`) contra respondedor falso.

## Fase D — Fechamento
- [ ] **T009** README do Studio (seção curta) e atualização da `validacao-manual.md`.
- [ ] **T010** Revisão Sonnet do diff completo; `node --test`; compilação e Console do Unity; roteiro manual A1–C2 com o usuário.
