# Validação no Mac, em ordem

*30/12/2026. Reúne o que as specs 245, 252 e 253 e a revisão de falas de 30/12 deixaram para o Unity 6. Tudo foi escrito na nuvem, sem Editor. Num ambiente com Unity 6 fora do Mac, como o do Codex, os passos 1 e 7a já podem rodar em lote. Pare no primeiro passo que falhar: os seguintes dependem dele.*

## 1. Compilar

1. Atualizar a `main`, abrir o projeto e esperar a importação.
2. Console sem erro novo. Se houver, anotar arquivo e linha e parar aqui.
3. EditMode, filtro `Freyja.Prototype.Tests`. Na nuvem, 200 testes passam, nenhum falha e 159 só rodam no Editor. Esses 159 são a novidade.

## 2. Abertura (252)

- A luz da atracação, às 5h42, deixa ver o corpo e o vulto.
- O marinheiro, que usa o corpo de Raul com outra cor, não parece Raul.
- O grito não estoura no volume normal.
- Na fuga do hotel, “Parem o barco, por favor!” e “Vão pegar a gente, gênio. Palavra dela.” cabem no tempo da legenda.

## 3. Dia 1, uma partida por possuído (245 e 252)

O F3 mostra e troca o possuído. Uma combinação por partida cobre tudo:

| Possuído | Fim | Olhar |
| --- | --- | --- |
| Artur | Cura por prova | Confrontos no caderno e última página com “prova” |
| Rosa | Entrega errada e depois cura | Relógio adianta 1h15, lagarto volta à horta, câmera da cura nova |
| Nuno | Cura por palpite | Última página com “palpite”, câmera da cura nova |
| Rita | Morte e, em outra partida, cura | Luto na manhã seguinte, câmera da cura nova |

Nas quatro, a M01 também fecha a volta falando com Rosa e Caio.

## 4. Lagarto sem explicação (30/12)

Pegar o lagarto sem ter falado com Dalva nem com Joaquim.

- Com H, Lara manda perguntar a Joaquim e diz que Elisa sabe o caminho.
- Elisa responde “Como eu chego ao casebre do Joaquim?”, e Joaquim explica para que o bicho serve.
- Entrar na mina com o lagarto no ombro não o prende nem o esconde.

## 5. Mina no escuro (253)

- Antes da planta: o escuro assusta, mas dá para andar até os vagonetes. Ajustes em `alcanceNoEscuro`, `forcaNoEscuro` e `Penumbra`.
- O vidro dos lampiões está apagado.
- A alavanca, em (392,7; -24; 21,3), não atravessa o poste nem fecha a passagem.
- Pegar o chapéu antes das tábuas numa partida e depois delas em outra.
- Refazer a M06, que usa o fundo da mina.

## 6. Dias 2 e 3

- Uma cura por prova em cada dia.
- Falas novas da polícia: ouvir seis moradores no Dia 2, dois deles ajudados antes, e conferir se o texto cabe na caixa.

## 7. Salvar e continuar (245)

a. PlayMode, `ResumeGameTests`: a ilha volta numa tarde do Dia 2 com mina aberta, polícia em terra e Rosa como possuída do Dia 1.

b. À mão, sair para o título e usar `Continuar` em cada ponto. Tudo deve estar como antes:

- Dia 1, com duas pedras do degrau no lugar e a terceira na mão. A da mão volta para o chão.
- Dentro da mina acesa, com um desvio virado e o vagonete em pé.
- Dia 2, com a dupla em terra e Nilo no cais. Ela não pode pegá-lo na volta.
- Dia 3, com três casas convidadas e quatro lampiões acesos.
- Durante a cena da morte: ao continuar, morre a mesma pessoa.

c. `Novo jogo` com partida guardada pede confirmação, e o fim da história apaga o arquivo.

## 8. Acusar no caderno (254)

a. Em Hipóteses, `Desconfiar de alguém`, escolher um rosto e duas peças, só com controle e depois só com teclado. Voltar uma página de cada vez com o botão de voltar.

