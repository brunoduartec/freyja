# Shader do F8 na câmera do jogo

**Branch** `165-shader-retro-camera`

**Estado** Aprovada em 2026-12-07

## Cenário de uso e testes

Ao iniciar a ilha, o jogador vê o acabamento visual que o F8 aplicava, já ligado na câmera de gameplay. O mundo continua na resolução da área de exibição desde o primeiro quadro.

1. Iniciar a cena principal e confirmar que o efeito aparece sem pressionar F8.
2. Conferir o acabamento durante a exploração e em um diálogo próximo. Rosto, pista e interface devem permanecer legíveis.
3. Alterar o tamanho da Game View e verificar que o efeito acompanha a imagem sem redução global de resolução ou ampliação de um quadro menor.

## Requisitos

- **RF-001** Aplicar por padrão o shader usado pelo antigo modo F8 de resolução cheia.
- **RF-002** Manter a câmera de gameplay com saída direta à tela e a interface na resolução da exibição.
- **RF-003** O efeito deve funcionar durante a exploração e o diálogo, inclusive após mudar o tamanho da janela.

## Critérios de sucesso

- Em Play Mode, confirmar que o shader está ativo na inicialização e que a câmera de gameplay continua com saída direta em duas resoluções com proporções diferentes.
- Registrar capturas da câmera real e verificar a legibilidade de um rosto, uma pista e a interface.

## Premissa

“Ligue o shader” significa ativá-lo por padrão no jogo. F8 identifica o acabamento a aplicar.
