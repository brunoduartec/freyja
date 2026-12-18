# Auditoria da câmera fixa (spec 224)

Gerado em 18/12/2026 · Cena: Ilha_Principal · Construções: 23
Câmera: yaw 45°, inclinação 35,26°, ortográfica. Direção até a câmera: sudoeste.

Resumo: 23 construções. Portas visíveis (face ≤ 60° e visão ≥ 2/3): 22/22. Portas ligadas por caminho: 21/22. chão encoberto 9%. Pontos encobertos 10/92.

## 1. Portas por face e visão

| Construção | Melhor | Ângulo | Visão | Tapado por | Portas encontradas |
|---|---|---|---|---|---|
| Construção — A2_Tripo_Interior | visível | 8° | 3/3 | — | 1 |
| Construção — Armazem_Modular_172 | visível | 23° | 3/3 | — | 5 |
| Construção — B2_Modular_158 | visível | 1° | 3/3 | — | 1 |
| Construção — Casa_Amelia_220 | visível | 30° | 3/3 | — | 1 |
| Construção — Casa_Batista_189 | visível | 45° | 3/3 | — | 2 |
| Construção — Casa_Costa_190 | visível | 45° | 3/3 | — | 2 |
| Construção — Casa_Faria_185 | visível | 18° | 3/3 | — | 1 |
| Construção — Casa_Gomes_176 | visível | 45° | 3/3 | — | 2 |
| Construção — Casa_Joaquim_220 | visível | 22° | 3/3 | — | 1 |
| Construção — Casa_Marcal_173 | visível | 45° | 3/3 | — | 2 |
| Construção — Casa_Marcal_Raul_194 | visível | 45° | 3/3 | — | 3 |
| Construção — Casa_Moura_186 | visível | 45° | 3/3 | — | 1 |
| Construção — Casa_Neves_187 | visível | 45° | 3/3 | — | 2 |
| Construção — Casa_Nogueira_192 | visível | 45° | 3/3 | — | 2 |
| Construção — Casa_Seixas_193 | visível | 45° | 3/3 | — | 2 |
| Construção — Igreja_180 | visível | 57° | 3/3 | — | 5 |
| Construção — L4_Tripo_Interior | visível | 5° | 3/3 | — | 1 |
| Construção — Oficina_Nina_220 | visível | 13° | 3/3 | — | 2 |
| Construção — Padaria_181 | visível | 45° | 3/3 | — | 1 |
| Construção — Ruina_179 | sem porta | — | — | — | 0 |
| Construção — Salao_178 | visível | 59° | 3/3 | — | 3 |
| Construção — Venda_177 | visível | 26° | 3/3 | — | 3 |
| Galpão | visível | 17° | 3/3 | — | 1 |

Totais por classe (face):
- visível: 22
- de lado: 0
- de costas: 0
- sem porta: 1
- Portas visíveis (face ≤ 60° e visão ≥ 2/3): 22 de 22.

## 2. Caminho até a porta

Redes de caminho (≥ 400 células): 2. Caminho = terra ou calçado (peso acima de 0,5).

- Construção — A2_Tripo_Interior: sem caminho
- Construção — Armazem_Modular_172: ligada
- Construção — B2_Modular_158: ligada
- Construção — Casa_Amelia_220: ligada
- Construção — Casa_Batista_189: ligada
- Construção — Casa_Costa_190: ligada
- Construção — Casa_Faria_185: ligada
- Construção — Casa_Gomes_176: ligada
- Construção — Casa_Joaquim_220: ligada
- Construção — Casa_Marcal_173: ligada
- Construção — Casa_Marcal_Raul_194: ligada
- Construção — Casa_Moura_186: ligada
- Construção — Casa_Neves_187: ligada
- Construção — Casa_Nogueira_192: ligada
- Construção — Casa_Seixas_193: ligada
- Construção — Igreja_180: ligada
- Construção — L4_Tripo_Interior: ligada
- Construção — Oficina_Nina_220: ligada
- Construção — Padaria_181: ligada
- Construção — Salao_178: ligada
- Construção — Venda_177: ligada
- Galpão: ligada

