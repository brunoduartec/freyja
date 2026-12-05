# Feature Specification: Perfis de interação persistentes no Docker

**Feature Branch**: `153-studio-profiles-persistence` (ainda não criada)
**Created**: 2026-12-05 · **Status**: Aprovada em 05/12/2026 (bind em `./studio-data`, não versionado, com o aviso da US2).
**Input**: "Eu tinha salvo já um perfil mas sumiu."

## Problema (causa confirmada em 05/12/2026)
`InteractionProfileService` grava os perfis em `dataRoot` (`server.mjs:1232`), que no Docker é `STUDIO_DATA_ROOT=/studio-data`. O `compose.yaml` declarava `/studio-data` como **`tmpfs`** (32 MB, em memória): os perfis sumiam a cada reinício ou recriação do container (`docker compose up -d --build` inclusive). Verificado: `/studio-data` vazio no container recriado às 17:40. Ações, templates e encaixes não sofrem isso porque têm bind mounts. O perfil salvo antes da reconstrução de hoje não é recuperável (a camada do container antigo foi removida).

## Proposta (a decidir)
**Montar `/studio-data` num diretório do host**: `type: bind`, `source: ${STUDIO_DATA_HOST:-./studio-data}`, `target: /studio-data`, criado se ausente, e `studio-data/` no `.gitignore` do Studio. Nenhuma mudança no formato dos perfis, na API, no MCP nem no Unity.

Alternativa descartada: guardar em `Assets/_Project/Studio/InteractionProfiles` (versionado). O serviço grava arquivos de trava e temporários na raiz, que o Unity transformaria em `.meta`; fica para depois, se quiser perfis no Git.

## User Stories
1. **Perfil sobrevive à reconstrução (P1)**: salvar um perfil, rodar `docker compose up -d --build` e reabrir: o perfil continua, mesma revisão.
2. **Aviso quando a pasta não é gravável (P2)**: se o bind falhar, o `/health` ou a tela dizem que os perfis não serão persistidos, em vez de salvar em silêncio num lugar efêmero.

## Requisitos
- **FR-001** `compose.yaml` monta `/studio-data` em diretório do host; README explica o caminho, o backup e a variável.
- **FR-002** `.gitignore` do Studio ignora o diretório novo.
- **FR-003** Verificação reproduzível: criar perfil por API, recriar o container, ler o perfil de volta.
- **FR-004** Sem mudança em código de aplicação, schema ou Unity (fora o aviso da US2, se aprovado).

## Critérios de sucesso
- **SC-001** Perfil criado antes de `docker compose up -d --build` continua listado e idêntico depois.
- **SC-002** `node --test` sem regressão; smoke de persistência documentado no `report.md`.

## Decisões (aprovadas)
Bind em `./studio-data` (não versionado) e aviso da US2 incluídos.
