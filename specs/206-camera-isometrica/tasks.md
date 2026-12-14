# Tarefas — câmera experimental

## Preparação
- [x] T001 Conferir projeto e cena ativos via MCP e dependências em `Freyja/Packages/manifest.json`.
## Explorar [US1]
- [x] T002 [US1] Implementar câmera reversível e acompanhamento em `Freyja/Assets/_Project/Scripts/Prototype/CaisCameraRig.cs` preservando diálogo e controles.
## Ajustar [US2]
- [x] T003 [US2] Integrar presets, parâmetros e cópia ao painel de `Freyja/Assets/_Project/Scripts/Debug/GameplayDebugPanel.cs`.
## Comparar [US3]
- [ ] T004 [US3] Validar compilação, Console, exploração e interação na cena `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`.
- [ ] T005 [US3] Comparar condições e registrar capturas, oclusões e recomendações em `specs/206-camera-isometrica/`.
## Conclusão
- [ ] T006 Registrar instruções, revisão independente e limitações em `specs/206-camera-isometrica/quickstart.md` e `tasks.md`.
- [x] T007 Integrar a versão experimental à `main` local para avaliação do usuário, conforme solicitado. A validação completa segue em T004 e T005.

Dependências: T002 → T003 → T004 → T005 → T006 → T007. O MVP é alternar a câmera e caminhar; a entrega completa inclui ajuste e comparação.

## Estado antes da recuperação do Editor

Implementação preliminar nos scripts do rig e painel; sem compilação ou validação de execução. Console antes da alteração: 12 erros existentes (incluindo metadados do UnityGLTF), compilação sem falha. Editor deixou de responder durante a saída do Play; amostra do processo mostra diálogo nativo sobre alteração de cena em disco, inacessível na automação. Não há capturas comparativas. Revisão independente encontrou cópia incorreta com câmera original; botão agora só habilita para câmera experimental, aguardando validação. `git diff --check` sem erros. Nenhuma tarefa de implementação é marcada concluída antes de verificação.

## Capturas na cópia isolada

O Editor original continuou inacessível. Uma cópia temporária com os scripts alterados compilou, abriu `Ilha_Principal` e entrou em Play Mode. A, B, C e o retorno à câmera original foram acionados pelo Unity Pipeline. Os PNGs vieram da Game View, a 1280 × 720, com o personagem no mesmo ponto do cais e o relógio da ilha fixado às 12h. A e B usam tamanho 8. C usa FOV de 20°, com distância 20 no preset e 45,37 na captura de escala equivalente. Em A e B, o telhado do cais esconde parte da área atrás dele. A comparação se limita a esse ponto e não verifica controles ou interações.
