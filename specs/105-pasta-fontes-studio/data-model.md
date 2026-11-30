# Modelo de dados

## Pasta de origem

| Campo | Tipo | Regra |
|---|---|---|
| `category` | enum: `animations`, `props` | Obrigatório; separa as duas origens. |
| `guid` | string | Identidade persistente da pasta no projeto Unity. |
| `path` | string | Caminho relativo `Assets/...`, para exibição e recuperação. |
| `diagnostic` | string opcional | Explica pasta ausente, vazia ou sem recursos compatíveis. |

As configurações continuam no arquivo `ProjectSettings/FreyjaStudioFolders.json`; não usar caminhos absolutos como identidade.

## Requisição de seleção

| Campo | Tipo | Regra |
|---|---|---|
| `requestId` | UUID | Gerado pelo serviço local; correlaciona a resposta. |
| `category` | `animations` ou `props` | Único valor aceito para indicar qual pasta será substituída. |
| `createdAtUtc` | data/hora UTC | Permite expirar requisições antigas. |
| `status` | `pending`, `selected`, `cancelled`, `failed`, `expired` | Atualizado uma vez pelo Editor ou pelo timeout. |
| `folder` | objeto Pasta de origem opcional | Presente em `selected` após validação no Unity. |
| `diagnostic` | string opcional | Presente em falha, cancelamento ou expiração. |

## Documento de encaixe

Adicionar `localPivot: [x, y, z]`, vetor no espaço local do prop preparado. Validar três números finitos. Se ausente em documentos legados, interpretar como `[0, 0, 0]`. `localPosition`, `localRotation` e `localScale` continuam representando a transformação efetiva aplicada pelo Unity; `localPivot` preserva a intenção de autoria para reabrir e continuar ajustando. A mudança de pivot não escreve no prefab nem na malha de origem.
