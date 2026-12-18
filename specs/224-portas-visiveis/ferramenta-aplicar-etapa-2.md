# Ferramenta 224 — aplicar-etapa-2

Modo: aplicar. Grava transforms, terreno (com backup) e NavMesh na cena aberta; a cena não é salva.

## Giros e deslocamentos

- Igreja_180: giro 180,0°, deslocamento (0,0, 0,0). Antes (399,5, 13,9, 15,6), depois (390,7, 13,9, 26,4); 1 pontos e 6 objetos com o nome dela acompanham.
- Oficina_Nina_220: giro -90,0°, deslocamento (1,0, 0,0). Antes (399,9, 9,8, 9,5), depois (400,9, 9,8, 9,5); 5 pontos e 0 objetos com o nome dela acompanham.
- Casa_Batista_189: giro 180,0°, deslocamento (0,0, -1,0). Antes (372,4, 15,7, 21,3), depois (365,6, 15,7, 25,7); 1 pontos e 3 objetos com o nome dela acompanham.
- Casa_Neves_187: giro 180,0°, deslocamento (-1,0, 2,0). Antes (380,5, 18,7, 34,4), depois (374,5, 18,7, 29,6); 1 pontos e 3 objetos com o nome dela acompanham.

## Pontos dos moradores e de interação

- Igreja (Destinos principais): de (395,1, 13,8, 23,1) para (395,1, 13,8, 18,9).
- front_oficina (Pontos de rotina 201): de (400,0, 7,2, 5,6) para (397,9, 9,8, 7,6).
- front_oficina_posto_1 (Pontos de encontro dos moradores): de (401,1, 7,1, 5,6) para (396,4, 10,1, 8,6).
- front_oficina_posto_2 (Pontos de encontro dos moradores): de (400,4, 7,1, 4,5) para (396,9, 9,7, 7,6).
- front_oficina_posto_3 (Pontos de encontro dos moradores): de (399,2, 7,1, 4,8) para (397,5, 10,1, 6,7).
- front_oficina_posto_4 (Pontos de encontro dos moradores): de (398,3, 7,2, 5,6) para (398,1, 7,1, 5,8).
- Batista (Acessos): de (371,0, 15,5, 20,9) para (364,4, 15,5, 23,0).
- Neves (Acessos): de (380,8, 18,5, 28,7) para (377,2, 18,5, 28,4).
Total: 8 pontos.

## Aplainamento

- Igreja_180: alvo 13,7 m; 314 amostras (33,8 m²), variação máxima 1,5 m.

## Caminhos até a porta

- Construção — Igreja_180: camada Paving (tijolo/piso), rota de 15,0 m, 65 células.
- Construção — Oficina_Nina_220: camada Terra, rota de 18,4 m, 177 células.
- Construção — Casa_Batista_189: camada Terra, rota de 22,0 m, 152 células.
- Construção — Casa_Neves_187: camada Paving (tijolo/piso), rota de 27,5 m, 198 células.

## Navegação

Malha NavegacaoV3 refeita por IslandWaypointSetup.BakeNavMesh (waypoints não foram gerados).

