# Tasks: Snowflake Iterativo para a Lore de Freyja

**Input**: Design documents from `/specs/111-snowflake-iterativo/`
**Prerequisites**: `spec.md`, `plan.md`, `research.md`, `data-model.md`
**Tests**: Nenhuma suíte automatizada foi solicitada. Validar JSON, IDs, dependências e rastreabilidade como aceite editorial.

## Phase 1: Fundamentos e formato de autoria

**Purpose**: Preparar as estruturas para o fluxo cumulativo sem redigir a história ainda.

- [X] T001 [US1] Atualizar `Lore/README.md` com a sequência formal 0–10, o uso do modelo Arreal, a regra de descartar as duas primeiras ideias e a diferença entre proposta e cânone.
- [X] T002 Definir em `Lore/snowflake/00_brainstorms.json` o envelope de decisão, IDs estáveis, ordenação imutável de ideias, motivos de rejeição/seleção e fontes canônicas.
- [X] T003 Registrar no guia a convenção de dependências `derivado_de`, mudanças `expansao` e invalidação `estado_revisao` para todas as etapas.

## Phase 2: User Story 1 — Brainstorm de cada decisão narrativa (P1)

**Goal**: Registrar as decisões inventadas e aplicar o descarte antes de qualquer expansão.
**Independent Test**: Para cada decisão usada na história, conferir duas primeiras ideias descartadas, razões específicas, candidata posterior selecionada e ausência das rejeitadas nos arquivos downstream.

- [X] T004 [US1] Criar brainstorms para cada escolha narrativa inventada usada nas etapas, incluindo premissa, protagonista, permanência, acontecimento inicial, conflito, picos, final, personagens e detalhes novos que surgirem ao expandir; preservar canon do GDD sem brainstormá-lo.
- [X] T005 [US1] Aplicar checagem contra GDD e ideias já selecionadas; rejeitar duplicatas, identificar uma candidata inédita dentro do universo Freyja e registrar seleção como proposta.
- [X] T006 [US1] Registrar em cada decisão os IDs das etapas que poderão depender dela e os limites canônicos aplicáveis.

## Phase 3: User Story 2 — Desdobramento formal do Snowflake (P1)

**Goal**: Expandir os elementos selecionados na ordem formal do método, com origem e acréscimo identificáveis.
**Independent Test**: Seguir IDs desde brainstorm até o rascunho e confirmar que cada etapa amplia conteúdo anterior sem introduzir escolhas sem brainstorm.

- [X] T007 [US2] Atualizar `Lore/snowflake/01_resumo.json` para uma frase central derivada dos brainstorms selecionados.
- [X] T008 [US2] Atualizar `Lore/snowflake/02_estrutura.json` expandindo a frase em cenário, arranque, três picos dramáticos e final, cada parte com `derivado_de` e `expansao`.
- [X] T009 [US2] Atualizar `Lore/snowflake/03_personagens.json` com resumos de personagem derivados da frase/estrutura, incluindo objetivo, motivação, conflito e mudança.
- [X] T010 [US2] Atualizar `Lore/snowflake/04_sinopse_uma_pagina.json` expandindo cada movimento da estrutura para um parágrafo rastreável.
- [X] T011 [US2] Criar `Lore/snowflake/05_sinopses_personagens.json` expandindo os resumos de personagem em fios narrativos por ponto de vista.
- [X] T012 [US2] Criar `Lore/snowflake/06_sinopse_expandida.json` expandindo os parágrafos e fios de personagem em sinopse mais desenvolvida.
- [X] T013 [US2] Atualizar `Lore/snowflake/07_fichas_personagens.json` a partir dos resumos e sinopses de personagem, definindo história, objetivos, motivação, conflito e arco.

## Phase 4: User Story 3 — Cenas, jornada e rascunho do conto (P2)

**Goal**: Converter as expansões em cenas e redigir um novela completa rastreável.
**Independent Test**: Ler a novela integralmente e ligar cada evento à cena, ao arco/personagem e a uma decisão selecionada.

