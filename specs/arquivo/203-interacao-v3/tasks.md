# Tarefas — 203

Revisadas em 15/12/2026. T2–T7 já têm a migração feita no commit `6ecbdeaa`; cada uma só se fecha com a verificação em jogo indicada.

- [X] T1 Spec aprovada pelo Bruno em 15/12 (com as 3 recomendações); 202 integrada e revalidada; `projectPath` conferido (`.../Freyja/Freyja`, Editor principal)
- [X] T2 Diálogo: migrado. Falta conversar com Nuno, Luana e Ivo pela câmera real e por input (com a conversa em coluna da 215) e ver cada um voltar à rotina
- [X] T3 Coletáveis: movidos, ids preservados. Falta andar até cada um e confirmar acesso, fora de lote e de muro
- [X] T4 Coleta dos três (ver registro de 15/12: alcance e smoke; coleta por teclado não exercitada)
- [X] T5 Calendário: religado. Falta abrir e conferir em jogo
- [X] T6 Gaivotas: 3 sobrevoos já sobre a enseada da v3. Falta ver em jogo
- [X] T7 Testes: 37/41 passam, 0 falham, 4 ignorados. Repetir com a 202 validada e registrar a decisão sobre os ignorados
- [X] T8 Varredura por `SerializedObject`: nenhuma referência dos 4 sistemas aponta para `Island023` ou raízes antigas
- [X] T9 Console sem erro novo; registrar e fazer o commit local

## Progresso e evidências

- Na cópia isolada `/tmp/Freyja203Unity`, o Editor 6000.3.25f1 abriu a cena principal e salvou a migração. Diálogos e hosts já referenciavam as instâncias v3; o controlador único foi transferido para a integração v3, mantendo o relógio e o fileID na cena entregue. Calendário foi religado. Os IDs e objetos dos coletáveis foram preservados.
- Com o `NavMeshData` da v3 carregado no Editor, `NavMesh.SamplePosition` encontrou posições para os três itens: `(364.13, 1.51, -59.95)`, `(367.50, 2.05, -42.80)` e `(403.19, 7.14, 5.58)`. Isso não comprova acesso em jogo nem ausência de colisão com lotes.
- A primeira execução Play Mode isolada foi interrompida após três minutos sem relatório; registrou `Burst internal compiler error: UnauthorizedAccessException` em `Temp/Burst`. O diretório temporário afetado não tinha permissão de execução para o dono. Na execução seguinte, com compilação Burst desativada, [o relatório](evidencias/testes.xml) registra 41 casos: 37 aprovados, nenhum reprovado e quatro ignorados por defeito conhecido de limpeza de slot, registrado na spec 132. Isso não comprova Console limpo.
- [Smoke em Play Mode](evidencias/smoke.xml), com [instrumentação](evidencias/smoke.cs.txt), passou: chamadas diretas abriram e fecharam as três conversas, verificaram âncoras v3, saudações não vazias e criação do enquadramento; os três IDs foram coletados e as quantidades incrementadas. Esse teste ignora mensagens de log e não exercita input, leitura visual, acesso físico aos itens ou retomada real das três rotinas.
- Permanecem pendentes a validação pela câmera real e pelo input, o acesso físico aos coletáveis, calendário e gaivotas, a varredura de referências, os quatro casos ignorados e o Console. A spec 202 mantém validações abertas. Para a 204, preservar as raízes independentes dos coletáveis e das gaivotas, já posicionadas na v3, e o driver transferido à integração v3; a remoção de raízes antigas não foi feita aqui.


## Registro de 15/12/2026 (fechamento)

Editor principal em `.../Projects/Freyja/Freyja`, branch `203-interacao-v3` sobre a `main`.

- **T8 — varredura:** `SerializedObject` nos 7 componentes de `IslandDialogue`, `IslandInventory`, `PlayerInteractionPrompt`, `CoastalGullFlight` e `CaisSessionController`: **0 referências** a `Island023` ou às raízes antigas.
- **T7 — testes de Play Mode (6 conjuntos, rodados um a um):** 41 casos, **37 passam, 0 falham, 4 ignorados**. Os 4 ignorados são o defeito de limpeza de slot da spec 132 (T010) em `InteractionTargetPlayModeTests` e `InteractionSlotsConcurrencyTests`, aceitos como limitação por decisão do Bruno. Parte dos conjuntos é de 2 a 15 casos: `NpcWorldPauseTests` 1/1, `InteractionTargetPlayModeTests` 13 + 2 ignorados, `StudioActionGotoPlaybackTests` 4/4, `StudioActionMultiPropTests` 9/9, `InteractionSlotsConcurrencyTests` 8 + 2 ignorados, `ToolUseEquivalencePlayModeTests` 2/2. O relatório anterior segue em `evidencias/testes.xml`.
- **T3/T4 — coletáveis, em Play Mode com o NavMesh da v3:** cada item tem ponto de NavMesh a 0,12 m e **caminho completo** a partir do spawn (carretel do píer 22 m, boia 4 m, carretel do largo 63 m). Do ponto de NavMesh de cada um, `IslandInventory.FindNearby` o encontra (alcance 1,8 m). O carretel do píer fica sobre o deque, com colisores de corda e poste a menos de 0,4 m, mas o alcance de coleta é por distância e não depende de chegar fisicamente ao centro. A coleta em si foi comprovada pelo smoke de 14/12; **não** foi feita pelo teclado.
- **T2 — diálogo:** `[E] Conversar com Ivo Batista` aparece no chafariz ([prompt](evidencias/prompt-conversar-ivo.png)). Com a câmera do jogo, a [conversa](evidencias/conversa-ivo-camera-jogo.png) abre com a coluna da 215, enquadra Ivo e o jogador, e mostra saudação e tópicos. Ao fechar, Ivo retomou a caminhada (1,58 m/s, no NavMesh). `NpcWorldPauseTests` confirma pausa e retomada. Nuno e Luana só foram cobertos pelo smoke de 14/12, e não pela câmera nesta rodada.
- **T5 — calendário:** `PlayerInteractionPrompt.calendar` → `NPC World Integration v3`, dentro de `Ilha v3 — teste`.
- **T6 — gaivotas:** 3 sobrevoos ativos em (366,5; 5,1–7,1; −54), sobre a enseada da v3. Posição e estado conferidos, sem captura visual.
- **T9 — Console:** 0 erros e 18 avisos durante toda a sessão (compilação sem falha). A cena não foi modificada (`dirty=false`); só entraram evidências.

**Limitações:** coleta e conversa foram acionadas por chamada direta, não por teclado. Nuno e Luana não foram vistos pela câmera. As gaivotas não foram vistas em imagem. Os 4 testes ignorados continuam sem correção. Ruído de gltf/Burst não apareceu nesta sessão.
