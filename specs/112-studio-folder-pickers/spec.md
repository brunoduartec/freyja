# Feature Specification: Seletores de pasta para modelos, animações e props no Freyja Studio

**Feature Branch**: `112-studio-folder-pickers`

**Created**: 2026-11-30

**Status**: Draft

**Input**: User description: "Ajustar os botões de selecionar pasta da biblioteca de projeto do Freyja Studio, garantindo que possamos selecionar os modelos, animações e props para configurar as animações."

## Contexto observado

- A seção **Biblioteca do projeto** (`Tools/FreyjaStudioProof/index.html`) tem quatro botões: origem de animações, origem de props, saída preparada de animações e saída preparada de props. **Não existe origem de modelos/personagens.**
- O perfil de personagem é derivado das animações preparadas (`sourceCharacterProfiles` em `app.js`) e o prefab de personagem usado na preparação fica fixo no Editor (campo "Ivo prefab" em `StudioProofExporter.cs`). Um modelo sem animação já preparada não aparece no seletor "Perfil disponível".
- A descoberta no Unity (`StudioProofSourceCatalog.Discover`) só lê as pastas `animations` e `props`; a ponte de seleção (`/api/source-folders/select`) aceita apenas `animations`, `props`, `animationOutput` e `propOutput`.
- Os quatro botões ficam desativados juntos durante qualquer seleção, e o estado de cada pasta aparece em um único texto de status compartilhado.

## User Scenarios & Testing *(mandatory)*

### User Story 1 — Escolher a pasta de modelos (Priority: P1)

Quem configura uma animação escolhe uma pasta de modelos de personagem no Studio e vê os modelos encontrados como perfis selecionáveis, sem depender de uma animação já preparada nem de alterar o prefab fixo no Editor.

**Why this priority**: Sem uma origem de modelos, a combinação personagem + animação + prop fica presa ao personagem da amostra.

**Independent Test**: Escolher pelo Studio uma pasta com pelo menos dois personagens rigados, preparar um deles e confirmar que ambos aparecem em "Perfil disponível", com nome e caminho, e que o preparado pode ser usado na prévia.

**Acceptance Scenarios**:

1. **Given** o Studio conectado ao Unity, **When** a pessoa clica em "Escolher pasta de modelos…" e seleciona uma subpasta de `Assets`, **Then** o caminho escolhido aparece na linha "Origem dos modelos" e os modelos rigados dessa pasta aparecem em "Arquivos encontrados" com o tipo modelo.
2. **Given** um modelo preparado, **When** a pessoa abre "Perfil disponível", **Then** o modelo aparece como perfil com nome, caminho e assinatura de rig, mesmo sem nenhuma animação preparada para ele.
3. **Given** a pasta de modelos contém props, cenário ou objetos sem rig, **When** a biblioteca é atualizada, **Then** esses objetos não aparecem como modelos.
4. **Given** uma configuração anterior sem pasta de modelos, **When** o Studio abre, **Then** o perfil da amostra ativa continua disponível e a linha de modelos mostra "Não selecionada".

### User Story 2 — Filtrar animações e props pelo modelo escolhido (Priority: P1)

Depois de escolher um modelo, quem configura vê somente animações compatíveis com o rig desse modelo e os props de gameplay, e consegue formar a combinação para a prévia e para a sequência de ações.

**Why this priority**: É o objetivo final da biblioteca: configurar animações com o trio modelo, animação e prop.

**Independent Test**: Com modelos, animações e props escolhidos, selecionar um modelo, conferir que a lista de animações exclui clipes de rig incompatível, escolher animação e prop prontos e clicar em "Usar combinação na prévia".

**Acceptance Scenarios**:

1. **Given** pastas de modelos, animações e props selecionadas e preparadas, **When** a pessoa escolhe um perfil, **Then** a lista de animações mostra apenas clipes compatíveis com o rig e informa quantos foram ocultados por incompatibilidade.
2. **Given** perfil, animação e prop prontos, **When** a pessoa clica em "Usar combinação na prévia", **Then** a prévia carrega o modelo escolhido com a animação e o prop.
3. **Given** um perfil sem animação compatível pronta, **When** é selecionado, **Then** o Studio explica o motivo e indica a pasta de animações ou a preparação como próxima ação.

### User Story 3 — Botões e estados de pasta claros (Priority: P2)

Cada botão de pasta mostra o próprio estado e resultado, e a pessoa entende o que fazer quando o Unity não responde ou a pasta é inválida.

**Why this priority**: Hoje o retorno é um status único para todos os botões, o que dificulta saber qual pasta falhou.

