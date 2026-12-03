# Feature Specification: Interaction Point Editor 09C — autoria por MCP e rotinas da ilha

**Feature Branch**: `134-interaction-point-mcp-ilha`

**Created**: 2026-12-02

**Status**: Draft revisado em 03/12/2026 com os aprendizados da 132 e 133 — aguarda a validação manual da 133 e a aprovação desta spec. Nenhum plano, tarefa ou código foi iniciado.

**Input**: Etapa **09C** da fase 09 ([revisão](../../docs/freyja-studio/INTERACTION_POINT_EDITOR_ARCHITECTURE_REVIEW.md); prompts 09.5 + aceite final do 09.4). Depende da [133](../133-interaction-point-editor-visual/spec.md) aceita. Fecha a autoria por agentes sobre a mesma API da interface e aplica perfis em rotinas reais da ilha, com evidência de jogo. Absorve a antiga "etapa 10 · Action Runtime Integration" (retirada como etapa autônoma).

## Aprendizados da 132 e 133 que mudam esta spec

- **A API já existe**: `/api/interaction-profiles` (CRUD, validar, exportar, `apply-request`) e `GET /api/interaction-catalog` (ações publicadas e capacidades). O MCP só delega a elas; `mcp-server.mjs` já tem o padrão (`create_action`/`update_action` com `etag`, 412 como erro estruturado) a seguir.
- **Orientação não está provada**: a convenção de eixos (espelho em X) só será confirmada pela prova SC-001b da 133. Perfis criados por agente herdam o risco; a 134 não deve ser aceita antes dessa prova, e a captura MCP deve incluir a seta do `use` e a frente do NPC.
- **Perfil: `label` opcional por slot; `action.revision` é o token texto** publicado; capacidade é derivada dos slots.
- **Captura**: a preparação de cena agora é compartilhada (`action-scene-prep.js`), mas a paridade de pixels e as capturas v6/v7 não foram executadas; FR-003 deve fechá-las ou registrar o bloqueio.
- **Catálogo local** pode estar sem `interactionObjects` (reexportar pelo Unity) e o banco exporta visual de FBX sem GLB servível: o agente deve receber diagnóstico claro, nunca um preview mascarado.
- **Cais é objeto só de cena, sem prefab**: o segundo caso real é o poço, salvo se a 133 aprovar a leitura de cena.
- **Defeito aberto**: desativar o objeto com o NPC ocupando o slot (Loop/Exit) segue sem correção; FR-006 só cobre essa fase depois dela ou a registra como limitação.
- **Aplicação**: uma por vez (409), pendente se o Unity estiver fechado, recusada em Play Mode; o agente só pede, nunca importa.

## User Scenarios & Testing

### User Story 1 — Agente cria e revisa perfis pelo MCP (Priority: P1)

Pelo servidor MCP existente, um agente busca assets, ações e perfis, consulta contratos e revisões, **cria e edita perfis e slots**, valida, **captura imagens** do preview e exporta a configuração — sempre pela mesma API da interface (revisão, validação, erros por campo), sem gravação paralela de JSON e sem importar nada no Unity sozinho.

**Independent Test**: Um agente real cria o perfil do poço (ou do cais) por MCP, valida, captura um ângulo contextual identificado (revisão, geração, slot, instante) e o humano vê a alteração no Studio e pode revisar.

**Acceptance Scenarios**:
1. **Given** o catálogo, **When** o agente busca objetos, ações e perfis, **Then** recebe IDs, revisões e diagnósticos por campo, paginados.
2. **Given** um perfil criado por humano, **When** o agente o altera pela API, **Then** a edição aparece no Studio com a revisão nova; duas gravações simultâneas geram conflito 412 claro.
3. **Given** uma captura pedida, **When** concluída, **Then** o cliente MCP real abre a imagem com revisão, geração, slot e instante identificados.
4. **Given** a operação de importação no Unity, **When** pedida pelo agente, **Then** não é destrutiva e passa pelos controles Unity existentes (dry-run, pedido na ponte, Unity fora de Play Mode).

### User Story 2 — Dois perfis, um criado à mão e outro por agente, no mesmo pipeline do jogo (Priority: P1)

