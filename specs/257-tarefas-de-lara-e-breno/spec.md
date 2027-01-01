# 257 · Lara e Breno pensam e têm tarefas

*01/01/2027 · Aprovada pelo Bruno em 01/01. A etapa 1 só começa depois do teste do PR 30 no Unity 6. Pedido: “Eu quero que Lara e Breno sejam inteligentes. Podemos usar alguma técnica de IA? Faz sentido eles terem algumas missões? Tipo procurar alguma pista ou fazer alguma tarefa para ganhar confiança das pessoas?” Abre o que a [244](../244-companheiros-do-nilo/spec.md) deixou de fora: missões próprias dos dois.*

Hoje os dois reagem a regras fixas. Com esta spec, cada um escolhe o que fazer, explica por quê e, com o aceite de Nilo, sai para fazer. O jogador passa a dividir o dia com dois amigos, e não só a ouvi-los.

## Como eles pensam

**IA de utilidade com memória.** A cada mudança no caderno, cada amigo dá nota às ações possíveis e propõe a melhor. Pesam na nota: o que falta para Nilo sustentar uma acusação, a distância, as horas de sol, o que aquela casa pensa deles e o gosto de cada um.

- **Memórias separadas.** Cada um sabe só o que viu ou ouviu. Quem ficou no cais não conhece a conversa do largo até alguém contar.
- **Gostos diferentes.** Lara prefere gente, falas e papéis. Breno prefere lugares, objetos e ajudar com as mãos. Às vezes discordam e dão sugestões opostas.
- **Aprendem com o jogador.** Chamado ignorado três vezes, chamam menos. Quem deixa passar objetos recebe mais chamados de Breno.
- **Não sabem o culpado.** O cálculo não lê quem está possuído. Um teste cobra a mesma escolha para qualquer sorteado.

**Sem IA generativa durante a partida.** Ela pediria internet e custo por jogador, demoraria a responder e poderia inventar pista ou entregar o culpado. Pode servir fora do jogo, para rascunhar variações de fala que o Bruno aprova.

## As tarefas

O amigo propõe, e Nilo aceita, recusa ou troca (“Vai você, Lara”). Sai um por vez e o outro fica. A tarefa leva de 1h a 1h30 do jogo. Quem foi anda até lá, trabalha à vista de quem passar e volta para contar.

| Tipo | O que Nilo ganha | O que continua com o jogador |
| --- | --- | --- |
| **Procurar** num lugar | Onde olhar: “Tem coisa atrás das caixas, no Armazém.” | Ir, mexer e ler. A pista só entra no caderno assim. |
| **Ajudar** alguém | Confiança da casa: uma pergunta nova ou uma porta aberta | Fazer a pergunta e julgar a resposta. |
| **Escutar** uma conversa | “Lara ouviu: …”, marcado como ouvido de segunda mão | Confirmar. Não vale como prova na entrega. |

O custo é o dia: sem Breno, ninguém leva Nilo até as pessoas; sem Lara, ninguém liga os registros. Chuva e policiais podem atrasar a volta. Eles não morrem nem são possuídos.

## Confiança das casas

Três estados por casa, em palavras, na página de rostos: **desconfia**, **conversa**, **confia**. Sobem com tarefas dos amigos e missões de Nilo. Descem com entrega errada. O chute sem explicação (254) continua fechando a casa. A confiança abre caminhos extras e nunca tranca a solução do dia.

## Etapas (cada uma termina com avaliação)

1. **Dia 1, uma tarefa de cada.** Lara ajuda Rosa com a rede, e Rosa aceita uma pergunta nova. Breno carrega caixas para Nuno e volta dizendo onde olhar no Armazém. Inclui a escolha por nota, as memórias separadas e o salvar.
2. **Confiança e escuta.** Os três estados por casa e mais quatro tarefas no Dia 1.
3. **Dias 2 e 3**, com as discordâncias e o aprendizado com o jogador.

## Aceite

- Um dia resolvido sem aceitar nenhuma tarefa, e outro com todas.
- Com os quatro sorteados do Dia 1 e o mesmo caderno, as propostas são iguais.
- Nenhuma tarefa escreve prova no caderno sozinha.
- Salvar com alguém fora e continuar: a pessoa termina e volta.

## Antes de começar

O andar e o apontar do PR 30 ainda não foram vistos no Unity 6, e as tarefas dependem deles.

## Por decidir

As perguntas novas de Rosa e Nuno e todas as falas vão para leitura do Bruno antes da etapa 1.
