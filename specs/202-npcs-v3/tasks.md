# Tarefas — NPCs e rotinas na ilha v3

## Preparação
- [X] T001 Registrar aprovação, locais dos visitantes e cisterna em `specs/202-npcs-v3/spec.md`; incorporar a branch 201, ainda com validação aberta.
- [X] T002 Inventariar referências das NPCs, rede, registry, relógio, prefabs e objetos em `specs/202-npcs-v3/research.md`. Evidência: inventário no Editor registrado na pesquisa.

## US1 — NPCs e rotinas v3
- [ ] T003 [US1] Instanciar 15 NPCs e Bento nos locais aprovados em `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`, sem alterar prefabs ou agendas.
- [ ] T004 [US1] Configurar rede, registry, provider e relógio nas instâncias da cena e remover instâncias antigas em `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`.
- [ ] T005 [US1] Garantir resolução de casa correta por NPC e acesso aos objetos de atividade na cena e scripts em `Freyja/Assets/_Project/`.
- [ ] T006 [US1] Verificar dia de 24 horas em Play Mode, registrando eventos e posições em `specs/202-npcs-v3/evidencias/dia.json`.
- [ ] T007 [US1] Verificar Ivo na cisterna, entrega em casa, bancos e pontos da 201; registrar evidência em `specs/202-npcs-v3/evidencias/`.

## Finalização
- [ ] T008 Conferir Console, compilação, câmera de jogo e ausência de diff de agendas e prefabs; registrar em `specs/202-npcs-v3/tasks.md`.
- [ ] T009 Revalidar 201 e 202, revisar diff e integrar à `main` somente após validação, registrando resultado em `specs/202-npcs-v3/tasks.md`.

Sequência T001→T002→T003→T004→T005→T006→T007→T008→T009; sem alterações simultâneas na cena.

## Evidência parcial da implementação

As 15 instâncias e Bento foram movidos para `Moradores`, com referências da v3 e destinos por personagem; as instâncias existentes preservam referências e overrides. Onze já são ligadas a prefabs; as quatro de Elenco045 e Bento são objetos de cena com modelos FBX. Isto diverge da recriação por prefab pedida e T003–T004 permanecem abertas para revisão. Agendas e prefabs sem diff.

Ivo concluiu a coleta e entrega em casa com o relógio pausado às 10h30: [eventos](evidencias/ivo-playmode.json). Helena e Luana sentaram no banco com relógio ajustado às 11h06: [eventos](evidencias/bancos-playmode.json), [câmera de gameplay](evidencias/bancos-game.png). A imagem foi enquadrada posicionando temporariamente o jogador. Rotas focadas antes/depois em [caminhos](evidencias/caminhos-focados.json).

Joaquim continua sem caminho completo da ilhota. Os bancos de areia da travessia são visuais e não possuem colliders; não foi adicionada ligação que atravesse água. A execução de 24 horas e monitoramento contínuo não foram feitos; não há `dia.json`. A coleta ainda requer revisão visual e T005–T007 permanecem abertas. Compilação direcionada sem erros; Console inclui erros de metadados UnityGLTF e dois erros gerados pelo teste exploratório com destino não amostrado. Editor em Edit Mode.

Revisão independente: 15 controladores referenciam provider e registry v3, e os 30 pontos serializados pertencem à rede correta. Evidências de Ivo não identificam o ponto concreto de `home` nem comprovam visualmente a entrega. A travessia de Joaquim continua parcial; não foi identificada uma correção física segura sem desenhar e validar o acesso. Console atual: zero erros e dois avisos; histórico contém os erros descritos acima. Nenhum novo Play Mode foi executado nesta revisão.
