# Feature Specification: Atividade NPC de coleta de água

**Feature Branch**: `097-npc-activity-collect-water`

**Created**: 2026-11-28

**Status**: Draft para aprovação

**Input**: Anexo `freyja-npc-activity-collect-water.md` e pedido para implementar a etapa 10.2.1, reutilizando a infraestrutura NPC e os assets disponíveis.

## User Scenarios & Testing

### User Story 1 - Morador coleta e entrega água (Priority: P1)

Um morador segue a rotina configurada, vai até uma fonte, coleta água com um balde, transporta-o até um destino definido e então retoma a próxima atividade da rotina.

**Why this priority**: Este é o fluxo principal da expansão de atividades NPC e a demonstração de continuidade da etapa 10.1.

**Independent Test**: Em Play Mode na ilha, carregar a rotina salva e observar uma ocorrência completa, da saída da atividade anterior até o início da seguinte.

**Acceptance Scenarios**:

1. **Given** uma rotina carregada com `collect_water`, uma fonte acessível e um destino válido, **When** a janela começa, **Then** o morador reserva a fonte, o balde aparece em sua mão antes de caminhar até ela, e ele executa uma ação visual reconhecível de coleta.
2. **Given** a coleta terminou, **When** o morador sai da posição da fonte, **Then** a reserva é liberada antes do transporte e o mesmo balde permanece com ele até a entrega no destino configurado.
3. **Given** o balde foi entregue, **When** a ocorrência termina, **Then** o balde e as reservas dessa execução são removidos e a atividade seguinte da rotina começa sem reiniciar a coleta naquela ocorrência.

### User Story 2 - Autor configura e acompanha a atividade (Priority: P2)

O autor escolhe `collect_water`, a fonte e o destino no Schedule Editor e acompanha a intenção, etapa, destino, animação, reserva, falha ou fallback no Debug Monitor.

**Why this priority**: A atividade precisa ser reutilizável por configuração, sem código específico de personagem.

**Independent Test**: Editar e salvar uma rotina existente, recarregá-la em Play Mode e confirmar no Monitor as etapas e o estado da reserva.

**Acceptance Scenarios**:

1. **Given** o catálogo atualizado, **When** o autor abre o Schedule Editor, **Then** `collect_water` está disponível e permite escolher os destinos simbólicos válidos.
2. **Given** a execução está coletando ou transportando, **When** o autor consulta o Debug Monitor, **Then** identifica a etapa corrente e confirma que a fonte fica disponível durante o transporte.

### User Story 3 - Execução interrompida libera seus recursos (Priority: P3)

Se a atividade for cancelada, falhar ou o NPC for desativado durante coleta ou transporte, a execução encerra sem manter balde ou reserva órfãos.

**Why this priority**: Interrupções precisam preservar a rotina e a possibilidade de outros NPCs usarem a fonte.

**Independent Test**: Interromper separadamente durante a coleta e durante o transporte e observar a limpeza de recursos próprios da execução.

**Acceptance Scenarios**:

1. **Given** o NPC possui uma reserva na fonte, **When** a execução é cancelada ou interrompida, **Then** a ação é parada, o balde é removido e somente a reserva própria é liberada.
2. **Given** o destino é inválido ou inacessível, **When** o NPC tenta entregar, **Then** a execução termina com motivo observável e sem sucesso falso, espera infinita ou recurso órfão.

### Edge Cases

- A fonte está reservada por outro NPC; a atividade segue o fallback ou espera limitada já adotados pelo sistema.
- A janela termina, o caminho falha ou o destino deixa de ser válido durante a execução.
- A animação ou o prop não está disponível, ou o NPC é desativado/destruído em qualquer etapa.
- Uma segunda ocorrência na mesma janela não pode repetir automaticamente a coleta após uma conclusão antecipada.

## Requirements

### Functional Requirements

- **FR-001**: A rotina de um NPC MUST poder selecionar a atividade `collect_water` e apontar para uma fonte e um destino de entrega configuráveis.
- **FR-002**: O morador MUST reservar um ponto compatível antes de caminhar até a fonte e MUST liberar a reserva após sair da posição de coleta, antes de caminhar ao destino.
- **FR-003**: Após reservar a fonte, o morador MUST equipar um balde visível antes de caminhar, executar uma ação reconhecível de coleta e manter o mesmo balde durante o deslocamento à fonte e o transporte ao destino.
- **FR-004**: Após a entrega, o morador MUST remover o balde, concluir uma ocorrência e retomar a rotina sem reiniciar a coleta continuamente na mesma ocorrência.
- **FR-005**: O Schedule Editor MUST oferecer a atividade e permitir configurar seus destinos por referências simbólicas compatíveis com o projeto.
- **FR-006**: O Debug Monitor MUST permitir acompanhar etapa, destino, reserva e falha ou fallback relevantes para a execução.
- **FR-007**: Cancelamento, falha, timeout, desativação ou destruição MUST limpar os recursos pertencentes à execução e registrar o resultado observável.
- **FR-008**: A fonte e o balde MUST ser utilizáveis como assets coerentes com a escala e a direção visual do jogo; os arquivos de origem Tripo MUST permanecer preservados.
- **FR-009**: Um segundo NPC compatível MUST poder usar a mesma atividade por configuração, respeitando a disputa pela reserva da fonte.
- **FR-010**: A entrega MUST reutilizar a infraestrutura e o fluxo de criação de atividades existentes e MUST limitar a atividade a uma coleta e uma entrega por ocorrência.

### Key Entities

- **Fonte**: Local de coleta com um ponto de interação reservável e abordagem acessível.
- **Balde**: Prop reutilizável equipado pelo morador entre coleta e entrega.
- **Destino de entrega**: Local simbólico configurável para concluir o transporte.
- **Ocorrência de atividade**: Execução de `collect_water` dentro de uma janela da rotina, com estado observável até a conclusão ou interrupção.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Em uma demonstração na cena principal, um morador completa visualmente o percurso fonte → coleta → destino → atividade seguinte em uma ocorrência carregada pela rotina salva.
- **SC-002**: Em todos os pontos observados de coleta, transporte e entrega, o estado do Debug Monitor identifica a etapa e mostra a fonte liberada antes do transporte.
- **SC-003**: Em testes de cancelamento durante coleta e transporte, nenhum balde ou reserva pertencente à execução permanece após a limpeza.
- **SC-004**: A atividade é selecionável no Schedule Editor e pode ser atribuída a um segundo NPC compatível sem código específico de personagem.

## Assumptions

- A infraestrutura de catálogo, rotina, execução, navegação, Smart Objects, animação, prop, Schedule Editor e Debug Monitor da entrega 10.1 será reutilizada conforme seus contratos reais.
- O ID da atividade será `collect_water`; não será criado outro scheduler, formato de rotina, sistema de equipamentos ou inventário.
- A inspeção do arquivo em `tripoai/fonte` definirá se o balde pode ser separado com qualidade ou se será modelado como prop simples inspirado no original.
- A animação virá de clips já importados, se houver clip local compatível validado em Play Mode; ausência de clip adequado será reportada como limitação.
- A demonstração usará NPCs, fonte, destino e cena existentes quando possível; não altera o cânone dos personagens.
- Não haverá simulação de água, compra de assets nem uso de créditos Tripo AI.
