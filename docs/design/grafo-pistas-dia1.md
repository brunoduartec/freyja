# Grafo de pistas do Dia 1 (Artur)

*Spec 160 · 2026-12-05 · Fonte de verdade: [`grafo-pistas-dia1.json`](grafo-pistas-dia1.json) · Verificador: `python3 -I Tools/Design/verify_clue_graph.py docs/design/grafo-pistas-dia1.json`*

Cada conclusão tem pelo menos duas **rotas independentes**: alternativas (OU) cujas pistas, com os pré-requisitos incluídos, não compartilham `origin_id`. As pistas marcadas **(nova)** fecham lacunas do levantamento e não existem na Lore.

| Conclusão | Rota A | Rota B | Rota C |
| --- | --- | --- | --- |
| **C1** Ivo foi marcado | Aviso de embarque + tira azul (explorar) | Conta de Rita + foto comunitária (conversa e explorar) | Visto de Nuno (conversa; exige o aviso) |
| **C2** Artur quer que saiam por causa da contagem | Artur conta + caderno do cais | Rosa sobre Celina + Joaquim sobre o limiar | — |
| **C3** Artur está possuído | Mudança de fala de Artur + folha rasgada | Caio + Rosa notam a mudança (conversa) | — |
| **C4** A lagarta está na horta | Rastro rosa na horta **(nova)** | Rosa indica | Caio indica |
| **C5** O gatilho é o número em terra, não o galo | Caderno + Rosa (data de Celina) | Joaquim + enseada com Breno | Registro de quem ficou a bordo + rede guardada |
| **C6** Maura ajudou a vila | Rosa | Joaquim | Enseada com Breno + fragmento da cisterna (observação) |

## Leitura

- Nenhuma pista vem de Raul, Lídia ou Marina, as vítimas possíveis de Artur. A perda de qualquer uma não bloqueia conclusão do Dia 1 nem dos dias seguintes que dependam destas pistas.
- Joaquim (L4) exige a foto comunitária como pré-requisito de acesso; é a rota que o verificador aceitou para manter a independência entre C2 e C5.
- C3 e C4 têm rota por exploração e rota por conversa.
- Lacuna fechada: a lagarta ganha um sinal físico na horta (E15), proposto para a Fase 2.
- O grafo dos dias 2 e 3 não faz parte desta entrega.
