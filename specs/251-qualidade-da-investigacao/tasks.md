# 251 · Tarefas de qualidade da investigação

[Plano](plan.md) · [Roteiro de aceite](quickstart.md) · [Contrato de interação](contracts/interacoes.md)

US1 a US11 seguem os números da [spec](spec.md). Caminhos de C# partem de `Freyja/Assets/_Project/Scripts/Prototype/`. Os documentos ficam em `specs/251-qualidade-da-investigacao/`. Os demais caminhos partem da raiz. [P] indica trabalho separável conforme as dependências ao fim da página.

Em cada história, executar a linha correspondente do roteiro, conferir compilação e Console após mudanças de código e registrar o resultado junto à tarefa. Se a base integrada já satisfizer um requisito, documentar a prova e evitar nova edição.

## 1 · Preparação

- [X] T001 Conferir branch, histórico e mudanças locais. Preservar `NOTES.md`, `PLAYTEST-QUALIDADE.md`, a galeria e `specs/251-qualidade-da-investigacao/` antes de atualizar a 251 com a main local que contém 248–250. Confirmar `.specify/feature.json` na 251.
- [X] T002 Confirmar Editor, versão em `Freyja/ProjectSettings/ProjectVersion.txt` e Ilha_Principal. Registrar em `tasks.md` o commit de partida e os erros e avisos anteriores ao Play Mode.

## 2 · Base comum

- [X] T003 Usar `quickstart.md` e `PLAYTEST-QUALIDADE.md` para identificar quais casos persistem na base integrada. Registrar em `tasks.md` os estados reproduzíveis de inventário, virada, luto, fuga e cenas, distinguindo atalhos de percursos contínuos.

## 3 · US1 · Alta · Examinar o chapéu

- [X] T004 [P] [US1] Em `IslandDialogue.cs` e `IslandDialogue.Crabs.cs`, encaminhar Enter/A na linha examinável para a mesma ação do clique. Restaurar chave, foco e rolagem ao fechar a planta. Preservar itens comuns e outras telas.
- [X] T005 [US1] Conferir `Editor/FocusRingTests.cs` e executar US1 de `quickstart.md`. Aceite — planta acessível com os dois dispositivos, sem salto para Voltar ou registro duplicado.

## 4 · US2 · Alta · Datar a comparação

- [X] T006 [P] [US2] Em `Missions/LureMission.cs`, datar o título, as linhas da página e o fato M02_Registro pela chegada. Manter a hora de consulta de `InvestigationNotebook.cs` e o acesso subsequente de `Missions/MineMission.cs`.
- [X] T007 [US2] Conferir `Editor/CampaignTests.cs` e US2 de `quickstart.md`. Aceite — chegada com 33, manhã seguinte com 30 ou 31 antes dos policiais e leitura antiga disponível nas duas ordens.

## 5 · US3 · Alta · Dar acesso ao rastro

- [X] T008 [US3] Identificar as ações de deixar e recolher a fruta em `Missions/MissionSpot.cs` e `Missions/LureMission.cs` por finalidade estável, sem comparar o texto traduzido.
- [X] T009 [US3] Em `IslandDialogue.Missions.cs` e `IslandInterfacePanels.cs`, priorizar E15 inédita e em alcance somente contra essas ações. Conferir alvo, contorno e consumo único em `PlayerInteractionPrompt.cs`.
- [X] T010 [US3] Executar US3 de `quickstart.md` e conferir `Editor/PlayerInteractionSelectorTests.cs`. Aceite — ler nos três estados da fruta, voltar a usá-la e ainda conseguir abordar um morador próximo.

## 6 · US4 · Alta · Acompanhar e encerrar a isca

- [X] T011 [US4] Em `Missions/LureMission.cs`, separar fruta guardada, colocada, espera, aproximação e fuga. Expor o contexto ativo a `IslandDialogue.Hints.cs` e `CompanionHints.cs` sem exigir o depoimento de Caio ou a última anotação da lista.
- [X] T012 [US4] Em `Missions/LureMission.cs` e `CampaignDirector.cs`, encerrar a tarefa da isca na captura e na saída do Dia 1, inclusive se a cena interromper a atualização. Evitar que a tarefa reapareça. Conservar fatos, comparação, vínculos de abrigo e busca da cisterna.
- [X] T013 [US4] Conferir `Editor/CompanionHintsTests.cs`, `Editor/MissionRuleTests.cs` e US4 de `quickstart.md`. Aceite — instruções condizem com o animal e a tarefa da horta desaparece após a virada com ou sem isca no chão.

