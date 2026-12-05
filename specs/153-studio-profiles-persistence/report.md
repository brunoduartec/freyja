# Relatório: Perfis de interação persistentes (spec 153)

**Estado**: implementada e verificada (05/12/2026); aguarda a prova humana (T007). Sem commit.

## Causa
`compose.yaml` montava `/studio-data` como `tmpfs` (memória): perfis de interação sumiam a cada reinício/recriação do container.

## Entregue
Bind `./studio-data` (ignorado pelo Git), `storage.persistent` na listagem de perfis, aviso na tela, README.

## Evidência
| Verificação | Resultado |
|---|---|
| `node --test` | 514 passam, 0 falham |
| mountinfo no container | `/studio-data` é bind do host (fakeowner), não tmpfs |
| Marcador em `/studio-data` + `up -d --force-recreate studio` | sobreviveu; `studio-data/` no host |
| `GET /api/interaction-profiles` | `storage: { persistent: true }` |

## Limitações
- Perfis perdidos antes não voltam. O aviso só existe com `STUDIO_REQUIRE_PERSISTENT_DATA=1` (compose).
- Em Linux o diretório do host precisa ser gravável pelo uid 1000 do container (no macOS/Docker Desktop funcionou sem ajuste).

## Plano manual (T007)
1. `/interacao`: criar e salvar um perfil (ação completa nos dois slots).
2. `cd Tools/FreyjaStudioProof && docker compose --env-file .env.studio up -d --build`.
3. Recarregar `/interacao`: o perfil continua listado, mesma revisão; o arquivo está em `studio-data/`.
