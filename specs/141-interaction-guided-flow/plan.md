# Plano: Fluxo guiado do editor de pontos de interação (spec 141)

**Branch**: `141-interaction-guided-flow` (derivada da 133) · **Spec**: [spec.md](spec.md)

## Abordagem

Só front-end do Studio (Node/JS). Lógica nova em funções **puras** em `interaction-editor-view.js`, testadas em Node; `interaction.js` apenas as liga aos elementos. Sem mudança em API, schema, Unity, reprodução ou captura.

## Decisões

- **Sugestão de Id/nome** (`suggestProfileIdentity(object, profiles)`): nome vem de `object.name` (fallback: arquivo de `displayPath`); camelCase vira `palavra-palavra`; remove acentos; só `a-z0-9_-`; 2–64 caracteres; se o Id existe na lista, sufixo `-2`, `-3`…. Nome de exibição: o nome do objeto com espaços entre palavras.
- **Abrir ou criar** (`editTargetOf(object, profiles)`): perfis do objeto = `objectDisplayPath === object.displayPath` (único campo que o resumo da lista traz). 0 → `create`; 1 → `open` com o id; ≥ 2 → `choose`.
- **Dica** (`nextStepHint(...)`): função de estado; ordem: sem objeto → sem rascunho → slot sem ação → ação e uso sem reprodução → alterações não salvas → nada. Só texto, nunca grava.
- **Ctrl+S**: listener no `document`, `preventDefault`, chama o mesmo `saveProfile()`; vale com foco em campo (diferente de Ctrl+Z).
- **Tela**: o botão `#createProfile` vira `#editObject` "Editar este objeto"; Id e Nome passam a opcionais (placeholder mostra a sugestão do objeto escolhido). Nova linha `#nextStep` no palco.
- **Compatibilidade**: o fluxo manual antigo (Id digitado) continua dentro do mesmo botão; `ui-interaction-editor.check.mjs` troca o clique e passa a cobrir o caminho sem digitar.

## Verificação

`node --test` (≥ 473 + novos), `ui-interaction-editor.check.mjs`, Console do navegador sem erros; nada do Unity muda, então não há Edit/Play Mode.