Um perfil criado manualmente e outro programaticamente passam pelo mesmo caminho de aplicação e execução no Unity com ação composta, props e agenda atual, com evidência de jogo em instâncias distintas.

**Acceptance Scenarios**:
1. **Given** os dois perfis, **When** aplicados e atribuídos pelo Schedule Editor a NPCs, **Then** executam do alvo à liberação com a ação publicada e retomam a rotina.
2. **Given** várias instâncias do mesmo prefab, competição por slot e alvo inacessível, **When** executam, **Then** reservas, props e estado ficam limpos e a disputa é segura.
3. **Given** a regressão da fase 09 (132 e 133) e dos legados, **When** rodada, **Then** passa ou os bloqueios ficam explícitos.

### User Story 3 — Catálogo útil de perfis da ilha e documentação (Priority: P2)

Um pequeno catálogo real de perfis (banco/descanso, poço/trabalho, cais/pesca ou equivalentes) usando Action Composer, attachments e a agenda atual; documentação de autoria manual e programática, exemplos mínimos, troubleshooting e rollback; medição de passos e tempo de autoria.

## Edge Cases

- Cliente MCP sem suporte a imagem: caminho existente ou entrega mínima justificada; sem renderer novo.
- Autoimportação destrutiva: proibida; só o fluxo Unity existente.
- Perfil criado por agente referenciando ação obsoleta (131 resolve o caso compatível) ou ausente: erro por campo.
- Terceiro caso de produção só entra se o pipeline já o atender.

## Requirements

### Functional Requirements

- **FR-001**: Ferramentas MCP **somente** para o que falta: buscar objetos/ações/perfis, consultar contrato e revisões, criar/editar perfil e slots, validar, capturar imagem contextual (e um detalhe só quando necessário), exportar; nomes e convenções reais do servidor; delegam à API (sem escrita paralela), preservam revisão, validação, permissões locais e mensagens de erro.
- **FR-002**: Sem acesso amplo ao filesystem, sem execução arbitrária, sem portas públicas nem serviços externos; importação no Unity só pelos controles existentes.
- **FR-003**: Captura MCP usa a **mesma preparação de cena** do editor (133) e identifica revisão, geração, slot e instante; PNG aberto no cliente real.
- **FR-004**: Dois fluxos completos com evidência real (humano cria → agente revisa pela API → Studio mostra; agente cria por MCP → preview → humano revisa → aplica → executa no Unity); edição simultânea e conflito de versão testados.
- **FR-005**: Catálogo real mínimo (banco, poço, cais ou equivalentes) com ações do Composer, attachments e a agenda atual; assets ausentes e diferenças de proporção registrados; sem dependência de LLM no runtime.
- **FR-006**: Validação em jogo: transições, múltiplas instâncias, competição por slot, acessibilidade, liberação de reservas; relatório de regressão consolidando 132–134.
- **FR-007**: Medição de passos/tempo de autoria de um perfil simples (MCP e interface vs Inspector), chamadas, retrabalho e tokens quando o cliente expuser; limitações de fidelidade do preview.
- **FR-008**: Documentação de autoria manual e programática, exemplos mínimos, troubleshooting e rollback; roadmap e estado real da antiga etapa 10 atualizados; próximo foco proposto (distribuir atividades aos moradores pela agenda atual e observar o ciclo do dia).

## Success Criteria

- **SC-001**: Um agente real cria ou edita um perfil por MCP, valida e obtém evidência visual; as mudanças aparecem no Studio e são revisáveis.
- **SC-002**: Um perfil manual e outro programático passam pelo mesmo pipeline de aplicação e execução, com evidência de jogo.
- **SC-003**: Testes de concorrência, integridade, referências, reservas e regressão passam ou têm bloqueios explícitos.
- **SC-004**: Documentação descreve limites, procedimentos e próxima etapa a partir do estado entregue; se a execução real não puder ser feita, os testes pendentes são listados e a feature **não** é marcada como concluída.

## Assumptions

- Agentes novos e reconfiguração da banca ficam fora; automação ilimitada e geração de assets por IA também.
- O Schedule Editor Unity continua atribuindo as atividades.
