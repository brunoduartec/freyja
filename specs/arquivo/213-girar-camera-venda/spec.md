# Giro horizontal na venda

**213-girar-camera-venda** · Aprovada com giro manual e livre

A avaliação da entrega 212 rejeitou a mudança de perspectiva ao entrar. O ajuste automático fica restrito à venda. O giro manual funciona em toda a exploração elevada.

## Cenários de aceite

1. **Entrada.** Ao cruzar a porta, a câmera gira suavemente na horizontal ao redor do personagem. A inclinação, a projeção e o zoom da rua permanecem constantes durante todo o giro. O personagem permanece visível e a caminhada continua sem saltos.
2. **Interior.** A direção escolhida evita que telhados vizinhos encubram o percurso até o balcão e o estoque. As faces que obstruem a nova vista baixam a 20 cm. Loja e estoque abrem juntos. A porta interna não dispara outro giro. A conversa preserva seu enquadramento próprio e devolve a vista interna ao terminar.
3. **Saída.** A câmera retorna suavemente à orientação de entrada e a fachada volta a fechar. Recuar durante a transição inverte o giro a partir da orientação atual.

## Verificação

Comparar rua, meio do giro, entrada, balcão, estoque e saída na câmera real em Play Mode. Conferir os valores de inclinação e zoom durante o percurso, três ciclos e um recuo. Preservar colisões, sombras e comportamento dos demais prédios. Escolher o menor giro que mantenha o percurso legível após comparar os ângulos na ilha.

4. **Giro manual aprovado.** Comparar passos de 90° e giro livre pelo painel. Z e X e analógico direito giram, arraste central permite ajuste livre e duplo clique central restaura a orientação inicial. A escolha manual dentro da venda prevalece sobre o retorno automático. Preservar o rumo de uma caminhada já iniciada ao girar.
