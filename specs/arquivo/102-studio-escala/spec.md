# Feature Specification: Referência de escala para props

**Feature Branch**: `102-studio-escala`

**Created**: 2026-11-29

**Status**: Draft

**Input**: User description: "Acho que eu preciso de uma tabela de scaling que daí quando eu for exportar objetos já fica mais fácil pras próximas."

## User Scenarios & Testing

### User Story 1 - Consultar e reutilizar escala de props (Priority: P1)

Ao preparar um prop para exportação, o autor consulta uma tabela com as dimensões do modelo, o fator de escala e as dimensões finais em unidades Unity. Pode registrar a escala escolhida para voltar a usá-la quando reexportar esse prop.

**Why this priority**: Uma referência consistente reduz tentativa e erro ao preparar os próximos objetos.

**Independent Test**: Registrar os valores do balde e da vara, reexportar cada prop e confirmar que dimensões e fatores aparecem iguais na tabela.

**Acceptance Scenarios**:

1. **Given** um prop com limites mensuráveis, **When** o autor abre a preparação da exportação, **Then** a tabela mostra dimensões de origem, fator aplicado e dimensões finais em unidades Unity.
2. **Given** um prop com escala registrada, **When** o autor reexporta o mesmo modelo, **Then** a escala registrada continua associada a esse prop e pode ser aplicada novamente.
3. **Given** um modelo novo, **When** o autor o adiciona à preparação, **Then** ele aparece com seu tamanho medido e sem receber automaticamente a escala de outro prop.

### Edge Cases

- Um modelo sem geometria mensurável deve indicar que não há dimensões disponíveis e não inventar um fator.
- Uma mudança no tamanho do modelo após reexportação deve atualizar as dimensões e manter visível o fator salvo para revisão.
- A escala alterada para um prop não deve modificar o modelo fonte nem a configuração de outros props.

## Requirements

### Functional Requirements

- **FR-001**: O autor MUST poder consultar, para cada prop preparado para exportação, suas dimensões de origem, fator de escala e dimensões resultantes em unidades Unity.
- **FR-002**: O autor MUST poder registrar e reutilizar a escala escolhida para um prop em exportações futuras do mesmo modelo.
- **FR-003**: Um prop novo MUST começar sem herdar a escala de outro prop.
- **FR-004**: A referência de escala MUST permitir comparar os props existentes com a altura de Ivo, sem impor uma escala universal para categorias diferentes.
- **FR-005**: A escala registrada para um prop MUST permanecer independente da transformação salva para encaixá-lo em uma mão.
- **FR-006**: Ajustar a escala MUST preservar o modelo fonte e os valores dos demais props.

### Key Entities

- **Referência de escala**: Prop identificado, dimensões medidas de origem, fator escolhido e dimensões finais; pode ser reusado em uma reexportação do mesmo modelo.
- **Transformação de encaixe**: Posição, rotação e escala local aplicadas ao prop na mão; permanece separada da escala de preparação do modelo.

## Success Criteria

### Measurable Outcomes

- **SC-001**: A tabela apresenta corretamente as dimensões, o fator e o tamanho final de pelo menos os dois props atuais: balde e vara.
- **SC-002**: Em uma reexportação do mesmo prop, o fator registrado pode ser reaplicado sem redigitação.
- **SC-003**: Ao adicionar um terceiro modelo, sua escala começa independente e não altera os dois props existentes.

## Assumptions

- A tabela serve de referência por modelo e não define regras automáticas de tamanho para todos os objetos.
- As dimensões são apresentadas em unidades Unity; o autor escolhe o fator apropriado com Ivo como referência visual.
- A escala de preparação é reutilizada na exportação, enquanto o encaixe de mão continua editável no Studio.
