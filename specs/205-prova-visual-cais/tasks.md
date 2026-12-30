# Tarefas — prova visual no cais

## Preparação
- [ ] T001 Confirmar projeto, cena, câmera de gameplay e trecho do cais em `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`; capturar o visual atual nas três horas em `specs/205-prova-visual-cais/evidencias/antes/`.

## Fundação (bloqueia o resto)
- [ ] T002 Criar `RenderLab.cs`, `RenderLabLayer.cs` e `RenderLabPreset.cs` em `Freyja/Assets/_Project/Scripts/Rendering/RenderLab/`, com cadeia ordenada de passes, `ProfilerMarker` por camada e ligação à hora de `CoastalDayNight`.
- [ ] T003 Migrar o filtro "memória em fita" de `RetroVisualComparison` para a camada inicial do `RenderLab`, preservando shader e valores; preset A em `Settings/RenderLab/A_atual.asset`.
- [ ] T004 Conferir que o preset A reproduz o visual atual comparando com as capturas de T001.

## US1 — Comparar no laboratório

Aceite independente: quadros dos presets A, B, C e C+ às 9h, 17h30 e 21h no mesmo enquadramento, mais uma captura por camada.

- [ ] T005 [US1] Painel F4 `RenderLabPanel.cs`: ligar e desligar camadas, parâmetros ao vivo, comparação original e processado, visualização de profundidade, normais, AO, contorno e máscaras, captura por etapa, salvar preset e custo por camada.
- [ ] T006 [US1] Máscaras por categoria: `RenderLabMasks.cs` e shader de máscara; marcar protagonista, interlocutor, pista e cenário do trecho.
- [ ] T007 [P] [US1] Camada 07 color grading: LUTs de 32 px por fase do dia em `Settings/RenderLab/LUTs/`, misturadas pela hora, sem usar o azul reservado #2E5FB8.
- [ ] T008 [P] [US1] Camada 01 luz estilizada: shader em rampa de 3 faixas com sombra tingida e contorno quente em `Shaders/Stylized/`, aplicado em cópias dos materiais do galpão, de uma casa, do protagonista e do interlocutor em `Materials/RenderLab/`.
- [ ] T009 [P] [US1] Camada 02 ambient occlusion por profundidade e normais, puxada para o violeta da sombra.
- [ ] T010 [P] [US1] Camada 06 névoa costeira por profundidade, com cor e densidade por hora.
- [ ] T011 [P] [US1] Camada 08 composição final: bloom leve, grão fixo atual, vinheta e profundidade de campo só no quadro de diálogo.
- [ ] T012 [P] [US1] Camada 03 contornos por profundidade e normais, cor derivada do objeto e intensidade por máscara.
- [ ] T013 [P] [US1] Camada 04 pintura: Kuwahara leve e máscara de pincelada, protegendo rostos, pistas e interface.
- [ ] T014 [P] [US1] Camada 05 halftone e hachura só nas faixas escuras, desligada por padrão.
- [ ] T015 [US1] Presets B, C, C+ e perfis de dia, entardecer e noite em `Settings/RenderLab/`; preset de teste de possessão acionável só pelo painel (RF-005).
- [ ] T016 [US1] Capturar os doze quadros e as capturas por camada em `specs/205-prova-visual-cais/evidencias/`.

## US2 — Avaliar em jogo

Aceite independente: caminhada e diálogo gravados por preset, com rosto, pista e interface legíveis.

- [ ] T017 [US2] Gravar caminhada no cais e diálogo próximo por preset e registrar legibilidade e cintilação em `specs/205-prova-visual-cais/evidencias/avaliacao.md`.

## Finalização
- [ ] T018 Medir custo por camada e por preset no Profiler, conferir passes no Frame Debugger e registrar em `evidencias/avaliacao.md`.
- [ ] T019 Conferir compilação e Console e registrar resultado neste arquivo.
- [ ] T020 Entregar a comparação ao Bruno e aguardar a escolha das camadas antes de qualquer integração à `main`.

Dependências: T001 → T002 → T003 → T004 → T005 e T006 → T007 a T014 (paralelas, cada uma em seu shader) → T015 → T016 e T017 → T018 → T019 → T020.
