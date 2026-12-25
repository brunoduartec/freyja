# 245 · Tarefas

## Feito na nuvem (24/12)

- [x] T001 Transição entre clipes (`PoseBlend`), pés mais próximos (`NaturalStance`) e último trecho andado.
- [x] T002 38 gestos de ofício com ferramenta, peças e efeitos.
- [x] T003 Pesos da saia corrigidos em Rosa, Joana e Clara, para a saia não rasgar ao sentar e ajoelhar.
- [x] T004 33 postos com mobília própria, medidos ao começar o jogo.
- [x] T005 Agendas de 29 moradores, exceção de Mauro na M01 e testes novos.
- [x] T006 Roça do leste: 96 canteiros, cerca, espantalho, carrinho e barril; menu e gerador.

**Conferido:**
- Agendas, por script, minuto a minuto das 8h às 18h: no máximo 4 moradores em 6 m fora da aula (eram 7) e 2 trocas no mesmo minuto (eram 6). Só Ivo e Helena conversam, às 17h.
- Gestos, num banco de prova com os 28 modelos que têm ofício: mãos a até 2,6 cm do trabalho, laços sem salto acima do ritmo do próprio gesto e pés parados (até 0,9 cm). [Prancha](../../output/Oficios245/Oficios-Prancha.jpg).
- Roça, sobre as alturas do terreno da cena: campo plano a 7,1 m, trilha com até 12° de rampa. [Prévia](../../output/Oficios245/Roca-Leste.jpg).
- Código do jogo e o menu da roça compilados contra bibliotecas do Unity, sem erro novo. Os testes de Editor foram escritos e compilados, mas não rodaram.

**Depois de juntar a `main` com a 242 e a 244:** as dicas de Lara e Breno mandam procurar Rosa na praia, e os cinco moradores que elas citam já estão no posto às 6h.

## No Mac (24/12, 6000.3.25f1)

- [x] T007 Importado e compilado sem erro. `Pecas.png` entrava como cubemap e o FBX criava material solto: corrigido nos `.meta`.
- [x] T008 Roça montada e cena salva. Cinco pontos do campo com caminho completo desde o largo, nada flutuando. Desligadas (não apagadas) 18 plantas soltas pelo menu e 3 flores que atravessavam Joaquim. [De perto](../../output/Oficios245/Capturas/Roca-perto.jpg), [no jogo](../../output/Oficios245/Capturas/Roca-jogo.jpg).
- [x] T009 Editor 460/460, Play Mode 82/82. O teste do banco leste mudou: cobra os mesmos 5 cm e 2° quando a ação começa, porque o último trecho agora é andado.
- [x] T010 Um dia em tempo real, com os 31 moradores medidos das 8h às 18h: todos chegam ao posto (o mais lento em 57 s), nenhum salto de posição, no máximo 4 em 6 m fora da aula. Mãos em média a 4 mm do trabalho; o pior instante é de Osvaldo, 3,1 cm. Nenhum aviso de posto. [Capturas de cada ofício](../../output/Oficios245/Capturas/).
- [x] T011 Volta da M01 à C04 e E02 andando, em ~4 min, com as dicas de Lara e Breno em cada etapa. Mauro espera na horta até o recado, Rosa está no varal, Caio vai à horta depois da C04. [Prancha](../../output/Oficios245/Volta-M01-C04-E02.jpg).
- [x] T011b Casas de Elisa, Clara e Joana e salão, fechados, abertos e fechados de novo: a louça some e volta certo e a estante velha não reaparece. Só as três chaminés de quem cozinha soltam fumaça. [Capturas](../../output/Oficios245/Casas242/).
- [x] T012 Tempo de quadro às 9h no Editor, mediana, 245 (duas sessões) contra a `main` 75fe819c: largo 5,1–5,7 ms contra 6,3–6,5; cais 5,0–5,3 contra 5,1–5,8; entrada da roça 5,3–5,6 contra 5,8–6,3. Dentro da margem de 1 ms; a diferença a favor é ruído de medição, não ganho comprovado.
- [x] T013 Mapa refeito com a costa nova e lugar “Roça” criado. [Captura](../../output/Oficios245/Capturas/Mapa-Roca.jpg).