21/22 portas ligadas por caminho.

## 3. Chão escondido por célula de 15 m

- Terreno: Terreno v3 (heightmap); x de 325 a 475, z de -72 a 116.
- Caminhável: 3043 de 12500 amostras (24,3%).
- Encoberto: 259 de 3043 caminháveis (8,5%).

Mapa (norte no topo; cada célula é o % encoberto; " . " = menos de 15 amostras; x do oeste ao leste a partir de 325):

```
z   108 |  .  .  .  .  .  .  .  .  .  . 
z    93 |  .  .  .  .   0 10 .  .  .  . 
z    78 |  .  .  .  .  .  .  .  .  .  . 
z    63 |  .  .  .  .  .  .  .  .  .  . 
z    48 |  .  .  .  .  .   0 .  .  .  . 
z    33 |  .  .  .  23  1  9  2 .  .  . 
z    18 |  .  .   9 19 32 19  0  0 .  . 
z     3 |  .  .   0 22 15  6 20  0 .  . 
z   -12 |  .   0  0  1 31  3 22 15 .  . 
z   -27 |  .   0 12  6  0 19  0  0  0 . 
z   -42 |  .  .  10 29 28  3  0  0 .  . 
z   -57 |  .  .  15  0  0  0 .  .  .  . 
z   -72 |  .  .  .  .  .  .  .  .  .  . 
```

## 4. Pontos de interação e de NPC

- Total: 92; encobertos: 10; sem posição (pulados): 0.
  - NPC Integration Bench — West / sit_left — encoberto por Casa_Moura_186
  - NPC Integration Bench — West / sit_right — encoberto por Casa_Moura_186
  - NPC World Integration v3 / front_A2 — encoberto por Casa_Amelia_220
  - NPC World Integration v3 / front_A4 — encoberto por Casa_Seixas_193
  - NPC World Integration v3 / front_venda_posto_1 — encoberto por [Muros de arrimo]
  - NPC World Integration v3 / front_venda_posto_2 — encoberto por Casa_Moura_186
  - NPC World Integration v3 / front_venda_posto_3 — encoberto por Casa_Moura_186
  - NPC World Integration v3 / front_A4_posto_1 — encoberto por Casa_Seixas_193
  - NPC World Integration v3 / front_A4_posto_4 — encoberto por Casa_Seixas_193
  - NPC World Integration v3 / front_A4_posto_5 — encoberto por Casa_Seixas_193

## 5. Encobridores (top 15, amostras de chão)

| # | Encobridor | Amostras |
|---|---|---|
| 1 | Igreja_180 | 23 |
| 2 | Casa_Gomes_176 | 20 |
| 3 | Casa_Amelia_220 | 19 |
| 4 | Casa_Faria_185 | 18 |
| 5 | Casa_Marcal_173 | 17 |
| 6 | Casa_Moura_186 | 17 |
| 7 | Casa_Marcal_Raul_194 | 16 |
| 8 | Casa_Seixas_193 | 16 |
| 9 | Casa_Batista_189 | 13 |
| 10 | Casa_Costa_190 | 11 |
| 11 | Salao_178 | 10 |
| 12 | [Lotes] | 8 |
| 13 | [Muros de arrimo] | 8 |
| 14 | Padaria_181 | 7 |
| 15 | [Terreno v3 (heightmap)] | 7 |

## 6. Limitações

- A amostra depende de colisores: árvores e objetos sem colisor não contam.
- Chão íngreme (normal abaixo de 0,75, cerca de 41°) é ignorado.
- Copa de árvore com colisor e normal para cima pode contar como chão caminhável.
- Grade de 1,5 m; células de 15 m. Visibilidade testada por um raio por ponto, não por silhueta.
- InteractionSlot e NpcLocationPoint são classes serializadas dentro de SmartObject.slots e NpcLocationRegistry.points; são lidos por SerializedObject.
