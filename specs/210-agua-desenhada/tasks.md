# Tarefas — 210

- [X] T001 `CaisVisualProof` em todas as builds, preset aplicado ao iniciar, painel só em desenvolvimento.
- [X] T002 `CaisCameraRig` ortográfico em todas as builds e posicionamento imediato.
- [X] T003 Reescrever `IslandWater.shader` (profundidade, cor, cristas, espuma, luz).
- [X] T004 Criar `WaterLightReflections` e ajustar `IslandWaterMain.mat`.
- [X] T005 Capturas na praia e no cais às 12, 18 e 22 h; movimento entre quadros.
- [X] T006 Título e conversa em perspectiva, barcos, Console, custo de quadro.
- [X] T007 Compilação do código de jogador sem símbolos de desenvolvimento.
- [ ] T008 Avaliação do Bruno em movimento.
- [X] T009 Câmera de ombro automática em interiores (achado na verificação: o telhado escondia o jogador).

## Evidências (2026-12-15, Editor, M4 Pro)
- `evidencias/depois-praia-cais.jpg`: praia e cais às 12, 18 e 22 h. `evidencias/titulo-conversa-interior.jpg`: demais câmeras.
- Preset ativo ao abrir, sem F4. Título e conversa em perspectiva; a câmera volta à ortográfica ao fim.
- Interior testado em uma casa (387, -41): entrar e sair troca a câmera.
- Scripts compilados como build final (macOS, sem símbolos de desenvolvimento): preset presente, painel ausente. Nenhuma build completa foi executada.
- Console sem erros novos no Play Mode.
- Custo no cais, 1920×1080, média de 150 quadros: sem mar 4,8–6,1 ms; água antiga 5,2–5,3 ms; nova 6,6–7,1 ms (cerca de +1,4 ms).
- O terreno não aparece em `_CameraDepthNormalsTexture`; a inclinação da areia vem da profundidade.

## Limitações
- Ao ar livre, atrás de uma casa, o jogador ainda pode ficar escondido na câmera isométrica.
- Mina e demais interiores não foram percorridos.
