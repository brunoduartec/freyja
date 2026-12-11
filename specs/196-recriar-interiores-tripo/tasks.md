# Tarefas do piloto

- [x] T001 Registrar a imagem aprovada da cadeira INT-042 na fila.
- [x] T002 Gerar o modelo pelo MCP do Tripo e registrar o identificador. Geração `3e7b70f0-c61b-4224-a40b-d7d86f3db7d3` e conversão `58282a54-3042-4c6d-b849-225e3cfd7267`.
- [x] T003 Adequar o export ao orçamento via MCP do Blender. Export de 490 triângulos, albedo de 256 × 256 e fonte em `Source/Blender/CadeiraTripo196/`.
- [x] T004 Substituir as 33 cadeiras da Ilha v3 pelo MCP do Unity. A cena usa overrides de malha e material nas instâncias. A verificação comparou transforms, bounds e colisores com a cena original.
  - Casa Batista 6, Marçal (Raul) 4, Nogueira 4, Moura 3, Faria 3, Neves 3, Marçal (Artur) 2, Gomes 2, Seixas 2, Costa 2, Pires 1 e Galpão do cais 1.
- [x] T005 Validar no Unity 6000.3.25f1 em Play Mode. Conferidos 33 alvos da Ilha v3, 490 triângulos, um albedo 256 × 256 com filtro Point e assento a 0,480 m. A busca não encontrou pontos de assento configurados nessas cadeiras. [Captura na Casa Nogueira](evidencias/INT-042-cadeira-casa-nogueira.png).
  - O Console registrou uma exceção do indexador interno do Unity Search durante a inicialização. A compilação e a validação do piloto foram concluídas.
- [x] T006 Atualizar a fila e o inventário 184. Baixa de INT-042 registrada em 11/12/2026.

## Caixa B2

- [x] T007 Registrar a imagem aprovada da caixa INT-102.
- [x] T008 Gerar e ajustar o modelo via MCPs Tripo e Blender. Aprovação registrada na fila. A primeira geração apresentou falhas no fundo. Na segunda, 25 raios na abertura atingiram o fundo a 0,052 m. Export com 500 triângulos e albedo de 256 × 256.
- [x] T009 Substituir as 30 caixas da Ilha v3 via MCP do Unity. Conferidos bounds, posições e objetos empilhados. Em Play Mode, os 26 raycasts nos colisores repetiram as alturas originais. O Unity importou 500 triângulos e albedo de 256 × 256 com filtro Point.
  - Moura 9, Faria 5, Costa 5, Marçal (Artur) 3, Galpão do cais 2, Gomes 2, Pires 1, Venda 1, Seixas 1 e Neves 1.
  - Compilação concluída. Na inicialização, o Console registrou uma exceção do indexador interno do Unity Search.
- [x] T010 Registrar a baixa de INT-102 no inventário e guardar a [captura em Play Mode no Galpão do cais](evidencias/INT-102-caixa-galpao-do-cais.png).

## Caixote fechado

- [x] T011 Registrar a imagem aprovada do caixote fechado INT-103.
- [x] T012 Gerar pelo MCP do Tripo e ajustar pelo MCP do Blender. Malha de 500 triângulos e albedo de 256 × 256. Os 25 raios na tampa atingiram a superfície entre 0,411 e 0,450 m, com a moldura no topo original.
- [x] T013 Substituir as 19 instâncias confirmadas na Ilha v3. Em Play Mode, os 18 raycasts de colisão repetiram o resultado anterior. Na pilha do galpão, as quatro caixas fechadas mantiveram o apoio da caixa aberta, com 36 raios sobre a tampa visual sem interpenetração nos pontos amostrados. A compilação passou. O Console registrou a exceção do indexador interno do Unity Search na inicialização.
- [x] T014 Dar baixa na fila e no inventário 184. [Captura das duas variantes no Galpão do cais](evidencias/INT-103-caixotes-galpao-do-cais.png).