**Corrigido no Mac:** Caio, Cecília e Joaquim paravam depois de um gesto (a ação publicada toca uma vez; agora dura o turno, `IActivityLastingPorts`). Caio andava sem a caixa e o cesto de pão de Joana não estava ligado (`carriesTo`). O posto de Inês na casa de Clara ficava sem caminho. A peça da cisterna cobria o poço da cena. A bola de Tomás não chegava à parede. As pontas dos pés de quem ajoelha entravam no chão. Dois testes novos cobrem o turno inteiro e o destino das cargas.

**Não conferido:** das 6h às 8h, porque a medição do dia começou com todos já nos postos das 8h.

## Revisão das mãos (24/12, pedida pelo Bruno)

- [x] T014 Punhos de todos os ofícios refeitos. **Causa:** o gesto dizia para onde iam os dedos e o dorso sem olhar o antebraço, e o punho dobrava além do que um braço faz em 49,7% das leituras. Além disso, o clipe de espera abria e fechava os dedos até 18° por baixo do gesto. **Agora:** `Tools/Oficios245/punhos.py` escolhe o giro natural a partir dos braços de cada morador, e `HandPose.Bend` fixa os dedos. Em 9.932 leituras, nenhuma passa do limite do teste (5° de folga; a pior sobra 2,6°) e toda mão fica a até 1,3 cm do lugar pedido. A mão também não gira mais de repente: o pico dos gestos calmos caiu de ~500 para até 355°/s. [Prancha](../../output/Oficios245/Maos-de-perto.jpg). As capturas de T010 são de antes desta revisão.
- [x] T015 Mãos fora do corpo e peças na mão. A malha de cada morador mostrou mãos que o atravessavam: Artur na barriga (11 cm), Mauro no quadril (10 cm), Cecília e Nuno na cabeça (mais de 7 cm), Inês e Dalva no rosto (3 cm). Resta contato leve: a mão livre de Mauro toca a coxa quando ele se curva (até 3 cm). Fruta, percevejo, pão, frascos, tampas, foto e livro agora ficam entre os dedos. O lápis e a agulha atravessavam a mão: o encaixe agora sai do ponto onde o polegar e o indicador de cada morador se encontram (`punhos.pinca`), e os outros dedos não entram na folha. Os dedos de Artur furavam a prancheta e os polegares de Elisa, a tampa: ele agora a segura pela borda, com a mão do lápis passando por fora, e ela pega o pote mais embaixo. A capina foi refeita por cálculo, com a mão livre na cintura. Joana leva o cesto com o punho reto (pendia até 45°).
- [x] T016 Depois da revisão: Editor 461/461 e Play Mode 82/82.

**Para mudar um gesto:** edite `gestos.py`, rode-o, use o menu `Freyja/Ofícios/Medir braços e mãos` e rode-o de novo, duas voltas. O teste `HandsReachTheWorkWithoutBentWrists` acusa o punho torto e a mão fora do lugar, no posto ou levando carga.

**Corrigido junto:** alunos flutuavam no banco, potes de Elisa, tábua de Nina, álbum de Amélia, enxada de Mauro, mão de Raul no motor, aviso de Cecília, concha de Clara, costura de Helena e braços de Tomás. Inês atende à mesa de jantar, André limpa o peixe numa tábua, Sara corrige sentada, Caio pousa a caixa sobre as outras, Joana leva o pão na mão e nenhum pedaço de pão fica no ar no balcão da venda.

**Mantido como estava:** o clipe de pesca de Vítor passa do limite só no arremesso (10–12% do tempo), e Bento, no balcão, até 8°. De perto, os dois parecem naturais.
