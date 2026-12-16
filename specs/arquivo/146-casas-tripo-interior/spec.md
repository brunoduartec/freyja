# Casa Tripo do mapa com interior modular

**Branch** `146-casas-tripo-interior`  
**Data** 2026-12-04  
**Status** Aprovada em 2026-12-04

## Origem

Usar a casa B1, instanciada como `Tripo08` em `Ilha_Principal`, com
`Piece08.prefab`, `Piece08.fbx` e atlas `Piece08.png`.
O manifesto do projeto vincula a peça ao GLB Tripo `8 - casa com terraço baixo.glb`.
Usar o modelo implantado como referência de escala, orientação e aparência.
A spec 146 corrige a origem adotada na spec 145.

## Cenário e requisitos

1. Separar a geometria original da casa no Blender em paredes, telhado,
   janela e porta. Preservar atlas, UVs e geometria externa reaproveitável.
   Onde a malha unir peças ou incorporar um detalhe na textura, recortar
   o contorno e reconstruir localmente. Criar piso, faces internas, espessura
   e vãos reais para a entrada e as janelas.
2. Entregar a fonte editável, os prefabs individuais e a B1 remontada com
   módulos vinculados. A porta terá pivô na dobradiça e ficará aberta no piloto.
3. Comparar a B1 original com o piloto na câmera do jogo e na mesma escala.
   Em Play Mode, verificar entrada, saída e bloqueio de paredes. O ensaio
   usará uma instância temporária. O escopo começa pela B1.

## Implantação aprovada no mapa

Substituir a instância visual Tripo08 no lote B1 da Ilha_Principal pelo prefab
B1_Tripo_Interior, na mesma pose mundial e com escala 1. Deixar a porta aberta,
desativar a caixa antiga do lote e preservar terreno, acesso e pontos de
interação. O aceite é alcançar a B1 a pé pelo mapa e entrar pela porta no jogo.
