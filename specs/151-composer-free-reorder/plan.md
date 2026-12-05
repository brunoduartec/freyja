# Plan 151 — Reordenação livre de clips

## Núcleo (action-sequence-state.js)
- `phaseAfterMove(segments, id, targetIndex, {isLoop})` (pura): devolve `{ phase, reason }`. Com a sequência já reordenada, olha só os **outros** segmentos de Execução: índice destino topo da lista → `enter`; fim → `exit` (clip em loop não usa essa regra); no meio guarda a fase se os vizinhos permitem, senão assume a mais próxima compatível. O único Execução nunca sai de Execução. Ação sem fases (v1–v3): `phase: undefined`.
- `moveSequenceSegment(segments, id, targetIndex, options)` usa a função acima, troca a fase do movido só se mudar (cópia do segmento; sem mudança mantém o mesmo objeto), recusa com `RangeError` clip em loop fora de Execução (mensagem com a razão) e o caso do único Execução que cruzaria Entrada/Saída; `assertPhaseOrder` fica como rede de segurança.

## Interface (app.js, só o que existe hoje)
- `reorderSequenceSegment` passa `isLoop` do catálogo (`actionCatalogClip(segment)?.loop === true`) e, no sucesso, informa a fase nova quando mudou.
- Arrasto na timeline (`startClipDrag`): durante o movimento, calcula o destino pelo mesmo critério e mostra a fase resultante (ou a recusa) no clip/`actionComposerStatus`; soltar usa `moveClipTo`.
- Subir/Descer e setas: sem mudança de contrato; continuam passo a passo, agora sem recusa por fase.
- Recusa: mensagem também no item do segmento (classe `refused`, `aria-live`), não só na barra de status.

## Fora do escopo
Schema, API, catálogo, Unity; arrastar na lista de segmentos (a lista segue com Subir/Descer); histórico de desfazer.

## Verificação
Testes Node da função; `node --test`; check de UI do compositor atualizado/rodado; plano manual no `report.md`.