b. Dia 1: acusar um inocente e entregar. A tela já traz as duas peças. O lagarto foge, passa 1h15 e a frase fica riscada no caderno. Acusar outra pessoa e curar no mesmo dia.

c. Dias 2 e 3: uma cura pela acusação em cada um. A página do dia começa em branco e a anterior continua legível.

d. Sair com uma acusação escrita e `Continuar`: ela volta igual.

## 9. Roteiro que joga sozinho (30/12)

`CampaignRehearsal` joga os três dias e a travessia: conversa com todos, erra uma entrega, acusa, cura, espera o pôr do sol e chega à última página. Começa no cais, depois da abertura. Pode ser rodado logo depois do passo 1.

Em lote, com o Unity da versão do projeto e sem `-quit`:

```
<Unity> -batchmode -projectPath Freyja -runTests -testPlatform PlayMode -testFilter "Freyja.NpcWorldAgendas.Tests.CampaignRehearsalTests" -testResults Freyja/Logs/Roteiro/testes.xml -logFile Freyja/Logs/Roteiro/unity.log
```

- São cinco partidas, uma por possuído e uma sem nenhuma cura. Cada uma tem até 40 minutos. Para começar por uma só, acrescente `.ThreeDaysWithoutACureAlsoEnd` ao filtro.
- Para rodar os outros testes de Play Mode sem ele, use `-testCategory "!Roteiro"`.
- No jogo, o F3 tem os mesmos botões em `Jogar os três dias sozinho`. Eles recomeçam a ilha e não mexem na partida guardada.
- O relatório fica em `Freyja/Logs/Roteiro/roteiro-<possuído>.md`: onde travou, com dia, hora, tela e posição, os erros do Console e os atalhos usados.
- O que ele não prova: caminhada entre os lugares, abertura, desafios de habilidade, polícia dos Dias 2 e 3, leitura, som e imagem.

## 10. Leitura do Bruno

Falas novas das specs 252 e 253 e de `PoliceVoices.cs`. Marcar as que não soam como a pessoa.

## 11. Igreja com cruz e vitrais (01/01)

1. Console sem erro em `Vitrais.shader` e sem aviso de script ausente em `Igreja_180/Cruz e vitrais`.
2. De fora, às 11h e às 21h: cruz inteira no alto da torre, rosácea sobre a porta, dois vitrais ao lado do banco, acesos à noite. Conferir se as flores não atravessam o vidro.
3. Dentro, às 9h, 12h e 15h30: as cores caem no piso, nos bancos e em Nilo e andam com o sol. Cruz da torre, molduras e vidros somem com as paredes e voltam ao sair.
4. Entrar e sair três vezes, e passar da igreja para uma casa vizinha: nada fica aceso nem invisível.
5. O altar com telhadinho não aparece, só o de pedra com toalha. Atrás do altar, a cruz não prende Nilo. Se a luz ficar forte ou fraca, mudar `_SunStrength` e `_SkyStrength` em `Luz_Vitral.mat` e as constantes `SUN, SKY` de `vitrais.py`.

## 12. Farol, sino e ilha para mexer (01/01)

Tudo por código, sem mexer na cena. Nada disso rodou no Unity 6.

1. **Farol:** depois das 18h o facho gira (uma volta em 15 s) e uma luz passa pelo chão. Conferir a força do facho de longe e dentro da sala da lente. A alavanca fica na sala do vigia, perto da mureta de frente para a câmera: ver se não atrapalha a porta nem a escada. Apagar à noite deve durar até alguém acender; acender de dia deve se acertar sozinho ao escurecer. Salvar e continuar com ele apagado.
2. **Sino:** puxar a corda na torre. Três badaladas, corda descendo e sino balançando. Ver se o eixo do balanço está certo.
3. **Luneta:** no mirante, `E` abre a vista. Ver o mar e o céu em perspectiva, se o tubo não aparece na frente e se parar num lugar anota o nome no mapa. `Esc` fecha.
4. **Sentar:** uma cadeira de mesa, uma poltrona, o sofá dos Nogueira, um banco da igreja e um banco de fora. Ver se Nilo fica virado para a frente, na altura certa, e levanta onde estava.
5. **Lampiões:** um de dentro de casa, um da rua e um da igreja, de dia e de noite. Ver se acende o lampião certo.
6. **Bichos e praia:** carinho num gato, milho para as galinhas, 15 conchas, pedra no mar (parado, virado para a água).
7. **Prioridade do botão:** ao lado de um morador, de uma pista e de um item, a placa deve oferecer essas ações, e não o objeto. Conversar com Lara e Breno perto de móveis continua possível.
8. **Desempenho e ruído:** andar pelas casas e ver se a placa troca de texto demais. Peça comum perde para as outras em `Weight`; para tirar uma, apagar a linha em `IslandTouches.Rules.cs`.

