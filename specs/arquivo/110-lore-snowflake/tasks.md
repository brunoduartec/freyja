# Tasks: Base de Lore de Freyja em Snowflake

**Input**: Design documents from `/specs/110-lore-snowflake/`
**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`
**Tests**: Nenhuma suíte solicitada. A validação de sintaxe JSON e rastreabilidade editorial faz parte do aceite.

## Phase 1: Orientação e formato compartilhado

**Purpose**: Criar o ponto de entrada e tornar o esquema comum fácil de aplicar.

- [x] T001 Criar `Lore/README.md` com objetivo, sequência de leitura, origem de dados, categorias e orientação para pendências.
- [x] T002 Criar `Lore/snowflake/00_brainstorm.json` usando o envelope comum e sementes narrativas do GDD classificadas por categoria e fonte.

## Phase 2: User Story 1 — Consultar a lore organizada (P1)

**Goal**: Disponibilizar base narrativa inicial consultável e rastreável.
**Independent Test**: Conferir orientação, abrir os primeiros JSONs e localizar fonte e estado para cada afirmação preenchida.

- [x] T003 [US1] Criar `Lore/snowflake/01_resumo.json` com a premissa atual derivada do GDD, sem fechar lacunas autorais.
- [x] T004 [US1] Criar `Lore/snowflake/02_estrutura.json` com cenário, arranque, três picos dramáticos e final; marcar detalhes ainda não definidos.
- [x] T005 [US1] Criar `Lore/snowflake/03_personagens.json` com os papéis centrais do GDD, nomes conhecidos e pendências explícitas.
- [x] T006 [US1] Criar `Lore/snowflake/04_sinopse.json` como sinopse inicial alinhada ao GDD, distinguindo verdade da maldição e crença da vila.
- [x] T007 [US1] Criar `Lore/snowflake/05_fichas_personagens.json` com campos de função, objetivo, motivação, obstáculo, aprendizado e ponto de vista, mantendo sem definição como pendente.

## Phase 3: User Story 2 — Aprofundar o conto em etapas (P2)

**Goal**: Preparar a expansão posterior para cenas e jornada sem inventar eventos.
**Independent Test**: Conferir que a estrutura de cenas permite evolução gradual e que eventos não aprovados aparecem pendentes.

- [x] T008 [US2] Criar `Lore/snowflake/06_cenas.json` com lista inicial ou estado pendente para abertura e cenas ainda não aprovadas.
- [x] T009 [US2] Criar `Lore/snowflake/07_cenas_detalhadas.json` com campos de objetivo, conflito e resultado, sem cenas ficcionais novas.
- [x] T010 [US2] Criar `Lore/jornada_heroi.json` com partida, iniciação e retorno; associar eventos do GDD e marcar os estágios sem suporte como pendentes.

## Phase 4: Validação e acabamento

**Purpose**: Verificar que os documentos estão prontos para autoria continuada.

- [x] T011 Validar todos os arquivos `.json` de `Lore/` com parser JSON padrão e revisar nomes de arquivo/campos contra `data-model.md`.
- [x] T012 Comparar afirmações dos JSONs com o GDD, confirmar que propostas/pendências não viraram cânone e atualizar esta lista com evidências de conclusão.

## Completion Evidence

Nove JSONs passam por parser padrão. A checagem estrutural confirmou o envelope comum e 59 afirmações com categoria, estado de decisão e fonte. `git diff --check` passou. Foi revisada a exceção do idoso que conhece a finalidade da festa; o acontecimento inicial, a motivação dos visitantes e os picos específicos seguem pendentes.
