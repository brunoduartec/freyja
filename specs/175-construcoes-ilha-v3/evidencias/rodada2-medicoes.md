# Rodada 2 (09/12/2026): escada dos Gomes, grama e flores

Teste a pé (Play Mode, controle e câmera do jogo, passos de 1/60 s): 13/13 entram, ficam sob o teto e saem.
Gomes: sobe a escada da 059 até a varanda (2,88 m), entra pela porta e volta ao chão. Corrimão segura nos 6 pontos testados da varanda.

Grama v3: 29.664 → 59.814 tufos (159 células de 8 m, mesmo CoastalGrass com GPU instancing, culling por frustum e distância).
Desempenho no Editor (câmera do jogo, 1600×900; frame/render ms, batches, tufos desenhados):

| Ponto | Antes | Depois |
|---|---|---|
| largo (−4, −14) | 4,6/3,8 ms, 5.321, 6.658 | 5,0/4,2 ms, 5.985, 12.364 |
| Marçal/Gomes (−20, −30) | 6,0/5,2 ms, 7.248, 9.992 | 7,6/6,6 ms, 8.634, 18.784 |
| leste (20, 8) | 2,8/2,1 ms, 2.282, 7.887 | 3,2/2,5 ms, 2.483, 17.451 |
| norte (−25, 28) | 3,0/2,4 ms, 3.113, 5.421 | 3,2/2,7 ms, 3.493, 10.628 |

Flores: 278 → 805 (533 em manchas pela área verde, ≥1 m dos caminhos, fora de lotes e do largo).
