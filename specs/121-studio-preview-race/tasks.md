# Tasks: Prévia correta no Studio completo após o atalho

**Input**: `specs/121-studio-preview-race/`. **Status**: aprovado em 2026-12-01; plano revisado e aprovado após o diagnóstico; em implementação.

## Phase 1: Diagnóstico

- [x] T001 Expor `window.freyjaStudio` em `app.js` e registrar o início e o fim de cada `loadScene` (manifesto, `previewPath`, escala do prop).
- [x] T002 Reproduzido. Hipótese da corrida refutada; causa real: módulos JS antigos em cache por falta de `Cache-Control` (detalhes na spec). Evidência: 5/5 repetições corretas com os módulos atualizados.
- [x] T002b `server.mjs`: `Cache-Control: no-cache` nos estáticos (verificado com `curl -D -`).

## Phase 2: Correção (US1)

- [-] T003 Descartada com o usuário (corrida não ocorre). Token de carga em `loadScene`: cargas superadas param sem tocar na prévia.
- [-] T004 Descartada com o usuário. `applyTransform` usa o documento capturado no início da carga.
- [x] T005 Remover o registro temporário da T001 (manter só `window.freyjaStudio`).

## Phase 3: Teste e validação

- [x] T006 `ui-library-shortcut.check.mjs`: contexto novo a cada rodada, atalho sem esperar a prévia inicial, 5 repetições. Resultado: **35/35** (clip `PickUp_Table`, prop em `mixamorigRightHand`, escala de mundo 1,000, Ivo com 1,77 m, personagem no quadro, sem erros de página). Captura: `Artifacts/121-studio-preview-race/library-shortcut.png`.
- [x] T007 `node --test`: 54/54.
  - `ui-workspaces.check.mjs`: **falha** em `#previewSequence` desativado após adicionar um clip na aba Ação. **Falha antiga:** reproduzida igual com o código da `main` (mudanças da 121 guardadas com stash e container recriado). Fica fora desta entrega.
  - `ui-save-apply.check.mjs`: 15/17. Falham as duas checagens de idempotência (o 2º salvar sem mudança gera revisão nova). Não foi rodado de novo na `main` porque **altera o projeto**: aplicou encaixes de teste na `Ilha_Principal.unity` e criou 2 documentos em `Studio/Attachments/`. A cena foi revertida com `git checkout`, os 2 documentos apagados e a cena recarregada no Editor (`dirty=False`). Pela leitura, a falha está na gravação do servidor, que a 121 não toca, mas isso não foi comprovado.
- [x] T008 README (teste novo e aviso sobre o `ui-save-apply`), `git diff --check` sem problemas, commit na branch. Integração à `main` aguarda a avaliação do usuário.
- [x] T009 Aprovado pelo usuário; merge `0dd035b` na `main`, conteúdo idêntico ao da branch 121.
