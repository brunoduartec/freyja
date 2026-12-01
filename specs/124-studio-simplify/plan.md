# Plan: Studio simplificado — Templates e Ação, com configurações num menu

**Spec**: `specs/124-studio-simplify/spec.md` · **Branch**: `124-studio-simplify` (a partir de `main` `fc2f118`).

## Componente compartilhado: `studio-shell.js` + `studio-shell.css` (novos)

`mountStudioShell({ active: "template" | "action" })`, usado pelas duas páginas:

- **Barra:** links **Template** (`/`) e **Ação** (`/avancado#acao`), com `aria-current="page"` na ativa, e o botão **⚙ Configurações** (`aria-haspopup="dialog"`).
- **Painel:** `<dialog>` lateral com `showModal()`, para ter foco preso, Esc e fundo; clicar no fundo fecha. Tem quatro seções:
  - **Pastas:** lidas de `/api/source-catalog` (`folders.animations`, `folders.props`, `folders.models`), com contagem por pasta;
  - **Itens:** animações e props das pastas fixas, com estado e motivo da falha. O botão **Preparar pendentes no Unity** só aparece se houver item não pronto. Ele envia lotes de até 8 a `POST /api/source-preparation` (com `characterId` do Ivo quando há animação), acompanha `GET /api/source-preparation/:id` por até 3 min e, no fim, avisa a página com o evento `studio:catalog-updated`;
  - **Conexão:** em `/avancado`, os elementos que já existem (`#connection`, `#applicationStatus`, `#authoringStatus`, `#authoringButton`) são **movidos** para o painel, com os mesmos IDs, e `app.js` continua controlando-os. Em `/`, o painel mostra o resultado de `/api/authoring-status` e um campo de chave com "Lembrar neste navegador", gravando na mesma chave usada por `app.js` (`freyja-studio-authoring`, em session ou localStorage);
  - **Avançado:** link "Encaixe no Ivo da cena" para `/avancado#encaixe`.
- A preparação exige a chave. Sem ela, o painel mostra "Conecte a autoria para preparar" no lugar do botão.

## `/avancado` (`index.html`, `app.js`)

- A barra de abas antiga (`.workspace-tabs`) dá lugar à barra comum. O cabeçalho mantém só o título.
- **Os painéis Biblioteca e Encaixe continuam no DOM.** A lógica do `app.js` (catálogo, perfil, preparação, encaixe) depende deles. A Biblioteca fica sempre oculta, e o Encaixe só abre por `#encaixe`.
- **Hashes:**
  - sem hash, ou um hash desconhecido, abre a **Ação** (era Biblioteca ou Encaixe);
  - `#biblioteca` abre a Ação com o painel de configurações aberto;
  - `#encaixe` segue funcionando e mostra, acima do conteúdo, a nota "Tela avançada — aplica no Ivo da cena" com link de volta para Template.
- `workspace-state.js` mantém as três áreas internas, para não quebrar `workspace-state.test.mjs`. A escolha da área padrão muda só em `app.js`.
- Ao receber `studio:catalog-updated`, a página recarrega o catálogo pelo fluxo que já existe.

## `/` (`templates.html`, `templates.js`)

- A barra comum substitui o link "Studio completo"; o `studio:catalog-updated` recarrega `/api/tools` e as listas.

## Testes

- `ui-workspaces.check.mjs` reescrito para cobrir:
  - a barra nas duas páginas e a ida e volta Template ↔ Ação;
  - o painel abrindo pelo ⚙ e fechando no Esc, no ✕ e no fundo, sem perder o rascunho;
  - `#biblioteca` abrindo a Ação com o painel aberto;
  - `#encaixe` com a nota;
  - a Ação sem regressões.
- `ui-other-model.check.mjs` removido. `ui-library-shortcut.check.mjs` dá lugar a `ui-shell.check.mjs`, que verifica as seções do painel, a contagem de itens e a ausência de seletores de pasta, de modelo e de caixas de marcar visíveis.
- Mantidos: `ui-save-apply` (usa `#encaixe`) e `ui-sequence-playback`.
- `node --test` completo.

## Riscos

- Mover os elementos de conexão para dentro do `<dialog>` pode afetar o diálogo de credencial do `app.js` (dois diálogos modais). Se houver conflito, o diálogo de configurações fecha antes de abrir o de credencial.
- O Encaixe continua com as opções antigas; só sai do caminho principal.
