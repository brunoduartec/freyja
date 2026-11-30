# Feature Specification: Seleção de pastas e pivot no Freyja Studio

**Feature Branch**: `105-pasta-fontes-studio`

**Created**: 2026-11-29

**Status**: Draft

**Input**: O campo “Buscar animações e objetos” deve abrir a seleção de uma pasta; também deve ser possível mudar o pivot do prop.

## User Scenarios & Testing

### User Story 1 - Escolher pastas de recursos (Priority: P1)

Ao preparar uma edição, o usuário escolhe a pasta que contém as animações e a pasta que contém os props. Ele aciona o seletor diretamente na área da biblioteca, vê as pastas selecionadas e encontra os recursos listados a partir delas.

**Why this priority**: Sem apontar as pastas do próprio projeto, o usuário não consegue trabalhar com seu conjunto real de animações e objetos.

**Independent Test**: Selecionar duas pastas com recursos em subpastas, reabrir o Studio e confirmar que os caminhos e recursos continuam disponíveis.

**Acceptance Scenarios**:

1. **Given** que o usuário abriu a biblioteca do projeto, **When** aciona a seleção de pasta de animações ou props, **Then** pode escolher a pasta correspondente e vê o caminho escolhido identificado na interface.
2. **Given** que foram selecionadas pastas válidas, **When** a biblioteca é atualizada, **Then** os recursos compatíveis dessas pastas e subpastas aparecem para seleção.
3. **Given** que o usuário reabre o Studio, **When** a biblioteca carrega, **Then** as pastas previamente escolhidas são mantidas.
4. **Given** que uma pasta está vazia, removida ou não contém itens compatíveis, **When** o usuário a seleciona, **Then** recebe uma mensagem clara e pode escolher outra pasta sem perder a edição em andamento.

### User Story 2 - Ajustar o pivot do prop (Priority: P1)

Ao encaixar um objeto na mão, o usuário move o ponto em torno do qual o prop gira e escala, conferindo o resultado na prévia. O pivot ajustado acompanha o encaixe salvo e pode ser revisto depois.

**Why this priority**: Um pivot inadequado dificulta orientar objetos compridos ou irregulares e torna ajustes de rotação menos previsíveis.

**Independent Test**: Mudar o pivot, girar o prop ao redor do novo ponto, salvar, reabrir e confirmar que o ponto e o comportamento permanecem iguais.

**Acceptance Scenarios**:

1. **Given** um prop carregado na prévia, **When** o usuário escolhe ajustar o pivot e move seu ponto, **Then** o ponto atualizado fica visível e o prop gira e escala ao redor dele.
2. **Given** que o usuário mudou o pivot, **When** salva e reabre o encaixe, **Then** o pivot e o resultado visual são restaurados.
3. **Given** que o usuário altera o pivot de um prop, **When** salva o encaixe, **Then** a mudança não modifica o arquivo-fonte original do modelo.

## Edge Cases

- O seletor é cancelado: manter a pasta atual e o rascunho sem alterações.
- Uma pasta escolhida deixa de existir ou fica inacessível: indicar o problema e permitir selecioná-la novamente.
- Duas pastas incluem itens com o mesmo nome: mostrar origem suficiente para distingui-los.
- Um prop não tem geometria ou dados de origem utilizáveis: impedir o ajuste do pivot e explicar o motivo.
- O pivot é movido enquanto existem alterações não salvas: manter o fluxo de salvar, descartar ou continuar editando antes da troca de contexto.

## Requirements

### Functional Requirements

- **FR-001**: A área da biblioteca oferece seleção separada das pastas de animações e de props, acionada pela própria interface do Studio.
- **FR-002**: A seleção apresenta o caminho atual de cada pasta, permite substituí-la e preserva a escolha ao reabrir o Studio.
- **FR-003**: A lista de cada categoria inclui recursos compatíveis presentes em subpastas da pasta correspondente e identifica itens pela origem quando nomes se repetem.
- **FR-004**: Cancelamento, pasta vazia, inválida ou inacessível recebe tratamento claro e não descarta uma edição em andamento.
- **FR-005**: O usuário pode alterar o ponto de pivot do prop na prévia e observar o efeito em sua rotação e escala.
- **FR-006**: O pivot alterado é salvo com o encaixe, restaurado ao reabrir e usado ao aplicar o encaixe no destino escolhido.
- **FR-007**: Alterar o pivot do encaixe não modifica o arquivo-fonte do modelo.
- **FR-008**: A interface mantém explícita a diferença entre ajustar o pivot do prop e mover o conjunto prop/encaixe em relação à mão.
- **FR-009**: Mudanças pendentes no pivot seguem as decisões existentes para salvar, descartar ou continuar editando.

### Key Entities

- **Pasta de recursos**: origem selecionada para animações ou props, identificada pelo caminho exibido e categoria.
- **Pivot do encaixe**: ponto local do prop que define o centro de rotação e escala para uma definição salva.

## Success Criteria

### Measurable Outcomes

- **SC-001**: O usuário consegue selecionar e identificar as duas pastas e localizar um item em cada categoria em até 1 minuto, sem editar caminhos em texto.
- **SC-002**: O usuário consegue reposicionar o pivot, verificar rotação ao redor dele, salvar e reabrir o encaixe mantendo o mesmo resultado.
- **SC-003**: Em todos os testes de seleção cancelada ou inválida, a pasta ativa e o rascunho existente permanecem recuperáveis.
- **SC-004**: Verificação do arquivo-fonte antes e depois da edição confirma que a mudança do pivot não alterou o modelo original.

## Assumptions

- As pastas escolhidas contêm recursos já importados e utilizáveis no projeto Unity.
- As pastas de animações e de props são configuradas separadamente, pois podem estar em locais diferentes.
- O pivot é uma propriedade do encaixe salvo; o modelo-fonte permanece intacto.
- Regras existentes de identidade, compatibilidade, salvamento e aplicação de encaixes continuam valendo.
