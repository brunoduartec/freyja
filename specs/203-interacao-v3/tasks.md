# Tarefas — 203

Revisadas em 15/12/2026. T2–T7 já têm a migração feita no commit `6ecbdeaa`; cada uma só se fecha com a verificação em jogo indicada.

- [ ] T1 Spec aprovada; 202 integrada (revalidada em 15/12); conferir `projectPath` do Unity
- [ ] T2 Diálogo: migrado. Falta conversar com Nuno, Luana e Ivo pela câmera real e por input (com a conversa em coluna da 215) e ver cada um voltar à rotina
- [ ] T3 Coletáveis: movidos, ids preservados. Falta andar até cada um e confirmar acesso, fora de lote e de muro
- [ ] T4 Coleta dos três por input, com o inventário incrementando
- [ ] T5 Calendário: religado. Falta abrir e conferir em jogo
- [ ] T6 Gaivotas: 3 sobrevoos já sobre a enseada da v3. Falta ver em jogo
- [ ] T7 Testes: 37/41 passam, 0 falham, 4 ignorados. Repetir com a 202 validada e registrar a decisão sobre os ignorados
- [ ] T8 Varredura por `SerializedObject`: nenhuma referência dos 4 sistemas aponta para `Island023` ou raízes antigas
- [ ] T9 Console sem erro novo; registrar e fazer o commit local

## Progresso e evidências

- Na cópia isolada `/tmp/Freyja203Unity`, o Editor 6000.3.25f1 abriu a cena principal e salvou a migração. Diálogos e hosts já referenciavam as instâncias v3; o controlador único foi transferido para a integração v3, mantendo o relógio e o fileID na cena entregue. Calendário foi religado. Os IDs e objetos dos coletáveis foram preservados.
- Com o `NavMeshData` da v3 carregado no Editor, `NavMesh.SamplePosition` encontrou posições para os três itens: `(364.13, 1.51, -59.95)`, `(367.50, 2.05, -42.80)` e `(403.19, 7.14, 5.58)`. Isso não comprova acesso em jogo nem ausência de colisão com lotes.
- A primeira execução Play Mode isolada foi interrompida após três minutos sem relatório; registrou `Burst internal compiler error: UnauthorizedAccessException` em `Temp/Burst`. O diretório temporário afetado não tinha permissão de execução para o dono. Na execução seguinte, com compilação Burst desativada, [o relatório](evidencias/testes.xml) registra 41 casos: 37 aprovados, nenhum reprovado e quatro ignorados por defeito conhecido de limpeza de slot, registrado na spec 132. Isso não comprova Console limpo.
- [Smoke em Play Mode](evidencias/smoke.xml), com [instrumentação](evidencias/smoke.cs.txt), passou: chamadas diretas abriram e fecharam as três conversas, verificaram âncoras v3, saudações não vazias e criação do enquadramento; os três IDs foram coletados e as quantidades incrementadas. Esse teste ignora mensagens de log e não exercita input, leitura visual, acesso físico aos itens ou retomada real das três rotinas.
- Permanecem pendentes a validação pela câmera real e pelo input, o acesso físico aos coletáveis, calendário e gaivotas, a varredura de referências, os quatro casos ignorados e o Console. A spec 202 mantém validações abertas. Para a 204, preservar as raízes independentes dos coletáveis e das gaivotas, já posicionadas na v3, e o driver transferido à integração v3; a remoção de raízes antigas não foi feita aqui.
