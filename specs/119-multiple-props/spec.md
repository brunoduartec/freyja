# Feature Specification: Vários props e transferência entre encaixes

**Feature Branch**: `119-multiple-props`

**Created**: 2026-12-01

**Status**: Draft — planejada; implementação aguarda autorização explícita do usuário

**Input**: Parte adiada do prompt 08.3 (vários props por atividade, identidade lógica por instância, perfis de attachment por ID, transferência entre sockets); rascunho AC-6. Depende da 109 e da 114. Pós-MVP: entra quando um caso real precisar.

## User Scenarios & Testing

### User Story 1 — Mais de um prop na mesma ação (Priority: P1)

O autor adiciona até três instâncias de prop (por exemplo, balde e corda, ou duas vezes o mesmo prefab), cada uma com ID lógico próprio e encaixe próprio. O encaixe pode ser copiado de um encaixe salvo no Studio (referência por ID e revisão) ou ajustado na ação.

**Why this priority**: Atividades reais usam mais de um objeto; a 109 recusa o segundo prop.

**Independent Test**: Ação com dois props e eventos coincidentes: salvar, reabrir, reproduzir/buscar no preview e executar no Unity; cancelar em cada intervalo.

**Acceptance Scenarios**:

1. **Given** duas instâncias do mesmo prefab, **When** salvas, **Then** são distinguidas pelo ID lógico e cada uma tem seus eventos.
2. **Given** qualquer instante, **When** o autor busca ou reproduz, **Then** a presença de cada instância é idêntica nos dois caminhos e repetir não acumula objetos.
3. **Given** execução no Unity, **When** conclui, cancela ou falha, **Then** todas as instâncias da execução são removidas e reservas liberadas.
4. **Given** encaixe copiado de um encaixe salvo, **When** aquele encaixe muda depois, **Then** a ação mostra que a origem tem revisão nova e oferece atualizar, sem mudar sozinha.

### User Story 2 — Transferir entre encaixes (Priority: P2)

Um evento `transfer` move uma instância anexada para outro encaixe compatível do mesmo personagem (ex.: balde da mão direita para a esquerda).

**Why this priority**: Pedida no 08.3, mas só quando preview e runtime concordarem.

**Independent Test**: Ação com attach na mão direita, transfer para a esquerda e detach; buscar antes/depois da transferência; executar no Unity e comparar.

**Acceptance Scenarios**:

1. **Given** uma instância anexada, **When** ocorre `transfer`, **Then** ela passa ao novo encaixe com o ajuste definido para ele.
2. **Given** instância não anexada, osso incompatível ou encaixe inexistente, **When** o autor salva, **Then** a API recusa.

## Edge Cases

- Dois eventos de instâncias diferentes no mesmo instante (ordem estável por ID de instância).
- Transfer no mesmo instante de attach/detach da mesma instância (inválido).
- Encaixe de origem apagado; prefab de uma instância ausente na importação.
- Prop atravessando iterações (regra da 114 por instância).

## Requirements

### Functional Requirements

- **FR-001**: Schema v6 com `props` (0–3 instâncias, IDs únicos) e eventos `attach`/`detach`/`transfer` referenciando `propInstanceId`.
- **FR-002**: Encaixe da instância é snapshot na ação, com `source` opcional (ID e revisão de encaixe salvo) apenas informativo.
- **FR-003**: Regras da 109/114 valem por instância; eventos simultâneos de instâncias diferentes têm ordem estável.
- **FR-004**: `transfer` exige instância anexada, osso de destino compatível com o rig e ajuste de destino válido.
- **FR-005**: Runtime mantém instâncias por execução em mapa por ID lógico; limpeza remove todas; nada no asset compartilhado.
- **FR-006**: Editor mostra encaixes cuja origem tem revisão mais nova e o impacto antes de atualizar.
- **FR-007**: v1–v5 continuam válidos.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Ação com dois props executada em Play Mode e Player sem resíduos em conclusão, cancelamento e falha.
- **SC-002**: Seek com ≥ 2 props e eventos coincidentes produz o mesmo estado por reprodução e por busca (teste automatizado).
- **SC-003**: `transfer` validado no preview e no Unity, ou recusado pela API com registro do motivo se a equivalência falhar.

## Assumptions

- Física, inventário e transferência para objetos do mundo ficam fora.
- Limite de três instâncias até haver caso que peça mais.
