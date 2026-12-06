# Grafo de pistas do Dia 1 (Artur)

*Spec 160 · 2026-12-05 · Fonte de verdade: [`grafo-pistas-dia1.json`](grafo-pistas-dia1.json) · Verificador: `python3 -I Tools/Design/verify_clue_graph.py docs/design/grafo-pistas-dia1.json`*

Cada conclusão tem pelo menos duas **rotas independentes**: alternativas (OU) cujas pistas, com os pré-requisitos incluídos, não compartilham `origin_id`. As pistas marcadas **(nova)** fecham lacunas do levantamento e não existem na Lore.

| Conclusão | Rota A | Rota B | Rota C |
| --- | --- | --- | --- |
| **C1** Ivo foi marcado | Aviso de embarque + tira azul (explorar) | Conta de Rita + foto comunitária (conversa e explorar) | Visto de Nuno (conversa; exige o aviso) |
| **C2** Artur quer que saiam por causa da contagem | Artur conta + caderno do cais | Rosa sobre Celina + Joaquim sobre o limiar | — |
| **C3** Artur está possuído | Mudança de fala de Artur + folha rasgada | Rosa percebe a mudança + mostrar E23 a Caio (E22) | — |
| **C4** A lagarta está na horta | Rastro rosa na horta **(nova)** | Rosa indica | Caio indica |
| **C5** O gatilho é o número em terra, não o galo | Caderno + Rosa (data de Celina) | Joaquim + enseada com Breno | Registro de quem ficou a bordo + rede guardada |
| **C7** A lagarta cura a possessão | Joaquim explica **(nova)** | Rosa lembra **(nova)** | — |
| **C6** Maura ajudou a vila | Rosa | Joaquim | Enseada com Breno + fragmento da cisterna (observação) |

## Leitura

- Nenhuma pista vem de Raul, Lídia ou Marina, as vítimas possíveis de Artur. A perda de qualquer uma não bloqueia conclusão do Dia 1 nem dos dias seguintes que dependam destas pistas.
- Joaquim (L4) exige a foto comunitária como pré-requisito de acesso; é a rota que o verificador aceitou para manter a independência entre C2 e C5.
- C3 e C4 têm rota por exploração e rota por conversa.
- Lacuna fechada: a lagarta ganha um sinal físico na horta (E15), proposto para a Fase 2.
- C5 descreve a crença da vila; o roteiro governa a possessão na campanha escrita (P1 = B).
- C7 fecha a lacuna apontada na revisão: o jogador precisa de pista para saber que a lagarta cura.
- Rotas com sobreposição parcial de origem: C1 (visto de Nuno exige o aviso) e C5 (rede exige a data de Rosa); ambas mantêm outro par disjunto.
- O grafo dos dias 2 e 3 não faz parte desta entrega.

## Mentiras e confrontos (T6b, `mecanica-conclusao.md` §1-§4)

Pistas novas, todas fora das conclusões C1–C7 (`role: trap` ou `refuter`), com `reliability` e `signOf` no JSON:

| Id | Fonte | Confiabilidade | Papel | Afirmação |
| --- | --- | --- | --- | --- |
| E26 | Rosa | `belief` | trap | o galo causa a partida (`galo-causa`) |
| E27 | Caio | `protective_lie` | trap | Artur só está cansado (`pai-cansado`) |
| E28 | Nuno | `opinion` | trap | se tem visto, Ivo aceitou (`visto-aceitou`) |
| E29 | Luana | `true` | refuter | a assinatura veio do pedido da vila (`assinatura-pedido`, verdadeira) |

Afirmações falsas e o que as refuta (`refutedBy`); o depoimento que as assere fica ligado a elas:

| Afirmação | Asserida por | Refutada por |
| --- | --- | --- |
| `galo-causa` | E26 | E04 (caderno com a contagem), E16 (registro de quem ficou a bordo) |
| `pai-cansado` | E27 | E12 (mudança de Artur), E11 (folha rasgada) |
| `visto-aceitou` | E28 | E29 |

Confrontos que o jogador pode fazer (grátis, sem pista nova, salvo E22):

| Ação | Resultado |
| --- | --- |
| Mostrar **E23** a Caio | abre **E22** (Caio admite a mudança do pai); E22 passa a exigir E23 mostrada |
| Mostrar **E04** a Rosa | `show-e04-rosa`: Rosa admite que a conta não bate com o galo |
| Mostrar **E29** a Nuno | `show-e29-nuno`: Nuno concede que o visto só prova a entrega |

Decisões:

- Refutadoras (E04, E16, E11, E12, E29) não se ligam à afirmação que refutam: senão o motor as sinalizaria como refutadas por si mesmas. Por isso E29 liga-se à afirmação verdadeira `assinatura-pedido`.
- Sinais de acusação (`signOf: artur`): E11, E12, E22, E23.
- E17 (Joaquim, crença da vila) recebeu `reliability: true` pelo levantamento; pode ser revisto como `belief` se a leitura de crença for adotada.
