# Freyja · Bíblia de mecânicas

*Spec 160 · v0.1 · 2026-12-05 · Base: `GDD.md` v0.7.1, `docs/canon/decisoes-v0.7.md`, `Lore/plano_missoes.md`. Cada regra tem estados, transições, casos de borda e um exemplo numérico. Onde o texto diz "sistêmico", vale só para o modo posterior.*

## Vocabulário

- **Em terra:** moradores vivos na ilha mais visitantes que estão em terra no amanhecer. No dia 1, os três contam desde a chegada (a contagem do cais é 33). Visitante a bordo não conta.
- **Ausente:** morador que partiu da ilha. Na campanha escrita ninguém parte antes de Ivo no fim.
- **Dia:** do amanhecer ao pôr do sol. O relógio de partida roda só durante o dia jogável (duração real a calibrar no playtest).
- **Possuído escrito:** Artur (dia 1), Luana (dia 2), Ivo (dia 3). **Vítimas possíveis:** Artur → Raul, Lídia, Marina; Luana → Teresa, Clara, Joana; Ivo → Dalva, Mauro, Osvaldo.

## Cinematics de orientação

Durante a exploração, usar cinematics pontuais para despertar uma pergunta e sugerir uma ação possível, como seguir alguém, examinar um objeto ou voltar a um local conhecido. Reservar essas cenas para momentos em que a investigação ganha uma nova direção. As descobertas comuns continuam no fluxo da exploração.