- [X] T014 [US3] Atualizar `Lore/snowflake/08_cenas.json` para uma linha por cena derivada da sinopse expandida e das fichas.
- [X] T015 [US3] Criar `Lore/snowflake/09_cenas_detalhadas.json` com os beats de objetivo/conflito/reviravolta ou reação/dilema/decisão, ligados às cenas.
- [X] T016 [US3] Atualizar `Lore/jornada_heroi.json` como mapa transversal conectado a personagens, decisões e cenas; marcar estágios sem função narrativa em vez de forçá-los.
- [X] T017 [US3] Criar `Lore/snowflake/10_conto.json` como narrativa ficcional longa de 15 capítulos (~7 mil palavras), com mistérios, diálogos e trama, ligada às cenas e decisões selecionadas; manter a história inventada como proposta de Lore.

## Phase 5: Revisão e validação editorial

**Purpose**: Garantir que a regra de brainstorm e a cadeia de expansão sejam auditáveis.

- [X] T018 Validar todos os JSONs em `Lore/` com parser padrão e verificar IDs únicos e referências existentes.
- [X] T019 Percorrer todas as decisões narrativas inventadas usadas do brainstorm ao conto e confirmar duas ideias iniciais descartadas por decisão, razões registradas, seleção válida e nenhuma ideia descartada reutilizada.
- [X] T020 Verificar a cadeia de origem/acréscimo de cada etapa, estados `revisar` e a cobertura dos elementos usados na Jornada do Herói.
- [X] T021 Comparar conteúdo de cânone com `GDD.md`, preservar a separação entre verdade e crença e registrar evidências desta revisão.

## Phase 6: User Story 4 — Página de personagens e leitura (P1)

**Goal**: Apresentar rostos e novela final numa página local que use os mesmos dados editoriais.
**Independent Test**: Abrir `Lore/index.html` por HTTP local, ver os cartões dos personagens e ler o novela completa sem erros de carregamento.

- [X] T022 Associar em `03_personagens.json` os 30 moradores e três visitantes aos retratos correspondentes; incluir as 16 poses familiares aprovadas mais recentes em `Referencias/`, retratos conceituais locais para os demais e Maura, e identificar os estados visuais.
- [X] T023 [US4] Criar `Lore/index.html`, `Lore/reader.css` e `Lore/reader.js`; carregar personagens e conto pelos JSONs existentes, mostrar retratos e texto integral na mesma página.
- [X] T024 [US4] Atualizar `Lore/README.md` com o comando local para servir a raiz do projeto e abrir `/Lore/`.
- [X] T025 [US4] Abrir a página em viewport desktop e mobile, corrigir cortes de retrato, navegação, contraste, leitura e erros visíveis.
- [X] T026 Conferir que o texto da página vem de `10_conto.json`, que os 30 moradores, os três visitantes e Maura têm cartão com rosto e que arte conceitual não é apresentada como modelo final do jogo.

## Dependências

`T001–T003` precedem o brainstorm. `T004–T006` precedem o resumo. `T007–T013` seguem a ordem Snowflake. `T014–T017` dependem das sinopses e fichas concluídas. `T018–T021` validam conteúdo e referências. `T022–T026` criam e revisam a página após retratos, personagens e conto estarem definidos.

## Completion Evidence

Evidências de conclusão:

- 12 JSONs parseados; 15 decisões de brainstorm com duas primeiras ideias descartadas e uma terceira selecionada; IDs únicos, referências derivadas existentes e nenhuma ideia descartada reutilizada.
- 15 capítulos, 6.963 palavras; elenco com 34 cartões (30 moradores, Nilo, Lara, Breno e Maura); todas as imagens referenciadas existem no projeto.
- As 16 referências aprovadas das famílias Batista, Neves, Costa, Pires, Seixas e Gomes foram copiadas para `Lore/assets/referencias-familias/`; as restantes e Maura estão marcadas como retratos conceituais.
- `node --check Lore/reader.js` aprovado. Página verificada no Chrome em desktop e em 390×844; filtros de Nilo e Ivo testados; Ivo mostra referência aprovada; o filtro retorna ao conto completo. A numeração original dos capítulos é preservada ao filtrar.
- `Lore/README.md` documenta como servir a página localmente e mantém a história marcada como proposta, separada do cânone do GDD.