## 7 · US5 · Média · Visitar Inês

- [X] T014 [P] [US5] Em `IslandDialogue.Loss.cs` e `IslandDialogue.Houses.cs`, orientar a visita conforme a atividade de Inês e dar uma pista à porta vazia. Manter as regras de acesso e encerrar a visita só após o encontro.
- [X] T015 [US5] Conferir a saudação abreviada da 250 em `IslandDialogue.Returns.cs` e as respostas de `IslandDialogue.Cast.cs`. Se restar pergunta sem opção, ajustar a apresentação de luto. Preservar a voz de Inês e a espera de Lara pela patrulha.
- [X] T016 [US5] Executar US5 de `quickstart.md` e conferir `Editor/DialogueMemoryTests.cs`. Aceite — encontrar Inês pela pista sem atravessar porta fechada, conversar e retornar sem apresentação ou pergunta indevida.

## 8 · US6 · Média · Descobrir o autor do visto

- [X] T017 [US6] Em `IslandInterfacePanels.cs`, tornar a marca legível na leitura ampliada sem nomeá-la. Em `InvestigationNotebook.cs` e `NotebookTitles.cs`, conservar E01 como fato e registrar cada confirmação ouvida com fonte e título próprios.
- [X] T018 [US6] Em `Missions/PhotoMission.cs`, oferecer pergunta neutra antes da confirmação e a pergunta de significado depois. Permitir a confirmação na conversa e ao mostrar o aviso. Preservar E05, M03_Visto e assuntos já liberados nos reencontros.
- [X] T019 [US6] Conferir `Editor/NotebookTests.cs` e US6 de `quickstart.md`. Aceite — passar pelas quatro combinações de ordem e salto da discussão sem autoria antecipada, duplicata ou bloqueio da investigação.

## 9 · US7 · Média · Encontrar Nuno

- [X] T020 [US7] Em `IslandDialogue.Hints.cs`, `CompanionHints.cs` e `CompanionVoice.cs`, usar a situação de Nuno no primeiro pedido manual e deixar o comentário de Artur para uma pausa. Respeitar a saída antecipada do píer em `FirstMissionGuide.cs`.
- [X] T021 [US7] Conferir `Editor/CompanionHintsTests.cs` e US7 de `quickstart.md`. Aceite — H ou direcional para cima fornece local e característica reconhecível antes e depois da mudança de turno, inclusive após pular a cena.

## 10 · US8 · Média · Ler a saída sob chuva

- [X] T022 [P] [US8] Coordenar início e dissipação em `ArrivalRain.cs`, `HeavyRain.cs` e `FirstRain.cs`, inclusive se a leitura interromper a entrada da chuva. Aliviar os traços sobre o trio e as legendas sem adiar o objetivo.
- [X] T023 [P] [US8] Em `PlayerInteractionPrompt.cs`, atrasar apenas os atalhos durante a primeira chamada. Preservar a ação ativa, o relógio e a legenda.
- [X] T024 [US8] Comparar as duas rotas de `quickstart.md` em `output/Qualidade251/US08/`. Aceite — saída visível enquanto Lara chama, atalhos depois e transição de chuva gradual nas duas rotas.

## 11 · US9 · Média · Entender o resgate

- [X] T025 [P] [US9] Em `RescueWave.cs` e `PierRescue.cs`, distinguir pressão, soltar, espera, puxada válida e falha nos comandos, na corda e na postura de Lara. Conservar tempos, penalidade e duas puxadas.
- [X] T026 [US9] Em `PierRescue.cs`, ajustar a oferta da mão de Artur durante o corte da contagem. Verificar o gesto em `Cinematics/CinematicActor.cs` antes de alterar qualquer pose compartilhada.
- [X] T027 [US9] Conferir `Editor/RescueWaveTests.cs` e US9 de `quickstart.md`. Aceite — distinguir uma falha e dois acertos sem áudio, com e sem ajuda, e ver o rosto de Artur ao contar.

