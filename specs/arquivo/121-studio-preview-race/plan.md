# Plan: Prévia correta no Studio completo após o atalho

**Spec**: `specs/121-studio-preview-race/spec.md` · **Branch**: `121-studio-preview-race` (a partir de `main` `f3be72f`).

## Revisão aprovada (2026-12-01)

O diagnóstico refutou a corrida entre carregamentos; a causa era o cache do navegador (detalhes em `spec.md`). O token de carga (passos 2 e 3 abaixo) foi **descartado** com o usuário. Plano vigente: manter `Cache-Control: no-cache` nos estáticos, remover a instrumentação temporária (mantendo `window.freyjaStudio` para testes), criar o teste de navegador do passo 4 e rodar a regressão.

## Abordagem original

1. **Confirmar a causa antes de corrigir.** Expor `window.freyjaStudio = { state, preview }` em `app.js` (o mesmo padrão de `templates.js`, só para inspeção) e envolver `loadScene` com um registro temporário de início e fim, guardando o manifesto, o `previewPath` carregado e o tamanho final do prop. Reproduzir o atalho logo após abrir `/avancado`. Se a causa for outra, registrar na spec e parar para revisar o plano com o usuário.
2. **Correção em `app.js#loadScene`:** contador `sceneLoadToken`. Cada chamada guarda o próprio token e captura `manifest` e o documento no início. Depois de cada `await`, se o token não for mais o atual, a função retorna sem tocar na prévia. Só a carga mais recente aplica clip, osso, ajuste, vista e o texto de "carregando".
3. **Ajuste coerente:** `applyTransform` recebe o documento capturado no início da carga, não o `currentDocument()` do momento em que a carga termina.
4. **Teste no navegador:** `ui-library-shortcut.check.mjs`, no padrão de `ui-other-model.check.mjs` (playwright-core + Chrome/SwiftShader). Ele abre `/avancado#biblioteca`, aciona o atalho sem esperar a carga inicial e repete 5 vezes. Verifica que o `previewPath` do personagem é o da animação escolhida, que a escala de mundo do prop fica perto de 1 e que o personagem cabe no quadro. Também confirma que não houve erro de página.

## Arquivos

- `Tools/FreyjaStudioProof/app.js`: token em `loadScene`, documento capturado e exposição de depuração.
- `Tools/FreyjaStudioProof/ui-library-shortcut.check.mjs` (novo).
- `Tools/FreyjaStudioProof/README.md`: como rodar o teste.

## Verificação

`node --test`; o novo `ui-library-shortcut.check.mjs` contra o container recriado; `ui-workspaces.check.mjs` e `ui-save-apply.check.mjs` como regressão; captura da prévia em `Artifacts/121-studio-preview-race/`.

## Riscos

- Os `*.check.mjs` existentes podem depender do estado do Unity ou da chave de autoria. Se algum falhar por ambiente e não por regressão, isso fica registrado com a mensagem original.
