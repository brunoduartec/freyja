# Modelo de dados · Fundação de ações

## ActionDefinition v1

`schemaVersion: 1`, `id` UUID, `name` não vazio, `revision` identificadora de conteúdo, `catalogGenerationId`, `rig` com identidade de origem e assinatura e `segments` com exatamente um segmento. Documento canônico por ID; nomes são rótulos. Identidades Unity são `{guid, localFileId}` com GUID hexadecimal e ID decimal assinado em string. A revisão é calculada a partir do conteúdo canônico sem o próprio campo revision; uma mudança válida altera a revisão e leitura não a altera. Alteração externa é detectada pelo recálculo. Catálogo incompatível ou desconhecido impede gravação/exportação. `ETag` representa a revisão do conteúdo e atualização exige correspondência.

## Segment

`id` UUID estável, `clip` com identidade de origem, `durationSeconds` finito positivo e `playback` fixo `once`, velocidade `1`; tempo local em segundos de 0 até duração, sem root motion nesta prova. Duração e rig são verificados contra a geração, sem confiar em duração arbitrária enviada pelo cliente. Não armazenar eventos, props, loops, trim ou transições em v1; rejeitar campos desconhecidos. Uma futura versão pode associar evento a ID de segmento + tempo local e prop a ID de instância, sem reservar uma estrutura executável agora.

## Projeção Unity

Asset serializado com ID da ação, revisão aplicada, identidade do clip/rig, referência Unity direta ao clip e destino/compatibilidade. Importação valida tudo e detecta divergência externa antes de aplicar; diff e confirmação precedem operação, Undo/rollback preserva o estado anterior. O asset é imutável durante execução.

## Execução

Estado por NPC e ID de execução, com lifecycle pendente → executando → concluída/cancelada/falhou. Ownership do Animator e restauração são da instância; dados compartilhados não mudam. Cancelamento e cleanup são idempotentes; falha observável impede reportar sucesso. Scheduler continua dono de agenda/reservas.
