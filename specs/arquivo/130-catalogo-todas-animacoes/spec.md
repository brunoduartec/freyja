# Feature Specification: Catálogo com todas as animações dos pacotes

**Feature Branch**: `130-catalogo-todas-animacoes`

**Created**: 2026-12-02

**Status**: Draft — aguarda aprovação da spec antes de planejar tarefas e implementar

**Input**: Pedido do usuário em 02/12/2026: "aparecem poucas animações; estamos usando pacotes de animação com várias animações, mas no Template Editor só aparecem 4. Quero uma spec para mostrar todas as animações que temos."

## Diagnóstico (feito em 02/12)

- O Studio lê **uma única pasta de animações**, e desde a spec 120 ela é **fixa no código** (`StudioProofSourceCatalog.DefaultAnimationsFolder` e `ApplyFixedFolder` sobrescrevem `ProjectSettings/FreyjaStudioFolders.json`): `Assets/_Project/Art/Animations/Tools`, que só tem 4 `.anim` (`Fishing01_Loop`, `FishingThrow01`, `Interact`, `PickUp_Table`). O catálogo (`previews/source-catalog.json`) e a lista do Template Editor (`toolLibrary`) mostram só o que está nessa pasta e **já preparado** (status `ready`).
- Os pacotes que o projeto tem ficam fora dela: `Assets/ThirdParty/Kevin Iglesias/Human Basic Motions FREE` (119 arquivos FBX: Idle, Fall, Hands, ObjectGrip etc.) e `Assets/Kevin Iglesias/Human Animations/Animations/Female/Work/Fishing` (9 FBX de pesca: Begin, Loop, Stop, Fighting, PullOut…), além de animações usadas pelo sistema de NPCs (`NpcSystemDemo`).
- A lista de clipes é um único `<select>` sem busca nem agrupamento, e cada clipe precisa ser **preparado** (prévia GLB) no Unity antes de aparecer pronto; hoje a preparação é por seleção de pasta única.
- Mesmo que a pasta apontasse para os pacotes, 100+ clipes num `<select>` seriam inutilizáveis.

## User Scenarios & Testing

### User Story 1 — Ver todas as animações dos pacotes (Priority: P1)

O autor abre o Template Editor (ou o Composer) e encontra **todas** as animações do projeto, agrupadas por pacote e categoria (ex.: "Kevin Iglesias · Basic Motions · Idle", "Kevin Iglesias · Human Animations · Fishing", "Projeto · Tools"), com busca por nome e filtros (loop/único, duração, compatível com o rig). Selecionar um clipe mostra a prévia no personagem.

**Why this priority**: Sem ver as animações disponíveis, não dá para montar templates e ações variados (e os moradores andando, sentando, trabalhando).

**Independent Test**: Com os dois pacotes do projeto, o catálogo lista todos os clipes humanoides (≥ 119 + 9 + 4); buscar "fishing" mostra os 9+ de pesca em grupos; escolher um clipe de um pacote mostra a prévia animada no Ivo.

**Acceptance Scenarios**:

1. **Given** várias pastas de animação configuradas, **When** o catálogo é gerado, **Then** todos os clipes das pastas aparecem, sem duplicar o mesmo clipe, cada um com pacote, caminho, duração, loop e estado (`ready`, `not-prepared`, `incompatible` com motivo).
2. **Given** mais de 100 clipes, **When** o autor abre o seletor, **Then** pode buscar, filtrar e navegar por grupo, e o clipe escolhido fica visível mesmo fora do filtro atual.
3. **Given** clipes `not-prepared`, **When** o autor pede "Preparar visíveis" ou "Preparar este", **Then** o Unity prepara em lote com progresso e cancelamento, sem diálogo por clipe, e os clipes passam a `ready`.
4. **Given** um clipe de rig incompatível com o personagem, **When** listado, **Then** aparece marcado como incompatível com o motivo e não pode ser usado, mas continua visível.

### User Story 2 — Escolher onde estão as animações (Priority: P1)

O autor configura **várias pastas** de animação (adicionar/remover/ativar) em vez de uma só, e os pacotes de terceiros do projeto vêm sugeridos por padrão.

**Why this priority**: É a causa direta de só aparecerem 4.

**Independent Test**: Adicionar `Assets/ThirdParty/Kevin Iglesias` e `Assets/Kevin Iglesias` às pastas de animação; o catálogo passa de 4 para todos os clipes dessas pastas, e remover uma pasta tira só os clipes dela.

**Acceptance Scenarios**:

1. **Given** as configurações atuais (uma pasta), **When** a feature é instalada, **Then** a pasta existente é preservada e as pastas dos pacotes do projeto são oferecidas como sugestão, sem mudar nada sem confirmação.
2. **Given** uma pasta removida ou inexistente, **When** o catálogo é lido, **Then** a falha aparece como diagnóstico da pasta e as demais continuam.

### User Story 3 — Usar qualquer clipe nos templates e nas ações (Priority: P2)