**Independent Test**: Selecionar cada uma das origens e saídas, cancelar uma seleção, escolher uma pasta inválida e fechar o Unity durante uma solicitação; conferir o retorno exibido na linha correspondente.

**Acceptance Scenarios**:

1. **Given** as linhas de origem (modelos, animações, props) e de saída (animações, props), **When** a pessoa abre a biblioteca, **Then** as origens aparecem agrupadas antes das saídas, cada uma com caminho, contagem de itens encontrados e estado (não selecionada, vazia, com itens, inválida, erro).
2. **Given** uma seleção em andamento, **When** a pessoa observa os botões, **Then** o botão ativo indica "Aguardando o Unity…", os demais ficam indisponíveis e há como cancelar a espera.
3. **Given** a pessoa cancela a janela do Unity, escolhe uma pasta fora de `Assets`, escolhe `Assets` inteira para props ou modelos, ou o Unity não responde, **When** a solicitação termina, **Then** a linha correspondente mostra o motivo e a pasta anterior permanece configurada.
4. **Given** uma pasta escolhida com sucesso, **When** a lista é atualizada, **Then** os itens novos aparecem em "Arquivos encontrados" sem recarregar o Studio.

### Edge Cases

- A mesma pasta é escolhida como origem de modelos e de props, ou um FBX contém modelo e clipes ao mesmo tempo.
- Uma pasta selecionada é movida ou apagada no Unity depois de configurada.
- O Unity está fechado, em Play Mode, compilando ou com outra solicitação da ponte pendente.
- Dois modelos têm o mesmo nome em pastas diferentes.
- O limite de 8 recursos por preparação inclui modelos, animações e props misturados.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A biblioteca MUST oferecer uma origem de modelos de personagem, além das origens de animações e props e das duas saídas preparadas.
- **FR-002**: A seleção de pasta de modelos MUST usar o mesmo fluxo autorizado de ponte com o Unity das demais pastas e aceitar somente pastas existentes dentro de `Assets`, recusando a raiz `Assets`.
- **FR-003**: A descoberta MUST listar como modelos apenas prefabs ou modelos com rig humanoide compatível, excluindo props, cenário e templates de ambiente.
- **FR-004**: Modelos encontrados MUST poder ser marcados e preparados pelo mesmo comando de preparação seletiva usado por animações e props.
- **FR-005**: "Perfil disponível" MUST listar modelos preparados da origem de modelos e manter o perfil da amostra ativa como fallback.
- **FR-006**: A lista de animações MUST ser filtrada pela compatibilidade de rig com o perfil escolhido, informando itens ocultados.
- **FR-007**: "Usar combinação na prévia" MUST usar o modelo escolhido, e não somente o personagem fixo da amostra.
- **FR-008**: Cada linha de pasta MUST mostrar seu caminho, estado, contagem de itens e mensagem de erro própria.
- **FR-009**: Uma seleção cancelada, inválida ou expirada MUST preservar a pasta configurada anteriormente.
- **FR-010**: Configurações de pastas e documentos de encaixe existentes MUST continuar válidos sem migração manual.

### Key Entities

- **Origem de pasta**: categoria (modelos, animações, props, saída de animações, saída de props), caminho, GUID e diagnóstico.
- **Item de catálogo de modelo**: identidade (GUID + localFileId), nome, caminho, assinatura de rig e estado de preparação.
- **Perfil de personagem**: modelo preparado ou amostra ativa, usado para filtrar animações e montar a combinação.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A partir de pastas vazias, a pessoa configura modelo, animação e prop e carrega a combinação na prévia em até 3 minutos, sem abrir janelas do Freyja Studio no Editor além do seletor de pasta.
- **SC-002**: 100% dos modelos rigados de uma pasta de teste aparecem como modelos, e 0 props ou objetos de cenário dessa pasta aparecem como modelos.
- **SC-003**: Em cada cenário de falha listado (cancelar, fora de `Assets`, raiz ampla, Unity fechado), a mensagem aparece na linha da pasta afetada e a configuração anterior é mantida.
- **SC-004**: Documentos de encaixe e sequências de ação salvos antes da mudança abrem e aplicam sem erro.

## Assumptions

- Somente personagens com Animator humanoide entram como modelos; rigs genéricos ficam fora desta entrega.
- A janela de seleção continua sendo o seletor nativo do Unity, acionado pela ponte; não haverá navegador de pastas dentro do Studio.
- A preparação de modelos gera prévia no mesmo destino de saída das animações, sem uma terceira pasta de saída.
- A reorganização das pastas de arte e a aplicação ao salvar continuam como definidas na spec 108.

## Fora de escopo

- Novos formatos de modelo, retarget de animações ou edição de rig.
- Seleção de templates de ambiente (parede, chão, teto) no fluxo de encaixe.