Ao retomar o controle de Nilo, o jogador pode seguir a sugestão ou investigar outra pista. O que a cena mostra é uma observação. Cabe ao jogador interpretar o acontecimento e formular uma hipótese. Ver [Como se joga](../../GDD.md#como-se-joga).

## 1. Relógio de partida

**Estados:** `Parado` (menu, diálogo, leitura, caderno), `Correndo`, `Fim do dia`.

| Evento | Transição |
| --- | --- |
| Início do dia | `Parado` → `Correndo` quando o jogador recebe o controle |
| Abrir diálogo, caderno, leitura ou modal | `Correndo` → `Parado` |
| Fechar o que pausou | `Parado` → `Correndo` |
| Chegar ao pôr do sol | `Correndo` → `Fim do dia` e dispara a resolução (seção 8) |
| Deslocamento e investigação | Relógio avança continuamente |

**Casos de borda.** (a) Diálogo aberto no instante do pôr do sol: o relógio estava `Parado`, então o pôr do sol só ocorre quando ele fechar e o tempo restante for zero. (b) Cutscenes de resolução não consomem tempo. (c) Debug: aceleração sem mudar as regras.

**Exemplo.** Dia de 24 min reais; o jogador conversa 4 min; restam 20 min de relógio, não 16.

## 2. Estado da partida

**Dados:** dia atual, moradores vivos, moradores mortos, visitantes em terra, pessoa possuída hoje, lagarto (posição, estado), conhecimento do caderno, marcadores de conversa, estado de ato (cura concluída), eventos do dia.

**Persistência (decisão 2):** morte persiste entre dias. Curas concluídas mudam falas e relações como "estado de ato". Reinício: só pelo game over (seção 9).

**Caso de borda.** Mortes e visitantes a bordo mudam a contagem em terra, mas **não** o roteiro (decisão P1).

**Exemplo.** Dia 1 sem cura: morre Raul. Dia 2 amanhece com 29 moradores, Nilo em terra e Luana possuída. A contagem em terra é 30, e a possessão ocorre porque o roteiro manda.

## 3. Possessão

**Estados do possuído:** `Normal` → `Possuído` (amanhecer) → `Curado` (lagarto antes do pôr do sol) ou `Assassino` (pôr do sol sem cura).

| Regra | Valor |
| --- | --- |
| Quem | Escrito: Artur (d1), Luana (d2), Ivo (d3). Sistêmico: sorteio entre moradores vivos elegíveis |
| Quando | No amanhecer do dia, sem condição numérica na campanha escrita (P1 = B) |
| Sinal | Mudança de fala, rotina e lugar, descrita na matriz de sinais |
| Elegibilidade | Nunca: Joaquim, Nilo, Lara, Breno. Nunca o morto |
| Sem cura | No pôr do sol, uma pessoa sorteada entre as 3 vítimas possíveis do possuído morre fora de cena. O sorteio prefere quem Nilo já conhece (v0.7.5). A possessão termina |
| Com cura | A possessão termina. O possuído não é mais possuído na campanha |

**Casos de borda.**
1. Vítima já morta ou ausente: a morte recai sobre outra das 3 vítimas; se as 3 estiverem mortas ou ausentes, ninguém morre (o possuído "se contém").
2. Possuído morto antes do pôr do sol: não acontece nesta campanha (sem combate).
3. Possuído a bordo (visitante) não existe: visitantes nunca são possuídos.

**Sorteio.** Uniforme entre as vítimas vivas e presentes. A partida grava uma semente ao começar, e o reinício gera outra. Testes e leitores usam a semente fixa para reproduzir um resultado.

**Exemplo.** Dia 2: Luana possuída e sem cura. Teresa, Clara e Joana estão vivas; o jogo sorteia uma, por exemplo Clara, o aviso do pôr do sol informa "Clara morreu".

## 4. Lagarto rosa

Era o lagarto de Maura (decisão de 22/12/2026). Ninguém diz isso ao jogador antes da M04.

**Estados:** `Escondido` → `Encontrado` → `Em posse` → `Entregue (certo)` ou `Entregue (errado)` → `Escapou` → `Encontrado`.

| Evento | Resultado |
| --- | --- |
| Encontrar na horta (rota explorada ou indicada) | `Em posse` |
| Entregar ao possuído antes do pôr do sol | Cura. Fim do lagarto no dia |
| Entregar a outra pessoa | O lagarto escapa. O inocente segue vivo. O possuído continua ameaçado |
| Pôr do sol com o lagarto em posse | *(proposta da bíblia, confirmar no playtest)* Perde o efeito do dia; ele reaparece no dia seguinte |

**Casos de borda.** (a) Escapou perto do pôr do sol: o jogador pode ter tempo só para procurar de novo; sem tempo extra. (b) Entrega durante diálogo: o diálogo pausa o relógio, mas a entrega só vale com o relógio em `Correndo` antes do pôr do sol. (c) Possuído a quem se tenta entregar está em local inacessível (casa trancada): o jogo oferece uma saída por diálogo, nunca um impasse.

**Exemplo.** Entrega errada a Rosa às 17h de um dia que termina às 18h: o lagarto escapa e reaparece na horta; sobra 1 h para nova tentativa.

## 5. Caderno

**Entradas:** fato observado (objeto, lugar, pessoa), depoimento (quem disse e onde) e hipótese (do jogador). Cada registro guarda fonte, local e momento.

| Regra | Valor |
| --- | --- |
| Registro | Automático para fatos; depoimentos registram a fala e o autor; hipóteses só por escolha do jogador |
| Confronto | O jogador escolhe duas peças e vê se se apoiam, se contradizem ou nada |
| Resposta pronta | O caderno nunca informa quem está possuído nem confirma uma hipótese; só a cura ou o fato confirmam |
| Pausa | Abrir o caderno pausa o relógio (seção 1) |

**Caso de borda.** Uma pista cuja única fonte morreu continua no caderno; novas fontes, não. O verificador de grafo garante que isso não bloqueie uma conclusão necessária.

## 6. Diálogo condicional

**Condições:** pista conhecida, estado do dia, horário, pessoa viva, estado de ato (cura concluída), marcadores. **Variantes:** por possessão (sinal), por luto (parentes da vítima) e por ato.

**Caso de borda.** Pessoa morta: o interlocutor some do mapa e das listas de falas; parentes têm uma linha de reação e um aviso curto, sem ramificação de luto longa.

**Exemplo.** Rosa com Artur possuído, antes da cura: "Hoje ele só fala dos números." Depois da cura: "Ele pediu desculpas ao Caio."

## 7. Festa de ações de graças

**Participantes obrigatórios:** moradores vivos na ilha no momento da festa. **Excluídos:** mortos, partidos e visitantes. **Exceção:** Joaquim conhece a finalidade e também contribui de bom grado.

| Regra | Valor |
| --- | --- |
| Contribuição | Cada morador oferece algo por vontade própria (comida, banco, gravação, ajuda). O jogador facilita, não obriga |
| Finalidade | Ninguém além de Joaquim a conhece. Revelá-la não substitui a contribuição |
| Janela | Tarde e noite do dia 3 (M08). *Proposta da bíblia, confirmar no playtest:* no dia 3 o relógio continua após o pôr do sol até a meia-noite apenas para a festa; a possessão é resolvida no pôr do sol. A quebra é confirmada no quarto amanhecer |
| Resultado | Todos contribuíram → vitória. Alguém não contribuiu → a maldição continua; game over no fim do dia 3 |

**Casos de borda.** (a) Morte de vítima no pôr do sol do dia 3 (Ivo sem cura): a festa continua com os vivos (P2 = B); a mesa ganha variante de luto. (b) Contribuição forçada ou coagida: não vale.

**Exemplo.** Ivo sem cura sorteia uma das 3 vítimas, por exemplo Dalva. Dos 29 moradores vivos, Joaquim contribui por conhecer a finalidade; os outros 28 contribuem sem saber. A festa exige as 29 contribuições; Osvaldo tem a variante de luto (traz o banco que Dalva usava).

## 8. Resolução do pôr do sol

1. Se o lagarto curou o possuído: mensagem de cura; a vila muda (estado de ato).
2. Se não: o possuído mata uma vítima sorteada das 3, primeiro entre as que Nilo já conhece (v0.7.5); mensagem de morte ("[nome] morreu"), fora de cena; a possessão termina.
3. Gravar o estado do dia seguinte (mortos, visitantes em terra, atos).
4. Dia 3: depois do pôr do sol o relógio segue até a meia-noite só para a festa (seção 7). Festa concluída → vitória; senão, fim do jogo (seção 9).

## 9. Game over e reinício

| Condição | Resultado |
| --- | --- |
| Fim do dia 3 e a festa não foi concluída | **Game over**; o jogador reinicia a partida a partir do dia 1 |
| Falha nos dias 1 ou 2 | Não é game over: a morte persiste e o jogo segue |
| Reinício | Zera o estado de partida e o caderno; conhecimento do jogador permanece |

## 10. Contagem em terra (referência)

Visitantes em terra no amanhecer: soma-se ao total de moradores vivos. Na campanha escrita, serve de indício no cais e no caderno, e não de regra de possessão. No modo sistêmico, vale a regra de mais de 30.

| Dia | Moradores vivos (sem mortes) | Visitantes em terra (Lore) | Em terra | Possessão escrita |
| --- | ---: | ---: | ---: | --- |
| 1 | 30 | 3 | 33 | Artur |
| 2 | 30 | 1 (Nilo) | 31 | Luana |
| 3 | 30 | 1 (Breno) | 31 | Ivo |
| 4 | 30 | 0 | 30 | nenhuma |

Com 1 morte antes do dia 2: dia 2 = 29 + 1 = 30 (no modo sistêmico não haveria possessão; na campanha escrita Luana é possuída).

## Pendências para o playtest

Duração do dia, limiar de dificuldade e quantidade de pistas por rota. Nenhuma decide cânone.