## 12 · US10 · Média · Isolar a cadeira vazia

- [X] T028 [P] [US10] Em `Cinematics/SceneStage.cs` e `Cinematics/CinematicTake.cs`, identificar no Editor a âncora da cadeira em M02_PorDoSolMorte. Ajustar a composição por fachada preservando a porta e os móveis após saída ou salto.
- [X] T029 [US10] Registrar os três planos em `output/Qualidade251/US10/`. Aceite — ver a cadeira antes do nome nas casas dos Costa, de Raul e dos Pires, sem sobreposição visual nem objeto residual após reiniciar.

## 13 · US11 · Acabamento · Gestos e perseguição

- [X] T030 [US11] Em `Cinematics/CinematicTake.cs` e `Cinematics/CinematicActor.cs`, conferir a associação dos objetos e ajustar o apoio do casaco durante o abraço da M07 e a pose do peixe antes de pousá-lo na M08. Restringir os ajustes a essas tomadas.
- [X] T031 [P] [US11] Em `PolicePatrol.cs` e `HotelActor.cs`, variar fase da passada e direção do olhar por agente, preservando sincronismo dos passos, locomoção, detecção e busca.
- [X] T032 [US11] Conferir `Editor/PolicePatrolTests.cs` e comparar sequências em `output/Qualidade251/US11/`. Aceite — mão e peixe distinguíveis em movimento, patrulheiros com poses próprias, perseguição e captura preservadas.

## 14 · Validação conjunta e entrega

- [X] T033 Executar a passagem final de `quickstart.md` na base integrada. Registrar em `tasks.md` resultados, Console e evidências dos onze casos, incluindo retorno a Nuno, mapa e trio nas escadas.
- [ ] T034 Registrar em `output/Qualidade251/estreia.md` o teste com uma pessoa em sua primeira partida. Conferir Nuno, pegadas com fruta, fonte do visto e explicação das contagens sem orientação externa. Distinguir resultados de pendências.
- [X] T035 Após aceite e validação da entrega, revisar o diff, atualizar `tasks.md` e `NOTES.md`, integrar a 251 à main preservando trabalho local e conferir a integração e o fluxo afetado.

## Dependências e paralelismo

T001 → T002 → T003. A partir daí, cada história tem aceite próprio. Dentro de cada história seguir a ordem indicada, exceto T022 com T023 e T030 com T031. Na mesma árvore, serializar US2 → US3 → US4 → US7 pelas edições compartilhadas. US6 aguarda US3 se houver trabalho simultâneo nos painéis. US11 espera US9 e US10 para editar atores e tomadas. A validação no mesmo Editor é sequencial.

| Trabalho | Exemplo independente após a base |
|---|---|
| US1 e US2 | Bolsa e data do livro, T004 com T006 |
| US3 e US5 | Rastro e porta dos Costa, T008 com T014 |
| US4 e US8 | Isca e chuva, T011 com T022 |
| US6 e US7 | Registro do visto e direção para Nuno, T017 com T020 após US3 e US4 |
| US9 e US10 | Corda e âncora da cadeira, T025 com T028 |
| US11 | Objetos da festa e patrulha, T030 com T031 |

**Primeira entrega jogável** — US1, da bolsa à planta e de volta. Em seguida validar US2–4 em conjunto antes dos ajustes de diálogo e encenação. Concluir US1–11 antes de T033 → T034 → T035.

## Diário de execução · 28/12/2026

**34 de 35 concluídas.** Falta só a T034, o teste com uma pessoa em sua primeira partida, que Bruno decidiu manter pendente. Resumo em duas folhas, [US1 a US6](../../output/Qualidade251/casos-1-a-6.jpg) e [US7 a US11](../../output/Qualidade251/casos-7-a-11.jpg). As outras capturas citadas abaixo ficam só neste Mac.

Testes por trechos em Ilha_Principal com dispositivos virtuais. Os arquivos de texto registram também tentativas de preparação. Em US03, o primeiro bloco usa teclado e o segundo, controle. O campo tarefas ficou sem os IDs no primeiro bloco. Em US02, na primeira tentativa com Caio perto de E15 já lida, a releitura venceu a conversa. A exceção de prioridade vale só para a disputa do rastro inédito com a fruta. Para falar com o morador, sair de cima do rastro. A virada com perda de Raul confirma a fruta guardada sem recolhimento forçado.

