# Feature Specification: Fundação de ações e prova vertical

**Feature Branch**: `106-action-foundation`
**Created**: 2026-11-29
**Status**: Implementação autorizada e em andamento
**Input**: Primeira vertical do Action Composer: autoria programática, importação e execução de uma ação com um clip real.

## User Scenarios & Testing

### User Story 1 — Criar e recuperar uma ação (Priority: P1)

Pessoa ou agente cria uma ação com uma animação disponível, altera, reabre e entrega uma revisão identificada ao Unity pela interface programática local.

**Why this priority**: Uma definição confiável é a base compartilhada para autoria humana e por agentes.

**Independent Test**: Em raiz isolada, criar, ler, alterar, reabrir após reinício e exportar; rejeitar uma revisão antiga e referência inválida sem alterar o documento.

**Acceptance Scenarios**:

1. **Given** uma animação compatível identificada no catálogo, **When** o autor cria e consulta uma ação com um segmento, **Then** recebe identidade estável, versão e revisão, preservadas após reinício.
2. **Given** uma definição alterada por outro cliente, **When** tenta salvar ou exportar com revisão antiga, **Then** recebe conflito e a definição atual permanece intacta.
3. **Given** uma animação ausente, incompatível ou catálogo obsoleto, **When** valida ou grava a ação, **Then** recebe diagnóstico e não há escrita parcial.

### User Story 2 — Aplicar e executar no jogo (Priority: P1)

O autor importa a revisão escolhida e executa um clip original num NPC de teste. A ação pode ser interrompida sem prender a animação ou afetar comportamentos existentes.

**Why this priority**: O contrato precisa chegar ao runtime antes do investimento em composição visual.

**Independent Test**: Com uma definição válida criada, importar em destino de teste, executar e cancelar durante o clip em Play Mode, verificar restauração e atividade legada, e comprovar resolução de referência fora de APIs exclusivas do Editor.

**Acceptance Scenarios**:

1. **Given** uma revisão válida, **When** o autor importa para um destino compatível, **Then** vê o destino e diff, confirma e pode reaplicar a mesma revisão sem duplicação.
2. **Given** a ação importada em NPC compatível, **When** iniciada em Play Mode, **Then** a animação é reproduzida sem classe exclusiva da ação.
3. **Given** a ação em execução, **When** é cancelada ou concluída, **Then** o controle de animação é restaurado e não restam recursos da execução.
4. **Given** referência ausente ou destino incompatível, **When** tenta importar, **Then** recebe o motivo e o destino permanece inalterado.

### Edge Cases

- Dois clientes criam o mesmo ID ou gravam a mesma revisão: somente uma escrita vence.
- Asset movido com identidade preservada continua resolvível; removido ou recriado com outra identidade gera diagnóstico, sem remapeamento silencioso.
- Catálogo muda entre validação, gravação, exportação e importação: revalidar nas fronteiras e preservar estado anterior em falha.
- Schema, campos ou capacidades não suportadas são rejeitados sem perda silenciosa.
- Cancelamento antes, durante ou após execução e desativação do NPC têm limpeza idempotente; falhas são relatadas.
- Edição externa de destino ou interrupção de escrita/importação não produzem sucesso falso ou alteração parcial.

## Requirements

### Functional Requirements

- **FR-001**: Criar, consultar, alterar, validar e exportar ação pela interface programática comum, com ID estável, nome, versão e revisão.
- **FR-002**: A definição inicial contém exatamente um segmento com ID estável, referência à animação original e rig compatível, tempo em segundos, playback normal e término definido; nomes não são identidade.
- **FR-003**: Separar documento, projeção importada e estado mutável por NPC. Documentar como futuras instâncias de prop e eventos se relacionariam a segmentos, sem aceitá-los nesta entrega.
- **FR-004**: Gravação exige revisão atual; criação duplicada, entrada inválida e concorrência são rejeitadas sem perda da revisão salva. Dados persistem após reinício e podem ser versionados.
- **FR-005**: Validar versão/schema, referências, rig e geração; exportação exige revisão atual e revalidação.
- **FR-006**: Importar assets originais com destino e diff antes de confirmar; reimportação é idempotente e falhas ou mudanças externas não deixam aplicação parcial. Registrar origem e revisão aplicadas.
- **FR-007**: Executar o clip importado em NPC compatível sem classe exclusiva para aquela ação; agenda, movimentação e recursos continuam sob autoridade do jogo.
- **FR-008**: Conclusão, cancelamento, falha e desativação limpam recursos e restauram controle de animação; erro de limpeza não é mascarado como sucesso.
- **FR-009**: Demonstrar resolução de referência em Player ou teste específico fora do Editor, sem dependência de API exclusiva do Editor e sem importar GLB de preview como asset do jogo.
- **FR-010**: Preservar comportamentos e encaixes existentes. Prop não é exigido nesta prova; caso demonstrado, registrar cobertura e limpeza separadamente.
- **FR-011**: Documentar contrato, exemplos válidos/inválidos, procedimentos, resultados e bloqueios. Indisponibilidade de Unity ou Player bloqueia seu aceite.

### Key Entities

- **Definição de ação**: ID, versão, nome, revisão e um segmento; sem estado de execução.
- **Segmento**: ID estável, referência à animação original e rig, duração e regra temporal.
- **Projeção importada**: representação para o jogo com origem, revisão e assets originais resolvidos.
- **Execução**: instância transitória por NPC com estado e recursos próprios.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Uma ação é criada, alterada, reaberta após reinício e exportada com a mesma identidade; duas gravações concorrentes da mesma revisão produzem uma única vencedora.
- **SC-002**: Em todos os testes de revisão antiga, referência inválida, schema incompatível e importação incompatível, a última definição e o destino permanecem intactos.
- **SC-003**: A ação criada pela interface programática é importada duas vezes sem duplicação, reproduz o clip real em Play Mode e retorna ao controle anterior após conclusão e cancelamento.
- **SC-004**: Uma atividade legada continua executável após a prova; a referência do clip original funciona em Player ou teste específico fora do Editor com evidência identificável.
- **SC-005**: O relatório distingue resultados executados, falhas e bloqueios; o gate só passa quando SC-001 a SC-004 forem comprovados.

## Assumptions

- O usuário autorizou a implementação de todas as tarefas e a integração à main após validação.
- Existe ao menos um rig Humanoid e clip compatível com origem e direitos identificáveis; a implementação seleciona a amostra e registra fallback.
- Fora do escopo: timeline, múltiplos clips, props obrigatórios, eventos executáveis, fases, novos editores, MCP específico de ações e migração de rotinas.
- Pendências das entregas 104 e 105 são avaliadas pelo impacto concreto, sem supor conclusão nem bloqueio automático. As entregas posteriores continuam sujeitas à avaliação do usuário.
