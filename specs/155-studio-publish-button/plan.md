# Plano — 155 Botão Publicar no Studio

Spec aprovada em 05/12/2026 com as recomendações: **Salvar não publica**; **rascunho sujo é salvo pelo botão**; **capability só é sugerida a partir de receita já publicada, senão é digitada na primeira vez** (não há fonte confiável de capability na ação).

## Restrição que molda o desenho
O servidor do Studio (Docker/Node) **não enxerga** `Assets/`; `activities.json` e `recipes.json` só existem para o Unity. Logo, toda consulta a "esta ação já tem receita?" e toda gravação passam pela ponte `Freyja/Library/FreyjaStudioBridge/`. O navegador nunca envia receita: só ID de ação, revisão e três campos.

## Fluxo
1. UI: **Publicar** → se rascunho sujo, `PUT /api/actions/:id` (If-Match); 412 interrompe.
2. UI: `POST /api/actions/:id/publish` `{revision, activityId?, template?, capability?, confirm?}` → 202 `{publishId, stage}`.
3. Servidor (tarefa assíncrona por `publishId`, um job por vez, em memória): valida revisão (409) e catálogo (422, regra da 131) → pede **import** pela ponte existente (`requestActionImport`) e aguarda `applied`/`already-applied` → grava `action-publish-request.json` → aguarda `action-publish-response.json`. Estágios: `saving`(UI) → `importing` → `publishing` → `done`/`failed`/`needs_input`/`planned`. TTL 180 s por pedido, mesmo padrão `hasPendingBridgeRequest`.
4. Unity (`StudioProofActionPublishBridge`, novo arquivo; o monitor só chama): carrega a ação da `StudioActionLibrary` por `actionId`, confere revisão importada = pedida, recusa Play Mode/compilação, resolve campos (dados do pedido, senão receita existente com `source.actionId`), monta `PublishSource` (mesma lógica da janela: `UntilStop`, `Route`), roda `StudioActionPublisher.Plan`:
   - campos faltando → `needs_input` com sugestões (`studio_` + nome sem acento, modelo `at_slot` se há segmento goto de papel `approach`, senão `in_place`);
   - `noop` → `noop`; `rejected`/`blocked_manual_edit` → recusa com `Reason`;
   - primeira publicação (sem receita) e `confirm` falso → `planned` com `Diff`; receita existente → aplica direto;
   - `Apply` + `AssetDatabase.Refresh` → `published` com `activityId`, revisão e hash.
5. `GET /api/actions/:id/publish/:publishId` devolve o job. A UI mostra estágios, painel de primeira publicação (3 campos + diff + Confirmar) e, ao concluir, atualiza "publicada rev X" e recarrega a lista de não publicadas (152).

## Decisões
- **Nada novo em receita**: `StudioActionPublisher` e a janela existente ficam intactos (FR-008); o handler reaproveita `Plan/Apply` (tornar `internal` visível ao assembly já é o caso; `PublishSource` é `internal` no mesmo assembly Editor).
- **Pedidos serializados**: o job só inicia se nenhum outro pedido da ponte está pendente (409 "Unity ocupado"); import e publish nunca coexistem.
- **Idempotência**: import `already-applied` e publish `noop` são sucesso.
- **Sem estado persistente** no servidor: perder o job (reinício) deixa, no pior caso, ação importada e não publicada; repetir é seguro.
- Fora: salvar publica, agenda de NPC, Play Mode.

## Arquivos
- Servidor: `Tools/FreyjaStudioProof/server.mjs` (rota + job), novo `action-publish-state.js` (estágios, rótulos pt-BR, slug de ID, sugestão de modelo; puro e testado) + `action-publish-state.test.mjs`, teste de contrato do endpoint com respondedor falso da ponte.
- UI: `index.html` (botão e painel), `app.js` (fluxo), `styles.css`.
- Unity: `Editor/FreyjaStudioProof/StudioProofActionPublishBridge.cs` (+ `.meta`), chamada em `StudioProofApplicationMonitor.cs`, testes Edit Mode em `Editor/FreyjaStudioProof/Tests/`.
- Docs: `Tools/FreyjaStudioProof/README.md` (seção curta), esta pasta.

## Verificação
Node: `node --test` do Studio; Unity: Edit Mode dos testes novos + compilação/Console limpos; manual: `validacao-manual.md` A1–C2 (Unity real, Edit Mode). Comparar `activities.json`/`recipes.json` byte a byte nas falhas (SC-003).

## Riscos remanescentes
Dois pedidos encadeados podem deixar "importada, não publicada" (visível, repetível). Nome sem acento pode colidir com ID existente → `activity_id_in_use` mostrado no painel para escolher outro.
