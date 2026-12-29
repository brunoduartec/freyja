# 241 · Tarefas

## Etapa 1 · Menus, letra e controle

- [X] T001 `IslandInput` e `FocusRing`, com testes de Editor da navegação
- [X] T002 Botões de pular, correr e agir no `InputSystem_Actions`; B não solta o personagem
- [X] T003 Letra e barra de rolagem próprias em caderno, painéis, inventário e aviso de foco
- [X] T004 Título, pausa e confirmação de saída
- [X] T005 Configurações: volumes, legenda, tela cheia, resolução e qualidade
- [X] T006 Leitura, entrega e fim do dia com foco
- [X] T007 Caderno, mapa, inventário, conversa e escolha de pista com foco
- [X] T008 Conversar e examinar com o controle; nomes dos botões por aparelho
- [X] T009 Play Mode só com controle e só com teclado, do título à C04
- [X] T010 Capturas em 1280×720, 1920×1080 e 2560×1080, legenda em 100% e 140%, contraste medido
- [X] T011 Testes de Editor e Play Mode

**Evidência, 23/12.** A missão 1 foi do título à C04 só com controle simulado (57 s) e só com teclado simulado (113 s). O mouse foi conferido por cliques simulados em abas, Fechar, menu, volume e qualidade. Contraste nas capturas: menor valor 5,0, na fala antiga da conversa em 1280×720. Testes: 396 de 396 no Editor e 82 de 82 em Play Mode na última rodada completa. As duas rodadas anteriores tiveram uma e duas falhas, em testes de NPC diferentes, que passaram quando rodados sozinhos.

**Não verificado.** Controle físico, nomes dos botões em PlayStation e Switch, tela cheia e troca de resolução na build.

**Limites.** Escrever hipótese pede teclado.

## Etapa 2 · HUD

- [X] T012 `KeyGlyph`: tecla e botão desenhados, com testes de Editor
- [X] T013 `HudPlate`: ação, aviso, lugar e atalhos na mesma placa
- [X] T014 `SunDial`: arco de sol com 18h, “Anoitecendo” e noite
- [X] T015 Atalhos dos primeiros minutos
- [X] T016 Gatos no mapa do caderno; minimapa e etiqueta removidos
- [X] T017 Ícones em pular cena, voltar e encerrar
- [X] T018 Play Mode com teclado e com controle
- [X] T019 Capturas em 1280×720, 1920×1080 e 2560×1080, contraste medido
- [X] T020 Testes de Editor e Play Mode

**Evidência, 23/12.** A missão 1 foi do título à C04 só com controle simulado (56 s) e só com teclado simulado (113 s). Nas três resoluções nada saiu cortado. Menor contraste medido no HUD: 6,6, em “Anoitecendo”. Os atalhos sumiram no fim do prazo, o do caderno voltou com uma pista nova e sumiu depois do Tab. Testes: 406 de 406 no Editor, 10 deles novos. Em Play Mode, 81 de 82; `DeactivatingTargetInExitPhaseReleasesReservation`, de NPC, falhou na rodada completa e passou sozinho.

**Também corrigido.** O mapa do caderno procurava a ilha na posição antiga, 400 m a oeste, e desenhava só mar. O relevo voltou a aparecer. O desenho em ângulo continua na etapa 3.

**Não verificado.** Controle físico e símbolos do PlayStation na tela, que só têm teste de Editor.

## Etapa 3 · Mapa ilustrado

- [X] T021 `IslandMapView`: a mesma conta para o desenho e para as marcações, com teste de Editor
- [X] T022 Camadas do desenho exportadas da cena por menu do Editor
- [X] T023 `Source/Mapa/tinta.py`: traço, telhas, encostas, areia, árvores e mar
- [X] T024 Mapa do caderno em página dupla, com os cinco lugares novos e a ilhota depois da visita
- [X] T025 Nilo, destino e gatos na vista nova; marca para quem está encoberto
- [X] T026 Posições medidas contra a cena
- [X] T027 Missão 1 só com controle e só com teclado
- [X] T028 Capturas em 1280×720, 1920×1080 e 2560×1080, contraste medido
- [X] T029 Testes de Editor e Play Mode

**Evidência, 23/12.** Nos 14 lugares do mapa, o ponto marcado e o desenho diferem menos de 0,1 m. Missão 1 do título à C04 só com controle simulado (76 s) e só com teclado simulado (82 s). As setas alcançam as 16 opções do mapa cheio. Nada cortado nas três resoluções. Menor contraste: 4,6, na letra do gato Rute. Testes: 409 de 409 no Editor, 3 deles novos. Em Play Mode, 80 de 82; `UnreachableDestinationFailsWithCleanup` e `CancelDuringEntryLeavesNoProps`, de NPC, falharam na rodada completa e passaram sozinhos. O primeiro parou num aviso do Editor sobre o pacote `unitygltf`.

**Também mudou.** Os canteiros da horta não existem na cena, por isso os terraços saem vazios no desenho. Um lugar conta como visitado a 8 m, contra 7 m antes. O mapa abre no lugar mais perto quando não há destino.

**Não verificado.** Controle físico e a leitura do mapa em TV ou tela pequena.

## Etapa 4 · Caderno

- [X] T030 Títulos dos registros e id próprio para a cena da tira azul, com testes
- [X] T031 Fio azul, papéis e moldura em `NotebookArt`
- [X] T032 Listas, página do registro, pergunta em aberto e confronto
- [X] T033 Hipótese em papel pautado, com os registros ao lado
- [X] T034 “Mostrar pista” e “Rostos” no mesmo desenho
- [X] T035 Todas as páginas só com controle e só com teclado; missão 1 do título à C04
- [X] T036 Capturas em 1280×720, 1920×1080 e 2560×1080, contraste medido
- [X] T037 Testes de Editor (422/422) e Play Mode (82/82)

**Evidência, 23/12.** Só com direção e confirmar, todas as opções das seis abas e do confronto são alcançadas, com controle e com teclado simulados. Missão 1 do título à C04, com o código final, só com controle simulado (56 s) e só com teclado simulado (120 s; a volta anterior levou 72 s, e a causa da diferença no roteiro de teste não foi investigada). Correr com Shift: cerca de 5 m/s, contra 3 m/s andando. Hipótese de 794 letras: o cursor entra no fim, o texto antigo fica e a página acompanha a escrita. Capturas em 1280×720, 1920×1080 e 2560×1080 sem nada cortado. Menor contraste medido: 4,9, em lugar e dia sobre a linha escolhida, antes de essa tinta ser escurecida.

**Também mudou.** Entrar no campo de hipótese pelo teclado selecionava tudo, e a primeira letra apagava o texto. A aba “Depoimentos” era cortada quando aberta. Fixar um registro não troca mais de página sozinho ao mudar de aba.

**Não verificado.** Controle físico e leitura em TV ou tela pequena.
