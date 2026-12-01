# Data Model: Seletores de pasta para modelos, animações e props

## Folders (`ProjectSettings/FreyjaStudioFolders.json`)

| Campo | Tipo | Regra |
|---|---|---|
| `models` | Folder | **Novo.** Opcional; ausente → `{guid:"", path:"", diagnostic:""}`. Recusa raiz `Assets`. |
| `animations`, `props` | Folder | Inalterados (`props` recusa raiz `Assets`). |
| `animationOutput`, `propOutput` | Folder | Inalterados; recebem padrão em `Assets/_Project/Studio/Prepared/*`. |

`Folder = { guid, path, diagnostic }`. A pasta é resolvida pelo GUID; o caminho é atualizado quando a pasta é movida.

## Item de catálogo (`previews/source-catalog.json` → `items[]`)

| Campo | `model` | `animation` | `prop` |
|---|---|---|---|
| `id` = `guid:localFileId` | ✓ | ✓ | ✓ |
| `type` | `"model"` (novo) | `"animation"` | `"prop"` |
| `status` | `not-prepared` · `pending` · `ready` · `failed` | idem | idem |
| `rigSignature` | assinatura do modelo | assinatura do modelo usado na preparação | — |
| `bones[]` | mãos humanoides | mãos do modelo usado | — |
| `character`, `characterName`, `characterPath` | — | identidade do modelo usado (antes: Ivo fixo) | — |
| `heightMeters` | **novo**, altura medida | — | — |
| `previewPath`, `hash` | GLB em pose de bind | GLB animado | GLB do prop |

Regras:
- Um modelo só é listado se tiver `Animator` humanoide.
- Uma animação tem uma única preparação ativa; preparar para outro modelo a substitui (R2).
- O mesmo asset pode aparecer como `model` e como `prop`/`animation` apenas se as categorias diferirem; a deduplicação continua por `type + guid + localFileId`.

## Perfil de personagem (derivado no cliente)

`{ id: "<characterIdentity>|<rigSignature>", characterIdentity, name, path, rigSignature, source: "model" | "animation" | "sample" }`

Ordem de origem: itens `model` prontos → personagens referenciados por animações prontas → amostra ativa (fallback).

## Estado de linha de pasta (somente UI)

`unselected` → (`waiting` ⇄ cancel) → `selected-empty` | `selected-with-items(n)` | `invalid(diagnostic)` | `error(message)`.
Uma seleção cancelada, expirada ou inválida volta ao estado anterior, com a mensagem na linha.

## Pedido de preparação (ponte)

`{ requestId, items: [{ id, type: "model"|"animation"|"prop" }], characterId?: "guid:localFileId", status, createdAtUtc }`
- `characterId` é obrigatório quando há animações e deve apontar para um `model` pronto ou para o personagem da amostra.
- Até 8 itens no total, somando todas as categorias.
