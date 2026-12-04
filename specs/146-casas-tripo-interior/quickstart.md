# Avaliar a B1 Tripo com interior

Abra `Assets/_Project/Prefabs/CasaTripoB1146/B1_Tripo_Interior.prefab`.
A raiz está em metros, com escala 1 e fachada voltada para −Z local.

| Peça | Montagem no piloto |
| --- | --- |
| Paredes | Casca única da B1 com faces internas e vãos. O anexo e o barril fazem parte da malha exterior. |
| Telhado | Cobertura Tripo com forro e vigas internas. |
| Piso | Assoalho e soleira, com nível acabado em Y = 0,263 m. |
| Janelas | Três prefabs com os caixilhos da frente, dos fundos e da lateral. |
| Porta | A raiz fica na dobradiça, em (-1,511; 0,263; -1,553) m. A folha do piloto abre 102° para fora. |

Paredes, cobertura, piso e janelas mantêm a origem de encaixe da B1.
Todos usam o mesmo `Piece08.mat` da casa no mapa.
A fonte editável está em `Source/Blender/CasaTripoB1146/CasaTripoB1.blend`.

Para comparar no lote da B1, use uma instância temporária do piloto com
posição mundial (-25,73; 3,54; -24,60), giro Y de 345° e escala 1.
Desative a instância visual original `Tripo08` e a caixa de colisão
do pai `B1` durante o ensaio. Em Play Mode, atravesse a porta nos dois
sentidos e confira a aproximação das paredes pela câmera do jogo.
