# Renderização direta pela câmera do jogo

**Branch** `164-render-camera-direta`  
**Criada em** 2026-12-07  
**Estado** Aprovada em 2026-12-07

## Cenário de uso e testes

Como jogador, quero ver a ilha renderizada diretamente pela câmera do jogo na resolução da área de exibição, sem redução global de resolução para pixelizar a imagem.

1. Ao iniciar a cena principal e caminhar pelo cais, a câmera de exploração exibe o mundo diretamente na tela, sem a etapa de redução e ampliação do quadro.
2. Ao iniciar e encerrar um diálogo, o enquadramento existente de conversa e o retorno à exploração funcionam com renderização direta. Rosto, legendas e indicadores de interação continuam legíveis.
3. Ao alternar entre duas resoluções com proporções diferentes, o mundo acompanha a área de exibição sem tela preta, imagem duplicada ou deformação.

## Requisitos

- **RF-001** A câmera de gameplay existente deve renderizar diretamente na resolução da área de exibição desde o início da sessão, sem depender de uma opção ou comando de debug.
- **RF-002** A apresentação do mundo 3D em gameplay deve deixar de usar a redução global de resolução e a camada que amplia o quadro reduzido.
- **RF-003** Caminhada, transições de câmera em diálogo e exibição da interface devem continuar funcionando na cena principal.
- **RF-004** O GDD e a constituição devem refletir a decisão de usar renderização direta e a verificação de legibilidade de rostos e pistas na câmera real.

## Critérios de sucesso

- Confirmar em Play Mode que a câmera de gameplay apresenta o mundo diretamente na tela em duas resoluções, sem a etapa de redução do quadro. Registrar as resoluções e uma captura de cada.
- Completar uma caminhada e um diálogo na ilha. Verificar o retorno à exploração e a legibilidade de um rosto, de uma pista e da interface.
- Conferir que as duas referências de direção visual descrevem a decisão atual.

## Premissas

A cena `Ilha_Principal` direciona hoje a imagem para `Mundo_480x270`. Esta proposta interpreta “sampling” como essa redução global do quadro. O escopo é a apresentação em gameplay, com os modelos, as texturas e a direção low poly existentes.