Qualquer clipe `ready` pode ser usado em templates (`.tooluse`) e em ações (Composer e MCP), com a mesma identidade estável (GUID + fileID) e a mesma regra de rig.

**Why this priority**: Fecha o uso real, mas só depende de a lista aparecer e de o clipe ser preparado.

**Independent Test**: Criar um template com um clipe de `Human Basic Motions` e uma ação que o use; salvar, reabrir, importar no Unity e executar em Play Mode.

**Acceptance Scenarios**:

1. **Given** um clipe de pacote, **When** usado em template e ação, **Then** salva, reabre, importa e toca no Unity como os clipes atuais.
2. **Given** um clipe com várias takes no mesmo FBX (ex.: `Idle01-Idle02`), **When** listado, **Then** cada take aparece como clipe separado com nome legível.

## Edge Cases

- Clipes duplicados entre pastas sobrepostas (mesmo GUID e fileID): aparecem uma vez.
- FBX sem clipe, com clipe de importador (`__preview__`) ou só de máscara/avatar: ignorados com contagem no diagnóstico.
- Pacote não humanoide ou com Avatar diferente: marcado incompatível, não removido.
- Preparação de centenas de clipes: lote com limite de concorrência, retomável e sem travar o Editor.
- Unity fechado: lista a última geração do catálogo com data; preparar exige o Unity.
- Nomes com `@` e espaços (`HumanF@Fishing01 - Begin`): nome de exibição limpo, id inalterado.

## Requirements

### Functional Requirements

- **FR-001**: Configuração de **várias pastas de animação** (lista com ativar/desativar), preservando a pasta atual como padrão e migrando as configurações antigas sem perda; a regra "pastas fixas" da spec 120 passa a valer só para modelos e props (animações viram lista configurável); API e UI usam o mesmo modelo.
- **FR-002**: O catálogo do Unity (`StudioProofSourceCatalog`) varre todas as pastas ativas (recursivo), expande cada FBX em seus clipes, dedupe por GUID+fileID e registra por clipe: pacote (pasta raiz configurada ou pasta de pacote detectada), grupo/categoria (a partir do caminho), nome de exibição limpo, duração, loop, estado e diagnóstico.
- **FR-003**: Estados do clipe: `ready`, `not-prepared`, `incompatible` (rig/Avatar/não humanoide) e `ignored`; incompatível e ignorado com motivo legível.
- **FR-004**: Seletor de clipes do Template Editor, do Composer e do MCP (`list_*`) com busca por nome, filtros (grupo, loop, duração, estado, compatibilidade) e paginação ou virtualização; o clipe selecionado permanece visível; ordenação estável.
- **FR-005**: Preparação em lote pela ponte existente: "Preparar visíveis", "Preparar este", progresso, cancelamento, um pedido por vez, sem diálogos, retomável; a prévia GLB continua gerada como hoje.
- **FR-006**: Sugestão de pastas dos pacotes do projeto (`ThirdParty/Kevin Iglesias/Human Basic Motions FREE`, `Kevin Iglesias/Human Animations`) na primeira abertura, sem aplicar sem confirmação.
- **FR-007**: Identidade, revisão e regras das ações e templates inalteradas (v1–v7): o clipe continua referenciado por GUID+fileID; nenhum template ou ação existente muda.
- **FR-008**: Desempenho: catálogo de 150+ clipes gerado em < 10 s depois do primeiro scan e seletor responsivo (< 100 ms para filtrar); sem carregar todas as prévias de uma vez.

### Key Entities

- **Pasta de animações**: caminho de `Assets` ativo/inativo, com diagnóstico próprio.
- **Clipe do catálogo**: item de animação com pacote, grupo, nome de exibição, duração, loop, estado e motivo.
- **Lote de preparação**: pedido de preparar um conjunto de clipes, com progresso e cancelamento.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Com as duas pastas de pacotes ativas, o Template Editor lista ≥ 131 clipes (118 + 9 + 4; hoje 4), mais os do pacote Quaternius `UAL1_Standard.fbx` quando a pasta estiver ativa, agrupados e pesquisáveis.
- **SC-002**: Um clipe de cada pacote é preparado, usado num template e numa ação e executado no Unity sem erro.
- **SC-003**: Buscar e filtrar 150 clipes responde em < 100 ms no navegador do check; preparar 20 clipes em lote conclui sem diálogo e é cancelável.
- **SC-004**: Templates e ações já salvos abrem e importam sem mudança de revisão.

## Assumptions

- Os pacotes de terceiros ficam em `Assets` (não são copiados para `_Project/Art`); a licença do pacote "FREE" e do pacote completo é responsabilidade do projeto.
- O Template Editor e o Composer usam o mesmo catálogo (`/api/tool-library` e `/api/source-catalog`); mudanças valem para os dois.
- A retargeting continua humanoide (Avatar), como hoje; animações de outro tipo de rig ficam `incompatible`.
- Esta spec não cria animações novas nem altera o importador de FBX do Unity.
