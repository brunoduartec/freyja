# Feature Specification: Interaction Point Editor 09B — editor visual e vários slots

**Feature Branch**: `133-interaction-point-editor-visual`

**Created**: 2026-12-02

**Status**: Draft revisado em 03/12/2026 com os aprendizados da 132 — aguarda a validação da 132 (T011/T012) e a aprovação desta spec. Nenhum plano, tarefa ou código foi iniciado.

**Input**: Etapa **09B** da fase 09 ([revisão](../../docs/freyja-studio/INTERACTION_POINT_EDITOR_ARCHITECTURE_REVIEW.md); prompts 09.2 + 09.3 + testes de concorrência do 09.4). Depende da [132](../132-interaction-point-fundacao/spec.md) aceita (API de perfis, aplicação no Unity e prova do slot na ilha). Reaproveita shell, câmera, gizmos, histórico e playback do Studio (Attachments Editor e Composer).

## Aprendizados da 132 que mudam esta spec

- **Orientação é o risco principal**: o NPC sentou invertido no banco (spec 137 só o contornou girando o modelo 180° e baixando as poses 0,5 m; o export do banco mostra `approach`/`pose` com quaternion `(0,1,0,~0)`). A 132 converte Unity↔Three por espelhamento do eixo Z, testado só matematicamente. **Esta spec precisa provar o espelhamento contra o GLB renderizado no Studio e contra o NPC no Unity**, com o banco como primeiro caso de aceite.
- **Editor mostra a orientação**: seta do ponto de uso, indicação de "frente do NPC" e alerta de autoria quando o `use` aponta para dentro do encosto/objeto (a mesma seta que o `SmartObjectEditor` já desenha no Unity).
- **Fluxo de aplicação já existe**: a 132 entrega perfil, API, importador com dry-run/noop/rollback e a ponte de pedido. A 133 usa essa API e a ponte; não cria outro caminho de gravação.
- **`action.revision` é o token texto** publicado pela receita; a UI mostra e compara esse token.
- **Catálogo**: `interactionObjects` traz banco e poço; o **cais é objeto só de cena, sem prefab**, e entra só se a spec aprovar ler a cena (senão, poço é o segundo caso).
- **Defeito aberto (FR-007/SC-004)**: desativar o objeto com o NPC já sentado deixa o animador com um ticket preso; isso foi proposto como tarefa à parte. O critério de "desativação em cada fase" da US3 só fecha depois dessa correção; sem ela, a US3 cobre cancelamento e troca de rotina, e a desativação em Loop/Exit fica registrada como limitação.

## User Scenarios & Testing

### User Story 1 — Posicionar visualmente aproximação e pose de um slot (Priority: P1)

No Studio, a pessoa seleciona um objeto interativo (banco, poço, cais), um personagem de referência compatível e uma ação publicada, e posiciona o **ponto de aproximação** e o **ponto de uso** (posição e seta de orientação) com gizmos de translação/rotação e campos numéricos, vendo objeto com pivô/eixos, piso, escala e o personagem alinhado ao ponto de uso, reproduzindo a ação completa (props e eventos) com play, pausa e scrub, sem editar JSON ou C#.

**Independent Test**: Criar o perfil do banco só pela interface, ajustar os dois pontos, reproduzir a ação, salvar, reabrir: valores e posição preservados; seek e play não movem os pontos nem duplicam props.

**Acceptance Scenarios**:
1. **Given** objeto, personagem e ação escolhidos, **When** os pontos são movidos por gizmo, teclado ou campos numéricos, **Then** o perfil muda no referencial local do objeto e o desfazer reverte um gesto.
2. **Given** a reprodução da ação, **When** o autor avança ou volta o tempo, **Then** os pontos não se deslocam e os props não duplicam; a pose inicial de alinhamento é distinta do deslocamento do clip/root motion.
3. **Given** troca do personagem de referência, **When** feita, **Then** o perfil não muda sozinho e aparece o alerta visual de proporção/aproximação (alerta de autoria, não colisão do Unity).
4. **Given** conflito de edição (412), **When** ocorre, **Then** o rascunho é mantido com mensagem clara; assets ausentes e incompatibilidades nunca são mascarados.

### User Story 2 — Vários slots independentes no mesmo objeto (Priority: P1)

Objetos como o banco têm vários slots: criar, selecionar, renomear, duplicar e excluir, com `slotId` imutável, cada um com aproximação, pose e ações compatíveis; todos aparecem no preview e o selecionado é editado.

**Independent Test**: O banco da ilha com dois assentos de poses distintas; duplicar um slot gera ID novo; renomear não altera referências; excluir um slot referenciado é bloqueado; duas ações compatíveis no mesmo objeto sem duplicar o asset; incompatibilidade com erro claro.

**Acceptance Scenarios**:
1. **Given** um banco com dois slots, **When** salvo e reaberto, **Then** API e preview mostram a mesma configuração e os IDs/referências se mantêm.
2. **Given** capacidade e restrições do Smart Object System, **When** o perfil é validado, **Then** a capacidade é derivada dos slots reserváveis, sem contagem duplicada divergente.
3. **Given** poses potencialmente sobrepostas, **When** o autor edita, **Then** aparece aviso geométrico de autoria (não teste de colisão).

