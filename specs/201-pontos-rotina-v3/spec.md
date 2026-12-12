# Spec 201 — Pontos de rotina e objetos de atividade na ilha v3 (E4 da migração 196)

**Branch:** `201-pontos-rotina-v3` (sobre `200-navegacao-v3`, pilha local) · **Data:** 12/12/2026 · **Estado:** rascunho, aguardando aprovação do Bruno · **Depende de:** 200

## Problema
As 15 agendas em `NpcScheduling/Data/npcs/world_integration` (393 entradas) só usam ids de lugar: 28 ids distintos (na spec 196 contei 27; a conta certa é 28). Esses ids são resolvidos pelo `NpcLocationRegistry` que vive em `Waypoints da ilha/NPC World Integration` na ilha antiga: 21 pontos (`front_A1…L4`, `front_venda/oficina/salao/igreja/armazem_cais`, `beach_west/center/east`, `well_water`), mais ids que parecem regiões ou apelidos (`village_square`, `beach`, `beach_east_path`, `square_largo`, `square_venda`, `water_source_square`, `home`). Os objetos de atividade (`SmartObject`) também estão lá: dois bancos, a pesca no píer e a coleta de água do poço.

## Objetivo
Todo id usado pelas agendas resolve para um ponto da v3, e os objetos de atividade existem na v3, sem alterar nenhuma agenda.

## Mapa de lotes (antigo → v3), usado para os pontos `front_*`
B1 → Marçal (Artur) · B2 → Pires · B3 → Faria (Teresa) · B4 → Marçal (Raul) · A1 → Neves · A2 → Faria (Amélia) · A3 → Batista · A4 → Seixas · L1 → Nogueira · L2 → Costa · L3 → Gomes · L4 → Joaquim · Venda → Venda · Oficina → Oficina (Nina) · Salão → Salão comunitário e escola · Igreja → Igreja · Armazém do cais → Galpão do cais · praça → Largo · praias → praia da v3, de oeste a leste.

## Decisões provisórias (reversíveis, do Bruno confirmar)
- **`front_L4`** vai para a casa do Joaquim (a v3 pôs o interior L4 nesse lote). Se for do lote Moura, é só trocar o lote na tabela.
- **Água:** `well_water` e `water_source_square` ficam no **chafariz do largo** (−4; −5), que a v3 já tem com bica; a cisterna (10; 12) fica fora.
- **Famílias novas sem agenda** (Gomes, Moura, Nogueira, Seixas, Costa, Raul/Nina) não ganham NPC nesta migração, mas seus lotes ganham o ponto `front_*` do mapa.

## Objetos de atividade
- **Bancos:** os dois `NPC Integration Bench` vão para o largo, um de cada lado, virados para o chafariz.
- **Pesca:** `Smart Object - Pier Fishing` no cais de pedra da v3, em frente ao ponto `front_armazem_cais`.
- **Coleta de água:** `StoneWell_CollectWater` troca o poço pelo chafariz, com o mesmo tipo de objeto e os mesmos slots de reserva.

## Aceite
1. Verificação em lote no Editor: os 28 ids de `world_integration/*.json` resolvem para um ponto dentro do NavMesh da v3, a ≤ 0,5 m dele; relatório `evidencias/ids.json` com id, ponto, lote e distância.
2. Nenhuma agenda JSON foi alterada (diff vazio em `NpcScheduling/Data/npcs`).
3. Os 4 `SmartObject` existem na v3, estão ativos, têm slot dentro do NavMesh e nenhum fica na ilha antiga.
4. Console limpo.

## Fora de escopo
Colocar as NPCs (E5), diálogo e coletáveis (E6), apagar a ilha antiga (E7).
