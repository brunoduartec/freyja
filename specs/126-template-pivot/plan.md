# Plan: Ajuste de pivot do prop na tela Template

**Spec**: `specs/126-template-pivot/spec.md` · **Branch**: `126-template-pivot` (a partir de `main` `71d7f05`).

## Convenções (confirmadas no código)

- `localPivot` é um ponto **no espaço local do prop**, em metros do próprio prop, sem a escala da mão. O Encaixe grava em Unity (`[-x, y, z]`, ver `app.js` ~linha 158), e o Studio já aplica com `applyAttachmentTransform` (`attachment-preview.js`), que faz `pivotOffset = pivot × prop.scale` na escala do osso.
- Por isso, no template o pivot **não** é dividido nem multiplicado por `handScale` (diferente da posição e da escala). Ele é gravado como está.
- No Studio, a conversão `previewTransformToUnity(position, quat, scale, pivot)` já existe e é a referência; o Unity precisa reproduzir a mesma posição.

## Studio — orquestrador revisa, subagente Haiku implementa

1. **`tool-template-state.js`:** `localPivot` no rascunho (padrão `[0,0,0]`), em `draftFromTemplate`, `savePayload` (arredondado) e `isDirty`. `templateToBoneLocal` e `boneLocalToTemplate` **repassam o pivot sem alterar**. Teste unitário dessa regra.
2. **`tool-templates.mjs`:** `buildTemplate` valida `localPivot` (3 números finitos, |valor| ≤ 10 m) e grava o campo. Arquivo sem o campo lê como zero. `parseTemplate` repassa.
3. **`templates.html`:** botão `data-mode="pivot"` **Ajustar pivot** depois de Tamanho.
4. **`templates.js`:**
   - `applyAttachmentTransform(...)` recebe `localPivot: state.draft.localPivot` (hoje está fixo em zero nas duas chamadas).
   - Modo pivot: ao arrastar, portar a lógica de `app.js` (~linhas 150–162): `pivotDragStart` no início do arraste, `localDelta` em espaço local, `preview.setPivot(...)`, e gravar o pivot no rascunho junto com a posição.
   - Em modo pivot, pular a trava de escala da 125 (o arraste não muda a escala).
   - Pivot em Unity: `[-x, y, z]` do vetor de preview, como o Encaixe.
5. **Testes:**
   - `tool-templates.test.mjs`: round-trip do pivot; arquivo sem pivot = zero; pivot inválido → 422 com campo `localPivot`.
   - `tool-template-state` teste: repasse do pivot na conversão.
   - `node --test` completo.

## Unity — orquestrador

- `ToolUseTemplate`: campo `localPivot` (Vector3, padrão zero) e parâmetro no `Create`.
- `ToolUseTemplateFile.Data` / importador: lê `localPivot` (opcional).
- `AttachProp` com o pivot, espelhando `applyAttachmentTransform`:
  - `pivotOffset = localPivot ⊙ scaleBone`, girado por `quatBone`;
  - **contêiner** no osso: posição `localPosition/h + pivotOffset`, rotação `quatBone`, escala `EffectiveLocalScale/h`;
  - **instância do prop** como filho do contêiner, em `localPosition = -localPivot`, rotação identidade, escala 1.
- Mantém `PropDiagonalMeters` (125) sobre o contêiner.

## Verificação

- Numérica: com um pivot não nulo, a posição do centro dos bounds do prop na mão, no Unity, bate com a da prévia do Studio (tolerância 5 mm). Medição: Studio pelo navegador (posição do mesh relativa à mão); Unity pelo Play Mode.
- Navegador: ajustar o pivot, salvar, reabrir → mesma posição; a regressão `ui-workspaces`, `ui-shell`, `ui-sequence-playback` continua passando.
- Unity: compilação e Console limpos; teste de importação com e sem pivot.

## Riscos

- Se a fórmula do Unity divergir da prévia, o erro aparece como deslocamento constante do prop. A verificação numérica acima pega isso antes de integrar.
- O contêiner adicional muda a hierarquia do prop instanciado; o aviso de tamanho (125) mede o contêiner, então continua correto.
