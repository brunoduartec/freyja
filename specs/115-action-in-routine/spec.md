# Feature Specification: Ação do Studio na rotina do NPC

**Feature Branch**: `115-action-in-routine`

**Created**: 2026-12-01

**Status**: Draft — planejada; implementação aguarda autorização explícita do usuário

**Input**: Prompt 08.5 (Unity Runtime Integration); rascunho AC-2 em `specs/backlog/action-composer/02-acao-na-rotina/spec.md`. Depende da 114.

## User Scenarios & Testing

### User Story 1 — Publicar uma ação como atividade (Priority: P1)

O autor importa uma ação no Unity e a publica como atividade de agenda: escolhe um ID de atividade, o tipo de alvo e um dos dois modelos de receita (no local ou em slot reservado). A atividade aparece no catálogo que o Schedule Editor já usa, sem migrar o editor nem escrever C# para a ação.

**Why this priority**: Hoje a ação só roda por fixture de teste. Sem entrar no catálogo de atividades, o Studio não produz conteúdo de jogo.

**Independent Test**: Importar uma ação v4, publicar como `studio_<nome>`, abrir o Schedule Editor e ver a atividade disponível e válida; publicar de novo a mesma revisão e confirmar nenhuma alteração; publicar uma revisão nova e ver o diff antes de aplicar.

**Acceptance Scenarios**:

1. **Given** uma ação importada válida, **When** o autor publica, **Then** `activities.json` e `recipes.json` ganham uma atividade e uma receita que referenciam a ação por ID estável, e o Schedule Editor as reconhece como válidas.
2. **Given** a mesma revisão publicada, **When** publica de novo, **Then** nada muda (idempotente).
3. **Given** ID de atividade já usado por outra atividade, ação ausente, referência inválida ou receita que o loader recusa, **When** publica, **Then** nada é gravado e o diagnóstico aponta a causa; há instrução de rollback.
4. **Given** uma revisão nova da ação, **When** republicada, **Then** o autor vê o diff e confirma; edição manual na receita gerada é detectada e exige reconciliação.

### User Story 2 — O NPC executa a ação pela rotina (Priority: P1)

O autor atribui a atividade publicada a um NPC no Schedule Editor. Em Play Mode, o NPC navega pelo sistema existente, executa a ação (entrada, iterações, saída pelo fim da agenda) e segue para a próxima atividade.

**Why this priority**: É a prova de ponta a ponta Studio → Unity → NPC do roadmap.

**Independent Test**: Em cena de teste com dois NPCs humanoides compatíveis (ex.: Ivo e Bento), atribuir uma atividade sequencial e outra com loop e prop; acelerar o relógio; observar execução, transição e limpeza; repetir com troca de rotina no meio, desativação e destruição do NPC.

**Acceptance Scenarios**:

1. **Given** uma atividade publicada atribuída na agenda, **When** o bloco começa, **Then** o NPC executa a ação sem classe C# específica e conclui pela agenda.
2. **Given** dois NPCs executando a mesma ação ao mesmo tempo, **When** ambos rodam, **Then** não compartilham estado, prop ou grafo.
3. **Given** troca de rotina, falha, desativação ou destruição durante a ação, **When** ocorre, **Then** prop, reserva e Animator ficam limpos de forma idempotente.
4. **Given** as atividades legadas (água, pesca, sentar), **When** executadas na mesma cena, **Then** mantêm o comportamento.

### User Story 3 — Comparar preview e Unity (Priority: P2)

O autor gera um relatório que compara, em instantes correspondentes, a pose da mão e a posição do prop no preview e no Unity, com tolerâncias definidas antes do teste e capturas lado a lado.

**Why this priority**: O preview é aproximação; sem medir a diferença, o autor não sabe quando confiar nele.

**Independent Test**: Para a ação com prop, amostrar início, meio de cada fase, fronteiras e uma iteração intermediária nos dois lados e comparar com as tolerâncias da R1 (5 mm / 1° / 1%).

**Acceptance Scenarios**:

1. **Given** a ação e os instantes, **When** o relatório roda, **Then** registra valores, pior instante e capturas; divergências acima da tolerância ficam marcadas, não escondidas.

## Edge Cases

- Ação removida ou renomeada depois de publicada; atividade publicada sem a ação no NPC.
- NPC sem Avatar humanoide válido; NPC humanoide com rig diferente do de autoria (Ivo).
- Atividade em slot sem objeto/slot compatível na cena.
- Duas publicações concorrentes da mesma ação; edição manual de `recipes.json` entre publicações.
- Bloco de agenda mais curto que a entrada + uma iteração + saída.
- Destruição do NPC durante a saída.

## Requirements

### Functional Requirements

- **FR-001**: Publicar cria/atualiza uma atividade e uma receita a partir de dois modelos (`in_place`, `at_slot`), referenciando a ação por `studio:<actionId>` e `until: "schedule_end"` quando a ação é `until_stop`.
- **FR-002**: Publicação é validada pelo mesmo loader de atividades/receitas do jogo antes de gravar; falha não grava nada; gravação é atômica e idempotente.
- **FR-003**: Os NPCs encontram ações publicadas por uma biblioteca única de ações Studio, sem precisar listar a ação em cada NPC manualmente.
- **FR-004**: O Schedule Editor existente lista e valida a atividade publicada sem mudanças de fluxo.
- **FR-005**: Execução usa assets originais (nunca GLB de preview), estado por NPC, e reaproveita navegação, reserva e alinhamento existentes.
- **FR-006**: Qualquer NPC com Avatar humanoide válido pode executar a ação (clips Humanoid são retargetados, como nos templates da 120); NPC sem Avatar humanoide falha a atividade com motivo estável (`studio_action_not_humanoid`), sem tocar o Animator. Rig diferente do de autoria só gera aviso no log.
- **FR-007**: Edição manual da receita gerada é detectada por hash e exige reconciliação na próxima publicação.
- **FR-008**: O relatório de equivalência registra tolerâncias definidas antes, valores medidos, pior instante e capturas.
- **FR-009**: Evidência de Edit Mode, Play Mode com dois NPCs, legado e Player; bloqueios declarados.

### Key Entities

- **Atividade publicada**: entrada de catálogo + receita gerada, com origem (ação, revisão, modelo, hash).
- **Biblioteca de ações Studio**: asset único com as ações importadas disponíveis para os NPCs.
- **Relatório de equivalência**: amostras pareadas preview/Unity por instante.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Uma ação criada no Studio é importada e publicada 2× sem duplicação e executada por rotina em Play Mode.
- **SC-002**: Um caso sequencial e um com loop e prop executados por dois NPCs simultâneos sem resíduos.
- **SC-003**: Interrupção em cada fase durante rotina não deixa props, locks ou estado de animação; legados passam.
- **SC-004**: Relatório de equivalência com valores e capturas; bloqueios declarados, não tratados como sucesso.

## Assumptions

- Casos reais escolhidos na implementação conforme assets presentes: coletar água (pegar/segurar/soltar) e um loop com prop (varrer se houver vassoura e clip; senão substituto presente, registrado). Pesca real e deslocamento fonte→casa não são declarados prontos.
- A atividade legada `collect_water` continua existindo; a publicada usa ID próprio.
- Interaction Point Editor e migração do Schedule Editor ficam fora (backlog da 116).
- Os templates `.tooluse` da 120 (um clip + um prop) são um caminho separado e continuam fora das rotinas; publicá-los como atividade pode reutilizar esta infraestrutura numa spec futura.
- Após a 124, o Composer de ações fica em `/avancado` no Studio.
