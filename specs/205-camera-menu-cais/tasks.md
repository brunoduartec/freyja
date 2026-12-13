# Tarefas — câmera do menu no cais v3

## Preparação
- [X] T001 Confirmar projeto, cena, estado e câmera do menu em `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`.

## US1 — Cais e barco no menu

Aceite independente: menu em duas proporções mostra cais e barco, sem prejudicar texto e transição.

- [X] T002 [US1] Ajustar enquadramento do menu na cena ou em seu controlador em `Freyja/Assets/_Project/`.
- [X] T003 [US1] Capturar visão real do menu em duas proporções em `specs/205-camera-menu-cais/evidencias/`.
- [ ] T004 [US1] Verificar opções e transição de Novo jogo em Play Mode e registrar em `specs/205-camera-menu-cais/evidencias/`.

## Finalização
- [ ] T005 Conferir compilação e Console e registrar resultado em `specs/205-camera-menu-cais/tasks.md`.
- [ ] T006 Revisar alterações e integrar a entrega validada à main, conforme `AGENTS.md`.

Dependências: T001 → T002 → T003 e T004 → T005 → T006. Entrega única, sem fases paralelas que alterem a cena.

Evidências: `menu-16x9.png` e `menu-4x3.png` mostram o cais e barco. Compilação sem erros. A transição foi exercitada pelo método acionado por Novo jogo, mas o clique real e as demais opções não foram verificados; T004 permanece aberta. Console registrou erros de metadados preexistentes do pacote UnityGLTF e um erro de índice durante limpeza da proporção de teste; T005 permanece aberta. Cena e proporção restauradas.
