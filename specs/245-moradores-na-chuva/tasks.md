# 245 · Tarefas

## Etapa 1 · Todos têm abrigo

- [x] T001 `IslandWeather` e ligação com a chuva do F6.
- [x] T002 `RainShelter`: telhado, trabalho coberto, ponto próprio, corrida e retorno.
- [x] T003 Convivência com `CompanionParty`: cada um só devolve a rotina que suspendeu.
- [x] T004 Contagem ao vivo e levantamento em `output/Chuva/Abrigos.csv`, no painel F6.
- [ ] T005 Compilação e Console no Unity.
- [ ] T006 Levantamento na cena e correção de quem ficar sem abrigo ou fora de casa.
- [ ] T007 Play Mode: chuva às 8h, 12h, 16h e 22h, parada no meio da corrida, viradas de turno e de dia, conversa, Joaquim na ilhota.
- [ ] T008 Testes de Editor e Play Mode sem falha nova.

### Evidência (26/12, fora do Unity)

- T001 a T004 compilaram com o código real do projeto contra as bibliotecas da Unity 2021.3, com substitutos para entrada e interface. Nenhum erro nos arquivos da entrega. Nada rodou em Play Mode.

## Etapa 2 · Correr e proteger o rosto

- [x] T009 `RainGuard`: medida da cabeça, pose das duas mãos ou só da mão livre, entrada e saída suaves.
- [x] T010 `RainShelter`: mãos erguidas só ao ar livre e sem conversa durante a corrida.
- [x] T011 `CompanionParty`: mãos no rosto ao lado de Nilo e espera sob telhado a até 12 m.
- [x] T012 Pose conferida fora do Unity, na malha dos 31 moradores.
- [x] T016 Correção do teste do Bruno em Play Mode (26/12): Breno seguia com as mãos no rosto dentro de casa. O interior agora conta como coberto, e a mudança vale também para a escolha dos abrigos. Falta confirmar no Unity.
- [x] T017 Correção do segundo teste (26/12): Lara e Breno esperavam na chuva fora da casa apertada e agora entram. A busca de lugar dentro das casas parte do piso, porque falhava em cômodo alto e deixava moradores sem abrigo. Falta confirmar no Unity.
- [x] T018 Correção do terceiro teste (26/12): na cena, a chuva sumia e o som continuava. Som, vento, raios e mãos no rosto agora param juntos e voltam no fim da cena. Falta confirmar no Unity.
- [ ] T013 Compilação e Console no Unity.
- [ ] T014 Play Mode, na câmera do jogo: 7 moradores correndo, com Tomás, Bia, Duda, Breno (aba), Artur e Teresa.
- [ ] T015 Play Mode com Lara e Breno: Nilo parado perto e longe de telhado, dentro de casa pequena e em conversa.

### Evidência (26/12, fora do Unity)

- T012: a mesma conta, refeita em Python sobre os FBX, em 3 posturas por morador (93 casos), sem vértice da mão ou do antebraço dentro da cabeça. O corpo estava parado, com tronco e cabeça inclinados à mão: o clipe de corrida não foi usado.
- T009 a T011 compilaram com o código real, como na etapa 1, sem erro nos arquivos da entrega.

## Chuva do começo

- [x] T019 `FirstRain`, corrida de Lara e Breno, refúgio dos moradores, objetivos e falas. Compilou com o código real, fora do Unity.
- [ ] T020 Play Mode desde a abertura: correr ao armazém, conversar com duas pessoas, chuva passa, ler o aviso, M01 até Nuno.
- [ ] T021 Play Mode: pular a abertura, não entrar no armazém, ler o aviso na chuva, reiniciar no meio da pancada.
- [x] T022 Emenda com a chuva da 246 e integração à `main` a pedido do Bruno, em 26/12. Compilou com o código real, fora do Unity.
- [ ] T023 Play Mode: passagem do resgate para a chuva forte sem falha de imagem ou som, e Nuno correndo do píer.
