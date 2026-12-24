# 244 · Plano

*Etapa 1 aprovada em 23/12. Etapa 2 aprovada em 23/12. A etapa 3 é planejada depois da avaliação da 2.*

## Etapa 1 · Andar juntos

### Base

- `CompanionParty` cuida dos dois. Nasce do `CinematicDirector`, como a campanha e o guia da M01, e não exige mudança na cena salva.
- A rotina deles fica suspensa enquanto acompanham Nilo (`NpcActivityController.Suspended`). O relógio e os sinais do dia continuam chegando, então a rotina volta no ponto certo ao pôr do sol.
- `IslandWaypointWalker` ganha o modo de seguir. Ele continua sendo o único dono do `NavMeshAgent`.
- `CompanionTrail` guarda o caminho andado por Nilo. Cada amigo mira um ponto desse rastro, atrás dele. Com espaço dos dois lados, andam lado a lado. Em escada ou passagem estreita, em fila.

### Regras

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

### Riscos

- Nilo anda a 3 m/s e corre a 5,4 m/s. A rotina anda bem mais devagar, então o passo dos dois precisa acompanhar a velocidade para o pé não deslizar.
- Mudanças da 241 ainda sem commit mexem em `PlayerInteractionPrompt` e `IslandDialogue`. Aqui, tocar o mínimo nesses arquivos.

## Etapa 2 · Dicas

As falas estão em [dicas.md](dicas.md).

### Base

- `CompanionHints` escolhe a dica a partir do que está no caderno, da hora e das cenas que já aconteceram. É só regra, sem cena, e os testes percorrem todas as situações. A M01 vem antes da M02, na ordem em que o caderno mostra.
- `CompanionVoice` decide quando falar, ouve o botão e desenha a fala. Nasce do `CinematicDirector`, como o grupo. A cena salva não muda.
- A fala usa a legenda das cenas ao vivo: nome em azul, texto em marfim e o tamanho escolhido em Configurações. Fica de 3 a 6 s, conforme o texto.
- O que a dica lê do caderno fica em arquivo próprio, `IslandDialogue.Hints.cs`, para não disputar com a etapa 4 da 241.
- `H` e direcional para cima estão livres na exploração. O direcional ganha um símbolo em `KeyGlyph`, e o atalho “Dica” aparece nos primeiros minutos, como os do caderno e do inventário.

### Regras

| Situação | O que acontece |
| --- | --- |
| Primeiro toque | Observação. Se um deles já comentou esse passo sozinho, vem logo a direção |
| Novos toques | Repetem a direção até o passo mudar |
| 40 s de exploração sem avanço | Observação. Avanço é registro novo, passo novo ou lugar novo |
| Continua sem avanço | Segunda observação após mais 60 s e direção após mais 120 s. Depois se calam até haver avanço |
| Passa a menos de 4 m de uma pista e se afasta 7 m sem ler | Um comentário por pista, na partida |
| Fala espontânea a menos de 60 s da anterior | Não sai |
| Conversa, cena, leitura, menu ou cena ao vivo por perto | Ninguém fala, e o tempo não conta |
| Quem falaria está a mais de 15 m, na mina ou na gruta | O botão repete a última dica, com “Nilo lembra” no lugar do nome. Sem dica anterior, mostra o objetivo |

- O objetivo escrito continua aparecendo quando o passo muda ou Nilo chega a um lugar novo. Só o lembrete dos 40 s dá lugar à fala.
- O convite de Lara para o largo, hoje um aviso de 2,5 s, passa a usar a mesma legenda.
- Nenhuma dica entra no caderno. Com o lagarto no ombro, nenhuma cita Artur.

### Riscos

- A 243 ainda vai encadear a dedução da M02. As dicas dependem dos registros do caderno, então a tabela precisa ser revista quando ela entrar.
- Uma fala fixa mente se o morador sair do lugar. Hoje só Ivo sai, às 17h. Um teste compara cada direção com as agendas.
