# 249 · Tarefas de Dois a mais no cais

[Plano](plan.md) · [Estado](data-model.md) · [Contratos](contracts/patrulha.md) · [Aceite](quickstart.md)

Caminhos C# relativos a `Freyja/Assets/_Project/Scripts/Prototype/`. Roteiros em `Freyja/Assets/_Project/Resources/Cinematics/`. Arquivos Police* são novos. [P] permite trabalho paralelo quando as dependências indicadas estiverem prontas. Em cada aceite, registrar aqui a evidência de compilação, Console e Play Mode. Guardar capturas em `output/Policia249/`.

## 1 · Preparação

- [X] T001 Conferir a versão de CampaignDirector.cs e IslandDialogue.cs frente ao luto do playtest. Registrar em research.md a sequência real da manhã e variantes com morte.
- [X] T002 Medir na Ilha_Principal o cais, caixotes, fundos, escola, casas e mina com a câmera real. Registrar rotas viáveis e abrigos públicos em research.md após T001.

## 2 · Base comum

- [X] T003 Cobrir em Editor/PoliceStateTests.cs contagem, eventos repetidos, virada, reinício e ausência de interferência em Campaign.Possessed.
- [X] T004 Implementar em PoliceState.cs e CampaignDirector.cs presença por fase, total atual, registro histórico da manhã e prioridade do pôr do sol.
- [X] T005 [P] Extrair de HotelEscape.cs e HotelEscape.Cap.cs a criação das duas cópias provisórias para PoliceCast.cs. Preservar aparência, originais e rotinas.
- [X] T006 Verificar Editor/PoliceStateTests.cs e Editor/CampaignTests.cs e reproduzir o hotel até o resgate. Registrar em output/Policia249/Base/.

## 3 · US1 · P1 · Dormir no bote e ver a polícia chegar

Aceite independente com noite e chegada vistas ou puladas separadamente terminando nos caixotes.

- [X] T007 [P] [US1] Criar M02_NoiteNoBote.asset e animar a caminhada com mochilas, o embarque com apoio mútuo e os dois se deitando. Conferir mãos, peso, balanço e Nilo no cais no enquadramento que abre a manhã.
- [X] T008 [US1] Em CampaignDirector.cs e CompanionParty.cs, tocar a cena após o desfecho do dia 1, preservar Bury e suspender seguidores até o reencontro. Ver ou pular leva uma vez a Turn e mantém os dois a bordo em M05_TrintaEUm.asset.
- [X] T009 [P] [US1] Criar M05_Desembarque.asset com aproximação da lancha, amarra, furo do motor, gesto de Nuno, riscos, pergunta e Lara puxando Nilo. Legendar e marcar o reencontro após M05_TrintaEUm.asset.
- [X] T010 [P] [US1] Preparar em Cinematics/PoliceLanding.cs lancha, cabo, cópias, olhares, apoios e enquadramento. Reutilizar Cinematics/CinematicTake.cs e o movimento de barco existente.
- [X] T011 [US1] Encadear em CampaignDirector.cs e Cinematics/CinematicDirector.cs manhã, luto aplicável e cena. Unificar fim e pulo, consumir o comando e transferir o par à primeira caminhada rumo ao Armazém.
- [X] T012 [US1] Validar o cenário 1 de quickstart.md com e sem morte, reinício, objetivo da escola e visibilidade sem áudio. Registrar em output/Policia249/Chegada/.

## 4 · US2 · P1 · Fugir do cais até a escola

Aceite independente com dois caminhos de fuga e uma captura, inclusive sem casa amiga.

- [X] T013 [P] [US2] Cobrir em Editor/PolicePatrolTests.cs recuo, oclusão, perda e retomada de contato, suspensão, captura única e fim do dia.
- [X] T014 [US2] Implementar em PolicePatrol.cs ronda comum, paradas, espera do parceiro, desvio de portas, recuperação de rota e primeira volta entre cais e escola.
- [X] T015 [US2] Implementar em PoliceSight.cs e PolicePatrol.cs visão por agente, suspeita, perseguição, busca no último ponto, captura com caminho livre e retorno à ronda.
- [X] T016 [P] [US2] Criar PoliceRefuge.cs com HouseAccess.cs e HouseDoors.cs. Revalidar acesso, escolher abrigo público alternativo e afastar a dupla antes da retomada.
- [X] T017 [US2] Integrar CompanionParty.cs e CompanionTrail.cs para esconder e reposicionar o trio sem detecção dos seguidores, inclusive em portas estreitas e chuva.
- [X] T018 [P] [US2] Sinalizar direção e estados em PoliceHud.cs e IslandAudioDirector.cs com gesto, passos e aviso visual legível sem cor ou áudio.
- [X] T019 [US2] Coordenar em IslandInterfacePanels.cs, PlayerInteractionController.cs e Missions/MissionBoard.cs pausa, caderno, cenas, diálogos, portas e bloqueios durante corrida. Cancelar busca ao virar o dia.
- [X] T020 [US2] Executar cenário 2 de quickstart.md com teclado e controle. Medir tempo de alerta, busca e retorno, calibrar em PolicePatrol.cs e registrar em output/Policia249/Fuga/.

