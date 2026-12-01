# Plan: Clips em loop na aba Ação e salvar sem mudança

**Spec**: `specs/122-studio-check-fixes/spec.md` · **Branch**: `122-studio-check-fixes` (a partir de `main` `7b8e22e`).

## Servidor (`Tools/FreyjaStudioProof/server.mjs`)

- Na rota `PUT /api/authoring/documents/:id`, dentro de `serializeManagedWrite`, depois de `validateManaged`, comparar o documento validado com o gravado usando o `canonical()` já existente, sem o campo `revision`. Se forem iguais, devolver `current.document` e `current.etag` (200) sem chamar `saveManaged`.
- A comparação fica na rota de atualização, não em `saveManaged`, porque `saveManaged` também atende a criação (`POST`), onde sempre deve haver revisão nova.
- A rota antiga `PUT /api/document` (amostras sem gerenciamento) fica igual; os testes de navegador usam a rota gerenciada.

## Página (`Tools/FreyjaStudioProof/app.js`)

- `fillSelect` passa a aceitar `item.disabled` (`option.disabled`).
- `renderActionComposer`: clips com `loop` entram com `disabled: true` e o rótulo "· loop · não aceito". Sem seleção anterior válida, seleciona o primeiro clip aceito. A recusa em `addSequenceSegment` continua como proteção.

## Testes

- `server.test.mjs`: salvar o mesmo documento duas vezes mantém `revision` e `ETag`; mudar o TRS gera revisão nova; ETag antigo continua dando 409.
- Navegador: `ui-workspaces.check.mjs` e `ui-save-apply.check.mjs` completos; regressão com `ui-library-shortcut.check.mjs`.
- O `ui-save-apply` altera a `Ilha_Principal.unity` e cria documentos em `Studio/Attachments/`. Ao final, reverter a cena com `git checkout`, apagar os documentos criados pelo teste e recarregar a cena no Editor, conferindo `dirty=False`.

## Riscos

- Diferenças de ponto flutuante entre o rascunho e o gravado podem impedir a igualdade. Ambos passam por `validateManaged`, que normaliza o quaternion; se ainda divergir, o teste Node mostra e a comparação ganha arredondamento explícito.
