# Playtest do Dia 1 sem atalhos

Base `1db86187` (`origin/main`). Unity `6000.3.25f1` no Linux da nuvem.

## Resultado desta tentativa

| Item | Estado | Evidência |
|---|---|---|
| Atualizar a base e criar a branch | Passou | `git rev-list --left-right --count HEAD...origin/main` retornou `0 0` antes deste registro. |
| Partida 1, desembarque ao fim do Dia 1, tentando a cura por prova | Não testado | O Editor parou na verificação de licença, antes do Play Mode. |
| Partida 2, com outro possuído e uma entrega errada | Não testado | O Editor parou antes do Play Mode. |
| Joaquim, pé de cabra, mina escura, planta no chapéu e luz | Não testado | Nenhuma das partidas começou. |
| Voltar ao título a meio do dia e usar Continuar | Não testado | Nenhuma das partidas começou. |
| `ResumeGameTests` em Play Mode | Não testado | Unity encerrou com código `198` antes dos testes e sem gerar o XML. |
| Pistas, aviso sobre a folha de Artur, câmera, colisões e dificuldade | Não testado | Sem observação em jogo. |

O log do runner registra `Access token is unavailable` e `No valid Unity Editor license found. Please activate your license.` O Unity Hub abriu na tela de login. O bloqueio observado é do ambiente. Ainda não há diagnóstico de bugs do jogo.

## Tempos de jogo

| Atividade | Partida 1 | Partida 2 |
|---|---|---|
| Caminhada | — | — |
| Conversa | — | — |
| Investigação | — | — |
| Desafios | — | — |
| Sem saber o que fazer | — | — |
| Caminhada mais longa sem evento | — | — |

As duas colunas estão sem medição. Faltam as capturas das partidas e os cinco problemas de diversão em ordem de impacto.
