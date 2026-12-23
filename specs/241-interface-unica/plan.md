# 241 · Plano

*Etapas 1 e 2. As etapas 3 e 4 são planejadas depois da avaliação da anterior.*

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

## Etapa 2 · HUD

- `KeyGlyph` desenha a tecla ou o botão nas telas de `OnGUI` e no HUD, com a mesma forma. Tecla é retangular, botão de ação é redondo e botão de ombro é alongado. No PlayStation, cruz, círculo e triângulo são desenhados.
- `HudPlate` é a placa escura do HUD: abre no tamanho do texto e aparece ou some em 0,12 s. Ação, aviso, lugar e atalhos usam a mesma placa.
- `SunDial` é o relógio: o sol percorre o arco das 6h às 18h, o trecho andado fica dourado e o fim do arco leva a marca “18h”. A partir das 17h30 o sol fica laranja e aparece “Anoitecendo”. À noite o arco fica apagado.
- Cada atalho some no primeiro uso ou depois de 4 minutos de exploração. Se algo novo entrar no caderno ou no inventário e o atalho nunca tiver sido usado, ele volta por 12 s.
- G abre o mapa com os gatos e, com eles à vista, fecha. No mapa, “Mostrar gatos” faz o mesmo pelo controle ou pelo mouse. O minimapa e a etiqueta saem do código.
