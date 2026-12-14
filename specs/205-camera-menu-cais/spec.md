# Câmera do menu no cais da ilha v3

**Branch:** `205-camera-menu-cais`  
**Estado:** proposta para aprovação

## Cenário e objetivo
Ao abrir o jogo, o menu mostra atualmente a ilha antiga ao fundo. O jogador deve ver o cais da ilha v3 a partir de uma câmera um pouco acima e atrás, com o barco visível, criando uma vista de chegada à ilha.

## Requisitos
- Enquadrar o cais da ilha v3 visto de trás e ligeiramente de cima, com o barco reconhecível e o acesso à vila visível.
- Preservar a legibilidade do título e das opções do menu, sem cobrir o barco ou o ponto principal do cais.
- Preservar o funcionamento de Novo jogo, Configurações e Sair e a transição para o início da partida.
- Manter a composição adequada na proporção padrão e em uma proporção de tela diferente, sem cortar o barco.
- Entregar uma captura real do menu para avaliação visual e verificar a transição ao jogo e o Console.

## Critérios de aceite
1. Ao apertar Play, o fundo do menu mostra o cais da ilha v3, a partir de uma posição afastada e elevada, e o barco aparece no quadro.
2. O título e as três opções continuam legíveis e utilizáveis; Novo jogo inicia a partida normalmente.
3. Em duas proporções de tela, o cais e o barco permanecem visíveis; uma captura da câmera real documenta o resultado.

## Limites e pressupostos
- A mudança é na vista de fundo do menu; não altera a câmera durante a exploração.
- Usar o barco existente junto ao cais da ilha v3; a posição e o enquadramento exatos serão avaliados pela captura.
- Não mudar a geometria da ilha nem refazer a interface.
