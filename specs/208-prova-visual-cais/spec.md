# Prova visual no cais

> **Emenda 2026-12-15** (pedido do usuário): além de AO e bloom, a prova inclui vinheta + correção de cor, névoa de profundidade, contorno por profundidade/normais e profundidade de campo, como efeitos independentes e combináveis. Mesmas restrições (Built-in, sem pacote, desligados por padrão). RF-08 e CS-06 abaixo.

**Branch**: `208-prova-visual-cais`

**Data**: 2026-12-15

**Estado**: proposta para aprovação

## Cenários e testes

1. **Ver a diferença (P1)**: no cais da ilha v3, com a câmera real do jogo, alternar em execução entre a imagem original, só ambient occlusion (AO), só bloom e AO + bloom. A diferença de profundidade (encontros de piso, parede, madeira, barco) e de brilho (luz, água, céu) deve ser visível lado a lado, de dia e à noite.
2. **Ajustar (P1)**: em um painel de desenvolvimento, mudar raio, intensidade e bias do AO e limiar, intensidade e raio do bloom, sem editar código nem reiniciar. Copiar os valores atuais para reprodução.
3. **Comparar e julgar (P2)**: registrar capturas equivalentes (mesmo ponto, resolução e hora) em cada combinação, com custo de quadro estimado, para o usuário decidir se o efeito entra no jogo. A decisão definitiva fica fora desta entrega.

### Casos de atenção

- Pixels visíveis nas silhuetas: o AO e o bloom não podem borrar o estilo low poly nem criar halos nas bordas.
- Câmera ortográfica e perspectiva (câmera experimental da spec 206): o AO deve funcionar nas duas ou registrar a limitação.
- Redimensionamento da janela, troca de câmera e Play Mode repetido não podem deixar texturas temporárias vazando nem erros no Console.

## Requisitos

- **RF-01**: Implementar AO e bloom como efeitos de imagem próprios (shaders e scripts em `Assets/_Project/`), escritos à mão para o pipeline Built-in. Não adicionar nem atualizar pacotes; `manifest.json` e `packages-lock.json` permanecem intactos.
- **RF-02**: Os efeitos são ligados por componente na câmera de teste, desligados por padrão e removíveis sem deixar rastro na cena principal. A câmera e a iluminação oficiais da `Ilha_Principal` não são alteradas além do necessário para a prova; usar cena ou configuração temporária se isso bastar.
- **RF-03**: O AO usa profundidade (e normais quando disponíveis) e oferece raio, intensidade, bias e qualidade (amostras). O bloom usa extração por limiar, desfoque em resolução reduzida e composição aditiva, com limiar, intensidade e raio ajustáveis.
- **RF-04**: Painel temporário só para desenvolvimento com as quatro combinações, os parâmetros acima, valores atuais copiáveis e o custo de quadro de cada combinação.
- **RF-05**: Preservar movimento, interação, câmeras e menu existentes. Registrar o que não pôde ser exercitado.
- **RF-06**: Entregar capturas por combinação (dia e noite), parâmetros reproduzíveis, medição de desempenho, riscos e recomendação para o usuário experimentar.
- **RF-07**: Escopo: o cais. Excluir pós-processamento global do jogo, URP/HDRP, novos pacotes, mudanças de terreno, assets, Tripo e decisão definitiva de estilo.

- **RF-08** (emenda): efeitos adicionais independentes, cada um com parâmetros ajustáveis no painel F4: vinheta + correção de cor (saturação, contraste, temperatura, exposição), névoa por profundidade, contorno por profundidade e normais (1 px, preserva o pixel), profundidade de campo (foco, faixa, força). Seletor de hora e visão "só o efeito" no painel.

## Critérios de sucesso

- **CS-01**: Compilação sem erros e Play Mode sem novos erros ou avisos de Console atribuíveis à prova.
- **CS-02**: As quatro combinações alternam em execução, sem reinício, e o estado original volta idêntico ao desligar tudo.
- **CS-03**: Ao menos oito capturas (quatro combinações × dia e noite) com câmera, resolução e posição equivalentes.
- **CS-04**: Nenhum pacote adicionado e `git diff` sem alterações em `Packages/`.
- **CS-05**: Custo de quadro de cada combinação registrado, com a máquina e a resolução usadas.

- **CS-06** (emenda): cada efeito novo liga e desliga em execução, sozinho e combinado com os demais, sem erro de Console; ao desligar todos, o buffer é removido da câmera.

## Premissas

- O pipeline do projeto é Built-in (6000.3.25f1); AO e bloom usam `OnRenderImage` ou `CommandBuffer` com shaders próprios, e a câmera precisa gerar textura de profundidade.
- Os valores iniciais são hipóteses a serem refinadas no painel.
- Os efeitos vivem no código da prova, sem entrar nas configurações finais do jogo antes da avaliação.
