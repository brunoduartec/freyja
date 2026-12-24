# 241 · Plano

*Etapas 1 a 4.*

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

## Etapa 3 · Mapa ilustrado

- `IslandMapView` guarda a vista do mapa: mesma inclinação e direção da câmera do jogo. O desenho e as marcações usam essa conta, por isso não se desencontram.
- O menu `Freyja/Mapa/Exportar camadas do desenho` lê a cena sem alterá-la e grava relevo, objetos e distâncias em `Temp/MapaDaIlha`. `python3 Source/Mapa/tinta.py` transforma as camadas em traço e grava `Mapa_Ilha.png` e `Mapa_Ilhota.png`. Para refazer o mapa, basta repetir os dois passos.
- O mapa ocupa a página dupla: desenho à esquerda, lugar escolhido, legenda e opções à direita. Cada nome tem uma linha até o ponto.
- Lugar sem nome aparece como ponto vazado. A ilhota de Joaquim só entra no papel depois que Nilo chega lá.
- Quem está atrás de um morro ou debaixo da terra ganha um círculo tracejado. Na gruta, a marca fica no chão acima de Nilo.
- O mapa abre no destino da missão ou, sem destino, no lugar mais perto de Nilo.

## Etapa 4 · Caderno

- Cada registro ganha um título curto, em `NotebookTitles`, com teste que cobra título de toda fala e de toda cena. O título diz o assunto e não conclui nada. Quem disse continua escrito logo abaixo.
- `NotebookArt` desenha o fio azul, os dois papéis e a moldura. Papel com linhas é fato e papel com aspas é depoimento.
- Na lista: papel, título, pessoa, lugar e dia. A hora fica na página do registro, que mostra também o retrato de quem falou.
- A pergunta em aberto traz os registros que a levantaram. O confronto usa o livro aberto, com um registro inteiro em cada página.
- A hipótese fica à direita, em papel pautado que cresce com o texto. À esquerda ficam os registros para reler enquanto se escreve.
- O mesmo desenho vale para “Mostrar pista” e “Rostos”.
- A cena da tira azul usava o id do aviso (`E01`) e por isso nunca entrava no caderno. Ganha id próprio, com teste contra repetição.
