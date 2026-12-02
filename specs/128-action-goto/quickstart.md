# Quickstart: pontos de locais (US4, T005c)

Cena: `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`. Pontos em `Waypoints da ilha/Pontos de locais/Ponto - <id>`, registrados no `NpcLocationRegistry`.

## Como rodar

- Abrir `Ilha_Principal` em Edit Mode e executar `Freyja/NPC/Criar pontos de frente das construções`. A ferramenta é idempotente: pontos já registrados não são movidos.
- Salvar a cena. O `locations.json` é regravado ao salvar e pelo menu `Freyja/NPC/Exportar locais para o Studio`.
- Validação: `NpcLocationRules.Validate` (testes `NpcLocationRulesTests`).

## Pontos criados (21)

Frentes das construções (17), com região `home_<id>` nas casas e `service_<id>` nos serviços:

| Construção | Id |
|---|---|
| Casas B1, B2, B3, B4 | `front_B1`, `front_B2`, `front_B3`, `front_B4` |
| Casas A1, A2, A3, A4 | `front_A1`, `front_A2`, `front_A3`, `front_A4` |
| Casas L1, L2, L3 | `front_L1`, `front_L2`, `front_L3` |
| L4 — casa isolada | `front_L4` |
| Venda | `front_venda` |
| Oficina | `front_oficina` |
| Salão comunitário | `front_salao` |
| Igreja | `front_igreja` |
| Armazém do cais (apoio em terra) | `front_armazem_cais` |

Praia e poço:

- `beach_west`, `beach_center`, `beach_east`: pontos amostrados na linha da costa sul/sudeste (regiões `beach`).
- `well_water`: junto a `StoneWell_CollectWater/Approach_WaterBucket` (região `well`).

Já existentes e preservados: `square_largo`, `square_venda`, `beach_east_path`, `beach_east_access`, `world_ivo_home`, `world_helena_home`, `world_luana_home`, `pier_fishing_point`.

## Verificação executada (01/12)

- Edit Mode: `NpcLocationRulesTests`, 12 testes passando. Suíte completa sem falhas.
- Play Mode: suíte completa 42/42 (sem regressão).
- Cena: diff de 767 linhas adicionadas e 0 removidas. Rodada 2 da ferramenta: 21 mantidos, nenhum aviso.
- NavMesh, rede e caminho desde `square_largo`: verificados por script nos 21 pontos (todos ok).
- Capturas do Scene View em `Artifacts/validacao-manual/128-pontos/`: `igreja-frente.png`, `venda-frente.png`, `b1-frente.png`, `praia-oeste.png`, `poco-agua.png`.

## Play Mode (Ivo)

Agenda temporária de Ivo (`world_ivo.json`, um bloco `idle` de 00:00 a 24:00), restaurada com `git checkout` ao final. O movimento usou `IslandWaypointWalker.TryBeginMove` com o ponto registrado, sem usar a agenda:

| Destino | Chegada (distância ao ponto) | Captura |
|---|---|---|
| `front_igreja` | 0,18 m | `playmode-1-igreja.png` |
| `front_venda` | 0,19 m | `playmode-2-venda.png` |
| `front_B1` | 0,19 m | `playmode-3-casa-b1.png` |
| `well_water` | 0,19 m | `playmode-4-poco.png` |

Não foi feito o ciclo de "buscar água" (balde na mão e volta): depende das US2/US3 (fixture T002).

## Limitações

- O `pier_fishing_point` continua fora da rede de waypoints (`Ponto de pesca - Cais`). O registro já loga esse erro antes desta entrega. Não foi alterado.
- Os `regionId` de `square_venda` e `beach_east_access` estão gravados com aspas literais (`"unused_access"`). Herdados da cena, não alterados; no export aparecem como `"unused_access"`.
- A praia usa pontos amostrados da linha da costa, não ajustados à mão.
- As frentes foram posicionadas pela porta (`Door023`). Nas capturas não há parede entre o ponto e a porta.
- Teste de cena (NavMesh/rede/caminho) não é automatizado; roda pela ferramenta e pelo validador.
