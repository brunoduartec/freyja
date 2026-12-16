# Relatório: passo de deslocamento (goto) na ação (spec 128)

**Branch**: `128-action-goto` · **Data**: 2026-12-02 · **Estado**: implementada e verificada; aguarda avaliação e aprovação do merge.

## O que foi entregue

- **Contrato v6** (`action-goto.js` + `StudioAction`/importador): segmento `kind:"goto"` com destino por papel (`target`, `approach`, `pose`, `delivery_target`) ou por local (id de ponto do `NpcLocationRegistry`); regras: sem gotos seguidos, com repetição só na Entrada, `pose` exige `approach`, região recusada; v1–v5 inalterados.
- **Studio**: painel "Ir até" (inserir, editar, mover, remover, seletor de locais agrupado, upgrade inline para v6), bloco tracejado na timeline, prévia segurando o último quadro com o prop, `GET /api/locations`, MCP (`create_action`/`update_action`/`capture_action`).
- **Publicador**: ação com goto vira receita com trechos `studio:<id>#k` e passos `move_to`/slot/waypoints; no-op e diff; loader aceita `#k`.
- **Runtime**: toca só o trecho `k`; prop e reserva pertencem à execução inteira (ficam durante o `move_to`; liberados em cancelamento, falha e desativação).
- **Pontos na cena (US4)**: 21 pontos novos filhos da rede de waypoints — `front_*` das 17 construções, `beach_west/center/east` e `well_water` — com ferramenta de Editor idempotente, validador, exportador `locations.json` e `quickstart.md`.
- **Moradores andando (US5)**: 12 dos 13 humanoides restantes integrados como NPCs do mundo, com agendas de caminhada (`stroll_to_point`, um ponto distinto por morador/bloco); Nuno pausa a rotina durante o diálogo. Bento ficou fora (rotina própria de balcão).

## Verificação (02/12)

- Node 245/245; ações no Docker: `ui-action-goto` 21/21 e smoke MCP 21/21 (relato do agente, reexecução parcial por mim).
- Edit Mode 201/201; Play Mode 47/47 (reexecutados por mim).
- Prova no jogo: o Ivo anda com o prop na mão até o cais e o solta no fim (contagem de props = 1 → 0); imagens em `Artifacts/validacao-manual/128-goto/` (a captura da vara é pouco nítida).
- Pontos: os 21 na NavMesh, filhos da rede e com caminho desde `square_largo`; o Ivo chegou a 0,18 m de `front_igreja`, `front_venda`, `front_B1` e `well_water`; capturas em `128-pontos/`.
- Moradores: os 12 se movem mais de 6,5 m em ~45 s, menor distância entre dois moradores 1,87 m; 15 NPCs ativos a CPU 6,7 ms / GPU 5,3 ms (sem baseline sem NPCs); capturas em `128-moradores/`.
- Build do Player: ver `tasks.md` (T015).

## Decisões fora do plano (para avaliação)

1. **Regra extra Unity↔Studio**: com repetição até parar/contagem, o goto só pode ficar na Entrada; trechos não finais tocam uma vez e só o último repete.
2. **Local nomeado sem campo novo** na receita (`move_to point: <id>`).
3. **Papel "casa" removido**: coberto por `delivery_target`.
4. **Loader aceita maiúsculas** em `targetId`/`deliveryTargetId` (ids `front_B1`).
5. **Atividade nova `stroll_to_point`** para os moradores, porque `wander` leva todos ao primeiro ponto da região.
6. **Bento fora** da integração; **Nuno com gancho** de pausa no `IslandDialogue` (campo `routinesPausedInConversation`).
7. **Ação "Pescar: lançar a vara e pescar" até parar**, publicada como `studio_pescar_lancar` (feito antes, na 127).

## Limitações

- Teste de importação v6 e de desativação durante o `move_to` não têm teste dedicado.
- Os moradores perdem os gestos de repouso próprios (o `NpcAnimationDriver` usa o perfil comum); a captura parada não confirma gesto.
- Pontos da praia amostrados da costa, sem ajuste fino à mão; `regionId` de `square_venda` e `beach_east_access` têm aspas literais (herdado).
- A prévia do bloco "Ir até" (quadro segurado e prop atravessando) foi testada na lógica, não vista na imagem.
- Os 16 moradores sem modelo/rig continuam fora (backlog).

## Para o plano de testes manuais

Ver a seção "128 · Ir até e moradores" em `specs/backlog/action-composer/plano-de-testes-manuais.md`.
