# Feature Specification: Snowflake Iterativo para a Lore de Freyja

**Feature Branch**: `111-snowflake-iterativo`
**Created**: 2026-11-30
**Status**: Draft para aprovação
**Input**: Refazer a base de Lore para aplicar o Snowflake de forma progressiva e rastreável, inventar a história ao longo das etapas e descartar as duas primeiras ideias de cada decisão narrativa.

## User Scenarios & Testing

### User Story 1 — Acompanhar brainstorms de cada decisão (Priority: P1)

Como autora, quero ver as alternativas criadas para cada decisão inventada e quais foram descartadas, para que a primeira resposta previsível não dite a história.

**Why this priority**: O filtro das duas primeiras ideias é uma regra central de autoria pedida pelo usuário.
**Independent Test**: Escolher qualquer decisão narrativa inventada e verificar que o registro mostra ao menos três ideias, identifica as duas primeiras como descartadas e não as reutiliza nos documentos posteriores.

**Acceptance Scenarios**:

1. **Given** uma decisão narrativa nova, **When** ela é registrada, **Then** seu brainstorm lista as duas primeiras ideias como descartadas, com justificativa, e identifica a primeira candidata restante que passou pelos critérios como selecionada.
2. **Given** uma ideia selecionada, **When** ela é usada nas etapas seguintes, **Then** as ideias descartadas não reaparecem como fatos, cenas, personagens ou soluções.
3. **Given** uma afirmação já fixada pelo GDD, **When** ela aparece no Snowflake, **Then** é preservada com fonte e não tratada como decisão inventada a ser descartada.

### User Story 2 — Ver a história crescer etapa por etapa (Priority: P1)

Como autora, quero que cada documento expanda material identificável da etapa anterior, para que o Snowflake seja um processo de descoberta cumulativa, não uma coleção de resumos independentes.

**Why this priority**: Corrige a lacuna identificada na primeira entrega.
**Independent Test**: Seguir referências de origem desde uma decisão no brainstorm, pela frase-resumo, sinopses, personagens e cenas, até o rascunho do conto.

**Acceptance Scenarios**:

1. **Given** uma etapa Snowflake, **When** um conteúdo se expande para a etapa seguinte, **Then** registra quais IDs anteriores desenvolve e o que foi acrescentado, aprofundado ou revisado.
2. **Given** uma revisão que altera uma ideia selecionada, **When** a alteração se propaga, **Then** os resumos, sinopses, fichas e cenas dependentes ficam identificados para revisão.
3. **Given** um estágio da Jornada do Herói, **When** ele é associado ao enredo, **Then** aponta para ideias, sinopses ou cenas existentes e não cria um arco paralelo sem rastreabilidade.

### User Story 3 — Ler o conto desenvolvido (Priority: P2)

Como autora, quero ler uma história longa, em capítulos, com personagens, mistérios, diálogos e trama suficientes para funcionar como uma novela curta completa.

**Why this priority**: O resultado das etapas deve ser uma história jogável compreensível, além de uma estrutura técnica de autoria.
**Independent Test**: Ler o rascunho do começo ao fim e confirmar que as pistas se revelam aos poucos, as conversas movem as decisões e a trama acompanha a origem, as curas e o fim da possessão.

**Acceptance Scenarios**:

1. **Given** as etapas de planejamento completas, **When** o conto é redigido, **Then** apresenta uma narrativa literária longa em quinze capítulos, com mistérios, diálogos e resolução coerentes com a sinopse e as cenas.
2. **Given** qualquer evento do conto, **When** a autora rastreia sua origem, **Then** encontra a decisão selecionada e as expansões que o sustentam.

### User Story 4 — Ver rostos e ler a história numa página (Priority: P1)

Como autora, quero abrir uma página local com retratos de todos os moradores da ilha e dos três visitantes e o conto completo, para ler o resultado e reconhecer quem participa da história.

**Why this priority**: A entrega precisa ser legível como experiência narrativa, não apenas como JSON.
**Independent Test**: Abrir a página no navegador local, conferir os rostos e percorrer a história inteira.

**Acceptance Scenarios**:

1. **Given** a página de Lore, **When** ela abre no navegador, **Then** mostra cartões dos 30 moradores, dos três visitantes e de Maura, cada um com retrato, nome e descrição.
2. **Given** os cartões de personagens, **When** a autora seleciona um deles, **Then** vê o arco ou a participação correspondente no conto.
3. **Given** a mesma página, **When** a autora navega até a leitura, **Then** encontra a história final completa, dividida em partes legíveis.

## Edge Cases

- Fatos já aprovados no GDD são canon e não podem ser descartados pelo filtro criativo.
- Uma das primeiras duas ideias pode parecer adequada; ainda assim, a regra exige descartá-la para aquela decisão.
- A terceira ideia pode repetir cânone ou uma escolha já usada. Nesse caso, registra-se a rejeição por repetição e brainstormam-se opções adicionais; as duas primeiras continuam descartadas.
- Uma etapa anterior pode mudar durante a escrita; as etapas dependentes precisam indicar que estão desatualizadas até serem revistas.
- A Jornada do Herói não deve forçar estágios incompatíveis com a história de investigação ou com as decisões do GDD.
- A promessa de novidade é limitada ao cânone de Freyja e às ideias já registradas no projeto; não se declara ineditismo absoluto em relação a toda ficção existente.

