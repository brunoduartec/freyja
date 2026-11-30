# Feature Specification: Base de Lore de Freyja em Snowflake

**Feature Branch**: `110-lore-snowflake`
**Created**: 2026-11-30
**Status**: Aprovada para planejamento e implementação
**Input**: Criar a base de lore do jogo como um conto planejado pelo método Snowflake e pela Jornada do Herói, seguindo a organização do documento Arreal – Snowflake.

## User Scenarios & Testing

### User Story 1 — Consultar a lore organizada (Priority: P1)

Como autora do jogo, quero consultar os fundamentos narrativos de Freyja em arquivos estruturados, para desenvolver o conto sem perder as decisões já estabelecidas no GDD.

**Why this priority**: Estabelece uma fonte de trabalho acessível antes de aprofundar o enredo.
**Independent Test**: Abrir a pasta de Lore, ler a orientação e cada etapa inicial do Snowflake, e rastrear os dados confirmados até o GDD.

**Acceptance Scenarios**:

1. **Given** a pasta do projeto, **When** a autora abre a documentação de Lore, **Then** encontra as etapas e o propósito de cada arquivo.
2. **Given** uma afirmação narrativa em um JSON, **When** a autora consulta sua classificação e fonte, **Then** consegue distinguir cânone confirmado, crença, depoimento, hipótese, proposta e questão pendente.

### User Story 2 — Aprofundar o conto em etapas (Priority: P2)

Como autora, quero que o material inicial deixe espaço para expandir resumo, personagens, sinopse e cenas, para que as próximas decisões avancem sem misturar etapas.

**Why this priority**: O projeto começa a criação agora e ainda tem escolhas de protagonista e abertura a avaliar.
**Independent Test**: Conferir que cada arquivo inicial corresponde a uma etapa identificada e pode ser ampliado sem alterar o significado das outras etapas.

**Acceptance Scenarios**:

1. **Given** as etapas do Snowflake, **When** a autora segue a sequência, **Then** parte do brainstorm e resumo para estrutura, personagens, sinopse e cenas.
2. **Given** a Jornada do Herói, **When** um estágio ainda não tem evento aprovado, **Then** ele permanece explicitamente pendente em vez de receber um acontecimento inventado.

## Edge Cases

- O GDD contém propostas e lacunas junto a decisões confirmadas; os arquivos precisam preservar essas diferenças.
- A vila acredita que a bruxa era má, mas a verdade canônica é que ela era boa; as duas informações não podem ser fundidas.
- A identidade do idoso, a motivação concreta que mantém os visitantes na ilha, o acontecimento inicial e aspectos da personagem jogável ainda têm pontos em aberto.
- Uma etapa narrativa ainda vazia ou pendente deve continuar sendo JSON válido.

## Requirements

### Functional Requirements

- **FR-001**: O projeto MUST incluir uma pasta `Lore/` na raiz com uma orientação de autoria e uma subpasta para arquivos Snowflake.
- **FR-002**: A base MUST conter arquivos JSON separados para brainstorm, resumo central, estrutura da trama, personagens, sinopse, fichas de personagem, lista de cenas, detalhamento de cenas e Jornada do Herói.
- **FR-003**: Os arquivos MUST seguir o fluxo de trabalho existente em Arreal – Snowflake quando aplicável, sem copiar o conteúdo de Arreal para o cânone de Freyja.
- **FR-004**: Cada afirmação narrativa MUST indicar sua categoria e fonte de acordo com o esquema documentado; categorias devem permitir separar cânone, crença, depoimento, hipótese, proposta e pendência.
- **FR-005**: O conteúdo inicial MUST derivar do GDD e das decisões aprovadas pelo usuário. Elementos ainda não decididos MUST ser marcados como pendentes, sem criar novas decisões canônicas.
- **FR-006**: `jornada_heroi.json` MUST relacionar os estágios narrativos a eventos de Freyja somente quando houver suporte no cânone; estágios sem suporte permanecem pendentes.
- **FR-007**: Todos os arquivos `.json` MUST ser JSON válido e usar nomes e valores legíveis em português.

### Key Entities

- **Afirmação narrativa**: Conteúdo de história com texto, categoria, fonte e estado de decisão.
- **Etapa Snowflake**: Parte sequencial do desenvolvimento narrativo, desde ideias até cenas.
- **Personagem**: Pessoa da história com papel, objetivos e arco; campos não definidos permanecem pendentes.
- **Estágio da Jornada**: Movimento narrativo associado a evento canônico ou marcado como pendente.

## Success Criteria

### Measurable Outcomes

- **SC-001**: A pasta contém orientação e os nove arquivos JSON propostos, incluindo a Jornada do Herói.
- **SC-002**: Todos os arquivos JSON passam por leitura de um parser JSON padrão.
- **SC-003**: Cada afirmação preenchida nos arquivos iniciais indica categoria e fonte; nenhuma proposta ou pendência aparece como cânone.
- **SC-004**: A estrutura permite identificar quais conteúdos podem ser expandidos em seguida sem consultar o manuscrito de Arreal.

## Assumptions

- A documentação de autoria fica em `Lore/` na raiz do repositório, fora de `Freyja/Assets/`, pois não é conteúdo importado pelo Unity.
- Os arquivos são uma base editorial manual; não haverá integração em runtime nem mudança no GDD nesta entrega.
- A Jornada do Herói será usada como mapa adaptável da narrativa, não como exigência de preencher todos os estágios com eventos novos.
- As definições do GDD são a fonte canônica para o conteúdo inicial. O documento Arreal serve como referência de processo e organização.
