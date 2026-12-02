# Feature Specification: Interaction Point Editor 09A — perfil de slot da API à rotina

**Feature Branch**: `132-interaction-point-fundacao`

**Created**: 2026-12-02

**Status**: Draft — aguarda aprovação da spec antes de planejar tarefas e implementar

**Input**: Fase 09 do Freyja Studio ([proposta e revisão](../../docs/freyja-studio/INTERACTION_POINT_EDITOR_ARCHITECTURE_REVIEW.md), [roadmap](../../docs/freyja-studio/FREYJA_STUDIO_ROADMAP.md), prompts originais em [interaction-editor-prompts](../../docs/freyja-studio/interaction-editor-prompts/)). Etapa **09A** = prompt 09.1 + o risco principal do 09.4: um perfil de **um slot** vai da API do Studio ao jogo e é executado pela agenda real, antes de investir na interface. Depende da fase 08 (publicador `at_slot`, `StudioActionLibrary`, Smart Objects 085, Schedule Editor, 127–131 na `main`).

## Contexto verificado no código (resumo da revisão)

- O **publicador** gera `targetKind: object` e receita `find_target(capability, intent_target)`; o **Schedule Editor** filtra slots pelo ID da atividade e oferece `ObjectId`; na execução, `FindTargets` trata o alvo como **filtro de região**. IDs de objeto, região, atividade e capability coincidem no poço (`water_source_square`) e escondem o defeito; nos bancos (`npc_world_bench_west/east`, região `village_square`) e no cais (`pier_fishing` × região `pier`) divergem.
- O `SmartObject`/`InteractionSlot` já é o modelo de execução: slots com ID local, atividades, `ApproachPoint`, `PosePoint`, habilitação; dono, token e ocupação são transitórios; o registro exige `ObjectId` único e exclui duplicados (instanciar o mesmo prefab pode copiar o ID).
- Chegar ao approach só prova a aproximação: o alinhamento aplica `SetPositionAndRotation` se o root estiver dentro de 1,35 m, sem varrer obstáculos; o walker pode reprojetar o agente na retomada.

## User Scenarios & Testing

### User Story 1 — Perfil de um slot por API, salvo e reaberto (Priority: P1)

Uma pessoa ou agente cria, por API, um **perfil de interação** de um slot vinculado a um objeto interativo real (prefab) e a uma ação publicada, com ponto de aproximação e pose de uso em coordenadas locais ao objeto; lê, atualiza com revisão condicional, valida e exclui (bloqueada se referenciado).

**Independent Test**: Criar o perfil do banco, reabrir, conferir referências, unidades, orientação e identidade; conflito de revisão (412) e perfil inválido falham sem corrupção.

**Acceptance Scenarios**:
1. **Given** um perfil válido, **When** salvo e reaberto, **Then** mantém referências (prefab por GUID+fileID, ação por ID e revisão), `slotId` estável, ponto de aproximação e pose (posição e quaternion locais) e revisão.
2. **Given** referência ausente (prefab, ação), escala não suportada, slot incompleto ou capacidade incompatível, **When** validado/salvo, **Then** recusa com diagnóstico por campo e nada é gravado.
3. **Given** duas gravações na mesma revisão, **When** a segunda chega, **Then** recebe conflito 412 e o primeiro permanece intacto.
4. **Given** o perfil referenciado por uma aplicação no Unity, **When** se tenta excluir, **Then** a API bloqueia com a lista de dependências.

### User Story 2 — Aplicar no Unity com diff e sem efeitos colaterais (Priority: P1)

O autor vê um **dry-run** (diff dos `InteractionSlot` e pontos que serão criados/alterados) e **aplica** o perfil ao prefab/variante (ou ao componente de projeção) com Undo e rollback; reimportar o mesmo perfil não duplica pontos nem muda nada; overrides e slots legados são preservados.

**Independent Test**: Dry-run → apply → segundo apply com `noop`; editar o destino à mão entre o dry-run e o apply é detectado e recusado; falha injetada no meio restaura o estado anterior.

**Acceptance Scenarios**:
1. **Given** um perfil válido, **When** aplicado duas vezes, **Then** a segunda é `noop` e não há pontos duplicados.
2. **Given** edição manual do destino depois do dry-run, **When** se aplica, **Then** é recusado por conflito com o diff atualizado.
3. **Given** falha injetada durante a aplicação, **When** ocorre, **Then** o prefab/cena volta ao estado anterior (rollback) sem estado parcial.
4. **Given** instâncias com overrides, **When** aplicado, **Then** os overrides e os slots legados são preservados.

### User Story 3 — O NPC usa o slot na ilha pela agenda real (Priority: P1)

Pelo Schedule Editor **atual**, atribui-se a atividade publicada a um NPC; em Play Mode o NPC encontra a **instância** indicada (não só a região), reserva o slot, anda até a aproximação, alinha ao ponto de uso, executa a ação publicada, sai, libera e retoma a rotina.

**Independent Test**: Caso decisivo com `ObjectId` distinto de `RegionId` e atividade publicada distinta da capability (banco da ilha, dois bancos na mesma região): o NPC usa exatamente o banco escolhido; repetir com o perfil vindo da API. Regressões `sit`, `fish` e `collect_water` legados passam.

