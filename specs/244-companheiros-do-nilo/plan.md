# 244 · Plano

*Etapa 1. As etapas 2 e 3 são planejadas depois da avaliação da anterior.*

## Base

- `CompanionParty` cuida dos dois. Nasce do `CinematicDirector`, como a campanha e o guia da M01, e não exige mudança na cena salva.
- A rotina deles fica suspensa enquanto acompanham Nilo (`NpcActivityController.Suspended`). O relógio e os sinais do dia continuam chegando, então a rotina volta no ponto certo ao pôr do sol.
- `IslandWaypointWalker` ganha o modo de seguir. Ele continua sendo o único dono do `NavMeshAgent`.
- `CompanionTrail` guarda o caminho andado por Nilo. Cada amigo mira um ponto desse rastro, atrás dele. Com espaço dos dois lados, andam lado a lado. Em escada ou passagem estreita, em fila.

## Regras

| Situação | O que fazem |
| --- | --- |
| Nilo parado | Param perto e não se reposicionam |
| Nilo vem na direção deles | Dão um passo para o lado. O corpo deles não barra Nilo |
| Presos ou a mais de 15 m | Voltam a um ponto do caminho fora da tela |
| Nilo muda de lugar no escuro (mina, cena) | Reaparecem ao lado dele antes de a tela clarear |
| Casa pequena, mina, gruta, andar sem navegação | Esperam no último ponto do rastro do lado de fora, sem tapar a porta |
| Conversa de Nilo com morador | Saem do enquadramento |
| Cena | Somem se não têm papel; com papel, só a cópia aparece |

- A casa comporta os três quando o piso de entrada tem pelo menos 11 m² livres de navegação. Entram em Armazém, Salão, Igreja e nas casas de Batista, Costa, Faria e Neves. Nas demais construções, esperam na porta.
- A trilha do farol tem uma emenda na malha de navegação, numa área que só os dois usam. A rota dos moradores não muda.
- `E` para conversar com um amigo só aparece com Nilo parado, de frente e sem outra ação ao alcance.
- No começo da M01, Lara sai do grupo, guia pela rotina atual e volta ao chegar ao largo.

## Riscos

- Nilo anda a 3 m/s e corre a 5,4 m/s. A rotina anda bem mais devagar, então o passo dos dois precisa acompanhar a velocidade para o pé não deslizar.
- Mudanças da 241 ainda sem commit mexem em `PlayerInteractionPrompt` e `IslandDialogue`. Aqui, tocar o mínimo nesses arquivos.
