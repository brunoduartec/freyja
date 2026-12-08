# Plano — spec 175

## Abordagem

Tudo continua saindo do gerador da 174 (`Freyja/Assets/_Project/Editor/Terrain174/BuildTerrain174.cs`, menu Freyja/Terreno 174/Gerar ilha v3), com `specs/174-terreno-ilha-v3/layout.json` como fonte única. A ilha atual (`Island023`) não é tocada: os prefabs são instanciados, as cenas-fonte só são lidas.

### Parte 1 — construções

- `layout.json`: campo opcional `construcao` por lote (`prefab`, `y`, `giro`). Os lotes com construção recebem largura e profundidade suficientes para o prefab, mais folga.
- Gerador: no lote com `construcao`, instancia o prefab dentro do objeto do lote, gira 180° (a porta dos prefabs fica no −Z local; a frente do lote é +Z), centraliza pela caixa dos renderizadores e aplica `y` (B3 e L3 têm a soleira 1,5 m e 2,85 m acima da base, porque na ilha atual ficam em encosta com escada).
- Relatório do gerador ganha `construcoes`: tamanho ocupado × lote e folga ao caminho.

### Parte 2 — ambiente

- Matas: `MegaKitTrees156` (TwistedTree_1, Pine_2, Pine_1, CommonTree_1, nas proporções da ilha atual e nas mesmas escalas) no lugar das árvores de cilindro e esfera; `Bush_Common` na borda das matas e na costa.
- Flores: `CoastalFlowers.fbx` em canteiros ao redor dos lotes de casa e do largo, com as pétalas creme, coral suave e amarela de `ThirdParty/Nature032`.
- Grama: novo `CoastalGrass` "Grama v3" com as mesmas configurações da ilha atual (cópia serializada) e um layout próprio (`Assets/_Project/Data/Terrain174/GramaV3Layout.asset`) gerado pelo gerador a partir da pintura do terreno v3 (camada Grama; Mata com meia densidade), fora de caminhos, lotes, largo, horta e areia. Mesmo vento global.
- Mar: plano com o material `IslandWaterMain` (o mesmo da ilha atual), encostado no plano atual em x = 300, sem sobreposição. O shader lê a textura de costa por coordenada fixa da ilha atual; na v3 ficam a cor por profundidade e a espuma de contato, sem as cristas da costa.
- Cais: `Cais_Modular_171` no lugar do píer do kit 020 e do cais de pedra; cópias do "Bote dos visitantes" e do "Barco do pescador" (`MooredBoat`, mesmo material do mar) na mesma posição relativa ao píer que na ilha atual.

## Verificação

Gerar duas vezes; Console sem erros; Play Mode pelo menu "Começar o jogo na ilha v3" com o controle e a câmera do jogo, entrando e saindo de cada construção; conferir que a ilha atual continua igual (contagem e posição das construções e vegetação de `Island023` antes e depois); vistas na câmera do jogo e vídeo de órbita.
