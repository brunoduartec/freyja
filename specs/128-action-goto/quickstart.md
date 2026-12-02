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

## Moradores (US5, T017)

Inventário dos 13 humanoides sob `Island023` (verificado no Editor em 02/12, script de leitura):

| Personagem | Grupo na cena | Componentes antes | Animator / controller | Diálogo (064) | Animação própria | Movimento hoje | Proposta |
|---|---|---|---|---|---|---|---|
| Duda Neves | Moradores060 | Capsule, NavMeshAgent, IslandWaypointWalker | DudaNeves | não | não | parado | integrar |
| Elisa Neves | Moradores060 | idem | ElisaNeves | não | não | parado | integrar |
| Joaquim Neves | Moradores060 | idem | JoaquimNeves | não | não | parado | integrar (sem horta: regiões de casa e largo) |
| Mauro Neves | Moradores060 | idem | MauroNeves | não | não | parado | integrar |
| Amélia Faria | Moradores060 | idem | AmeliaFaria | não | não | parado | integrar |
| Sara Faria | Moradores060 | idem | SaraFaria | não | não | parado | integrar |
| Tomás Faria | Moradores060 | idem | TomasFaria | não | não | parado | integrar |
| Nuno Pires | Moradores060 | idem | NunoPires (com NunoPiresMesh) | sim (IslandDialogue) | não | parado | integrar; diálogo sem pausa (ver exceções) |
| Teresa Faria | Elenco da ilha 045 | Capsule, NavMeshAgent, Walker | Teresa | não | cena do cais (sem script próprio) | parado | integrar |
| Artur Marçal | Elenco da ilha 045 | idem | Artur (controller Protagonista) | não | cena do cais | parado | integrar |
| Amiga de coral | Elenco da ilha 045 | idem | AmigaCoral | não | cena do cais | parado | integrar |
| Amigo de verde | Elenco da ilha 045 | idem | AmigoVerde | não | cena do cais | parado | integrar |
| Bento Nogueira | Construções / Bento Nogueira | CapsuleCollider, ShopkeeperRoutine | Bento (controller Protagonista) | não | sim: ShopkeeperRoutine anda no balcão e move o transform | anda de ida e volta no balcão | exceção (ver abaixo) |

Referência (Luana, `world_luana`): CapsuleCollider, NavMeshAgent, IslandWaypointWalker, SmartObjectReservationOwner, NpcAnimationDriver (profile `SharedResidentProfile`), NpcUnityActivityPorts, NpcActivityController; NpcAnimatorBindings no filho Animator.

Diálogo (`Scripts/Prototype/IslandDialogue.cs`): só residentes fixos Nuno, Luana e Ivo; não move NPCs, só abre painel e trava o jogador.

Exceções propostas:
- Bento: `ShopkeeperRoutine` já move o transform (ida e volta no balcão), o que conflita com NavMeshAgent e a rotina. Fica fora desta entrega e precisa de decisão do usuário.
- Nuno: integrado; o `IslandDialogue` pausa a rotina dele (`CancelExternal` ao abrir a conversa, `Resume` ao fechar o painel, só para as rotinas listadas em `routinesPausedInConversation`). Testado com o par `CancelExternal`/`Resume` (`NpcWorldPauseTests`); o clique real no diálogo do cais ficou para a validação manual.
- Artur, Teresa, Amiga e Amigo: integrados sobre o controller de Protagonista/própria; a cena do cais (CaisSessionController) não os controla por script, mas a pose de cena não foi conferida.
- Pontos: `pier_fishing_point` ficou fora (fora da rede de waypoints); não há horta registrada.
- Locomoção: o NpcAnimationDriver substitui o controller pelo `SharedResidentProfile`; gestos próprios dos 12 não foram preservados.

## Verificação US5 (T018–T020, 02/12)

- Edit Mode: 201/201 (baseline 195 + 6 de `NpcWorldAgendaTests`), reexecutado por mim em 02/12.
- Play Mode: 47/47 (baseline 46 + `NpcWorldPauseTests`), reexecutado por mim em 02/12.
- Movimento na `Ilha_Principal` (relógio natural, 96 s por dia): distância entre o repouso de edição e a posição atual, após ~1 min de Play Mode: Duda 30,7 m; Elisa 25,3; Joaquim 52,0; Mauro 25,0; Amélia 15,6; Sara 42,3; Tomás 8,3; Nuno 51,5; Teresa 51,3; Artur 47,1; Amiga 47,1; Amigo 46,8. Ivo 7,1; Luana 19,5; Helena 21,1. Medição por amostra pontual, não automatizada.
- Ivo, Helena e Luana: JSON sem diff em relação ao Git.
- Desempenho com 15 NPCs: CPU 6,7 ms, GPU 5,3 ms (`diagnostics_get_performance`). Sem medida sem NPCs.
- Capturas (câmera temporária criada só no Play Mode, sem salvar na cena): `Artifacts/validacao-manual/128-moradores/1-visao-geral.png`, `2-grupo-centro.png`, `3-grupo-sul.png`, `4-norte-jogadores-distintos.png`.

## Limitações e exceções (US5)

- Causa do aglomerado (corrigida): `find_waypoints` zerava o índice e `move_to next` ia sempre ao primeiro ponto da região. Agora as agendas usam `stroll_to_point` com ponto por morador e por bloco. A regex de alvo do loader passou a aceitar maiúsculas (`^[A-Za-z][A-Za-z0-9_]*$`), porque os ids `front_*` as usam.
- Pier (`pier_fishing_point`) continua fora da rede de waypoints e não entra nas agendas.
- Fallback: no grupo do cais, 3 blocos usam ponto fora da moradia para não repetir ponto no mesmo bloco.
- Bento fora (rotina própria de balcão, `ShopkeeperRoutine`, move o transform).
- Nuno Pires: a pausa durante o diálogo (`IslandDialogue`) não foi implementada. O gancho natural seria `CancelExternal` na abertura de `OpenConversation` e `Resume` em `ClosePanel`, só para o NPC da conversa. Não foi testado em Play Mode porque exige o fluxo de cais capturado (`CaisSessionController`). Fica como pendência.
- Gesto de repouso: o `SharedResidentProfile` substitui o controller original; a captura parada não confirma gesto de repouso.
- `git diff --check` acusa espaço final em `m_Name: ` vazio na cena. O Unity serializa assim e o HEAD tem 89 ocorrências.

## Atualização 02/12 (stroll_to_point)

- Edit Mode 201/201; Play Mode 47/47 (inclui `NpcWorldPauseTests`).
- Capturas substituídas em `Artifacts/validacao-manual/128-moradores/` (câmera temporária, Play Mode): `1-visao-geral.png`, `2-grupo-centro.png`, `3-grupo-sul.png`, `4-norte-jogadores-distintos.png`.
- `ScheduleDataLoader`: regex de `TargetId` e `DeliveryTargetId` aceita maiúsculas (ids de ponto). `RecipeSourceLoaderTests`: contagem de receitas 6 → 7 e catálogo do teste com `stroll_to_point`.

## Agendas de caminhada (correção do aglomerado)

`find_waypoints` + `move_to next` sempre usa o primeiro ponto da região (índice zerado a cada busca), então todos os NPCs de uma mesma região iam ao mesmo ponto. As 12 agendas usam a atividade nova `stroll_to_point` (`move_to point: target` + `wait 1800 s`) com um ponto distinto por morador e bloco; o teste `NoTwoNpcsShareAPointInTheSameBlock` garante isso. O loader passou a aceitar maiúsculas em `targetId`/`deliveryTargetId` (ids como `front_B1`).
