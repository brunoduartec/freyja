# 245 · Plano

*Etapas 1 e 2 escritas, sem validação no Unity. A etapa 3 é planejada depois da avaliação da 2.*

## Etapa 1 · Todos têm abrigo

- `IslandWeather.Raining` diz se chove. Por enquanto, só o painel F6 escreve nele.
- `RainShelter` nasce do `CinematicDirector`, como `CompanionParty`, e não muda a cena salva. Ele suspende a rotina de quem precisa se abrigar e a devolve no fim da chuva.
- O deslocamento usa o modo de seguir do `IslandWaypointWalker`, que já corre com o passo certo. As agendas em JSON não mudam.
- Está coberto quem está dentro de uma construção (`BuildingReveal`), porque nem todo telhado tem colisor. Fora delas, o telhado é medido na hora, com raios de cima para baixo em cinco pontos do corpo e as mesmas camadas que param as gotas. Por isso o levantamento sai da própria cena, e uma casa movida não exige refazer lista.

| Situação | O que o morador faz |
| --- | --- |
| Trabalho da hora com todos os lugares cobertos | Corre para lá e a rotina continua |
| Trabalho ao ar livre, ou fora do horário | Corre para o ponto coberto dele e espera |
| Ponto de casa na porta, sem telhado | Usa um lugar livre dentro da construção mais próxima da porta |
| Casa cheia ou sem interior | Usa a construção seguinte mais próxima |
| Joaquim na ilhota | Volta pela mina, no passo normal da rotina |
| Conversa com Nilo | Termina a conversa e depois corre |
| Lara e Breno das 6h às 18h | Seguem com Nilo. À noite, valem as regras dos moradores |
| Preso por 4 s | Só reaparece no abrigo se o lugar atual e o abrigo estiverem fora da tela |

Risco principal: casas pequenas com família grande e portas estreitas. O levantamento do F6 mostra quem ficou em casa e quem foi para outra construção.

## Etapa 2 · Correr e proteger o rosto

- `RainGuard` ergue as mãos em `LateUpdate`, com as contas de `HandPose` já usadas no barco e nas cenas. Não há clipe novo: a corrida continua a mesma.
- A altura da testa e a frente do cabelo ou do chapéu são medidas uma vez por morador, na malha deformada. A pose acompanha a cabeça.
- Mão deitada em viseira sobre a testa. Quem tem braço curto, como Tomás, põe a palma diante do rosto.
- `RainShelter` ergue as mãos de quem corre ao ar livre e as baixa sob o telhado. Enquanto corre, o morador não oferece conversa a Nilo.
- `CompanionParty` cuida de Lara e Breno. Com Nilo parado por 1,2 s, ou num lugar em que os três não cabem, eles procuram telhado até 12 m, em anéis. Voltam quando ele anda. Na casa apertada, entram com ele enquanto chove, e a regra da spec 244 de esperar fora vale só no tempo seco.
- Mãos baixas na conversa com Nilo e na passagem da mina.

## Chuva do começo

- `FirstRain`, criado pelo `CinematicDirector`, conduz a pancada: chuva assim que Nilo ganha o controle, chamados até Nilo entrar, espera e fim. O tempo só conta com o jogador andando.
- O destino é o Armazém do cais, achado pela mesa de registro de Artur (`vida_registro`). O galpão do píer, onde fica o aviso, é outro prédio e está vazio. `CompanionParty.Rally` manda os dois na frente e `RainShelter.Refuge` atrai quem está ao ar livre a até 45 m.
- `HeavyRain` saiu de `Scripts/Debug` para `Scripts/Prototype` e entra também na versão final. O F6 usa a mesma chuva.
- `IslandDialogue.Errand` põe o objetivo passageiro na frente do da etapa. As etapas da M01 não mudam.
- `ArrivalRain` (246) cobre a abertura e o resgate. Ao fim, `YieldToStorm` a apaga em 1,5 s enquanto `HeavyRain` engrossa. As tábuas molhadas e o reflexo do lampião ficam até a chuva passar. Nuno, que a 246 deixa no píer, volta à rotina e corre também.