### Evidência da primeira entrega · 27/12/2026

- T001–T006 · [Medições](research.md). Título, quarto e prólogo com atalho para o embarque até o resgate na câmera real. O início da investigação e o fim do dia foram ensaiados por atalhos separados. Compilação aprovada no Unity 6000.3.25f1. [245 testes passaram e os dez de polícia passaram novamente após os ajustes](../../output/Policia249/Base/testes.txt).
- T007–T012 · [Galeria local](../../output/Policia249/index.html). Cura e morte de Raul ensaiadas separadamente. Desembarque com Raul morto chegou a 34. Em outra partida, [Espaço na noite e A no desembarque](../../output/Policia249/Chegada/pulos.txt) preservaram a sequência 31 → 33 → 35 e o controle no abrigo. Poses e contato de mãos ainda pedem avaliação do Bruno. Usamos uma cópia do casco existente com motor e os dois modelos provisórios do hotel.
- T013–T020 · [Ronda](../../output/Policia249/Fuga/ronda.txt) e [controles](../../output/Policia249/Fuga/controles.txt). Com chuva e dispositivos simulados, o caderno parou a dupla nos dois controles. Foram usados reposicionamentos para disparar recuo, corrida e perda de contato. Alerta de 1,05 s, busca de 5 s e retomada protegida por 4 s. [Captura](../../output/Policia249/Fuga/casa.txt) manteve o item de teste e o registro, com o trio na casa dos Batista após simular a apresentação de Luana. Virada para dia 3 com nova ronda. Sem partida integral ou avaliação auditiva nesta etapa.
- Console · SearchDatabase lançou ArgumentOutOfRangeException antes de Novo jogo como na 248. Corrigida referência destruída na saída de Play Mode. Uma consulta de ensaio enviou ao controlador um ponto sem piso válido e derrubou o Editor. Reaberto o projeto e repetida a validação com pontos verificados. Sem erro dos scripts da entrega na execução final.

## 5 · US3 · P2 · Investigar sob vigilância

Aceite independente até o fim do dia 2, com retomada da mina e caminhos alternativos.

- [X] T021 [P] [US3] M01–M02 em Missions/StepMission.cs, Missions/LureMission.cs e IslandDialogue.Missions.cs. Plantar o relato do bote, ensinar o atalho e ganhar abrigo pela fruta sem fechar aviso ou Nuno.
- [X] T022 [P] [US3] M03–M04 em Missions/PhotoMission.cs e Missions/MineMission.cs. Revelar a passagem nas fotos, proteger galerias, mostrar a ronda na saída e manter progresso entre dias.
- [X] T023 [US3] M05 em Missions/VoiceMission.cs e Missions/GutterMission.cs. Alternar interrogatório e caminho livre, preservar os três pontos de escuta, a etiqueta, o cerco e a entrega.
- [X] T024 [P] [US3] M06 em Missions/PumpMission.cs. Relacionar acusação, testemunha alternativa e prova da água, com acesso seguro às bombas e retomada fora de ordem.
- [X] T025 [US3] Em Missions/MissionBoard.cs e CrabChallenge.cs reservar intervalos seguros nos desafios, exigir praia livre, proteger 40 s e liberar ao terminar, falhar ou cancelar.
- [X] T026 [US3] Ampliar PolicePatrol.cs para escola, entradas da mina, praia e vila. Respeitar rotinas, ausências, chuva e locais reservados. Garantir passagem sem ajuda de morador.
- [X] T027 [US3] Revisar prólogo a M06 em IslandDialogue.cs, DialogueMemory.cs, CompanionHints.cs, InvestigationNotebook.cs e NotebookTitles.cs. Distinguir ajuda, medo, luto, tiro visto, relato e hipótese sobre Maura.
- [X] T028 [US3] Executar cenário 3 de quickstart.md, incluindo rotas sem amizade, testemunha morta e cura de Luana. Registrar em output/Policia249/Investigacao/.

## 6 · US4 · P2 · Salvar a vila e partir

Aceite independente a partir do dia 3 com festa concluída e frustrada.

- [X] T029 [P] [US4] M07 em Missions/PierMission.cs, Missions/SluiceMission.cs e M07_LadoALado.asset. Atrair a dupla ao abastecimento, preservar o confronto histórico e abrir janela para as comportas.
- [X] T030 [P] [US4] M08 em Missions/FeastMission.cs e M08_Mesa.asset. Permitir devoluções e lampiões em ordens diferentes, manter dez casas e preparar o relato da costa oposta com fonte alternativa.
- [X] T031 [US4] M09 em CampaignDirector.cs, Missions/CrossingMission.cs e M09_PartidaPolicial.asset. Mostrar a saída conjunta, descontar dois uma vez e encerrar ronda antes da travessia. Manter o final sem festa.
- [X] T032 [US4] Atualizar M07–M09 em IslandDialogue.Missions.cs, CompanionHints.cs, InvestigationNotebook.cs e NotebookTitles.cs. Conferir contagem, pistas, luto, Vítor e despedida de Ivo.
- [X] T033 [US4] Seguir quickstart.md em Play Mode para testar os dois finais e a partida pulada. Registrar contagens e ausência da ronda em output/Policia249/Desfecho/.

