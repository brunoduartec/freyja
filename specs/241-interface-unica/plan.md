# 241 · Plano

*Etapa 1. As etapas 2 a 4 são planejadas depois da avaliação da anterior.*

## Base

- A interface continua em IMGUI. Trocar de sistema refaria telas que já funcionam e não muda o que o jogador vê.
- `IslandInput` é a única porta de entrada das telas: direção com repetição, confirmar, voltar, abas, rolagem e o último aparelho usado.
- `FocusRing` guarda as opções desenhadas na tela e leva o foco para a mais próxima na direção pedida. Clique e confirmação executam a mesma ação, sempre no `Update`, para não mudar a tela no meio do desenho.
- `IslandUiArt.UseSkin` põe Crimson Text e barra de rolagem própria em tudo o que é desenhado por `OnGUI`.

## Botões do teste

| Ação | Teclado | Controle |
| --- | --- | --- |
| Agir e confirmar | E / Enter | A |
| Voltar | Esc | B |
| Pausa | Esc | Start |
| Caderno | Tab | Y |
| Mapa | M | LB |
| Inventário | I | RB |
| Trocar de aba no caderno | setas | LB / RB |
| Correr | Shift | RT ou L3 |
| Pular | Espaço | X |

Pular sai do A, que hoje também conversa. O B deixa de soltar o personagem durante a exploração.

## Telas

- Configurações vira uma página dupla do caderno: som à esquerda, tela e leitura à direita. Qualidade tem três níveis, porque os dois mais baixos da Unity desligam as sombras.
- A pausa ganha as duas saídas. Toda ação que apaga a partida, inclusive “Reiniciar e ver abertura”, pede confirmação com o foco em “Voltar”.

## Riscos

- Tela cheia e resolução não têm efeito dentro do Editor. Só a build confirma.
- Escrever uma hipótese pede teclado. O campo avisa isso a quem está com o controle.
