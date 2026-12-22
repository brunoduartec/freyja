# 232 · Tarefas e validação (22/12)

- [x] Relógio: 25 s por hora das 6h às 18h, 4 s à noite (`CoastalDayNight.daySecondsPerHour`, ajustável no Editor; depois da entrega, o dia passou a 90 s por hora).
- [x] Evento no mundo: `WorldEvent` (dados) e `WorldEventDirector`. O evento liga um sinal do dia, e uma exceção de rotina em `NpcScheduling/Data/overrides` leva o morador. Ponto `vida_lagarto` em `IslandWorkplaces`.
- [x] Caio sai de onde a C04 o deixou (`Actor.Leaves`). O lagarto vai para a horta quando ninguém está olhando e volta ao passeio às 19h.
- [x] Perguntas a Caio e a Rosa. Rastro E15 (`Source/Blender/Rastro232/build.py`, 158 faces), com pergunta a Caio para quem só achou o rastro.
- [x] “Lagarta” virou “lagarto” no GDD, na bíblia, nos dois planos e no painel de entrega. [Divergência registrada](../../docs/canon/decisoes-v0.7.4.md).

## Conferido em Play Mode

- C04 vista, pulada e sem câmera: Caio parte e chega à horta. Saindo às 11h, chega às 14h45. Sem câmera (15h), chega perto das 17h50.
- Ele se ajoelha na ponta oeste do canteiro, com Mauro no lugar dele e o lagarto ao lado ([captura](e02-horta.png)). Às 19h vai para casa, e o sinal apaga na virada do dia.
- Falar com ele no caminho o faz parar, e depois ele segue.
- Rastro e perguntas registram uma vez cada, com o local certo. Reiniciar zera tudo.
- C01 a C04 tocam. Às 12h, os 31 moradores estavam em atividade, sem falhas.
- 28 testes passaram: 8 novos, 14 de cinematics e 6 de agendas. Nenhum erro novo no Console.

## Corrigido no caminho

- A rota tem 129 m (81 s), não 118 m. O limite fixo de 90 s por caminhada podia cancelá-la; agora ele cresce com a rota.
- O mapa do caderno usava coordenadas anteriores à mudança da ilha: Nilo ficava fora do desenho e os depoimentos saíam como “Degraus”. Corrigido, com a Horta no mapa.

## Limites

- Nilo foi posicionado por script: seguir Caio a pé, do cais à horta, não foi testado.
- Na versão sem câmera sobra cerca de 1 h de luz com Caio na horta. O rastro fica.
- Na horta, a saudação de Caio ainda é a do cais.
