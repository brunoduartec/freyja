# Plan: Prop nunca maior que o personagem

**Spec**: `specs/125-prop-size-limit/spec.md` · **Branch**: `125-prop-size-limit` (a partir de `main` `3991dca`).

## Função central — `Tools/FreyjaStudioProof/prop-size.js` (novo, ES module puro)

- `propDiagonalMeters(dimensions)`: diagonal da caixa (`Math.hypot`); `0` se os dados forem inválidos.
- `maxTemplateScale(dimensions, heightMeters)`: `heightMeters / diagonal`, ou `Infinity` quando faltam dados. Sem dados não há trava, para não bloquear props antigos.
- `clampTemplateScale(scale, max)`: escala uniforme, devolve `[s, s, s]` com `s = min(max(scale), max)`.
- `propSizeReport(dimensions, scale, heightMeters)`: `{ meters, percent }` para o painel de valores.
- Testes em `prop-size.test.mjs`: vara e balde com as dimensões reais do catálogo; sem dados → `Infinity`; trava abaixo e acima do limite.

## Servidor — `tool-templates.mjs` (subagente)

- `toolLibrary`: cada prop inclui `preparedDimensionsMeters`; a biblioteca inclui `referenceCharacterHeightMeters` (do catálogo).
- `buildTemplate`: se `max(localScale) > maxTemplateScale(...) + 1e-6`, responde 422 com o campo `localScale` e a mensagem "O prop ficaria com X m, maior que o personagem (Y m). Tamanho máximo: Z×.".
- Testes em `tool-templates.test.mjs`: aceita no limite e recusa acima.

## Tela Template — `templates.js` (subagente)

- Depois de converter a alça para valores do template (`boneLocalToTemplate`), trava a escala com `clampTemplateScale` e reaplica no prop da prévia quando a trava agir.
- Template novo, ou troca de prop: se a escala 1 passar do limite, começa no limite.
- Template aberto acima do limite: reduz, marca como não salvo e avisa no status.
- Painel "Valores": linha "Tamanho do prop: N cm · P% da altura do Ivo".

## Painel ⚙ — `studio-shell.js` (subagente)

- Props cuja diagonal passa de `referenceCharacterHeightMeters` ganham o rótulo "maior que o personagem · escala limitada nos templates".

## Unity — `ToolUseTemplate.AttachProp` (orquestrador)

- Depois de prender o prop, compara a diagonal dos bounds dos renderers do prop com a altura do personagem (bounds dos `SkinnedMeshRenderer` do Animator, sem o prop). Se passar, `Debug.LogWarning` com nome do template, tamanho e altura. Não altera nada.
- Verificação: Play Mode com um template de teste temporário acima do limite (criado só em memória, sem gravar arquivo) e outro dentro do limite.

## Validação

- `node --test`.
- Navegador: arrastar Tamanho até o fim → vara ≤ 1,77 m; painel mostra cm/%.
- Regressão: `ui-workspaces`, `ui-shell`, `ui-sequence-playback`.
- Unity: compilação e Console limpos; aviso aparece só no caso acima do limite.