**Acceptance Scenarios**:
1. **Given** dois bancos na mesma região, **When** a agenda aponta para `npc_world_bench_east`, **Then** o NPC usa essa instância.
2. **Given** a ação cancelada, a rotina trocada ou o alvo desativado em qualquer fase, **When** ocorre, **Then** reserva, props e estado são liberados e a próxima rotina começa.
3. **Given** o ponto de uso a mais de 1,35 m do root, **When** o alinhamento falha, **Then** é diagnosticado (sem teleportar através de obstáculo).

## Edge Cases

- ID de objeto herdado por instância do mesmo prefab (duplicado): excluído do registro e diagnosticado.
- Prefab variante e hierarquia aninhada: suportados só com escala uniforme positiva; o resto é recusado com diagnóstico.
- Capability derivada da receita da ação divergente das atividades do slot: erro claro, sem fallback silencioso.
- Smart Object desativado durante o uso: reserva invalidada; limpeza idempotente (hipótese a confirmar em Play Mode).
- Obstáculo entre aproximação e pose; walker reprojetando o agente na retomada.
- Perfil criado com Unity fechado: pendente, sem efeito.

## Requirements

### Functional Requirements

- **FR-001**: **Perfil de interação** (schema v1): `id`, `name`, `object` (prefab/variante por GUID+fileID e caminho de exibição), `slots[]` com `slotId` imutável, `activityIds`, `action` (ID e revisão da ação publicada), `approach` e `use` (posição e quaternion **locais ao `SmartObject`**, frente +Z), `schemaVersion`, `revision`. Sem ocupação transitória.
- **FR-002**: Referencial: root de gameplay do NPC alinhado ao ponto de uso (não quadril/mesh); escala uniforme positiva; rejeição de escalas e hierarquias não suportadas; conversão Unity↔Three.js declarada e testada com instâncias transladadas e rotacionadas. Tolerâncias iniciais (posição 5 mm, rotação 1°) a calibrar e justificar.
- **FR-003**: API do Studio (a mesma que o MCP usará): listar, detalhar, criar, atualizar com `If-Match`, validar, exportar e excluir com bloqueio por dependências; escrita atômica e um escritor por raiz; sem banco novo.
- **FR-004**: Catálogo exporta, por objeto interativo, a geometria de preview e seu referencial local canônico (sem GLB no runtime); seleção estreita de objetos (banco, poço, cais), não toda a cena.
- **FR-005**: **Alvo tipado na agenda**: unificar a interpretação de alvo entre Schedule Editor e `FindTargets` pelo modelo existente — alvo `instância` (`ObjectId`) ou `região` — preservando as receitas regionais legadas; diagnósticos dizem qual dos dois é. O defeito de contrato (objeto × região) é corrigido com o menor ajuste.
- **FR-006**: Capability derivada da receita da ação publicada e validada contra `InteractionSlot.ActivityIds`; atividade publicada ≠ capability é suportada.
- **FR-007**: Aplicação no Unity: dry-run com diff, validação de referências/schema/capacidade/transformações, idempotência, Undo e rollback; destino explícito; rechecagem do documento e da revisão do destino entre diff e apply; sem importar GLB de preview como fonte de runtime; slots legados e overrides preservados.
- **FR-008**: Execução na ilha usa o resolvedor, as reservas e a NavMesh existentes; alinhamento sem varredura de obstáculos é diagnosticado; cancelamento, desativação, troca de rotina e falha de caminho liberam reserva, props e estado de forma idempotente e a próxima rotina começa.

### Key Entities

- **Perfil de interação**: documento de autoria com slots e pontos locais.
- **Projeção**: o `SmartObject`/`InteractionSlot` materializado a partir do perfil.
- **Alvo tipado**: instância (`ObjectId`) ou região na agenda.

## Success Criteria

- **SC-001**: Perfil do banco criado por API, aplicado duas vezes sem duplicação, e o NPC usa exatamente `npc_world_bench_east` entre dois bancos da mesma região, do alvo à liberação, retomando a caminhada.
- **SC-002**: Um teste que só passe quando ID e região coincidem **não** atende; o caso decisivo usa IDs distintos.
- **SC-003**: Conflito 412, perfil inválido, dry-run com edição externa e rollback com falha injetada têm teste automatizado.
- **SC-004**: Tolerâncias de ponto/rotação em duas instâncias (translação e rotação) dentro do acordado, com gates de escala, alinhamento e invalidação de reserva registrados.
- **SC-005**: Regressão: `sit`, `fish`, `collect_water`, Edit Mode, Play Mode e Node sem queda (baselines da `main`).

## Assumptions

- Editor visual, vários slots editáveis, preview de ocupação e MCP de perfis ficam nas specs 133 e 134.
- O banco da ilha é o caso decisivo; cais e poço entram como casos de regressão ou segundo caso conforme a revisão.
- O Schedule Editor Unity continua sendo o atribuidor (não migra para a web).
- Sem créditos Tripo, sem assets novos; assets de terceiros intactos.
