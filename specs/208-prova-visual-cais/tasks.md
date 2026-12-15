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
