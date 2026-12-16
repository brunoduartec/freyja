# Feature Specification: Áreas separadas para encaixe de prop e composição de ações no Freyja Studio

**Feature Branch**: `113-studio-workspaces`

**Created**: 2026-11-30

**Status**: Draft

**Input**: User description: "A interface está muito confusa e misturando o posicionador de prop e o composer de eventos."

## Contexto observado

- A página tem uma única coluna lateral com rolagem própria. Nela ficam empilhadas, nesta ordem: **Biblioteca do projeto**, **Action Composer**, "Escolha o que ajustar", "Ajuste do objeto", conflitos e "Captura de revisão" (`Tools/FreyjaStudioProof/index.html`).
- A barra **Mover / Girar / Tamanho / Ajustar pivot** e a linha do tempo ficam sempre visíveis, inclusive quando a pessoa está montando uma sequência de clips, que não usa essas ferramentas.
- O título fixo "Encaixe de objetos" não muda quando a pessoa está compondo uma ação.
- A Biblioteca (pastas, preparação) é configuração de recursos, mas aparece misturada às tarefas de edição.
- A spec 109 (prop e eventos attach/detach na ação), já planejada e ainda não implementada, vai adicionar mais controles ao composer.

## User Scenarios & Testing *(mandatory)*

### User Story 1 — Escolher o que vou fazer (Priority: P1)

Ao abrir o Studio, a pessoa escolhe uma de três áreas: **Biblioteca**, **Encaixe do prop** ou **Ação**. Cada área mostra apenas os controles da sua tarefa.

**Why this priority**: a mistura das tarefas numa única coluna é a causa principal da confusão.

**Independent Test**: alternar entre as três áreas e verificar que cada uma mostra apenas os próprios controles, e que a prévia 3D continua visível e coerente.

**Acceptance Scenarios**:

1. **Given** o Studio aberto, **When** a pessoa olha o topo da página, **Then** vê as três áreas como abas, com a área atual destacada e o título correspondente ("Biblioteca", "Encaixe do prop" ou "Ação").
2. **Given** a área **Encaixe do prop**, **When** a pessoa olha a página, **Then** vê a barra Mover/Girar/Tamanho/Pivot, a escolha do encaixe, o ajuste do objeto, salvar/aplicar e a captura, e **não** vê o composer de ações.
3. **Given** a área **Ação**, **When** a pessoa olha a página, **Then** vê o nome da ação, os clips, a ordem dos segmentos, a duração e salvar ação, e **não** vê a barra de manipulação do prop nem o ajuste do objeto.
4. **Given** a área **Biblioteca**, **When** a pessoa olha a página, **Then** vê as pastas, os arquivos encontrados e a preparação, e mais nenhum controle de edição.
5. **Given** uma área escolhida, **When** a pessoa recarrega a página, **Then** a mesma área volta aberta.

### User Story 2 — Não perder trabalho ao trocar de área (Priority: P1)

Trocar de área não descarta o encaixe em edição, a sequência montada nem o preview atual, e deixa claro quando há algo não salvo em outra área.

**Why this priority**: separar as áreas não pode criar um novo jeito de perder alterações.

**Independent Test**: editar o encaixe sem salvar, ir para Ação, montar uma sequência, voltar ao Encaixe e confirmar que as duas edições continuam lá, com indicação de "não salvo" na aba correspondente.

**Acceptance Scenarios**:

1. **Given** um encaixe com alterações não salvas, **When** a pessoa abre a área Ação, **Then** a aba Encaixe mostra um marcador de "não salvo" e o rascunho continua igual ao voltar.
2. **Given** uma sequência em pré-visualização na área Ação, **When** a pessoa volta ao Encaixe, **Then** a prévia retorna ao encaixe atual, como faz hoje o botão "Voltar ao preview atual".
3. **Given** a área Encaixe, **When** a pessoa usa a combinação escolhida na Biblioteca ("Usar combinação na prévia"), **Then** o Studio abre a área Encaixe com essa combinação.