- **T001, T002** — 251 avançou por fast-forward de 72d49170 até 31d8ddc1. Notas locais conciliadas, galeria e spec preservadas, feature.json na 251. Unity 6000.3.25f1 na raiz Freyja, Ilha_Principal sem alterações em Edit Mode. Antes da atualização do Editor, zero erros e 166 avisos.
- **T003** — Base 31d8ddc1. [Bolsa antes](../../output/Qualidade251/US01/antes.txt) reproduzida em Play Mode com entrega simulada por ReceiveHat. Enter e A não abrem a planta, baixo pula do foco 0 ao 2. Sem erro novo na partida. Inspeção confirmou texto “hoje”, prioridade da fruta, dica vinculada a Caio e visita fixa. A saudação de luto já foi abreviada na 250. Para os demais casos, usar as rotas do [roteiro](quickstart.md), F3 para estados isolados e as tomadas da 249 como referência, com nova verificação a cada história. A atualização inicial reportou metadados de pacote UnityGLTF, sem falha de compilação.
- **T004** — Uma opção por linha na bolsa. A mesma ação atende clique, Enter e A. A planta e as telas de missão voltam pela chave do item sem zerar a rolagem. Compilação aprovada e Console sem erros antes do Play Mode.
- **T006** — LureMission.Compare identifica o Dia 1 e o total de 33 tanto na página quanto no fato. ToCompare e o horário de RegisterEntry seguem intactos. Validação separada em T007.
- **T008, T009** — MissionSpot.Bait distingue as duas ações da fruta. A disputa usa o ID de E15 e o caderno. A mesma seleção alimenta a ação e o contorno. Quatro casos adicionados em MissionRuleTests, execução em T010.
- **T011** — GardenHint fornece o contexto da horta direto a CompanionHints. A busca, a fruta e os estados de aproximação e fuga têm respostas próprias. Casos com e sem Caio adicionados para T013.
- **T012** — FinishHunt encerra a isca na captura e em CampaignDirector.Sunset. Uma guarda impede reabertura e mantém a fruta guardada e a origem. Viradas a conferir em T013.
- **T005** — 5 testes FocusRing aprovados. [Play Mode](../../output/Qualidade251/US01/depois.txt) com ReceiveHat, teclado e controle virtuais e clique na Game View. Item comum não abre tela. Chapéu sozinho e em 7º abre a [planta](../../output/Qualidade251/US01/planta.png), mantém um registro e volta ao foco 6, rolagem 334,50, com [teclado](../../output/Qualidade251/US01/voltaTecla.png) e [controle](../../output/Qualidade251/US01/voltaControle.png). A primeira entrada antecipada em Play interrompeu a restauração do Test Runner. Reabri Ilha_Principal limpa e repeti o teste.
- **T007, T010, T013** — Compilação concluída sem erros. 276/276 testes Freyja.Prototype.Tests passaram, incluindo Campaign 10, PlayerInteractionSelector 12, MissionRule 23 e CompanionHints 16. Editor restaurado em Ilha_Principal, zero erros e quatro avisos. As verificações jogáveis seguem abertas.
- **T010** — [Play Mode](../../output/Qualidade251/US03/horta.txt) com M01/E11 preparados, posição e inventário simulados, E15 removida entre leituras. E e A abriram o rastro nos três estados. Alvo Rastro_Lagarto, [comando](../../output/Qualidade251/US03/hortaControle2.png) e [leitura](../../output/Qualidade251/US03/pistaControle.png) conferidos. Deixar e recolher exigiram nova pressão. [Mauro](../../output/Qualidade251/US03/mauro.png) pôde conversar perto da horta.
- **T007** — Duas viradas pela campanha, relógio levado a 17h59 e cenas puladas. M01/E11 e posições preparados. [E no Dia 1](../../output/Qualidade251/US02/dia1.txt) às 12h13, perda de Marina, 30 antes do desembarque. [A no Dia 2](../../output/Qualidade251/US02/dia2.txt) às 08h01, cura sinalizada na preparação, 31 antes do desembarque. [Primeira](../../output/Qualidade251/US02/livro1.png) e [segunda](../../output/Qualidade251/US02/livro2.png) leituras datam os 33 na chegada. O comando antigo voltou nas duas e respondeu [sem a data da mina](../../output/Qualidade251/US02/antigo.png).
- **T011, T013** — Revisão da caça. A fala podia durar mais que o movimento indicado. Conferir o cancelamento da legenda ao passar de comer a alerta, sem cortar falas avulsas. Viradas e captura já observadas.
- **T007** — Matriz completada também com [leitura cedo sem perda](../../output/Qualidade251/US02/cedoSemPerda.txt) e [leitura tardia com perda de Raul](../../output/Qualidade251/US02/tardeComPerda.txt). As quatro viradas mantiveram a cisterna e 30 ou 31 antes da polícia. Fruta guardada confirmada novamente sem interferir no comportamento do animal.
- **T011** — CompanionVoice passa a retirar só a dica ativa da horta quando muda a ação indicada, após a atualização do animal. Compilação passou. Teste da transição em T013.
- **T013** — Em Play Mode, H e direcional com início de M02 e posições preparados. [Busca](../../output/Qualidade251/US04/buscaTecla.png), [espera](../../output/Qualidade251/US04/esperaReal.png), [fuga provocada](../../output/Qualidade251/US04/fugaReal.png) e [captura com E](../../output/Qualidade251/US04/captura.txt). A [fala de aproximação](../../output/Qualidade251/US04/comendo.png) saiu no [alerta](../../output/Qualidade251/US04/alerta.png), e [novo pedido](../../output/Qualidade251/US04/parar.png) orientou parar. [Fala avulsa preservada](../../output/Qualidade251/US04/legenda.txt). Estados de Caio e origens de Mauro e banca simulados. Conferidos os vínculos que habilitam os convites, sem jogar a fuga da polícia. Nas viradas com fruta guardada e no chão, M02 encerrou, fatos e cisterna ficaram. A primeira preparação usou recolhimento direto durante a refeição. A partida com perda de Raul confirmou o caso guardado sem essa intervenção. 21/21 testes Companion após o ajuste e nenhum erro novo no Play Mode.
- **Verificação do lote** — Último Play Mode com zero erros e 64 avisos, incluindo avisos de ações Studio. As exceções de restauração do Test Runner e de conexão do Unity Pipeline foram isoladas em tentativas anteriores. Compilação sem falha. Ilha_Principal limpa fora do Play Mode, auto tick restaurado e `git diff --check` sem problemas.
- **T022, T023** — Primeira chuva com emissão única, faixa central menos densa e dissipação em seis segundos. Atalhos aguardam a primeira chamada, mantendo relógio e interação. Verificação de câmera em T024.
- **T025, T026** — RescueWave separa pressão, soltura, espera e resultado. O comando só exibe botão quando pede uma ação. Corda e postura respondem à tensão. Oferta de Artur mais baixa e curta só no resgate. Teste adicionado sem mudar período, repuxo ou penalidade.
- **T014, T015** — Inês orienta a visita pelo prédio atual. A batida não libera acesso. Perguntas atualiza a pista e só a conversa encerra o passo. Saudação da 250 preservada após inspeção de Returns e Cast. Dois casos de memória incluídos.
- **T028** — Editor confirmou cadeira INT-044 em (1,60, 0, −0,90) local e banco dos Costa em (370,80, 18,64, 31,27). SceneStage identifica o banco, CinematicDirector o passa ao Hide/Dispose já existente de CinematicTake só na perda de Marina. Sem editar móveis nem portas.
- **T030, T031** — Editor confirmou Casaco_Bebe com Helena na M07 e Peixe com Caio na M08. Gola na mão direita e peixe erguido à frente do peito só nessas tomadas. Segunda passada deslocada e olhares alternados sem mudar detecção. Conferir animação e sincronismo em T032.
- **T017, T018** — Marca desenhada em tinta no aviso ampliado. E01 continua observação. E05 e VistoLuana documentam as fontes, a pergunta de significado depende da confirmação. Verificar quatro ordens em T019.
- **T020** — Nuno localizado pela posição e atividade no pedido manual. Longe dos amigos, a direção aparece no cartão. Comentário de Artur reservado para pausa. Novos casos em CompanionHintsTests.
- **T016** — Três partidas com o Dia 1 adiantado por atalhos, pôr do sol atravessado pela campanha e sorteio preparado para Marina. Sem conhecer Inês, bater nos Costa indica a Casa dos Seixas, Perguntas repete a pista, ela se apresenta pela porta e a visita encerra. Apresentada no Dia 1, não se apresenta de novo. Nos retornos, só um gesto, sem pergunta em aberto. [Registro](../../output/Qualidade251/US05/visita.txt).
- **T019** — As quatro combinações passaram, com teclado e controle. Sem autoria antes da confirmação, E05 ou VistoLuana como depoimento, nenhum registro repetido. A marca não aparecia no aviso ampliado porque o giro de `GUI.matrix` também deslocava a área. Agora ela é desenhada depois de `EndArea`. [Registro](../../output/Qualidade251/US06/ordens.txt).
- **T021** — H e direcional no píer, longe dos amigos e após a troca de turno, com a discussão vista e pulada. O comentário sobre Artur só saiu sem pedido, com a pausa adiantada por script. Entre 11h e 14h30 o silêncio é da cena da folha rasgada. [Registro](../../output/Qualidade251/US07/dicas.txt).
- **T024** — As duas rotas passaram. Na leitura imediata, o sol saltava de 0,66 para 1,16 quando a discussão começava. `HeavyRain` mantém o céu fechado enquanto a cena suspende a chuva e o abre em cerca de 3,5 s. Até o Armazém, 15 m andados com controle, atalhos só depois do chamado e sol de volta em 6 s. [Registro](../../output/Qualidade251/US08/chuva.txt).
- **T027** — Uma falha e dois acertos, com e sem ajuda. Bruno apontou que, no “Trinta e três”, a mão de Artur parecia bater na prancheta. A palma cruzava o caderno. Agora ela se oferece ao lado dele, barra Breno e volta à página para anotar, com o rosto livre. Quem pulava a abertura levava o vento da tempestade ao resgate, e a fumaça do motor cobria a tomada dos pés. O vento termina em `BreakMotor`. [Registro](../../output/Qualidade251/US09/resgate.txt).
- **T029** — Raul, Lídia e Marina com a cadeira isolada antes do nome. Porta e banco somem só durante a cena e voltam ao pular no meio e ao reiniciar. [Registro](../../output/Qualidade251/US10/cadeiras.txt).
- **T032** — Mão no casaco e peixe visíveis. O peixe dava meia-volta no ar ao baixar, corrigido em `CinematicActor.Put`. Na patrulha, o atraso de 0,21 s contava sobre a pose parada e virava 0,08 do ciclo na caminhada, quase em uníssono. Passou a um quarto do ciclo, recuperado aos poucos depois de cada parada (`Officer.Alternate`). Na busca, os dois fitavam o mesmo ponto por 2 s, e agora cada um olha para um lado. Alerta de 1,05 s, busca de 5 s e captura preservados. Limite: com Nilo parado num beco, os dois se sobrepõem por instantes na quina (0,3 m). Em duas fugas andando, mantiveram 0,99 m ou mais. As rotas da 249 não mudaram. [Registro](../../output/Qualidade251/US11/policia.txt).
- **T033** — Passada por trechos no código final. US1 a US4 repetidas com teclado, inclusive a virada com a isca no chão. Resgate, discussão vista, retorno a Nuno, que retoma a hora da entrega, e mapa com o alto igual ao da câmera, com controle. O trio subiu e desceu a escadaria do largo sem ninguém preso, com Lara e Breno a até 3,6 m. 288 testes Freyja.Prototype.Tests aprovados. Console com zero erros, e nenhum dos avisos vem de código da 251. Dia 1 adiantado por atalhos, posições e dispositivos simulados. [Registro](../../output/Qualidade251/Conjunta/passada.txt).
- **T034** — Pendente por decisão de Bruno. [Ficha](../../output/Qualidade251/estreia.md).
- **T035** — Diff revisado, notas atualizadas e 251 integrada à main local em 28/12, sem push.
