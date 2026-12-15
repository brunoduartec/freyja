# Tarefas — prova visual no cais

## Preparação
- [X] T001 Confirmar projectPath do Editor, cena ativa `Ilha_Principal` e Console base (erros/avisos anteriores).
- [X] T002 Confirmar câmera principal, `PrototypeDepth`, `RetroVisualComparison` e tecla livre para o painel (F4).

## Shader
- [X] T003 [P] Criar `CaisVisualProof.shader` com passe de AO sobre `_CameraDepthNormalsTexture`, perspectiva e ortográfica.
- [X] T004 Passe de desfoque bilateral do AO e composição multiplicativa.
- [X] T005 Passes de bloom: extração com limiar/knee, desfoque separável e composição aditiva.

## Componente
- [X] T006 Criar `CaisVisualProof.cs`: instalação por RuntimeInitialize, `Mode`, `CommandBuffer` em `BeforeImageEffects`, ciclo de vida e liberação dos RTs.
- [X] T007 Integrar o AO com parâmetros e qualidade.
- [X] T008 Integrar o bloom com parâmetros.
- [X] T009 Painel IMGUI F4: modos, sliders, copiar valores, restrito ao desenvolvimento.
- [X] T010 Medição de custo de quadro por modo.

## Verificação
- [X] T011 Compilar e ler Console (zero erros novos).
- [X] T012 Play Mode: alternar as quatro combinações; Off idêntico ao original.
- [X] T013 Trocar câmera (perspectiva→ortográfica) e repetir Play Mode (dois ciclos): sem erro. Redimensionar a janela não foi exercitado.
- [X] T014 Conferir câmera experimental ortográfica e perspectiva; registrar limitações.
- [X] T015 Capturas diurnas (4 combinações) no mesmo ponto do cais.
- [X] T016 Capturas noturnas (4 combinações).
- [X] T017 Registrar custo de quadro, máquina e resolução (inconclusivo: Editor a ~27 fps; ver validacao.md).
- [ ] T018 Validador independente revisa diff e capturas.

## Encerramento
- [X] T019 Confirmar `git diff` sem alterações em `Packages/` e na cena.
- [X] T020 Escrever `validacao.md` com evidências, limitações e recomendação; atualizar esta lista.

## Emenda — outros efeitos (2026-12-15)
- [X] T021 Shader: passes de vinheta + correção de cor, névoa, contorno, redução e composição de profundidade de campo.
- [X] T022 Refatorar o componente: efeitos como marcadores combináveis (`Effects`), pipeline em etapas com ping-pong entre buffers.
- [X] T023 Painel F4: caixa por efeito com seus parâmetros; "Tudo ligado/desligado"; "Só o efeito".
- [X] T024 Verificar cada efeito sozinho e todos juntos em Play Mode; buffer removido ao desligar.
- [ ] T025 Validador independente revisar o diff e as capturas `fx-*.png` (junto com T018).

## Ajuste do preset Rue Valley (2026-12-15)
- [X] T026 Acender os lampiões com a hora fixada no F4 (`VisualHour`).
- [X] T027 Criar Tom nítido, Nitidez e Luz dos personagens; neutralizar véu e grão no preset.
- [X] T028 Capturar dia, entardecer e noite; conferir reversão e Console.
- [ ] T029 Avaliação do Bruno em movimento, interiores e mina.
