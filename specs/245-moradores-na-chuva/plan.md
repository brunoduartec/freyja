# 245 · Plano

*Etapa 1 em andamento. As etapas 2 e 3 são planejadas depois da avaliação da anterior.*

## Etapa 1 · Todos têm abrigo

- `IslandWeather.Raining` diz se chove. Por enquanto, só o painel F6 escreve nele.
- `RainShelter` nasce do `CinematicDirector`, como `CompanionParty`, e não muda a cena salva. Ele suspende a rotina de quem precisa se abrigar e a devolve no fim da chuva.
- O deslocamento usa o modo de seguir do `IslandWaypointWalker`, que já corre com o passo certo. As agendas em JSON não mudam.
- O telhado é medido na hora, com raios de cima para baixo em cinco pontos do corpo. Por isso o levantamento sai da própria cena, e uma casa movida não exige refazer lista.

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