## 13. Morte às escondidas, noites e lembranças (spec 258, 01/01)

1. Importar, conferir o Console (`M02_Faca`, `M02_FacaVista`, `Faca_Cozinha.prefab`) e rodar o EditMode.
2. **Isca:** no Dia 1 sem cura, às 16h30, seguir a vítima. Ela avisa "Me chamaram ali atrás", anda até os fundos de uma casa e o possuído já espera. Entregar o lagarto às 17h30 cura, e os dois voltam à rotina.
3. **Facada sem ver:** longe dos dois às 18h. Sombra preta, mão tremendo com a faca para baixo, grito, braço no alto e corte para o preto antes do golpe. Repetir com os quatro suspeitos e nos Dias 2 e 3. Ver se a câmera não entra na parede e se a faca fica na mão.
4. **Facada vista:** a menos de 16 m, com vista livre. Aparece o rosto, e o caderno diz quem foi.
5. **Trancos:** só sem morador por perto, nunca com a casa cheia.
6. **Noite 1:** Nilo no cais às 20h, lanterna, relógio parado, vila vazia, portas trancadas com vozes. Achar a faca, ler o registro no Armazém, pegar o chapéu na praia, seguir a luz até a mina e falar com Joaquim.
7. Guardar no meio da noite, fechar e continuar: mesma noite, mesma faca. Deitar: galo, desembarque e moradores andando.
8. **Noite 2:** bater na casa dos Marçal, manivela, cisterna, recibo, bombas e Joaquim. Deitar também no casebre.
9. **Manhã seguinte:** quem matou não lembra, Vítor culpa outra pessoa e Cecília não acredita. Sem saber quem foi, nenhuma pergunta entrega o nome.
10. **Lembranças:** curar e conversar de novo; sem cura, perguntar do sono no dia seguinte.
11. Rodar o roteiro automático com e sem cura, até a última página.

## 14. Tarefas de Lara e Breno (01/01)

Spec 257, tudo por código. Atalhos no F3: “257: propor agora” e “257: terminar a tarefa”. A proposta só sai depois da primeira chuva e, no Dia 1, depois de Luana.

1. **Propor e responder:** um dos dois propõe na legenda e aponta. Conversar com quem propôs: a saudação repete a proposta, com mandar e “Agora não”. Conversar com o outro: “Vai você”.
2. **Ir e trabalhar:** quem foi anda até o lugar, para ao lado da pessoa e olha para ela, sem entrar em móvel. Passar por perto: uma fala, uma vez. O outro continua com Nilo.
3. **Voltar:** cerca de uma hora do jogo (90 s) depois, chega, conta e aponta. O caderno ganha o próximo passo. Nada entra nos registros antes de Nilo perguntar ou mexer.
4. **Achados:** gorro e garrafa no cais, folha no salão, tábua na horta e régua no salão. Ver se aparecem no chão, à vista e ao alcance, e se o gorro parece um gorro.
5. **Ouvido:** mandar Lara ouvir no largo. A frase aparece em Hipóteses, e não nos registros.
6. **Confiança:** na ficha da pessoa, “Casa … : desconfia / conversa / confia”. Sobe com a ajuda e cai com a entrega errada.
7. **Salvar com alguém fora** e continuar; deixar anoitecer com alguém fora; chuva, cena e polícia durante a tarefa. A pessoa sempre volta.
8. **Dias 2 e 3:** ver se um discorda do outro e se os chamados rareiam depois de três ignorados.

