# Modelo de dados: catálogo de animações (spec 130)

## Pastas de animação (`ProjectSettings/FreyjaStudioFolders.json`)

```json
{ "animationFolders": [
    { "path": "Assets/_Project/Art/Animations/Tools", "guid": "…", "enabled": true, "label": "Projeto · Tools", "diagnostic": "" },
    { "path": "Assets/ThirdParty/Kevin Iglesias/Human Basic Motions FREE", "guid": "…", "enabled": true, "label": "Kevin Iglesias · Basic Motions", "diagnostic": "" }
  ] }
```

- Migração: o campo antigo `animations` (pasta única) vira a primeira entrada; `ApplyFixedFolder` deixa de forçar animações (modelos e props continuam fixos).
- Padrão sem arquivo: só `Assets/_Project/Art/Animations/Tools`. Sugestões (não aplicadas sem confirmação): `Assets/ThirdParty/Kevin Iglesias/Human Basic Motions FREE` e `Assets/Kevin Iglesias/Human Animations` (e qualquer pasta fora de `_Project` com FBX de Avatar humanoide, varredura rasa).

## Item de animação no catálogo (`previews/source-catalog.json`, `type: "animation"`)

Campos novos além dos atuais: `package` (rótulo da pasta raiz), `group` (caminho relativo sem arquivo, ex.: `Work/Fishing`), `displayName` (limpo: `HumanF@Fishing01 - Begin` → "Fishing 01 · Begin"; `Human@Idle01-Idle02` → "Idle 01 · Idle 02"), `state` (`ready` | `not-prepared` | `incompatible` | `ignored`), `diagnostic` (motivo legível quando `incompatible`/`ignored`). `status` atual continua (compatível). Dedupe por GUID+fileID.

## Pedido de pastas (ponte)

`animation-folders-request.json`: `{ "requestId", "createdAtUtc", "animationFolders": [ { "path", "enabled", "label" } ] }` — substitui a lista inteira. Resposta `animation-folders-response.json`: `{ "requestId", "status": "ok|refused|failed", "diagnostic", "observedAtUtc", "animationFolders": [ …com guid e diagnostic ], "suggestions": [ { "path", "label", "fbxCount" } ] }`. O Unity aplica, grava `FreyjaStudioFolders.json` e regenera o catálogo.

## Preparação em lote (ponte)

`animation-prepare-batch-request.json`: `{ "requestId", "createdAtUtc", "ids": ["guid:fileId", …] }`; `animation-prepare-batch-cancel.json`: `{ "requestId" }`. Progresso em `animation-prepare-batch-response.json`: `{ "requestId", "status": "running|done|cancelled|failed", "total", "done", "failed": [ { "id", "reason" } ], "updatedAtUtc" }` atualizado a cada clipe. Um lote por vez; sem diálogos; os clipes preparados passam a `ready` e o catálogo é regenerado a cada N=5 clipes e no fim.

## Studio (API)

`GET /api/source-folders` → `{ animationFolders, suggestions }`; `PUT /api/source-folders/animations` com a lista completa (repassa ao Unity pela ponte, espera a resposta com timeout, devolve a lista atualizada); `POST /api/animations/prepare` `{ ids }` → `202 { requestId }`; `GET /api/animations/prepare/<requestId>` progresso; `DELETE` cancela. `GET /api/tool-library` e `/api/source-catalog` passam a trazer os campos novos; lista com `?query=&group=&state=&limit=&cursor=` onde couber (MCP).

## Seletor (módulo puro `animation-catalog-state.js`)

`normalize(items)`, `search(items, query)` (sem acento, por nome/pacote/grupo), `filter(items, {group, state, loop, minDuration, maxDuration, compatibleOnly})`, `groupBy(items)` (pacote → grupo), `windowOf(list, offset, size)`, ordenação estável por pacote, grupo, displayName, id.
