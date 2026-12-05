# Tarefas: spec 150

Marcar `[X]` com evidência ao concluir cada uma. US3 (bake por clip) fica fora até o autor decidir os clips.

## Fase 1 · Classificação e sonda (US1)

- [X] T001 `StudioRootHeightClassifier` (função pura: entrada raiz/quadril início-fim + nome; saída classe, perda em metros, texto do aviso) + testes Edit Mode (trio Sitting corrigido, Death01, Jump_Start, clip plano, limiar 4 cm / 50%). Evidência: código e `Tests/EditMode/StudioRootHeightClassifierTests.cs` escritos; compilação e Edit Mode pendentes no Unity (orquestrador). — Evidência: `StudioRootHeightClassifierTests` 9/9 no Unity (Edit Mode).
- [X] T002 `StudioClipHeightProbe`: mede `RootT.y` início/fim e quadril em 11 amostras com `applyRootMotion = false` (playable manual no Ivo), sempre destruindo grafo e objeto; teste Edit Mode em 2 clips conhecidos. Evidência: `StudioClipHeightProbe.cs` e `Tests/EditMode/StudioClipHeightProbeTests.cs` escritos; execução no Unity pendente. — Evidência: `StudioClipHeightProbeTests` 2/2 no Unity (Sitting_Enter 0,928→0,604 ok; Death01 perde-altura). Correção feita: `GetComponentInChildren<Animator>()` (o Animator do Ivo está num filho).
- [X] T003 `StudioClipHeightReport.Run` + item de menu: percorre UAL1/UAL2 e grava `Tools/FreyjaStudioProof/validacao-manual/altura-raiz-ual.{json,md}`; conferir contra a varredura de 05/12 (±1 cm) e que o trio Sitting corrigido aparece como `ok`. Evidência: `StudioClipHeightReport.cs` escrito; geração e conferência com a varredura pendentes no Unity. — Evidência: `StudioClipHeightReport.Run()`: processed=86, errors=[]; 69 ok · 12 perde-altura · 5 arco; trio Sitting e Fixing_Kneeling = ok; bate com a varredura de 05/12 (`validacao-manual/altura-raiz-ual.{json,md}`).

## Fase 2 · Aviso no catálogo e no Studio (US2)

- [X] T004 `StudioProofSourceCatalog.Item`: campos opcionais `heightClass` e `heightWarning`; `StudioProofExporter` roda a sonda após o preparo do clip (try/catch, nunca derruba o preparo) e grava os campos; catálogos antigos continuam válidos. Evidência: `ApplyRootHeightWarning` no exportador e 2 campos no `Item`; compilação pendente no Unity. — Evidência: compila; `source-catalog.json` do Studio traz `heightClass`/`heightWarning` para Death01 ("perde ~80 cm de altura; o personagem pula nos cortes"); Idle_Loop sem aviso; `state` continua ready.
- [X] T005 `animation-catalog-state.js`: repassa `warning` e `heightClass`; `animation-picker.js` + CSS exibem o aviso junto ao clip sem alterar estado nem seleção; testes Node (repasse, exibição, ausência de aviso em clip ok). Evidência: `node --test` 499/499 (494 + 5 novos em `animation-catalog-state.test.mjs` e `animation-picker.test.mjs`). — Evidência: `node --test` 499/499 (+5): repasse do aviso, exibição escapada, ausência em clip ok.
- [X] T006 Prova de ponta a ponta: preparar `Death01` (aviso visível no seletor do Composer) e conferir que `Idle_Loop` e o trio Sitting não mostram aviso; `previewHash` dos clips sem aviso inalterado. — Evidência: Death01 preparado: aviso no catálogo do Studio; Idle_Loop e trio Sitting sem aviso; `previewHash` mudou só em Sitting_Enter/Exit (149). Exibição no seletor coberta por teste Node; conferência visual no Studio depende de reconstruir o Docker.

## Fase 3 · Evidência

- [X] T007 `node --test` sem regressão; Edit Mode verde; Console do Unity sem erros novos; `report.md` (relatório dos 86 clips, o que mudou, limitações) e seção 150 no plano de testes manuais (inclui a decisão dos clips da US3). — Evidência: `node --test` 499/499; Edit Mode do assembly `Freyja.StudioProof.EditModeTests` 221/221; Console só com os avisos antigos do UnityGLTF; `report.md` e plano manual atualizados.

## Fase 4 · Integração

- [ ] T008 Após aceite: integrar à `main` (depende da 149, 143 e 145); preservar alterações locais de outras entregas.
