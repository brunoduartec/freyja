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

## Mesa B2

- [x] T015 Registrar a imagem aprovada da mesa INT-041.
- [x] T016 Gerar a mesa e ajustar o tampo. Malha de 500 triângulos, albedo de 256 × 256 e tampo a 0,802 m nas 25 amostras do Blender. Tripo cobrou 40 créditos pela geração e 10 pela conversão, total de 50. O saldo consultado após a geração foi de 755 (US$ 7,55), sem valor congelado.
- [x] T017 Substituir 25 mesas na Ilha v3. Em Play Mode foram conferidos 25 colisores, 225 amostras no tampo e 29 pontos sob objetos apoiados. As alturas coincidiram com o original dentro da precisão medida. Ajustadas 22 cadeiras, com 17 assentos cerca de 10,8 cm sob o tampo e cinco cabeceiras aproximadas até a folga disponível. Quatro cabeceiras tiveram a posição preservada para evitar contato com os pés ou travessas. Sete cadeiras ficaram fora do ajuste por cômodo ou desalinhamento.
  - A mesa manteve as dimensões de 1,05 × 0,52 m. O vão estimado de 0,857 m nos lados longos permite recolher as cadeiras, enquanto as cabeceiras de 0,319 m restringem o encaixe dos assentos de 0,424 m.
  - A compilação passou. O Console registrou uma exceção do indexador interno do Unity Search.
- [x] T018 Atualizar a fila e o inventário. Capturas na Casa Nogueira em Play Mode [antes](evidencias/INT-041-casa-nogueira-antes.png) e [depois](evidencias/INT-041-mesa-e-cadeiras-casa-nogueira.png).

## Grupo de livros

- [x] T019 Registrar a imagem aprovada de INT-054.
- [x] T020 Gerar pelo MCP do Tripo e ajustar os seis volumes e os cinco vãos no Blender. Export com 498 triângulos e albedo de 256 × 256. O Tripo cobrou 40 créditos pela geração e 10 pela conversão, total de 50. O saldo consultado foi de 705 (US$ 7,05), sem valor congelado.
- [x] T021 Substituir os 22 grupos da Ilha v3 via MCP do Unity. Preservados pivô, limites e poses. Em Play Mode, as 40 sondagens de apoio reproduziram os resultados do original. O Unity importou 498 triângulos e albedo de 256 × 256 com filtro Point. A compilação passou e o Console registrou uma exceção do indexador interno do Unity Search.
- [x] T022 Registrar a baixa no inventário e guardar a [captura da Casa Faria](evidencias/INT-054-grupo-livros-casa-faria.png).

### Revisão dos livros

- [x] T023 Separar os seis volumes pelo MCP do Blender, com bases e pivôs individuais. Render ortográfico das duas faces confirmou as lombadas em -Y no Blender, correspondente a +Z no Unity. São 498 triângulos somados e o mesmo albedo de 256 × 256. Reutilização da malha existente, sem nova geração no Tripo.
- [x] T024 Posicionar e orientar 132 livros individualmente em 22 conjuntos. São 14 deitados, com lombadas orientadas ao acesso.
- [x] T025 Validar em Play Mode. As 660 sondagens de apoio passaram, com folga máxima de 1,634 mm. Capturas na mesa e na estante em evidencias/INT-054-livros-individuais-*.png. O Console registrou a exceção conhecida do indexador Unity Search.

### Banco de madeira INT-040

- [x] Gerar pelo Tripo com a referência aprovada e preparar no Blender. Foram 40 créditos para geração e 10 para conversão. Saldo consultado: 655 (US$ 6,55).
- [x] Substituir 21 ocorrências na cena em Play Mode. O inventário registra 19 por contar o prefab da Casa Marçal uma vez, embora haja duas instâncias ativas. Preservados 21 colisores e validadas 126 amostras sobre as tábuas. Malha com 500 triângulos e textura 256 × 256. [Captura na igreja](evidencias/INT-040-banco-igreja.png). A compilação passou e o Unity Search manteve a exceção preexistente.

### Cama individual gratuita

- [x] T026 Integrar Bed_Single CC0 do Quaternius nas 15 camas da Ilha v3. Fonte e licença em Assets/ThirdParty/Quaternius/UltimateHouseInterior/ORIGEM.txt. Otimizada para 482 triângulos.
- [x] T027 Reabrir e conferir em Play Mode. Treze cabeceiras com folga 0–5 mm em três pontos, duas (Nina e Osvaldo) com apoio em dois pontos e abertura no terceiro. Não houve validação completa de navegação ou das aberturas. Console sem erros. [Captura](evidencias/INT-021-cama-quaternius.png).

### Louça INT-001

- [x] T028 Registrar aprovação da imagem de caneca, copo e tigela.
- [x] T029 Gerar e separar as peças no Blender. Caneca 322, copo 244 e tigela 434 triângulos, textura 256 × 256. Prato Quaternius CC0 com 136 triângulos. Tripo cobrou 40 créditos de geração e 10 de conversão, saldo consultado 605 (US$ 6,05).
- [x] T030 Substituir os 15 grupos da Ilha v3 por 60 peças individuais. Em Play Mode, 300 sondagens de apoio passaram com variação de até 3 mm. Não foi realizado teste exaustivo de interseção com todos os objetos.
- [x] T031 Registrar baixa e [captura da Casa Nogueira](evidencias/INT-001-loucas-casa-nogueira.png).

### Lote de seis itens

- [x] Gerar seis peças em uma imagem e separar no Blender. Geração 40 créditos e conversão 10, total 50. Saldo consultado 555 créditos (US$ 5,55). Textura compartilhada 256 × 256.
- [x] Integrar 14 lanternas, 12 pares panela e caneca, 11 grupos de três potes, 11 fogões e 11 pias. Em Play Mode, as pias e fogões foram girados para frente correta e os 22 colisores preservados. Sondagens amostrais validaram apoios; não houve teste exaustivo de interseções.
- [ ] Cabideiro de parede. A versão gerada é de chão e a conversão não resultou em fixação plausível. Os 12 originais permanecem.
