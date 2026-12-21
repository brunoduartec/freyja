# Freyja · Playtest de animações, ações e pontos (Claude, 20/12)

Segunda rodada depois da [revisão de contatos do Codex](PLAYTEST-CONTATOS.md). Play Mode em `Ilha_Principal` pelo MCP do Unity, 31 moradores às 07h54, 11h15 e 15h15 e logo após a troca de turno das 12h. Relógio pausado em cada horário.

**Evidências** em [output/Playtest-Animacoes](output/Playtest-Animacoes): uma captura por morador em cada amostra (câmera que evita paredes) e `amostras.tsv` por pasta. Painéis: [manhã](output/Playtest-Animacoes/painel-manha.jpg), [meio-dia](output/Playtest-Animacoes/painel-meio-dia.jpg), [tarde](output/Playtest-Animacoes/painel-tarde.jpg), [casos antes](output/Playtest-Animacoes/casos-antes.jpg), [manhã depois](output/Playtest-Animacoes/depois-manha.jpg), [tarde depois](output/Playtest-Animacoes/depois-tarde.jpg). A sonda está em `sonda.cs.txt`.

## O que mudou

| Problema medido | Correção | Depois |
|---|---|---|
| Luana (`vida_material`) e Teresa (`vida_estante`) a 33 cm uma da outra na mesma estante das 10h às 19h. O ponto de mão de Luana já estava no armário da sala, mas a pose ficou na estante. | Pose e aproximação de `vida_material` em frente ao armário alto da sala de aula (414,21; −2,95), virada para ele. | Nenhum par de moradores a menos de 55 cm nas duas amostras depois do ajuste. Luana alcança o armário (3,4 cm no meio do gesto). |
| Vítor (`vida_desembarque`) parado de frente para a folha do portão do galpão, a 1 m da mesa de triagem. | Pose na ponta leste da mesa (370,50; −36,25), fora do portão. | Vítor na ponta da mesa com o maço na mão ([tarde depois](output/Playtest-Animacoes/depois-tarde.jpg)). |
| Rosa (`vida_triagem`) a 0,8 m de Vítor depois do ajuste. | Pose de Rosa no centro da mesa (x 369,55). | 1,1 m entre os dois. |
| Rosa (`vida_rede`) sentada no ar, 26 cm à frente da cadeira. | Pose sobre a cadeira, com o mesmo recuo de Helena, e mãos 10 cm mais perto do suporte da rede. | Sentada na cadeira, mãos a 3,8 e 4,9 cm da rede. |
| Em ações com entrada e saída (costurar, desenhar, sentar), a mão saía do ponto a cada repetição do laço. | `NpcAnimatorBindings`: nessas ações a mão chega depois da entrada, fica no ponto entre as repetições e só sai na saída. As demais seguem a rampa por trecho. | Bia ficou a 2,5 cm da carteira em 60 de 60 quadros. |
| Artur, Caio, Ivo, Osvaldo, Marina, Nina e Raul (ações 08, 10 e 25, clipe `Fixing_Kneeling`) levantavam e ajoelhavam de novo a cada 5,2 s. O quadril ia de 48 a 93 cm ([traço antes](output/Playtest-Animacoes/ajoelhar-quadril.txt)). | Cada ação agora tem entrada (0–1,0 s), execução em laço (1,0–3,93 s) e saída (3,93–5,2 s). As pontas do laço diferem 7 cm somados em 8 ossos. `trim` foi liberado para a geração `98474d3e…` com o mesmo rig, a pedido de Bruno e sem novo gate de equivalência. As revisões foram reimportadas e as receitas atualizadas. | Em 600 quadros, o quadril variou no máximo 1 cm durante a execução em cada um dos seis que estavam ajoelhados. A mão ficou a menos de 6 cm do ponto em 100% das 1.400 medidas, com mediana de 3,3 cm ([medidas](output/Playtest-Animacoes/ajoelhar-depois.txt), [capturas](output/Playtest-Animacoes/depois-ajoelhar.jpg)). |

## Pendente

- **Mão longe do ponto em parte do ciclo.** Nas ações sem entrada e saída, a mão fica a menos de 6 cm do ponto em 53–71% dos quadros. Isso é a rampa de aproximação por trecho, e o pior caso ficou entre 43 e 72 cm ([60 quadros](output/Playtest-Animacoes/alcance-60-quadros.tsv)).
- **Sem mudança.** Marina se ajoelha na frente de bancadas de cozinha (`vida_luz`, `vida_poste`). Anotar usa o clipe `Yes`, sem lápis nem caderno. Pés de alunos sentados ficam 9 cm acima do piso, o que é plausível para crianças. Tomás corre com a bola e sai do chão 10 cm.

## Limites

As amostras são instantes isolados. A distância da mão foi medida até o metacarpo do dedo médio, e o vão até o piso usa o vértice mais baixo da malha deformada. A câmera das capturas é própria, não a do jogo, e o quadro de Teresa na tarde depois do ajuste caiu dentro de uma parede. A caminhada em terreno irregular só foi vista numa amostra logo após a troca de turno. A cena tinha alterações locais anteriores, que não foram salvas. Só o prefab `IslandWorkplaces` e o script mudaram.
