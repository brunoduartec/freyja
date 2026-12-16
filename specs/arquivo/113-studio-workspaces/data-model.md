# Data Model: Áreas separadas no Freyja Studio

Somente estado de interface; nenhum dado persistido no servidor muda.

## Workspace

| Valor interno | Hash | Rótulo da aba | Título do cabeçalho |
|---|---|---|---|
| `library` | `#biblioteca` | Biblioteca | Biblioteca do projeto |
| `attachment` | `#encaixe` | Encaixe do prop | Encaixe do prop |
| `action` | `#acao` | Ação | Composição de ação |

### Resolução inicial

`resolveWorkspace({ hash, stored, hasReadyResources })`:
1. Se `hash` corresponde a uma área, usa essa área.
2. Senão, se `stored` é uma área válida, usa `stored`.
3. Senão, usa `attachment` quando `hasReadyResources` é verdadeiro, e `library` quando é falso.

`hasReadyResources` = o catálogo tem ao menos uma animação `ready` e um prop `ready`.

### Transições

`setWorkspace(next)`:
- se a área atual é `action` e `state.sequencePreviewActive` é verdadeiro, chama `restoreAttachmentPreview()`;
- atualiza `main[data-active-workspace]`, as abas (`aria-selected`, `tabindex`), o título, `location.hash` e `localStorage`;
- não descarta rascunhos.

## Marcador de não salvo

| Área | Suja quando |
|---|---|
| `attachment` | `state.authoring?.isDirty \|\| state.sourceNew` |
| `action` | `isActionDirty(state.actionDraft, state.actionSavedSnapshot)` |
| `library` | nunca (a seleção é aplicada na hora) |

`isActionDirty(draft, snapshot)`:
- sem `draft` → `false`;
- sem `snapshot` → `draft.segments.length > 0 || Boolean(draft.name?.trim() && draft.name !== "Nova ação")`;
- com `snapshot` → `canonical(draft) !== snapshot`, comparando nome e segmentos (ids, clip, ordem).

`state.actionSavedSnapshot` é atualizado ao abrir uma ação (`openActionDefinition`) e ao salvar (`persistActionDefinition`).

## Propriedade dos blocos (`data-workspace`)

| Bloco existente | Área |
|---|---|
| `section` com `#sourcePanel` | `library` |
| `nav.transform-toolbar` | `attachment` |
| "Escolha o que ajustar", `#revisionConflict`, "Ajuste do objeto", `#applicationConflict`, `.capture-panel` | `attachment` |
| `#actionComposer` | `action` |
| `section.preview`, header, `#error`, diálogos | compartilhados (sem atributo) |
