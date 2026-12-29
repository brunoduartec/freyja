# 247 · Diálogos com memória

Caminhos sob `Freyja/Assets/_Project/Scripts/Prototype/`. T001 fundamenta as três histórias. A revisão de voz T005 é independente de T002–T004. T006 junta os fluxos para T007.

- [x] T001 Levantar as fontes e os limites de conhecimento em research.md e data-model.md.
- [x] T002 [US1] Cobrir apresentação vista, pulada, indireta e reinício em Editor/DialogueMemoryTests.cs e separar a memória de IslandDialogue.Conversation.cs do caderno.
- [x] T003 [US1] Ligar apresentações ao resgate e às legendas em PierRescue.cs, OpeningSequence.cs e Cinematics/CinematicDirector.cs.
- [x] T004 [US2] Fazer reencontros e perguntas acompanharem os fatos em IslandDialogue.cs, IslandDialogue.Cast.cs, IslandDialogue.Crabs.cs e KnownFaces.cs.
- [x] T005 [P] [US3] Dar voz individual aos convites, recusas e perdas em Missions/FeastMission.cs, com teste em Editor/FeastDialogueTests.cs.
- [x] T006 [US3] Revisar tons, ações e transições em ItemReactions.cs, CompanionHints.cs, Missions/ e cenas, conferir as personas em vozes.md.
- [x] T007 Conferir compilação, Console, testes, Play Mode de quickstart.md, diff e integração.

## Evidência (26/12/2026)

- 235 testes de Edit Mode do jogo (`Freyja.Prototype.Tests`) passam. Compilação limpa e Console sem erros em Play Mode.
- Play Mode na Ilha_Principal, por roteiro: chegada vista e pulada, as duas entradas de Nuno, Luana, marmita e retornos de Ivo, os 32 interlocutores com duas voltas, objeto mostrado duas vezes, três dias, curas, luto dos Pires, convites, quarto dia e reinício. Conversa e reencontro sem novidade vistos na câmera do jogo.
- Corrigido na revisão final: Dalva dizia “meu sogro” (é irmã de Osvaldo), Luana chamava o pai de Ivo na E01 e Artur e Lara ofereciam assunto vencido no quarto dia.
- Falta jogar a campanha inteira à mão. Dias, curas e mortes foram simulados no roteiro.
