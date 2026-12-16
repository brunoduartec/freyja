# Silhueta atrás de barrancos e muros

**218-silhueta-encoberta** · 16/12/2026 · Aprovada pelo Bruno em 16/12/2026

A [216](../216-revelar-encobertos/spec.md) abre uma janela nas casas. Barrancos e muros de arrimo ainda escondem o jogador, e recortá-los mostraria só terra. A proposta desenha a silhueta do personagem por cima do obstáculo, sem mudar o terreno.

![Jogador atrás de um barranco e atrás de casa com barranco, hoje e na proposta](simulacao/antes-depois.jpg)

*Simulação sobre capturas da `Ilha_Principal`. O contorno foi acrescentado na imagem. O efeito ainda não foi implementado.*

## Medição atual

Em 1.496 pontos caminháveis ao ar livre, barrancos e muros cobrem a maior parte do corpo em 1,3% a 4,9% deles, conforme o ângulo, e em 7,0% em pelo menos uma das quatro rotações. São 182 casos (ponto e ângulo). O relevo participa de 171, e pelo menos 41 também têm uma casa na frente (contagem por colisores, que não inclui telhados).

## Cenários de aceite

1. **Explorar (P1).** Ao passar atrás de um barranco, o jogador vira uma silhueta que acompanha sua pose e some quando ele reaparece.
2. **Conversar (P1).** Se o jogador ou o morador estiver encoberto, a silhueta marca quem está escondido. Rosto e nome continuam na coluna da [215](../arquivo/215-dialogo-coluna/spec.md).
3. **Casa e barranco juntos (P1).** A janela da casa continua fechada e a silhueta aparece por cima dos dois.

## Requisitos

- **RF-01** Mostrar a silhueta quando relevo ou muro de arrimo cobrir a maior parte do corpo. Árvores e objetos soltos ficam fora (escopo confirmado em 16/12/2026). Flores, postes e encobrimentos parciais não a acionam.
- **RF-02** Desenhar só as partes encobertas. O que está à vista mantém a aparência normal.
- **RF-03** Usar preenchimento claro e liso com contorno escuro, legível sobre grama, terra, muro e telhado, de dia e à noite.
- **RF-04** Surgir e sumir em cerca de 0,2 s, sem piscar nas bordas nem na troca entre janela e silhueta.
- **RF-05** Valer só para o jogador e para quem conversa com ele. Outros moradores escondidos não são denunciados.
- **RF-06** Não mudar terreno, muros, câmera, colisões, sombras, interação ou pistas.
- **RF-07** Não aparecer dentro de interiores revelados, na câmera de ombro nem na mina.

## Critérios de sucesso

- Nos 182 casos medidos, o jogador fica visível pela silhueta, exceto onde a câmera de ombro já atua. Conferir o estado em todos e a imagem em uma amostra.
- Caminhar atrás da Horta, do barranco entre Batista e Costa e da oficina, nas quatro rotações, sem piscar.
- Conferir uma conversa encoberta, de dia e à noite, e os casos da 216 sem regressão.
- Medir o tempo de quadro com e sem silhueta. Compilação e Console sem erros novos. Entregar capturas e um vídeo curto.

## Fora de escopo

Mudanças no terreno ou nos muros, marcação de objetos e pistas escondidos, e troca da janela das casas pela silhueta.

## Decisões consideradas

- **Recortar o barranco:** abriria um buraco para o subsolo ou mostraria outra camada de terra.
- **Mudar a câmera sozinha:** contraria o ângulo estável da 215 e tira o controle do jogador.
- **Rebaixar o terreno:** altera a ilha aprovada e não cobre todos os ângulos.

## Observação para o plano

Em um dos pontos, o contorno a tinta da 208 já vaza pelo barranco e desenha linhas finas do personagem escondido. O plano deve confirmar a causa e evitar dois contornos sobrepostos.
