# Quickstart: Rotina do dia

Dados lidos do projeto em 01/12/2026 (`Freyja/Assets/_Project/NpcScheduling/Data/`).

## NPCs

- **Do mundo (runtime, `world_integration/`)**: `world_ivo`, `world_helena`, `world_luana`.
- **Demo**: `demo_farmer`, `demo_fisherman`, `demo_livestock_keeper`, `demo_merchant`, `demo_resident`. Usam atividades sem receita (`sleep`, `rest`, `eat`, `chat`...), por isso o retrato os marca com `recipe_missing`. Isso é esperado e não afeta os NPCs do mundo.

## Contextos válidos (aceitos pelo resolvedor)

- Dia da semana: `monday`…`sunday`.
- Clima: `clear` e `rain` (o resolvedor não devolve a lista; vem dos overrides).
- Flags: `demo_secret_meeting_unlocked`.
- Overrides existentes: `demo_rain_repair` (chuva), `demo_story_event` (dia 4 + flag), `demo_sunday_market` (domingo).

## Como rodar

1. Studio no Docker: `cd Tools/FreyjaStudioProof && docker compose --env-file .env.studio up -d --build studio` (rebuild para refletir código novo).
2. Unity aberto no projeto `Freyja/` (em primeiro plano, sem diálogos).
3. Abrir `http://127.0.0.1:18009/rotina`, escolher o contexto e "Atualizar". Sem o Unity, a tela mostra o último retrato salvo com data e aviso.
4. Estado ao vivo: entrar em Play Mode na `Ilha_Principal`; a linha de hora e o estado de cada NPC aparecem em até ~2 s. Fora do Play Mode: "Jogo parado".

## Dados de teste

`Tools/FreyjaStudioProof/fixtures/routine/` (fora de `NpcScheduling/Data`): `day-monday-clear.json`, `problemDay()` (sobreposição, atividade sem receita, destino inexistente, ação Studio ausente) e `syntheticDay(30)` (30 NPCs). O check `ui-routine-day.check.mjs` injeta essas fixtures por `page.route`.

## Atenção ao testar no jogo

- O destino de um bloco `studio_*` com receita `move_to point: target` precisa ser o id de um ponto do `NpcLocationRegistry` (ex.: `square_largo`, `pier_fishing_point`), e não uma região (`village_square`, `beach`), senão a atividade falha com `destination_unavailable`.
- Depois de editar um JSON de agenda, forçar a reimportação no Unity (`AssetDatabase.Refresh`) antes do Play Mode.
