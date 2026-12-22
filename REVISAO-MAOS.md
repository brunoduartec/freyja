# Revisão de mãos e ossos — 22/12/2026

Branch `234-revisao-maos-animacoes`, ainda fora da `main`.

## Causa da mão torta na abertura

`BoatPassenger` levava o punho até o joelho ou a borda do bote, mas nunca girava a mão. Ela ficava com a rotação que sobrava do braço. Atingia Lara, Breno e Nilo, nas duas mãos, durante todo o trecho no bote.

- **Tempestade (~5–15 s):** dedos esticados, pendurados na borda. O mais visível era Breno. A mão de Lara atravessava o casco.
- **Chegada (~16–26 s):** mãos cruzadas para dentro, sem apoio nas coxas.

A correção é um ponto comum, `HandPose`, que orienta a mão depois do alcance e passa metade do giro ao antebraço. O pior giro do antebraço caiu de −0,89 para −0,25 (o limite do rig é ±1).

| Antes e depois | Imagem |
|---|---|
| Câmera real | [Abertura-Camera-Real.jpg](output/Revisao-Maos/Abertura-Camera-Real.jpg) |
| Tempestade, de perto | [Abertura-Tempestade.jpg](output/Revisao-Maos/Abertura-Tempestade.jpg) |
| Chegada, de perto | [Abertura-Chegada.jpg](output/Revisao-Maos/Abertura-Chegada.jpg) |
| Folha rasgada | [M02-Folha-Rasgada.jpg](output/Revisao-Maos/M02-Folha-Rasgada.jpg) |

## Sequências

| Sequência | Como foi vista | Resultado |
|---|---|---|
| Abertura no bote | Play Mode, câmera real | **Corrigida.** Nilo agora segura o banco, porque os braços não alcançam a borda |
| `M02_FolhaRasgada` | Play Mode | **Corrigida.** O caderno flutuava e as duas mãos pendiam por baixo. Artur escreve por mais 0,2 s, até puxar a folha |
| `M01_TrintaETres`, `M01_DiscussaoNoCais`, `M01_RedeDeCelina` | Play Mode | Sem defeito |
| Virada do dia (`DayTransitionSequence`) | Play Mode, inteira com Raul; Lídia e Marina só na pose | Sem defeito. Mãos das três vítimas apoiadas no chão |

## Clipes humanos (42)

Medidos nos 33 corpos da cena e vistos de perto em Nilo, no quadro de maior flexão. Nenhum corpo se afasta mais de ~12° da mediana, então avatar e retarget não são a causa. Não há osso esticado nem salto entre quadros. A emenda dos laços não foi medida.

"Punho" é a flexão máxima, na mediana dos corpos.

| Clipe | Punho | Resultado |
|---|---|---|
| `Sitting_Enter` | 48° | **Pendente.** Mão dentro da coxa: mediana 7 cm, até 14 |
| `Sitting_Idle_Loop` | 31° | **Pendente.** Mediana 4,5 cm, até 13 |
| `Sitting_Exit` | 70° | **Pendente.** Mediana 7 cm, até 15 |
| `Push_Loop` | 81° | **Pendente** no uso de Joana (amassar pão). O clipe em si é de empurrar |
| `FishingPullOut01` | 61° | Sem defeito visível. Só em modelos do Studio |
| `FishingPullOut02 - Loop` | 35° | Sem defeito visível. Só em modelos do Studio |
| `FishingFighting01` | 51° | Sem defeito visível |
| `Fishing01 - Begin`, `- Loop`, `- Stop`, `Fishing01_Loop`, `FishingThrow01` | 32–42° | Sem defeito visível |
| `HumanM@Idle01`, `Idle02`, `Idle01-Idle02`, `HumanF@Idle01`, `Idle02` | 16–28° | Sem defeito visível |
| `HumanM@Talk01`, `HumanF@Talk01` | 37–42° | Sem defeito visível |
| `HumanM@Walk01_Forward`, `Run01_Forward`, `Jump01` (Nilo) | 16–42° | Sem defeito visível, também em Play Mode (andar, correr e pular) |
| `Idle_Loop`, `Idle_No_Loop`, `Idle_Talking_Loop`, `Idle_FoldArms_Loop`, `Yes` | 17–33° | Sem defeito visível |
| `Walk_Loop`, `Walk_Carry_Loop`, `Jog_Fwd_Loop`, `Crouch_Fwd_Loop`, `SubidaEscada` | 14–28° | Sem defeito visível |
| `Interact`, `PickUp_Table` (duas cópias), `Punch_Jab`, `Fixing_Kneeling` | 17–34° | Sem defeito visível |
| `Farm_Harvest`, `Farm_PlantSeed`, `Farm_Watering`, `TreeChopping_Loop` | 19–30° | Sem defeito visível |
| `Corpo_DeBrucos` | 5° | Sem defeito visível |

