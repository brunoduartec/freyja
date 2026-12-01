# Tasks: Velocidade, trecho e transição de segmento

**Input**: `specs/118-segment-timing/`. **Status**: planejado; não iniciar sem autorização, sem a 114 aceita e sem um caso real que precise.

## Phase 1: Setup e gates

- [X] T001 Confirmar 114 (e 115, para o relatório) aceitas; registrar o caso real que motiva a entrega em `quickstart.md`. Evidência: `quickstart.md` criado; 114 implementada com relatório e autorização do usuário; caso real a6d89b19 (Interact 2 s, FishingThrow01 1,3 s) registrado.
- [X] T002 Criar `Freyja/Assets/_Project/Studio/Actions/timing-capabilities.json` com tudo desabilitado e o formato de evidência. Evidência: arquivo + `.meta` criados; `speed`, `trim`, `crossfade` com `enabled: false`; rigSignature do rig de autoria.

## Phase 2: Foundational — v5 e tempo efetivo

- [X] T003 [P] Testes Node de conversão efetivo↔clip, duração com sobreposição, fronteira lógica, evento fora do trecho, evento na janela de crossfade, velocidade/trecho inválidos (módulos de tempo + `server.test.mjs`). Evidência: `action-timing-state.test.mjs` 13/13; `action-lifecycle-state.test.mjs` +1 (v5); `server.test.mjs` +7 (v5). Ordem: o módulo de tempo foi escrito antes dos testes (decisão fora do plano, registrada no relatório).
- [X] T004 Implementar v5 nas funções puras de tempo/ciclo/eventos. Evidência: `action-lifecycle-state.js` normaliza v5 via `normalizeTimingDocument`; `lifecycleDocumentOf` leva trecho e velocidade; teste v5 do ciclo com velocidade 2 e trecho.
- [X] T005 Implementar validação v5 e leitura de capacidades em `server.mjs`; recusa `unsupported_timing_capability`. Evidência: `readTimingCapabilities`/`requireTimingCapability`, código no JSON de erro; `npm test` 171/171.

## Phase 3: US1 — Velocidade e trecho (P1)

- [X] T006 [US1] Velocidade e in/out no inspetor da timeline da 117 e na lista lateral (`app.js`, `index.html`, `styles.css`, `action-timeline.js`): largura do bloco = duração efetiva; conversão explícita para v5 com prévia dos eventos; check de navegador `ui-segment-timing.check.mjs` em `/avancado`. Evidência: `ui-segment-timing.check.mjs` 10/10 em `/avancado` (conversão com prévia dos eventos, velocidade 2 → total 3,133 s, trecho 0,2 s → 2,933 s, bloco com 1,100 s, velocidade 5 recusada com mensagem, prévia com tempo máximo 2,933 s, salvar recusado com "Velocidade ou trecho não aprovados", DELETE da fixture). Achado e corrigido nesta verificação: `server.mjs` não listava `action-timing-state.js` na allowlist estática e a página não carregava.
- [X] T007 [US1] Preview com `timeScale`/tempo inicial por segmento em `preview-scene.js`. Evidência: `setSequenceTiming` (tempo do clip = clipIn + t·speed; durações efetivas); prévia com tempo máximo 2,933 s no check; a amostragem da mão (T010) confirma o mapeamento nos instantes do `Interact` (0 mm).
- [X] T008 [P] [US1] Testes Edit Mode do importador v5 e Play Mode `StudioActionTimingTests.cs` (fronteiras ≤ 1 quadro, eventos no mesmo quadro do clip, root motion com speed ≠ 1). Evidência: Edit Mode `StudioProofTimingImporterTests` 8/8 (recusa por capacidade, geração/rig, velocidade fora de faixa, duração, crossfade, nada gravado em recusa); Play Mode `StudioActionTimingTests` 3/3 (velocidade 2: erro 0,5 ms; trecho 0,3 s: erro 0,2 ms; attach/detach em tempo de clip: 0,3 ms e 0,2 ms; tolerância 1/30 s). Root motion com speed ≠ 1: não aplicável, porque o root motion fica desligado durante a ação.
- [X] T009 [US1] Importador e runtime (`StudioAction.cs`, `StudioProofActionImporter.cs`, `NpcAnimatorBindings.cs`). Evidência: runtime aplica `SetSpeed` e `clipIn + t·speed`; importador valida v5, checa capacidade por geração e rig (espelha a API) e recusa crossfade; Edit Mode 158/158 e Play Mode 39/39, sem regressão (daf184c e commit seguinte). Importação real (Apply) não testada: o teste cobre Prepare e recusa sem escrita.
- [X] T010 [US1] Gate velocidade: comparação preview × Unity; registrar evidência e habilitar `speed` no arquivo de capacidades. Critério relativo (decisão do usuário, 01/12/2026): acréscimo de erro ≤ 2 mm e ≤ 0,5° contra o caso base (velocidade 1, sem trecho, mesmo ponto do clip), fronteira ≤ 1 quadro, e erro absoluto ≤ 5 mm e ≤ 1° onde o base também cabe. Evidência: 5 instantes do Interact a 2× com acréscimo 0,000 mm e 0,000°; fronteira 0,033 ms; `speed` habilitado com evidência no arquivo. Limitação registrada: preview de FishingThrow01 desvia 8,4 mm/1,4° do Unity, independente de velocidade e trecho. Números em `/tmp/freyja-evidence/118-gate-result.json`.
- [X] T011 [US1] Gate trecho: idem para `trim`. Evidência: 5 instantes do caso trim (saída com início em 0,2 s) com acréscimo máximo 0,000 mm e 0,001°; fronteira 0,033 ms; `trim` habilitado com evidência no arquivo. Mesma limitação do FishingThrow01 registrada.

## Phase 4: US2 — Crossfade (P2)

- [ ] T012 [US2] Preview com pesos de mistura e runtime com `AnimationMixerPlayable` de dois inputs; testes Play Mode no meio da janela. Adiado para o backlog por decisão do usuário (01/12). Escopo em `specs/backlog/action-composer/backlog-crossfade.md`.
- [ ] T013 [US2] Gate crossfade: comparação com capturas; habilitar só se dentro da tolerância, senão registrar recusa e manter desabilitado. Adiado para o backlog por decisão do usuário (01/12). `crossfade` segue desligado e recusado pela API e pelo importador.

## Phase 5: Polish

- [X] T014 Build Player, regressão v1–v4, schema MCP aceita v5 (smoke `mcp-actions.smoke.mjs`), checks `ui-*.check.mjs` em `/avancado`, README, `git diff --check`, `report.md` com "Para o plano de testes manuais". Evidência (fechamento 01/12/2026): `npm test` 171/171; Unity Edit Mode 158/158; Unity Play Mode 39/39; `ui-action-timeline` 18/18, `ui-action-lifecycle` 16/16, `ui-action-prop-preview` 22/22, `ui-action-prop-events` 13/13, `ui-workspaces` 32/32, `ui-shell` 17/17, `ui-segment-timing` 14/14 (salva v5, reabre, exporta, importa pela ponte do Unity: applied); smoke MCP 12/12; Build Player macOS Succeeded (0 erros, 349 avisos) antes da última rodada de servidor/UI. README atualizado. `git diff --check` limpo exceto espaço no fim de `userData:` nos `.meta` gerados pelo Unity. Crossfade adiado (T012/T013 fora desta entrega).
