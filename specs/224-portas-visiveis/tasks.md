# Tarefas — 224 Todas as portas visíveis

## Preparação
- [X] T001 Ler `IslandWaypointSetup.Generate` e decidir como refazer a navegação: inteira ou só o NavMesh. Conferir se os waypoints das portas seguem a construção ou o lote do `layout.json`.
  - Os acessos seguem a porta real da construção, que fica em `Lotes/<lote>`. O `layout.json` só define os destinos.
  - Rodar `Generate` inteiro apaga e recria `Acessos` e `Destinos principais`, o que quebraria 17 referências do `NpcLocationRegistry`.
  - **Decisão:** separar o bake num `BakeNavMesh()` reutilizável, que só refaz o NavMesh. Os pontos de `Acessos` giram junto com a construção.
- [X] T002 Auditoria: escolher a entrada principal por `Entrada`/`Rampa da entrada` e medir a visão com 3 raios. Acrescentar a seção "Caminho até a porta". Gerar a nova `auditoria-base.md`, em que a Igreja deve aparecer como porta escondida.
  - Evidência: `FixedCameraAudit.cs` tem `TryGetMainDoor` (marcador `Entrada`/`Rampa da entrada`, senão menor ângulo), `DoorView` com 3 raios, seção "2. Caminho até a porta" (`BuildPathNetwork`, `IsDoorLinked`) e `WriteReport(pasta, arquivo)` que grava `specs/224-portas-visiveis/auditoria.md`. Pendente: compilar e rodar no Editor para gerar `auditoria.md` e a `auditoria-base.md` (não executado).
- [X] T003 Criar `DoorVisibility224.cs` com a tabela, o modo simular, o giro e deslocamento, os pontos dos moradores, o aplainamento com backup, os caminhos até a porta e o refazer da navegação.
  - Evidência: `Editor/DoorVisibility224/DoorVisibility224.cs` (menus, tabela das 3 etapas, simular em memória com restauração, aplicar com `aplicado.json`, backup em `output/224-backup/` e Undo, pontos por `NpcLocationRegistry`/`SmartObject`, aplainamento Faria/Batista/Igreja, Dijkstra com faixa de 1,5 m). `Editor/IslandWaypointSetup.cs` ganhou `BakeNavMesh()` e `Generate()` o chama. Sintaxe conferida com o Roslyn do Unity (sem erro de parse). Pendente: compilação no Editor, execução real e confirmação de nomes em Play Mode.
- [X] T004a Pintar os caminhos que faltam nas construções que não se movem (feito depois das etapas). `ferramenta-pintar-caminhos.md`: Armazém, Amélia, Costa, Joaquim, Marçal e Seixas; interiores Tripo desativados ficam de fora.
- [X] T004 Rodar `Simular etapa 1–3` e conferir com a simulação de 18/12. Compilar e checar o Console.
  - A auditoria nova mostrou entradas diferentes em Batista e Neves e incluiu Nogueira e Marçal/Raul; giros refeitos pela simulação (tabela revista).
  - Corrigido: pontos de vizinhos e bancos do largo eram arrastados. Agora cada ponto tem um dono, e as vagas soltas de SmartObject ficam.
  - Compila sem erros.

## Etapa 1 — Largo (Venda, Faria, Moura, Padaria)
- [X] T005 Fazer capturas "antes" do largo e do lote novo da Faria. Reaproveitadas `output/estudo-camera/largo-antes.png` e `conjunto-*.png`.
- [X] T006 Aplicar a etapa 1 (+ Nogueira). `ferramenta-aplicar-etapa-1.md`: 5 construções, 16 pontos, Faria aplainada (122 m²), 4 caminhos pintados, NavMesh refeito; as luzes da noite das 5 casas foram levadas junto (a ferramenta agora faz isso). O patamar antigo da Faria não precisou baixar. Aplicar a etapa 1: girar e mover as 4 construções, aplainar o lote novo, baixar o patamar antigo e pintar os caminhos das 4 portas.
- [X] T007 Conferido na câmera: sem objetos sobrando nos lotes, exceto o muro do patamar antigo da Faria, que ficou como quintal. Na câmera, conferir objetos sem colisor nos lotes e mover junto quintal e objetos soltos da Faria. Refazer a navegação.
- [X] T008 Auditoria: 15/22 portas visíveis, 9/22 ligadas, 19/92 pontos encobertos (antes 27). Play Mode: as 5 revelam o interior (1,00), conversa com Bento na Venda ok, Console sem erros novos. Capturas `output/estudo-camera/portas/etapa1-*.png`. Rodar a auditoria e o Play Mode: entrar e conversar nas 4 construções, com Bento na Venda. Capturas "depois". Aguardar avaliação.

## Etapa 2 — Encosta e igreja (Igreja, Oficina, Batista, Neves)
- [X] T009 Etapa 2 aplicada (`ferramenta-aplicar-etapa-2.md`): 4 construções, 4 caminhos, patamar de 3 × 3 m em frente à rampa da Igreja (o retângulo de 4 × 6 cortava 3,7 m perto da escadaria). Muro da Oficina mantido: é a borda do terraço com 2,3 m de queda, e o caminho contorna pelo terraço. Pontos "front_" e acessos passam a ir para a frente da porta nova (refeito também na etapa 1). Aplicar a etapa 2: girar e aplainar a frente da Igreja e o lote da Batista. Abrir à mão a passagem no muro em frente à Oficina e pintar os caminhos das 4 portas.
- [X] T010 Auditoria: 19/22 visíveis, 11/22 ligadas, 16/92 pontos encobertos. Play Mode: as 4 revelam o interior (1,00), conversa com Nina ok, Console sem erros novos. Capturas `etapa2-*.png`. Refazer a navegação. Rodar a auditoria e o Play Mode nas 4 construções, com a Nina na Oficina. Capturas "depois". Aguardar avaliação.

## Etapa 3 — Cais e oeste (Gomes, B2, Marçal/Raul)
- [X] T011 Etapa 3 aplicada (`ferramenta-aplicar-etapa-3.md`): Gomes, B2 e Marçal/Raul, 3 caminhos, NavMesh refeito. Ajuste de altura dos pontos passou a ignorar beirais. Fazer capturas "antes". Aplicar a etapa 3 e pintar os caminhos da Gomes e da B2. Refazer a navegação.
- [X] T012 Auditoria final: 22/22 portas visíveis; todas as ativas ligadas por caminho (só o interior Tripo A2, desativado, sem caminho); 10/92 pontos encobertos (antes 27). Chão escondido 8,5% (base 7,8%): **fora do aceite por 0,7 ponto**. Play Mode: as 3 revelam o interior, conversa com Raul ok, Console sem erros novos. Capturas `etapa3-*.png`. Rodar a auditoria final: 20/20 portas visíveis e ligadas por caminho, chão escondido até 7,8% e até 27 pontos encobertos. Play Mode nas 2 construções. Capturas "depois".

## Fechamento
- [ ] T013 Atualizar `testes-manuais.md`, o artifact "Portas à vista" e o NOTES.md. Após a validação do usuário, integrar 223 e 224 à `main`.
