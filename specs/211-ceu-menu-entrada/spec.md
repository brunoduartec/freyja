# Céu vivo e menu de entrada

**Branch**: `211-ceu-menu-entrada` (a partir de `main`, 6a11ae25)
**Data**: 2026-12-15
**Estado**: aprovada pelo Bruno em 2026-12-15 (manhã dourada); implementada e aprovada para integração

## Pedido

"No menu de entrada o céu está feio e sem vida. Melhore a aparência do menu de entrada e do céu."

## Fatos observados

- O céu do menu aparece como um degradê laranja liso, sem nuvem, sol ou estrela (`evidencias/antes-menu.png`).
- As nuvens existem em `FreyjaCoastalSky.shader`, mas a faixa mais baixa fica centrada a cerca de 15° de altura. A câmera do menu aponta para baixo e só enxerga até cerca de 8°. Por isso nenhuma entra no quadro.
- O menu usa a hora 6h21. O sol ainda está fraco e fica atrás da câmera: a vila aparece escura contra um céu claro, e o laranja é igual em todas as direções, inclusive no lado oposto ao sol.
- A sombra lateral do menu cobre 72% da largura, com até 93% de opacidade. Ela transforma o laranja em marrom-acinzentado atrás do título.
- O enquadramento corta o alto da vila e deixa pouca área de céu.
- "Novo jogo" fica sempre sublinhado, mesmo com o mouse em outra opção. Pelo teclado só funciona Enter; não há setas.
- O céu não tem estrelas nem lua em nenhuma hora. Isso vale para o jogo todo, pois o shader é o mesmo.

## Direção visual proposta

**Manhã dourada de chegada**, por volta das 7h: luz quente batendo de frente na vila, horizonte pêssego passando a azul-turquesa no alto e nuvens grandes de base lilás com topo creme. Formas desenhadas, em poucos tons e borda nítida, na mesma linguagem da água da spec 210.

Alternativa: **pôr do sol**, com céu mais dramático, mas vila em contraluz e mais escura.

## Requisitos

- **RF-001**: Céu com degradê de três cores (horizonte, meio e alto), mais quente no lado do sol e mais frio no lado oposto.
- **RF-002**: Nuvens desenhadas em camadas: um banco baixo junto ao horizonte, visível no menu, nuvens médias e fiapos altos. Formas variadas, sem repetição evidente, com movimento lento e perceptível.
- **RF-003**: Sol com disco e brilho definidos. À noite, lua e estrelas discretas com cintilação suave.
- **RF-004**: O céu novo vale para o jogo inteiro, com paletas próprias para amanhecer, dia, entardecer e noite. A luz sobre a ilha (sol e ambiente) não muda durante a partida.
- **RF-005**: Menu reenquadrado: vila inteira, cais e barco visíveis, com céu ocupando cerca de um terço da tela. Deriva de câmera muito lenta.
- **RF-006**: Sombra lateral mais estreita e leve, que garanta leitura sem sujar o céu.
- **RF-007**: Título e opções com melhor hierarquia, entrada suave e um único destaque, que acompanha o mouse ou as setas. Enter aciona a opção destacada.
- **RF-008**: Novo jogo, Configurações, Sair e a pausa continuam funcionando; a hora da partida não é alterada pelo menu.
- **RF-009**: Built-in, sem pacotes, sem assets de terceiros e sem créditos do Tripo. Compatível com o preset Rue Valley.

## Aceite

1. Captura do menu em 16:9 e em 16:10, comparada com o "antes": nuvens visíveis, vila iluminada, textos legíveis e nada importante cortado.
2. Capturas do céu às 6h, 12h, 18h e 22h na câmera de conversa, que é onde ele aparece na partida.
3. Em Play Mode: mouse, setas e Enter nas opções, ida e volta das Configurações, Novo jogo e pausa, com o Console sem erros novos.
4. Custo de quadro registrado antes e depois.

## Fora do escopo

Música e som do menu, sistema de salvar ou "Continuar", chuva e clima, mudanças na geometria da ilha e na água.