`Fixing_Kneeling`, `Farm_Harvest`, `Farm_PlantSeed`, `Interact`, `PickUp_Table`, `SubidaEscada` e `Yes` também acusam mão na coxa (até 14 cm em algum corpo), em contato breve ou roupa larga. De perto, em Nilo, não aparece.

## Ações dos moradores vistas em Play Mode

Um dia de rotina, das 8h às 18h30. "Contato" é a distância mediana entre a base do dedo médio e o ponto de trabalho, na fase de execução, às 8h e às 11h. Perto de 3 cm, a palma está no ponto.

| Ação | Quem | Contato | Resultado |
|---|---|---|---|
| 01 Separar produtos | Elisa, Lídia, Nuno, Rosa, Vítor | — | OK |
| 05 Conferir e anotar | Artur, Lídia, Nuno, Rita | 3–7 cm | OK. Artur é o mais afastado, 7 cm |
| 06 Atender no balcão | Bento, Dalva, Rita | — | OK |
| 07 Remendar rede sentado | Rosa | 4–5 cm | OK trabalhando. Sentar e levantar, **pendente** |
| 08 Amarrar barco | Artur, Caio | 3 cm (Caio) | OK |
| 10 Bancada baixa | Marina, Nina, Raul | 3–4 cm | OK |
| 12 Amassar pão (provisória) | Joana | sem ponto | **Pendente.** [Mãos na altura do rosto](output/Revisao-Maos/Pendente-Amassar-Pao.png), longe da massa |
| 13 Preparar porções | André, Clara, Elisa | 2–6 cm | OK |
| 14 Recolher ovos | Dalva | — | OK |
| 15 Visita de enfermagem | Inês | — | OK |
| 18 Conversar em pé | 11 moradores | — | OK |
| 19 Dar aula | Sara | — | OK |
| 20 Estudar à mesa | Bia, Duda, Tomás | 2–3 cm (direita) | **Pendente.** A esquerda, sem ponto de apoio, entra na coxa |
| 21 Organizar livros | Amélia, Luana, Sara, Teresa | 2–4 cm | OK |
| 22 Regar | Joaquim, Mauro | — | OK |
| 23 Colher verduras | Duda, Joaquim, Mauro | — | OK |
| 24 Costurar | Helena | 2–3 cm | OK trabalhando. Sentar e levantar, **pendente** |
| 25 Assentar pedra, reparar mureta | Ivo, Osvaldo | 3 cm (Osvaldo) | OK |
| 26 Jogar bola | Tomás | — | OK |
| Desenhar a enseada | Bia | 3 cm | OK |
| Pescar na margem | André, Vítor | — | OK |

Nas poses vistas de longe ou atrás de paredes, vale a conferência do clipe.

**Só pelos clipes, porque não rodaram nesse dia:** Pescar lançar, Sentar no banco (**pendente**, usa os clipes de sentar), Buscar água, 02 Pegar volume, 04 Depositar caixa, 17 Afixar aviso, 22 Plantar muda, 27 Comer sentado (**pendente**, idem). Outras ~29 definições fora da biblioteca de ações também só passaram pelos clipes.

## Modelos de ferramenta do Studio (74)

Vistos e medidos em Ivo, no meio do clipe. Nenhuma cena, prefab ou asset os usa hoje.

| Grupo | Modelos | Resultado |
|---|---|---|
| Alça: balde, cesto, regador (pegar, segurar, caminhar) | 9 | OK |
| Item na mão: atadura, bola, giz, lápis, pão, peixe | 18 | OK |
| Demais: balde, caixa, cesto, enxada, maço, muda, regador, vara | 47 | OK, menos a caixa de mudas: **a mão entra na caixa** (pendente, menor) |

## Pendente de decisão

Mudam gestos já aprovados, por isso não foram alterados.

1. **Sentar.** [Mãos dentro das coxas](output/Revisao-Maos/Pendente-Sentar.png) ao sentar, levantar e na mão livre dos alunos. Os clipes afetam quase todos os corpos. `HandPose` permite uma correção única.
2. **Joana amassando pão.** Precisa de outro gesto e de um ponto de contato na massa.

## Validação

- Compilação limpa e nenhum erro no Console no Play Mode final.
- EditMode completo: 13 de 366 falham, o mesmo número já registrado em `NOTES.md`.
- PlayMode `Freyja.NpcAnimation.PlayModeTests`: 3 de 72 falharam. Uma já era conhecida (`DestructionWithAttachedPropLeavesNoActionPropInScene`). As outras duas, de `StudioActionTimingTests`, são intermitentes e passaram ao rodar isoladas.

**Não verificado:** os rigs de animais (galo, gatos, galinhas, lagarto, pombos) e os outros 10 testes de PlayMode, sem ligação com animação dos moradores.
