# Pesquisa — spec 201

- Decisão: `front_L4` na casa Moura e água na cisterna; confirmado por Bruno em 13/12/2026. Alternativas anteriores: casa Joaquim e chafariz.
- O registry resolve IDs de pontos exatamente e agrupa pontos por região; não resolve aliases por conta própria. O objeto de água também precisa manter a identidade/regionId esperada pela atividade.
- `home` é região de entrega e pode agrupar várias casas; o método atual não seleciona casa por NPC. Verificar o uso real, sem declarar seleção individual que não exista.
- A spec 200 foi integrada com rotas parciais e outros critérios pendentes. Proximidade da NavMesh não prova conectividade.

- Inventário: 15 agendas carregam pelo provider existente; 28 IDs distintos incluem pontos exatos, regiões `home`, `beach` e `village_square`, e o SmartObject `water_source_square`. Há 4 objetos com 6 slots. O registry original e o provider permanecem na rede antiga; registry e provider separados foram configurados para a v3, com os mesmos dados e IDs.
- Os três pontos `world_*_home` remetem ao acesso Batista; `home` continua retornando uma lista sem seleção por NPC. O poço visual e seu collider foram desativados na cisterna, preservando o objeto e slot.
- Os walkers das NPCs continuam usando o registry e a rede antigos; a v3 não está conectada aos NPCs, cuja migração pertence a E5. Os SmartObjects foram movidos para a v3 e não têm cópias ativas: o registry global rejeita IDs duplicados. Assim, restaurar a inicialização não garante que as atividades antigas alcancem esses objetos. A proximidade dos pontos não valida rotas ou execução.
- A evidência foi gerada no Editor com apenas `NavegacaoV3` adicionada temporariamente, testando `TryGetPoint`, `FindWaypointIds` e registro/candidatos de SmartObject. Foram conferidos approaches, não trajetos ou poses.

- A primeira geração do JSON omitiu listas por limitação de serialização do script efêmero; foi corrigida e o arquivo lido em disco contém 33 linhas de IDs (28 distintos), seis slots e posições/distâncias, sem falhas de proximidade.
