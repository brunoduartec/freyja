# Inventário — spec 175

Levantado em 08/12/2026 no Editor (Unity 6000.3.25f1, `Ilha_Principal` sem alterações). As medidas são os limites dos renderizadores de cada prefab, carregado só para leitura. Os números incluem beiral, degrau e anexos (abrigo de lenha, barril).

Para conferir o encaixe, a largura do prefab (X) foi comparada com a frente do lote, e a profundidade (Z) com o fundo, supondo a porta no eixo Z do prefab. Isso ainda precisa ser confirmado lote a lote na implementação.

## Correspondência ilha atual → planta v3 (GDD v0.7)

B1 Marçal (Artur), B2 Pires, B3 Faria (Teresa) com Cecília Moura, B4 Marçal (Raul), A1 Neves, A2 Faria (Amélia), A3 Batista, A4 Seixas, L1 Nogueira, L2 Costa, L3 Gomes, L4 Joaquim.

## Lotes com construção

| Lote v3 (frente × fundo) | Construção | Prefab (`Assets/_Project/Prefabs/`) | L × P × A (m) | Colisão, porta, interior | Cabe? |
| --- | --- | --- | --- | --- | --- |
| Marçal (Artur) 6 × 7 | Casa Marçal, 2 pavimentos (173), ativa na B1 | `Casa_Marcal_173.prefab` | 6,96 × 8,67 × 8,23 | 100 colisores, porta aberta, térreo e superior com móveis, validada | **Não**: +1,0 × +1,7 |
| — alternativa | B1 Tripo térrea (146), desativada | `CasaTripoB1146/B1_Tripo_Interior.prefab` | 6,50 × 5,20 × 4,82 | 8 colisores, porta a 102°, cômodo vazio | +0,5 na frente |
| Pires 6 × 7 | B2 Tripo (147/148), ativa | `CasasTripo147/B2/B2_Tripo_Interior.prefab` | 5,90 × 5,01 × 4,84 | 71 colisores, porta, 1º cômodo | Sim |
| — alternativa | B2 modular mobiliada (158), piloto desativado | `B2_Modular_158.prefab` | 6,15 × 4,83 × 4,44 | 33 colisores, 2 quartos com móveis, porta abre e fecha | Sim (beiral +0,15) |
| Faria (Teresa) 6 × 7 | B3 Tripo (147) | `CasasTripo147/B3/B3_Tripo_Interior.prefab` | 6,40 × 5,85 × 5,45 | 59 colisores, porta, 1º cômodo; na ilha atual, acesso pela escada da spec 059 (fora do prefab) | +0,4 na frente |
| Marçal (Raul) 6 × 7 | B4 Tripo (147) | `CasasTripo147/B4/B4_Tripo_Interior.prefab` | 7,50 × 5,94 × 6,87 | 71 colisores, porta, 1º cômodo | **Não**: +1,5 na frente |
| Neves 6 × 7 | A1 (148, fachada da B2) | `CasasTripo147/A1/A1_Tripo_Interior.prefab` | 5,22 × 5,61 × 4,45 | 71 colisores, porta, 1º cômodo | Sim |
| Faria (Amélia) 6 × 7 | A2 Tripo (147), sobrado | `CasasTripo147/A2/A2_Tripo_Interior.prefab` | 6,70 × 6,66 × 6,80 | 88 colisores, porta, 1º cômodo | +0,7 na frente |
| Batista 6 × 7 | A3 Tripo (147), sobrado | `CasasTripo147/A3/A3_Tripo_Interior.prefab` | 6,15 × 5,50 × 6,62 | 69 colisores, porta, 1º cômodo | Sim (beiral +0,15) |
| Seixas 6 × 7 | A4 Tripo (147), sobrado | `CasasTripo147/A4/A4_Tripo_Interior.prefab` | 6,15 × 5,20 × 7,44 | 63 colisores, porta, 1º cômodo | Sim (beiral +0,15) |
| Nogueira 6 × 7 | L1 Tripo (147) | `CasasTripo147/L1/L1_Tripo_Interior.prefab` | 6,60 × 5,61 × 4,73 | 67 colisores, porta, 1º cômodo | +0,6 na frente |
| Costa 6 × 7 | L2 Tripo (147) | `CasasTripo147/L2/L2_Tripo_Interior.prefab` | 5,50 × 4,58 × 4,49 | 49 colisores, porta, 1º cômodo | Sim |
| Gomes 6 × 6 | L3 Tripo (147), sobrado; acesso por escada (059) na ilha atual | `CasasTripo147/L3/L3_Tripo_Interior.prefab` | 7,60 × 7,17 × 6,87 | 64 colisores, porta, 1º cômodo | **Não**: +1,6 × +1,2 |
| Joaquim 5 × 5 | L4, casa isolada (147) | `CasasTripo147/L4/L4_Tripo_Interior.prefab` | 4,70 × 4,10 × 4,31 | 37 colisores, porta, 1º cômodo | Sim |
| Galpão do cais 10 × 7 | Armazém modular (172), planta "Galpão do cais" 9 × 7,2 | `Armazem_Modular_172.prefab` | 9,75 × 8,30 × 5,38 | 69 colisores, 2 portões, 4 zonas com móveis, validada | +1,3 no fundo |
| Cais (sem lote) | Píer e galpão 3,6 × 3,6 (171) | `Cais_Modular_171.prefab` | 7,74 × 18,31 × 5,92 | 96 colisores, porta de frente, mesa de registro, validado | Substitui `Pier_10m` (parte 2) |