### User Story 3 — Disputa e falhas no jogo com vários slots (Priority: P1)

No Unity, dois NPCs ocupam slots **distintos** do mesmo objeto ao mesmo tempo; dois NPCs não reservam o mesmo slot exclusivo; slot indisponível ou inacessível aciona o fallback/retry existente, com limite, sem deadlock; cancelamento, desativação e troca de rotina em cada fase liberam tudo.

**Acceptance Scenarios**:
1. **Given** dois NPCs na agenda para o mesmo banco, **When** ambos chegam, **Then** ocupam slots diferentes; um terceiro cai no fallback do sistema.
2. **Given** interrupção em Enter, Loop ou Exit, **When** ocorre, **Then** reserva, props e estado ficam limpos e a próxima rotina começa.
3. **Given** a paridade preview × captura, **When** se compara o mesmo frame de uma ação v5 (trecho/velocidade) e de uma v6/v7, **Then** estado, pose e props coincidem (divergência conhecida: a página de captura só aplica o ciclo na v4 e omite o timing).

## Edge Cases

- Slot sem ação, slot vazio/incompleto; exclusão referenciada; duplicação com `slotId` novo.
- Dois slots disputando o mesmo espaço físico: apenas aviso; sem regras automáticas de capacidade sem evidência do runtime.
- Overrides Unity de instância: preservados; a edição web de overrides fica fora (limitação declarada).
- Ação com `goto` (v6) ou vários props (v7): o preview usa a mesma preparação do Composer.
- Rascunho por slot e por campo com recuperação após erro 412.

## Requirements

### Functional Requirements

- **FR-001**: Módulo "Pontos de interação" integrado ao Studio (nova aba/workspace do shell existente), reusando catálogo, câmera, gizmo, histórico e playback/seek do Composer; sem segundo renderer.
- **FR-002**: Grupo de referência do objeto (pivô, eixos, piso, escala) e **anchor do NPC separado do rig animado**; gizmos de translação/rotação e campos numéricos no referencial local do objeto; órbita, zoom, enquadramento, reset, undo/redo e teclado/leitor de tela; o objeto de referência não se move por acidente.
- **FR-003**: Reprodução da ação completa no personagem alinhado ao ponto de uso (props e eventos), com a mesma preparação de timing/ciclo do Composer; seek/play preservam âncoras e não duplicam props.
- **FR-004**: Lista de slots (criar, selecionar, renomear, duplicar com ID novo, excluir com bloqueio por referências); ações compatíveis por slot; capacidade derivada do Smart Object System; validações de ID duplicado, ação incompatível, slot vazio, exclusão referenciada e sobreposição de poses como aviso.
- **FR-005**: Estados distintos na UI: rascunho, salvo, aplicado no Unity, comprovado no Unity; salvar/reabrir pela API com revisão otimista; rascunho preservado em conflito.
- **FR-006**: Captura e playback compartilham a mesma preparação de cena (corrigir a divergência de timing/ciclo da página de captura) com teste de paridade por versão (v5, v6, v7).
- **FR-007**: Unity: ocupação independente por slot e por NPC, fallback/retry com limite, limpeza idempotente em Enter/Loop/Exit, sem novo sistema de reserva.
- **FR-008**: Casos reais: banco (dois slots) e poço (prop) — ou cais — com evidência visual; passos e tempo de autoria comparados com o ajuste equivalente no Inspector.

### Key Entities

- **Slot**: ponto de interação com ID imutável, aproximação, pose e ações compatíveis.
- **Referência do objeto / anchor do NPC**: grupos de cena separados no preview.

## Success Criteria

- **SC-001**: O perfil do banco (dois slots) é criado, ajustado, reproduzido, salvo e reaberto sem editar arquivos; IDs e poses se mantêm.
- **SC-001b (orientação)**: O NPC de referência aparece no preview do Studio sentado com a mesma orientação que tem no Unity para o mesmo perfil, nos dois bancos (leste e oeste), e girar o `use` em 180° no editor muda o resultado no Unity de forma correspondente (captura pela câmera do jogo).
- **SC-002**: Seek, play e troca de personagem não movem âncoras nem duplicam props (teste automatizado).
- **SC-003**: Paridade playback × captura provada nas versões v5, v6 e v7 em frames idênticos.
- **SC-004**: Dois NPCs usam os dois slots do banco ao mesmo tempo; o terceiro usa o fallback; cancelamento e troca de rotina em cada fase não deixam resíduo. A desativação em Loop/Exit só entra neste critério depois da correção do defeito aberto; antes disso, fica registrada como limitação.
- **SC-005**: Registro de tempo e passos de autoria vs Inspector; regressões da `main` sem queda.

## Assumptions

- Edição web de overrides de instância, ocupação simultânea no navegador, simulação de colisão/NavMesh e regras globais ficam fora.
- A agenda continua sendo atribuída pelo Schedule Editor Unity.