### User Story 3 — Caminho claro da Biblioteca para a tarefa (Priority: P2)

Na Biblioteca, depois de preparar os recursos, a pessoa segue direto para encaixar um prop ou compor uma ação.

**Why this priority**: hoje a Biblioteca não indica qual é o próximo passo.

**Independent Test**: com modelo, animação e prop prontos, usar "Encaixar prop nesta combinação" e chegar à área Encaixe; usar "Compor ação com este modelo" e chegar à área Ação com os clips daquele modelo.

**Acceptance Scenarios**:

1. **Given** modelo, animação e prop prontos na Biblioteca, **When** a pessoa clica em "Encaixar prop nesta combinação", **Then** abre a área Encaixe com a combinação carregada na prévia.
2. **Given** um modelo com animações prontas, **When** a pessoa clica em "Compor ação com este modelo", **Then** abre a área Ação com a lista de clips filtrada por esse modelo.
3. **Given** nenhum recurso pronto, **When** a pessoa abre Encaixe ou Ação, **Then** vê uma orientação curta com um link para a Biblioteca.

### Edge Cases

- Uma ação está sendo pré-visualizada quando a pessoa troca para o Encaixe.
- Há alterações não salvas nas duas áreas ao mesmo tempo.
- A credencial é pedida dentro de uma área; depois de conectar, a pessoa continua na mesma área.
- Tela estreita (≤ 900 px): as abas continuam acessíveis e a prévia não some.
- Um link ou estado salvo aponta para uma área que não existe mais: o Studio abre o Encaixe.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: O Studio MUST oferecer três áreas, Biblioteca, Encaixe do prop e Ação, selecionáveis por abas no topo e acessíveis por teclado.
- **FR-002**: Cada área MUST mostrar apenas os seus controles. A barra de manipulação do prop e o ajuste do objeto pertencem só ao Encaixe; o composer, só à Ação; pastas e preparação, só à Biblioteca.
- **FR-003**: A prévia 3D e a linha do tempo MUST continuar compartilhadas, mostrando o conteúdo da área atual.
- **FR-004**: Trocar de área MUST preservar rascunhos e mostrar um marcador de "não salvo" na aba que tiver alterações pendentes.
- **FR-005**: A área ativa MUST ser lembrada ao recarregar a página.
- **FR-006**: A Biblioteca MUST oferecer atalhos para Encaixe e Ação a partir dos recursos prontos.
- **FR-007**: O indicador de autoria, o status do Unity e os diálogos existentes MUST continuar funcionando em todas as áreas.
- **FR-008**: A reorganização MUST manter os contratos da API e o comportamento de salvar, aplicar e exportar.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Em cada área, nenhum controle de outra área aparece na tela (verificado por teste automatizado no navegador).
- **SC-002**: A pessoa encontra o composer de ações e a barra de manipulação do prop em até 1 clique a partir de qualquer área.
- **SC-003**: Nenhuma alteração não salva é perdida ao trocar de área em 10 trocas consecutivas com edições nas duas áreas.
- **SC-004**: Os testes existentes do Studio continuam passando, sem mudanças na API.

## Assumptions

- As abas ficam numa barra abaixo do cabeçalho; não há rotas ou páginas separadas, só uma página com estado de área (o `#hash` da URL guarda a área).
- A área padrão na primeira abertura é Biblioteca enquanto não houver recurso pronto; depois, Encaixe do prop.
- A seleção de atividade de amostra (água/pesca) e os encaixes anteriores ficam na área Encaixe.
- A spec 109 vai colocar os eventos attach/detach dentro da área Ação; esta entrega só prepara o espaço, sem implementar eventos.

## Fora de escopo

- Novos recursos do composer (eventos, props na ação): spec 109.
- Mudanças na prévia 3D, nas regras de encaixe ou na API.
- Redesenho visual completo (cores e tipografia).
