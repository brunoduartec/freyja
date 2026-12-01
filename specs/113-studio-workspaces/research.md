# Research: Áreas separadas no Freyja Studio

## R1 — Como separar as áreas sem quebrar o código atual

- **Fato observado**: `app.js` (~2.400 linhas) acessa os elementos por `id` através de `$()`. Os três conjuntos de controles já estão em `<section>`s distintas dentro de `<aside>` (`index.html`). A barra `nav.transform-toolbar` fica fora do `aside`.
- **Decision**: manter todos os elementos no DOM e marcar cada bloco com `data-workspace="library|attachment|action"`. Um único controlador alterna `hidden` pelo atributo `data-active-workspace` no `<main>`. Os blocos compartilhados (prévia, linha do tempo, cabeçalho, diálogos) ficam sem marca.
- **Rationale**: nenhum `id` muda, então os listeners e as funções continuam válidos. O risco de regressão fica concentrado na marcação e no CSS.
- **Alternatives considered**: (a) três páginas HTML, que duplicariam a prévia e o estado; (b) recriar os blocos sob demanda, o que quebraria as referências por `id` e os listeners já registrados.

## R2 — Persistência da área ativa

- **Decision**: a área ativa fica em `location.hash` (`#biblioteca`, `#encaixe`, `#acao`), com espelho em `localStorage` (`freyja-studio-workspace`) usando `try/catch`. Na abertura, a ordem é: hash válido → valor salvo → padrão.
- **Padrão**: Biblioteca quando o catálogo não tem animação **e** prop prontos; caso contrário, Encaixe.
- **Rationale**: o hash permite link direto e funciona com voltar/avançar do navegador (`hashchange`); o `localStorage` cobre recarregar sem hash. Um valor inválido cai no padrão.

## R3 — Marcador de "não salvo"

- **Fato observado**:
  - o encaixe já expõe `state.authoring.isDirty || state.sourceNew` (`refreshDraft`, `updateSaveAvailability`);
  - a ação **não** tem rastreio de alteração: `state.actionDraft` muda a cada segmento e só há `state.actionEtag`.
- **Decision**: guardar `state.actionSavedSnapshot` (JSON canônico do rascunho) ao abrir e ao salvar uma ação. A ação está suja quando o JSON atual difere do snapshot, ou quando há rascunho com segmentos e nenhum snapshot. A comparação fica numa função pura em `workspace-state.js`.
- **Rationale**: é comparação de dados simples, sem acoplar ao composer, e pode ser testada em `node:test`.

## R4 — Prévia ao trocar de área

- **Fato observado**: `previewActionSequence` liga `state.sequencePreviewActive`, e `restoreAttachmentPreview` volta ao encaixe (`app.js` ~408–450).
- **Decision**: ao sair da área Ação com `sequencePreviewActive`, o controlador chama `restoreAttachmentPreview()`. Ao entrar na Ação, nada muda até a pessoa pré-visualizar.
- **Rationale**: atende US2-2 reaproveitando o fluxo existente.

## R5 — Barra de manipulação e linha do tempo

- **Decision**: `nav.transform-toolbar` pertence ao Encaixe. A prévia e os controles de reprodução (`section.preview`) são compartilhados. No layout, a barra some e a prévia sobe; a coluna lateral passa a mostrar só o painel da área.
- **Rationale**: FR-002 e FR-003.

## R6 — Atalhos da Biblioteca

- **Fato observado**: `#useSourcePair` já carrega a combinação na prévia e fecha `#sourcePanel`.
- **Decision**:
  - renomear o botão para "Encaixar prop nesta combinação"; ao concluir, abrir o Encaixe;
  - adicionar "Compor ação com este modelo", que abre a Ação e pré-seleciona os clips do perfil escolhido;
  - nas áreas sem recursos prontos, mostrar um aviso curto com um botão "Ir para a Biblioteca".
- **Rationale**: FR-006 e US3, usando o perfil já resolvido por `selectedSourceProfile()`.

## R7 — Verificação no navegador

- **Decision**: criar um script Playwright versionado, `Tools/FreyjaStudioProof/ui-workspaces.check.mjs`, executado contra um Studio em execução (porta por argumento), com Chrome do sistema ou `STUDIO_CHROME_PATH`. Ele verifica SC-001 (nenhum controle de outra área visível), a persistência por hash/reload e os marcadores de não salvo. Fica fora de `npm test`, porque `node --test` não sobe navegador; o script é documentado no quickstart.
- **Alternatives considered**: incluir em `npm test`, o que deixaria a suíte dependente do Chrome no CI local e no container.
