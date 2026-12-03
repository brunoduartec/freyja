# Tarefas: ajustes de cenário e colisão

## Preparação

- [x] T001 Preparar plano e critérios em `specs/139-ajustes-fisica-cenario/plan.md` e `quickstart.md`.
- [x] T002 Identificar estado do Editor, objetos e controladores em `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`, preservando alterações alheias.

## História 1 — poço e bancos

- [x] T003 [US1] Corrigir escala, posição e colisões dos objetos afetados em `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity` ou seus prefabs existentes.
- [ ] T004 [US1] Verificar apoio, proporção e aproximação aos objetos em Play Mode conforme `specs/139-ajustes-fisica-cenario/quickstart.md`.

## História 2 — cais

- [x] T005 [US2] Diagnosticar e corrigir apoio no cais e transições em `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity` ou ativos pertinentes.
- [ ] T006 [US2] Percorrer o cais em Play Mode, observando lateralmente e com câmera real conforme `specs/139-ajustes-fisica-cenario/quickstart.md`.

## História 3 — personagens

- [x] T007 [US3] Corrigir sobreposição de personagens sem impedir locomoção ou diálogo em `Freyja/Assets/_Project/`.
- [ ] T008 [US3] Verificar encontros e diálogo em Play Mode conforme `specs/139-ajustes-fisica-cenario/quickstart.md`.

## Finalização

- [ ] T009 Verificar compilação, Console e alterações; registrar evidências e limitações em `specs/139-ajustes-fisica-cenario/tasks.md`.
- [ ] T010 Integrar entrega concluída e validada à `main`, preservando trabalho local e verificando o resultado.

## Dependências

T002 precede as três histórias; T003, T005 e T007 exigem coordenação por compartilharem cena e sistemas. Cada história é verificada independentemente antes de T009 e T010.

## Evidências e pendências (2026-12-02)

- Cena e código alterados: `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity` e `Freyja/Assets/_Project/Scripts/Prototype/IslandWaypointWalker.cs`. O poço foi ampliado, os bancos alinhados ao solo, as colisões ajustadas e o visual do protagonista aproximado do ponto de apoio físico.
- No Editor, Play Mode confirmou bloqueio pelos quatro lados do poço e dos bancos, aproximações e cruzamento de personagens, diálogo com Nuno, apoio visual no convés, praça e uma escada, além de passagem lateral do cais ao terreno. Capturas: `cais-apoio.png`, `poco-praca.png`, `banco-oeste.png`, `banco-leste.png`.
- `SmartObjectDemoTests`: 3/3 passaram antes da última proteção de agente nulo e da inclinação dos bancos. A repetição posterior permaneceu em execução por mais de dois minutos e o cancelamento não respondeu. Compilação solicitada sem falhas.
- Pendente: repetir testes após alterações finais; conferir uso dos bancos inclinados, todas as bordas e emendas do cais e passagem estreita congestionada; então verificar Console e integrar à main. Não declarar validação completa antes dessas verificações.
