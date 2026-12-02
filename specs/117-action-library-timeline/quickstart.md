# Quickstart · 117 Biblioteca de ações e timeline

Fixtures de ação criadas pela API do serviço `studio` (Docker, `127.0.0.1:18009`) para os testes da 117. São apagadas ao fim da entrega, pela própria rota `DELETE` (ou pela ferramenta `delete_action`). Os IDs ficam aqui para rastreio.

| Versão | ID | Nome | Conteúdo |
|---|---|---|---|
| v1 | `269c7d82-8f67-4d58-a6fe-e7ceaa35ad6a` | Fixture 117 v1 interagir | 1 segmento (Interact), sem prop |
| v2 | `83d76d3f-2f4e-45e6-a603-bec1b5e84734` | Fixture 117 v2 coleta | 2 segmentos (PickUp_Table, Interact), sem prop |
| v3 | `0d8580be-cfb7-4ee0-b7cd-133269b73e97` | Fixture 117 v3 balde | 2 segmentos, prop WaterBucket, attach/detach |
| v4 | `d2b57364-91cb-4695-922b-47803ce659ce` | Fixture 117 v4 contagem | enter + execute, `repeat.mode = count` (3), sem prop |
| v4 | `2535c086-7015-4c96-b484-46c93be97e44` | Fixture 117 v4 balde até parar | enter + execute, prop WaterBucket, `until_stop` |

Origem: `Tools/FreyjaStudioProof/previews/source-catalog.json` (geração `5ff25ade84c9423eb80485164a934338`) e rig `IvoBatista`. Criação: 01/12/2026, por script externo que chama `POST /api/actions`.

Observação: a ação real `a6d89b19-2376-4715-9bde-2bd8d20c3964` (publicada e importada) não é fixture e não deve ser apagada.
