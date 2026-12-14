# Tarefas — 203

- [ ] T1 Spec aprovada; 202 integrada; conferir `projectPath` do Unity
- [ ] T2 Religar `IslandDialogue` (nuno, luana, ivo, rotinas pausadas) às NPCs da v3 e testar uma conversa com cada uma
- [ ] T3 Mover os 3 coletáveis para o cais, o largo e a praia da v3, mantendo ids; checar que ficam no NavMesh e fora de lotes
- [ ] T4 Religar `IslandInventory.pickups` e conferir a coleta dos três
- [ ] T5 Religar `PlayerInteractionPrompt.calendar` ao relógio das rotinas da v3
- [ ] T6 Recriar as 3 gaivotas sobre a enseada da v3
- [ ] T7 Ajustar os 6 conjuntos de testes de Play Mode das NPCs para a v3 e rodá-los; salvar `evidencias/testes.xml`
- [ ] T8 Varredura por `SerializedObject`: nenhuma referência dos 4 sistemas aponta para `Island023` ou raízes antigas
- [ ] T9 Console limpo; registrar e fazer o commit local

## Progresso e evidências

- Na cópia isolada `/tmp/Freyja203Unity`, o Editor 6000.3.25f1 abriu a cena principal e salvou a migração. Diálogos e hosts já referenciavam as instâncias v3; o controlador único foi transferido para a integração v3, mantendo o relógio e o fileID na cena entregue. Calendário foi religado. Os IDs e objetos dos coletáveis foram preservados.
- Com o `NavMeshData` da v3 carregado no Editor, `NavMesh.SamplePosition` encontrou posições para os três itens: `(364.13, 1.51, -59.95)`, `(367.50, 2.05, -42.80)` e `(403.19, 7.14, 5.58)`. Isso não comprova acesso em jogo nem ausência de colisão com lotes.
- A primeira execução Play Mode isolada foi interrompida após três minutos sem relatório; registrou `Burst internal compiler error: UnauthorizedAccessException` em `Temp/Burst`. O diretório temporário afetado não tinha permissão de execução para o dono. Na execução seguinte, com compilação Burst desativada, [o relatório](evidencias/testes.xml) registra 41 casos: 37 aprovados, nenhum reprovado e quatro ignorados por defeito conhecido de limpeza de slot, registrado na spec 132. Isso não comprova Console limpo.
- [Smoke em Play Mode](evidencias/smoke.xml), com [instrumentação](evidencias/smoke.cs.txt), passou: chamadas diretas abriram e fecharam as três conversas, verificaram âncoras v3, saudações não vazias e criação do enquadramento; os três IDs foram coletados e as quantidades incrementadas. Esse teste ignora mensagens de log e não exercita input, leitura visual, acesso físico aos itens ou retomada real das três rotinas.
- Permanecem pendentes a validação pela câmera real e pelo input, o acesso físico aos coletáveis, calendário e gaivotas, a varredura de referências, os quatro casos ignorados e o Console. A spec 202 mantém validações abertas. Para a 204, preservar as raízes independentes dos coletáveis e das gaivotas, já posicionadas na v3, e o driver transferido à integração v3; a remoção de raízes antigas não foi feita aqui.