## 15. Cinco técnicas visuais (01/01)

Tudo por código, sem mexer na cena. Nada disso rodou no Unity 6.

1. **Testes:** `GroundMarksTests`, `JumpGraceTests` e `LoosePartsTests` em EditMode. Console sem erro em `GroundMarks.shader` e `CaisVisualProof.shader` e sem aviso de `LooseParts`.
2. **Marcas:** pegadas de Nilo, Lara e Breno na areia e na terra, na direção do passo, sumindo em até 45 s na terra (na areia, ver o passo 18) e ausentes em pedra e madeira. Patas da pista até o lagarto, sumindo quando ele é pego. Patas no barro da calha. Marca de arrasto junto ao corpo, só enquanto ele está lá.
3. **Conversas:** os dois rostos nítidos e o fundo desfocado, de perto, com alguém sentado e na câmera elevada. Conferir o halo em volta das pessoas e a saída para uma cena. Ajuste no F4, `Desfoque nas conversas`; em 0, desliga.
4. **Tranco:** na captura pela polícia (e Nilo reaparece longe), na batida do motor, na queda do marinheiro e no auge da cura. O tempo volta ao normal sempre, também pausando durante ele.
5. **Pulo:** pular logo ao sair de um degrau e apertar pouco antes de pousar. Um aperto, um pulo; nenhum depois de fechar uma conversa.
6. **Partes soltas:** Rosa, Dalva, Elisa e Joana andando (saia sem rasgar nem atravessar demais as pernas), cabelo de Lara e mochila de Nilo correndo. Contorno de interação e cenas sem mudança. Anotar o custo no Profiler com o largo cheio.

## 16. Procurar, mexer e fazer, caderno novo e escolhas (spec 256, 01/01)

Tudo por código e modelos novos em `Resources/Missions`. Nada disso rodou no Unity 6.

1. Importar, conferir o Console e rodar o EditMode inteiro.
2. **Objetos no lugar:** entrar nas casas de Artur, Pires, Nogueira, Batista, Amélia Faria, Neves e Seixas e ver se algum objeto flutua, afunda ou atravessa outro. Posições em `HouseSearch.Finds.cs`.
3. **Olhar de perto:** boné, agulha de osso, relógio e baú, com teclado, controle e mouse. A câmera não entra na parede, o objeto volta ao lugar e o botão não disputa com conversa nem porta.
4. **Com as mãos:** tiras de Artur, fio da rede, folhas de Nuno, caderno de Rita, só com teclado e só com controle. Repetir com cada um dos quatro possuído: o mesmo objeto mostra a repetição.
5. **Prova:** acusar com duas conversas (Lara reclama e a cura vale como palpite) e com uma coisa e uma fala (vale como prova).
6. **Ser pego:** mexer nos papéis com Artur dentro de casa. Ele reclama, passa um quarto de hora e lembra na conversa seguinte.
7. **Dia 2:** quadro e globo só de dentro da sala, caderno no quarto de Luana, gaveta de Sara, martelo na escada do largo. Tocar o sino: a dupla sobe à igreja por uma hora.
8. **Dia 3:** mala no cais depois da cena, degrau solto, berço, caixas de Mauro.
9. **Caderno:** abas Hoje, Pessoas, Ilha e Mapa, com teclado e controle; preencher uma pergunta da Ilha e ver a frase na última página.
10. **Escolhas e festa:** rede de Celina, etiqueta de Luana, tira de Ivo; no dia seguinte alguém comenta. Na mesa da festa, os objetos assentam no tampo sem atravessar pratos nem mãos.
11. Guardar e continuar com objetos vistos, escolhas feitas e perguntas preenchidas. Rodar o roteiro automático nas quatro partidas com cura.

*Depois do passo 7, atualizar `tasks.md` da 245, da 252 e da 253 e `NOTES.md`.*

## 17. Chão molhado (01/01)

Feito na nuvem, sem Unity 6. A conta do shader foi desenhada num navegador com o terreno e as texturas do jogo, sem luz, grama nem modelos da cena.

