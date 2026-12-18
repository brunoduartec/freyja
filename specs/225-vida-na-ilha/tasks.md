# 225 · Vida na ilha
- [x] T001 Studio via MCP. Ação de Bia `e117a1a2-7eb8-479d-bd17-135e14fa44c8` importada e publicada como `studio_desenhar`. Perfil `vida-desenho` v1 criado. A posição foi configurada na instância para preservar a mesa compartilhada.
- [x] T002 Em `world_integration`, 29 moradores e dois visitantes. Bento usa `ShopkeeperRoutine`. O driver instancia `Resources/IslandWorkplaces` com 46 pontos de atividade e dez posições de retorno. O primeiro turno começa no trabalho.
- [x] T003 Em `IslandDialogue.Activities`, seis usos por E. Testados uso, interrupção e repetição. Desenho ausente antes da ação, visível depois e oculto no Dia 2. Artur retomou a atividade após conversa.
- [x] T004 Seis métodos de teste de `NpcWorldAgendaTests` aprovados por invocação no Editor. Play Mode com relógio normal, 61 entradas observadas em duas passagens, incluindo duas trocas de ação no mesmo ponto. Horários em [turnos.csv](turnos.csv). Bento atendeu durante a entrega na venda. Capturas da câmera de [aula](Freyja225-Aula.png) e [cais](Freyja225-Cais.png).

## Limites visuais
A aula ocorre no pátio. A entrega é encenada no balcão externo com pão e conversa, sem transferência física entre mãos. A [visita](Freyja225-Visita.png) usa um ponto de conversa perto de um telhado que pode cobrir parte do encontro. Há clipes provisórios, avisos de adaptação entre rigs humanoides e objetos decorativos sem colisão. A virada testada foi a do relógio. A campanha completa não foi simulada.

O teste final passou da meia-noite em velocidade normal. Para conferir os últimos retornos, o relógio foi pausado no Dia 2 e a simulação acelerada em 3×. Os 31 agentes chegaram aos destinos. Console sem erro de compilação ou execução na passagem final. Houve avisos de NavMesh, memória gráfica e conexão da conta Unity.