## 7 · Campanha e arte final

- [ ] T034 Executar cenário 4 de quickstart.md sem atalhos. Registrar tempos das três curas, captura, morte, contribuições e travessia em output/Policia249/Campanha/. Ajustar rondas e repetir trechos afetados.
- [X] T035 Consolidar em GDD.md decisões implementadas, contagens e falas. Atualizar NOTES.md e este tasks.md com provas, pendências e estado da versão provisória.
- [ ] T036 Após Bruno fornecer os dois modelos, substituir os provisórios em PoliceCast.cs e ajustar quepes, apoios, escala e animações no hotel, lancha e rua. Preservar GUIDs e regras.
- [ ] T037 Comparar os enquadramentos do cenário 5 de quickstart.md, testar fuga e captura com arte final e registrar em output/Policia249/Elenco/. Conferir diff, testes afetados e integração validada à main em tasks.md.

### Evidência da segunda entrega · 27/12/2026

Ensaios em Play Mode sem som, por um roteiro temporário já retirado do projeto. Ele posicionou Nilo, adiantou o relógio e entregou o lagarto por atalho.

- T021–T024 · Relato do bote (Nuno, dia 1), subida por trás da padaria (Ivo), casas abertas (Mauro, Rita), passagem nas fotos, passos na boca da mina, espera na escuta da voz e Osvaldo como segunda testemunha do recibo.
- T025–T026 · [Desafios](../../output/Policia249/Investigacao/ensaio_Desafios.txt): a dupla deixa voz, calha, comportas, píer, degrau e lampiões e volta depois. [Caranguejos](../../output/Policia249/Investigacao/ensaio_Caranguejos.txt): 40 s sem interrupção. [Rondas](../../output/Policia249/Investigacao/ensaio_Rondas.txt) da vila, encosta, praia e barco. A dupla ficava presa nos bancos do largo, fora da malha de navegação, e agora os contorna.
- T027 · [Falas](../../output/Policia249/Investigacao/ensaio_Falas.txt): os 30 moradores, Lara e Breno falam da dupla nos dias 2, 3 e 4, com no máximo cinco perguntas por pessoa.
- T028 · [Interrogatórios e conversa na câmera do jogo](../../output/Policia249/Investigacao/vigilancia.jpg). [Capturas](../../output/Policia249/Investigacao/ensaio_Captura.txt) nas quatro rondas, [mina](../../output/Policia249/Investigacao/ensaio_Mina.txt) e [luto](../../output/Policia249/Investigacao/ensaio_Luto.txt).
- T029–T032 · Nuno ou Lídia antecipam a espera no píer, que também acontece sozinha das 9h às 13h do dia 3. Vítor ou André contam do bote visto na costa oposta. A [partida](../../output/Policia249/Desfecho/partida.jpg) dura 18,6 s.
- T033–T034 · [Três curas](../../output/Policia249/Campanha/ensaio_CampanhaTresCuras.txt), 33 → 35 → 33. [Uma morte e partida pulada](../../output/Policia249/Campanha/ensaio_CampanhaComMorte.txt), 34 → 32. [Festa frustrada](../../output/Policia249/Campanha/ensaio_FestaFrustrada.txt): a M09 não abre.
- [576 testes aprovados](../../output/Policia249/Campanha/testes.txt).
- **Pendente em T034** · Partida inteira jogada sem atalhos, com teclado e com controle, medindo a hora de cada cura.

## Dependências e entregas

T001–T002 → T003–T006 → US1 → US2 → US3 → US4 → T034–T035. **Primeira entrega jogável até T020.** Avaliar cada trecho antes de ampliar o percurso. Só T036–T037 aguardam os modelos após o dia 13.

Paralelismo possível entre T003 e T005, T007, T009 e T010, T013 e T016, T021 e T022, T029 e T030. Integrar cada par antes do aceite da etapa.

### Ajustes de 28/12

- [x] Estender a [colcha](../../output/Policia249/Ajuste/M02_NoiteNoBote1.png) sob Lara e Breno e ajustar os apoios em `PoliceLanding.cs`. Fonte em `Source/Blender/Colcha249/`.
- [x] Mostrar a [corrida até a varanda](../../output/Policia249/Ajuste/M05_Desembarque1.png) antes da aproximação da lancha. Em Play Mode, com a cena completa e [pulando](../../output/Policia249/Ajuste/Pulo.png), nenhum dos policiais via os três na retomada. 258 testes de `Freyja.Prototype.Tests` passaram. Persiste a exceção de SearchDatabase do Editor ao iniciar.
