# Tasks: Prop nunca maior que o personagem

**Input**: `specs/125-prop-size-limit/`. **Status**: aprovado pelo usuário em 2026-12-01; implementado, aguardando avaliação.

## Phase 1: Função central (orquestrador)

- [x] T001 (4/4 testes; a estimativa do balde na spec foi corrigida de 6,3× para 6,2×) `prop-size.js` + `prop-size.test.mjs`; registrar `prop-size.js` como arquivo estático no servidor.

## Phase 2: Servidor, tela e painel (subagente Haiku, revisado pelo orquestrador)

- [x] T002 (subagente Haiku, revisado) `tool-templates.mjs`: dimensões e altura na biblioteca; 422 acima do limite; testes.
- [x] T003 (subagente Haiku, revisado) `templates.js`: trava no arraste, escala inicial no limite, template antigo reduzido com aviso, linha cm/% no painel Valores.
- [x] T004 (subagente Haiku, revisado; sem prop acima do limite no catálogo atual, então o rótulo não aparece hoje) `studio-shell.js`: rótulo de prop maior que o personagem.

## Phase 3: Unity (orquestrador)

- [x] T005 Aviso em `ToolUseTemplate.AttachProp`. Na validação, a primeira versão media errado nos dois lados:
  - o prop pelos bounds de mundo, que crescem com a inclinação da vara (3,93 m em vez de 2,77 m);
  - o personagem pelos ossos, que ficam abaixo do topo da cabeça (Ivo com 1,66 m em vez de 1,77 m).

  Isso gerava aviso falso com a vara exatamente no limite do Studio. Corrigido: o prop passou a ser medido no próprio espaço local, e o personagem pela malha em repouso, a mesma base do catálogo. Resultado em Play Mode:

  | Caso | Altura | Prop | Avisos |
  |---|---|---|---|
  | Ivo, escala 1 | 1,770 | 0,922 | 0 |
  | Ivo no limite 1,9203 | 1,770 | 1,770 | 0 |
  | Ivo, escala 3 | 1,770 | 2,765 | 1 |
  | Teresa, escala 1 | 1,620 | 0,922 | 0 |
  | Teresa no limite do Ivo | 1,620 | 1,770 | 1 |

  Os templates de teste foram criados só em memória, sem gravar arquivo.

## Phase 4: Validação e entrega

- [x] T006 Diff do subagente revisado.
  - Navegador: alça Tamanho levada a 10× na vara → escala travada em 1,9203, prévia na mesma escala, "177 cm · 100% da altura do Ivo" e aviso na tela. O template não foi salvo.
  - `POST /api/templates` com escala 2,5 → 422 "O prop ficaria com 2,30 m, maior que o personagem (1,77 m). Tamanho máximo: 1,92×.", sem arquivo criado.
  - `node --test` **60/60**; `ui-workspaces` **32/32**; `ui-shell` **17/17**; `ui-sequence-playback` **39/39**.
  - Limitação: o arraste foi simulado por evento (escala da prévia × 10 + `objectChange`), não com o mouse.
- [x] T007 README (regra de tamanho máximo); `git diff --check`; commit na branch. Integração à `main` aguarda a avaliação do usuário.
- [x] T008 Aprovado pelo usuário; merge na `main`, conteúdo idêntico ao da branch 125.