## Requirements

### Functional Requirements

- **FR-001**: A estrutura MUST conter uma seção de brainstorms com um registro independente para cada decisão narrativa inventada.
- **FR-002**: Cada registro MUST preservar a ordem de criação; as duas primeiras ideias MUST ser marcadas como descartadas e acompanhadas de motivo, sem uso nos conteúdos selecionados.
- **FR-003**: Uma decisão MUST ser selecionada apenas entre candidatas posteriores que não contradigam o GDD nem repitam cânone ou ideias anteriormente selecionadas. A seleção continua sendo proposta autoral até aprovação do usuário.
- **FR-004**: O fluxo MUST cobrir as etapas Snowflake de resumo em uma frase, expansão em parágrafo, resumos de personagens, sinopse de uma página, sinopses por personagem/ponto de vista, sinopse expandida, fichas de personagem, lista de cenas, detalhamento de cenas e rascunho do conto.
- **FR-005**: Cada etapa MUST declarar IDs de origem e registrar a contribuição nova em relação às etapas anteriores.
- **FR-006**: O modelo MUST seguir o método Snowflake de Randy Ingermanson e acomodar as notas e convenções de Arreal (brainstorm inicial, estrutura de cenário/arranque/picos/final e perfis de personagem) como referências do autor, sem confundir a numeração pessoal de Arreal com a sequência formal do método.
- **FR-007**: A Jornada do Herói MUST ser uma camada de leitura ligada aos IDs de resumo, personagem, evento e cena; não substituir nem forçar as etapas Snowflake.
- **FR-008**: Afirmações derivadas do GDD MUST preservar fonte e distinção entre cânone, crença, depoimento, hipótese, proposta e pendência.
- **FR-009**: O rascunho final MUST usar as decisões selecionadas e as cenas planejadas; ideias descartadas não podem reaparecer sem nova decisão explícita e novo brainstorm.
- **FR-015**: A história final MUST ser prosa ficcional contínua, com capítulos, diálogos e revelação gradual de mistérios; não deve soar como um manual, resumo de design ou instrução de jogo.
- **FR-010**: A entrega MUST atualizar a pasta `Lore/` existente, mantendo as etapas Snowflake agrupadas em `Lore/snowflake/`, sem modificar arquivos locais não relacionados à Lore.
- **FR-011**: A entrega MUST incluir uma página local navegável em `Lore/index.html` que apresente os 30 moradores, os três visitantes e Maura com retratos, além do conto final.
- **FR-012**: Cada personagem exibido MUST ter retrato de rosto coerente com sua descrição e legenda identificadora; imagens conceituais devem estar marcadas como proposta visual.
- **FR-013**: A página MUST apresentar o conto completo em seções na mesma página e manter os textos sincronizados com `Lore/snowflake/10_conto.json`.
- **FR-014**: A página MUST funcionar sem serviços externos ou dependências instaladas e explicar como abri-la localmente.

### Key Entities

- **Decisão narrativa**: Questão criativa identificada por ID, com alternativas ordenadas, duas rejeições iniciais, candidata selecionada e justificativas.
- **Expansão Snowflake**: Documento/etapa com IDs de origem, conteúdo desenvolvido, acréscimos e estado de revisão.
- **Proposta narrativa selecionada**: Conteúdo inventado que avança a história, mas não altera automaticamente o cânone do GDD.
- **Dependência narrativa**: Relação que identifica quais etapas precisam de revisão após mudança em uma decisão de origem.
- **Estágio da Jornada**: Movimento/estágio relacionado a personagens, eventos e cenas já rastreáveis.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Todas as decisões inventadas usadas no conto têm registro de brainstorm com as duas primeiras ideias descartadas e justificadas.
- **SC-002**: Todas as etapas formais do Snowflake até o rascunho estão presentes na ordem e cada etapa aponta para suas fontes anteriores.
- **SC-003**: 100% dos eventos narrativos do rascunho são rastreáveis a escolhas selecionadas e cenas planejadas.
- **SC-004**: Nenhuma ideia descartada é usada como conteúdo do conto sem novo brainstorm e seleção explícita.
- **SC-005**: Os JSONs permanecem válidos e as decisões canônicas do GDD não sofrem alterações silenciosas.
- **SC-006**: A página local abre e exibe os retratos dos 30 moradores, dos três visitantes e de Maura, além da novela integral em capítulos legíveis, sem erros de carregamento.

## Assumptions

- “Descartar as duas primeiras ideias” se aplica a cada decisão de história inventada, não a fatos existentes no GDD. As duas alternativas ficam documentadas como descartadas para tornar a regra verificável.
- O primeiro conteúdo selecionável é a terceira ideia ou a primeira candidata posterior que passe pela checagem de consistência e repetição.
- A história pode inventar eventos, personagens, conflitos e desfechos, mas tudo permanece proposta de Lore até aprovação do usuário e eventual atualização do GDD.
- A entrega cobre planejamento completo e uma novela curta integral, em quinze capítulos, com aproximadamente sete mil palavras; não inclui alterações de gameplay ou integração em Unity.
- A página será um leitor local estático servido a partir da raiz do projeto e usará os mesmos JSONs de personagens e conto como fonte.
- Os retratos dos moradores e visitantes usam as referências visuais aprovadas mais recentes; Maura usa arte conceitual, não modelo final de Unity.
