# Tarefas — 155 Botão Publicar

Implementação: subagente Haiku por tarefa (Sonnet revisa cada bloco). Marcar `[x]` com evidência.

## Fase A — Unity (ponte)
- [~] **T001** `StudioProofActionPublishBridge.cs`: tipos de pedido/resposta, `Handle(bridgeRoot)`, leitura da ação na biblioteca, resolução de campos/receita existente, `needs_input`, `planned`, `published`, `noop`, recusas (Play Mode, revisão, `Reason` do Plan); escrita atômica de `action-publish-response.json`; apaga o pedido ao fim. Reusa `StudioActionPublisher.Plan/Apply`. — _Evidência: escrito, NÃO compilado no Unity._
- [~] **T002** Ligar ao `StudioProofApplicationMonitor` (flag `actionPublishInFlight`, igual ao import) e incluir o pedido em `hasPending`/isolamento de pedidos. — _Evidência: escrito, NÃO compilado._
- [~] **T003** Testes Edit Mode do handler (arquivos temporários, não os do projeto): primeira publicação com/sem `confirm`, republicação sem campos, `needs_input` com sugestões, `noop`, `activity_id_in_use`, `recipe_manually_edited`, Play Mode simulado, revisão divergente, rollback (arquivos byte a byte). — _Evidência: 9+1 testes escritos, NÃO executados (Edit Mode pendente)._

## Fase B — Servidor Node
- [x] **T004** `action-publish-state.js` + testes: slug de ID (sem acento, `studio_[a-z0-9_]{3,40}`), sugestão de modelo, rótulos de estágio. — _Evidência: node --test ok._
- [x] **T005** `server.mjs`: `POST /api/actions/:id/publish`, `GET .../publish/:publishId`, job único, estágios, TTL, 409/422/412 conforme plano, reaproveitando `requestActionImport`. — _Evidência: node --test ok (server.test 79/79)._
- [x] **T006** Teste de contrato com respondedor falso da ponte (sucesso, needs_input, planned, falha, expiração, Unity ocupado). — _Evidência: 9 testes ok._

## Fase C — UI
- [x] **T007** Botão **Publicar**, painel de primeira publicação (ID/modelo/capability + diff + Confirmar), indicador de estágios, mensagens de falha, atualização de "publicada rev X" e da lista da 152. — _Evidência: node --test ok; revisão Sonnet corrigida._
- [~] **T008** Teste de navegador (`ui-action-publish.check.mjs`) contra respondedor falso. — _Evidência: escrito, node --check ok, NÃO executado (precisa Studio+Chrome)._

## Fase D — Fechamento
- [ ] **T009** README do Studio (seção curta) e atualização da `validacao-manual.md`.
- [ ] **T010** Revisão Sonnet do diff completo; `node --test`; compilação e Console do Unity; roteiro manual A1–C2 com o usuário.

`[~]` = código pronto, verificação no Unity/navegador pendente. Revisão Sonnet feita (7 achados; 1–5 e 7 corrigidos; capability do servidor aceita 1–64 chars `[A-Za-z0-9_.:/-]` por suposição).

## Fase E — Pontos (adendo)
- [x] **T011** Servidor: `POST/GET /api/interaction-profiles/:id/publish` (job dry-run→apply, destino do registro, recusas FR-010) + testes com respondedor falso da ponte `interaction-apply-*`. _Evidência: 24 testes ok; server.test 79/79._
- [~] **T012** UI `/interacao`: botão **Publicar** ao lado de Salvar (salva rascunho, pede destino se faltar, mostra estágios/resultado/diff de recusa), lógica pura testada; incluir novos módulos na lista de estáticos do `server.mjs` e conferir no navegador que a página carrega. _Evidência: página /interacao carrega com o botão; clique/Unity NÃO testados; sem revisão Sonnet ainda._
- [ ] **T013** `validacao-manual.md` D1–D3 e README.
