# Contrato: seleção de pastas e preparação (Studio ⇄ servidor ⇄ Unity)

Todas as rotas de escrita exigem a credencial de autoria local já usada pelo Studio.

## POST `/api/source-folders/select`

Body: `{ "category": "models" | "animations" | "props" | "animationOutput" | "propOutput" }`
- 200 `{ requestId, category, status: "pending" }`
- 400 categoria inválida · 403 sem credencial · 409 outra solicitação da ponte pendente

## GET `/api/source-folders/select/{requestId}`

- `pending` | `selected { folder: { path, guid } }` | `cancelled` | `expired` | `failed { diagnostic }`
- Unity recusa: fora de `Assets`; raiz `Assets` para `models`, `props` e saídas; pasta sem GUID.

## DELETE `/api/source-folders/select/{requestId}` (novo)

- 200 `{ status: "cancelled" }`: grava resposta `cancelled` e remove o pedido.
- 404 pedido inexistente ou já concluído (o cliente mantém o resultado já recebido).
- O monitor do Unity descarta uma seleção feita depois que o pedido foi cancelado.

## POST `/api/source-preparation`

Body: `{ items: [{ id, type: "model"|"animation"|"prop" }], characterId?: "guid:localFileId" }`
- 400: mais de 8 itens, tipo inválido, duplicados, animação sem `characterId`.
- 404: item fora do catálogo.
- `characterId` desconhecido para o servidor (por exemplo, o personagem da amostra) segue para o Unity, que o resolve pela pasta de modelos ou pelo prefab da amostra; se não resolver, cada item volta `failed` com diagnóstico.
- 409: item `ready`, **exceto** animação `ready` cujo `character` difere de `characterId` (repreparação).
- 422: pasta de props ou modelos igual a `Assets`; `characterId` aponta para modelo não pronto.

## GET `/api/source-catalog`

Inclui `folders.models` e itens `type: "model"`. Leitores devem ignorar tipos desconhecidos.

## GET `/api/source-manifest?clip=…&prop=…`

`character` passa a usar `clip.character`, `clip.characterName` (em vez de `ivo`/`Ivo` fixos) e `clip.rigSignature`. Encaixes salvos com o personagem Ivo continuam válidos, porque a identidade e a assinatura do rig não mudam.