`CasaModular145/Casa_Piloto` (6,60 × 8,45) é só um protótipo de kit e não está na ilha. Fica de fora.

## Lotes que continuam como bloco

Moura (Cecília), Venda, Oficina (Nina), Salão comunitário e escola, Padaria, Igreja, galinheiro e Ruína. Os interiores da spec 152 existem só no Blender, e Cecília não tem casa própria no GDD.

## Ambiente (parte 2): o que será reaproveitado

| Item | Na ilha atual | Na v3 hoje | Limite |
| --- | --- | --- | --- |
| Árvores | `Art/Environment/MegaKitTrees156/` Pine_1 (4), Pine_2 (9), TwistedTree_1 (22), CommonTree_1 (1) | 185 "Árvore" de cilindro e cone em `Matas` | Nenhum: são prefabs soltos |
| Arbustos | `MegaKitTrees156/Bush_Common.prefab` (100), grupos "Arbustos 157" e "Arbustos 163" | Nenhum | Nenhum |
| Flores | `ThirdParty/Nature032/CoastalFlowers.fbx` (656), "Campo florido - Quintais (coral)" e outros grupos de `Vegetação 083` | Nenhuma | Posicionadas à mão na ilha atual: na v3, o gerador precisa distribuí-las |
| Grama | `CoastalGrass` em "Coastal Grass — Ilha" (LitCoastalGrass, AuthoredCoastalTufts078, IslandSurfaceMask078, IslandDensity078) + `GlobalWindController`; autor em `Editor/CoastalGrassAuthoring*.cs` | Nenhuma | Tufos pré-calculados em coordenadas da ilha atual. O autor exige camadas `Grass` e `BeachSand`, e a v3 tem `Grass, Sand, Paving, Terra, Mata`. É preciso gerar novos assets para a v3 |
| Mar | `Island023/Mar`: plano de 600 × 600 m na origem, material `IslandWaterMain` (shader `Freyja/Island Water 079`) | Cubo `Mar` 240 × 260 m com `Unlit/Color` | O plano atual não chega à v3 (x de −300 a 300). A textura `_Coast` é da costa atual. Precisa de material próprio da v3 e de um novo `_Coast`. A espuma de costa (`TerrainShoreFoamOverlay`) também é ligada ao terreno atual |
| Píer | `Cais_Modular_171` em `Island023/Cais e píer` | `Pier_10m` e "Cais de pedra" | O galpão do píer é independente do armazém do lote "Galpão do cais" |
| Barcos | "Bote dos visitantes" e "Barco do pescador" na raiz, `MooredBoat` com `sea = Mar` | Volumes provisórios com os mesmos nomes | `sea` aponta para o mar atual: as cópias da v3 precisam do mar da v3. A chegada (spec 052) continua usando o bote atual |

## Decisões

1. **Casa Marçal (Artur)**: a 173 de dois pavimentos não cabe (6,96 × 8,67 contra 6 × 7). Aumentar o patamar para cerca de 7 × 9, ou usar a B1 Tripo térrea?
2. **Pires**: B2 Tripo (ativa hoje) ou B2 modular mobiliada da 158 (piloto, com quartos)?
3. **Lotes estreitos**: Marçal (Raul) +1,5, Gomes +1,6 × +1,2, Faria (Amélia) +0,7, Nogueira +0,6, Faria (Teresa) +0,4 e Galpão do cais +1,3 no fundo. Proposta: aumentar o patamar no `layout.json` até caber, com 0,5 m de folga para o caminho, e mover o lote quando o vizinho não deixar. Girar não resolve a B4 nem a L3.
4. **Moura (Cecília)**: o GDD v0.7 põe Cecília na B3 com Teresa, mas a planta v3 lhe dá casa própria. Manter o bloco, repetir uma casa Tripo ou tirar o lote da planta?
5. **Cais**: levar o píer com o galpão de 3,6 m da 171 junto com o armazém no lote do galpão, como na ilha atual?