1. Importar, conferir o Console (`WetGround.shader`) e rodar `WetGroundTests`.
2. **Chegada:** ao ganhar o controle no cais, esplanada, tábuas e chão já estão molhados, com pingos nas poças. Ver se as tábuas não brilham demais (`SlabGloss` em `WetGround.cs`).
3. **Chover e secar:** F6, `Chuva forte`, no largo. O chão escurece em uns 10 s e as poças crescem em 40 s. Ao parar, somem pelas bordas em até 5 min. `Encharcar` e `Secar o chão` pulam a espera.
4. **Onde não molha:** dentro das casas, sob o beiral e em gente e móveis. Entrar na Venda e na casa de Artur com o chão encharcado, porque o piso delas fica a 2 cm do terreno.
5. **Câmeras:** exploração, isométrica, conversa e cena. A mancha não desliza nem treme quando a câmera anda. Às 22h a poça fica escura.
6. **Nível do mar:** chuva e pegadas usavam 1,2 m, e o mar está em 0. Conferir respingos na esplanada e pegadas na praia baixa, sem nada sobre a água.
7. Anotar o custo no Profiler com o largo cheio, seco e molhado. Seco, o efeito não desenha nada.

## 18. Pegadas que afundam na areia (01/01)

Feito na nuvem, sem Unity 6. O shader foi desenhado num navegador com a areia e o relevo da praia.

1. Importar, conferir o Console (`GroundMarks.shader`) e rodar `GroundMarksTests`.
2. **Relevo:** andar na praia às 8h, 12h e 17h. A marca parece funda, e não um calombo: a parede do lado do sol fica escura e a do lado oposto, clara. À noite sobra uma marca fraca.
3. **Fundura:** correr e cair de um pulo marcam mais que andar. Lara e Breno também deixam pegadas.
4. **Tempo:** longe da água a pegada dura 2 min e meio. Na beira, some em uns 9 s. Com chuva, some cinco vezes mais depressa.
5. **Moradores:** todos deixam rastro na areia e na terra, do tamanho do próprio pé. Seguir Artur ou Caio perto do cais e Tomás no lugar dos caranguejos. O rastro de Nilo não some por causa deles. Ver o custo no Profiler ao meio-dia.
6. Na terra, a pegada lisa de antes continua igual. Patas, arrasto e mancha também.

## 19. Regras ditas e festa ligada às curas (01/01, spec 259)

Feito na nuvem, sem Unity 6. Só as regras foram testadas. Os atalhos ficam no F3.

1. Importar, conferir o Console e rodar `MannersTests`, `FeastTiesTests` e `FeastDialogueTests`.
2. **Regras:** no Dia 1, não falar com Dalva até as 10h30. Breno e Lara contam os três dias e o lagarto, sem atropelar cena nem conversa. O caderno guarda "Regras" e o objetivo mostra "Dia 1 de 3". Repetir falando com Dalva antes: a conversa deles não toca.
3. **Jeito de falar:** "Anotar o jeito de falar" aparece para todos, cabe na tela com teclado e controle e não empurra outra opção para fora. Anotar o possuído e mais um objeto cura com prova; anotar alguém normal não prova nada.
4. **Duas pistas:** na entrega, escolher uma terceira solta a mais antiga, e o contador mostra "n de 2".
5. **Passeio:** curar antes das 17h e aceitar o convite. A pessoa anda até o píer (Dia 1), a cisterna (Dia 2) ou o largo (Dia 3) sem travar. O achado não flutua nem afunda. F3, `Passeio: começar o do dia`, pula a espera. Às 17h30 acaba sozinho.
6. **Festa com curas:** os curados oferecem chamar uma casa, e mais uma com o passeio. Quem foi curado por palpite só oferece depois da explicação.
7. **Festa com morte:** deixar alguém morrer no Dia 1. O enlutado entrega o objeto, ele fica no banco do largo perto da lista, e só então a casa vem. Na mesa, objetos assentam no tampo.
8. **Última página:** quem trouxe quem e os lugares vazios cabem na página.
9. Guardar e continuar no meio do passeio e com o objeto do luto na mão.
