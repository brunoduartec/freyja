# Ferramenta 224 — aplicar-etapa-1

Modo: aplicar. Grava transforms, terreno (com backup) e NavMesh na cena aberta; a cena não é salva.

## Giros e deslocamentos

- Venda_177: giro 90,0°, deslocamento (1,0, 0,0). Antes (392,7, 7,2, -2,5), depois (387,8, 7,2, -1,4); 5 pontos acompanham.
- Casa_Faria_185: giro 180,0°, novo centro (374,0, 5,0), piso 9,9. Antes (385,7, 9,9, 2,4), depois (371,3, 9,9, 1,6); 4 pontos acompanham.
- Casa_Moura_186: giro 180,0°, deslocamento (0,0, 0,0). Antes (388,5, 6,4, -12,7), depois (383,5, 6,4, -7,3); 3 pontos acompanham.
- Padaria_181: giro 90,0°, deslocamento (0,0, 1,0). Antes (413,5, 4,2, -21,1), depois (408,4, 4,2, -20,0); 0 pontos acompanham.
- Casa_Nogueira_192: giro 180,0°, deslocamento (-1,0, 2,0). Antes (406,3, 5,2, -13,6), depois (399,9, 5,2, -18,4); 4 pontos acompanham.

## Pontos dos moradores e de interação

- square_venda (Pontos de rotina 201): de (392,9, 7,0, 4,9) para (395,2, 7,0, -1,6).
- front_venda (Pontos de rotina 201): de (392,9, 7,0, 4,9) para (395,2, 7,0, -1,6).
- front_venda_posto_1 (Pontos de encontro dos moradores): de (394,1, 7,3, 4,9) para (395,2, 7,0, -2,8).
- front_venda_posto_2 (Pontos de encontro dos moradores): de (395,2, 7,3, 4,9) para (395,2, 7,0, -3,9).
- front_venda_posto_3 (Pontos de encontro dos moradores): de (395,7, 7,1, 3,7) para (394,0, 7,0, -4,4).
- Faria (Teresa) (Acessos): de (386,0, 9,8, 1,0) para (371,0, 9,4, 3,0).
- front_B3_posto_1 (Pontos de encontro dos moradores): de (386,7, 10,1, 0,2) para (370,3, 9,4, 3,8).
- front_B3_posto_2 (Pontos de encontro dos moradores): de (386,0, 9,8, 2,1) para (371,0, 9,5, 1,9).
- front_B3_posto_3 (Pontos de encontro dos moradores): de (386,0, 10,1, 3,3) para (371,0, 9,6, 0,7).
- Moura (Cecília) (Acessos): de (389,7, 6,3, -10,7) para (382,3, 6,3, -9,3).
- front_L4_posto_1 (Pontos de encontro dos moradores): de (390,8, 6,4, -10,7) para (381,2, 6,2, -9,3).
- front_L4_posto_2 (Pontos de encontro dos moradores): de (390,1, 6,3, -11,8) para (381,9, 6,3, -8,2).
- Nogueira (Acessos): de (401,0, 5,0, -13,3) para (405,2, 5,0, -18,7).
- front_L1_posto_1 (Pontos de encontro dos moradores): de (399,9, 5,1, -13,3) para (406,3, 5,0, -18,7).
- front_L1_posto_2 (Pontos de encontro dos moradores): de (400,6, 5,1, -12,3) para (405,6, 5,0, -19,7).
- front_L1_posto_3 (Pontos de encontro dos moradores): de (401,7, 5,1, -11,7) para (404,5, 5,0, -20,3).
Total: 16 pontos.

## Aplainamento

- Casa_Faria_185: alvo 9,8 m; 1135 amostras (122,1 m²), variação máxima 1,1 m.

## Caminhos até a porta

- Construção — Venda_177: ligada, sem pintar.
- Construção — Casa_Faria_185: camada Terra, rota de 23,8 m, 278 células.
- Construção — Casa_Moura_186: camada Paving (tijolo/piso), rota de 17,7 m, 253 células.
- Construção — Padaria_181: camada Paving (tijolo/piso), rota de 10,8 m, 151 células.
- Construção — Casa_Nogueira_192: camada Paving (tijolo/piso), rota de 25,5 m, 452 células.

## Navegação

Malha NavegacaoV3 refeita por IslandWaypointSetup.BakeNavMesh (waypoints não foram gerados).

