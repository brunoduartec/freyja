# Tarefas · 235

Escopo entregue: etapas 1 e 2 do [plano](plan.md), mais os pedidos do Bruno durante a execução. Medidas feitas no Editor em 22/12/2026.

## Etapa 1 · Percurso

- [x] Gruta inteira em dois níveis sob a ilha, no lugar do túnel 183. Fonte em `Source/Blender/Dungeon235/Sculta/gruta.py`, montagem em `BuildGruta235`.
- [x] Três ligações, voltas e becos. Andador automático: 28 de 28 trechos nos dois sentidos, nenhum furo nas bordas.
- [x] Quatro passagens (encosta e ilhota, ida e volta) com câmera, luz e ambiente restaurados.
- [ ] Teste com alguém que não conhece a planta.

## Etapa 2 · Arte do lago

- [x] Reflexo real por câmera espelhada (512 × 256, até 30 Hz) e modo leve com faixas. Cristais e lampiões refletidos.
- [x] Custo a 867 × 415: lago com reflexo 3,42 ms por quadro (GPU 2,19), modo leve 3,44 ms (GPU 2,31), encosta 4,12 ms. Diferença dentro da oscilação da medida.
- [x] [Capturas](../../output/Dungeon235/Capturas/) com a câmera de jogo.
- [ ] Som da água, goteiras e galerias.

## Ilhota (pedido de 22/12)

- [x] Travessia por fora removida: 29 bancos de areia e 15 pedras. 36 tentativas a partir da costa, nenhuma chega.
- [x] Alçapão trocado por boca de pedra com escada, tampa e lampião que acende à noite com os da vila.
- [x] Bloco verde do lote `Mudas` trocado por três leiras plantadas.
- [x] Moradores contornam as pedras e as leiras. O acesso deles no lado da ilha foi da antiga boca na ruína para a encosta, e a rota de Joaquim até o cais voltou a existir.

## Pendente

- [x] Etapa 3: pé de cabra e barricada persistente, planta no caderno, nota do mineiro e pistas. Entregue em 24/12 pela [M04 e pela M06 da 243](../243-missoes-da-campanha/tasks.md). Em 26/12 a [245](../245-itens-investigacao/tasks.md) fez a barricada fechar também a volta à encosta e a rota dos moradores.
- [ ] Etapa 4: rota de cura com e sem visita, dia e noite completos, medição em build Mac.
- [ ] Texto da placa. Hoje traz só “MINA” e uma seta.
