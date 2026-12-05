# Plano técnico — Árvores do Stylized Nature MegaKit

## Contexto

Unity 6000.3.25f1, Built-in. Cena alvo em `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`. A spec 088 registra pinheiros e ciprestes na crista noroeste, além de 12 `Nature_Pine` existentes na época. O inventário no Editor define a contagem atual e identifica referências e colisões.

## Sequência

1. **Inventário e referência visual.** Abrir a cena pelo MCP do Unity, seguindo `Tools/MCP/README.md`. Inventariar árvores ativas e capturar a crista noroeste pela câmera do jogador com o visual retro ativo.
2. **Importação seletiva.** Obter a edição gratuita e mapear os candidatos aos portes atuais. Importar os FBX e texturas necessários em `Freyja/Assets/ThirdParty/Quaternius/StylizedNatureMegaKit/`, com licença e metadados. Montar variantes locais em `Freyja/Assets/_Project/` com materiais Built-in. Usar opacidade recortada se a textura das folhas exigir e verificar o filtro em movimento antes de ajustar mipmaps.
3. **Piloto.** Comparar duas variantes na crista usando os enquadramentos de referência. Avaliar silhueta, vista do mar, proporção e cintilação. Registrar a escolha. Se a edição gratuita não oferecer dois candidatos adequados, documentar a edição necessária e aguardar decisão de compra.
4. **Substituição.** Usar o inventário como mapa da troca. Preservar posição e quantidade como referência e corrigir o contato com o terreno. Reaproveitar a raiz e os componentes existentes quando a troca puder se limitar ao visual. Ajustar colisões ao tronco quando necessário, mantendo a passagem nas rotas afetadas.
5. **Validação e integração.** Salvar e reabrir a cena, conferir Console e referências e rodar o [roteiro de validação](quickstart.md). Guardar comparativos e inventário na spec. Integrar a entrega validada à main conforme o AGENTS.md.

## Constituição

A comparação usa a câmera real e preserva a direção low poly pixelada do GDD. O trabalho usa o MCP do Unity quando disponível e deixa evidência por tarefa. A proposta mantém o pipeline e as versões do projeto. A cena e os prefabs são os únicos pontos de integração internos.
