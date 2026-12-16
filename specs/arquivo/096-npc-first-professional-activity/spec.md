# Feature Specification: Primeira atividade profissional de NPC

**Feature Branch**: `096-npc-first-professional-activity`

**Created**: 2026-11-28

**Status**: Approved — implementation and validation complete; see report for coverage limits

**Input**: Anexo `.codex-attachments/.../freyja-npc-first-professional-activity.md` e pedido para provar a extensibilidade da infraestrutura de rotinas NPC.

## User Scenarios & Testing

### User Story 1 — Morador executa uma atividade profissional (Priority: P1)

Como desenvolvedor, quero cadastrar uma atividade profissional já prevista no catálogo e vê-la ser conduzida pela rotina real de um morador, para comprovar que a infraestrutura existente aceita novos comportamentos com pouca implementação específica.

**Why this priority**: A execução física guiada pela agenda é o principal critério de sucesso desta entrega.

**Independent Test**: Salvar uma janela de trabalho no Schedule Editor, iniciar a cena principal em Play Mode e observar o morador chegar ao destino compatível, executar o loop com a ferramenta, terminar a janela, limpar recursos e iniciar a próxima atividade.

**Acceptance Scenarios**:

1. **Given** um clip de trabalho real e um destino disponível, **When** a agenda inicia a atividade, **Then** o NPC reserva o ponto, navega até ele, alinha-se, equipa a ferramenta e executa o loop sem deslocamento indevido.
2. **Given** que o compromisso termina, **When** a próxima janela começa, **Then** o NPC encerra a animação, remove a ferramenta, libera sua reserva e inicia a atividade seguinte.
3. **Given** que a atividade está configurada, **When** o Schedule Editor e Debug Monitor são consultados, **Then** a atividade aparece como executável e o monitor apresenta intenção, execução, destino, reserva e animação observados.

### User Story 2 — Atividade reutilizável e resiliente (Priority: P2)

Como desenvolvedor, quero reutilizar a configuração em outro NPC compatível e interromper com segurança uma execução, para que a primeira atividade não dependa de um único personagem nem deixe recursos órfãos.

**Independent Test**: Executar a atividade em segundo Avatar compatível ou isoladamente; durante outra execução, cancelar ou desativar o NPC e confirmar limpeza. Verificar também disputa do destino ou falha de navegação.

**Acceptance Scenarios**:

1. **Given** outro NPC com Avatar e ponto de mão compatíveis, **When** recebe a mesma receita, **Then** executa o comportamento sem lógica específica de personagem.
2. **Given** cancelamento, desativação, falha ou destino ocupado, **When** a execução é interrompida ou não pode começar, **Then** prop e reserva são limpos conforme o ownership existente e a razão fica diagnosticável.

## Edge Cases

- O pacote gratuito pode exigir ação manual do proprietário da conta antes de aparecer em My Assets; nenhum download não autorizado ou credencial será usado.
- A atividade pode estar catalogada sem receita, o cais pode não expor slot adequado e o NPC pode não ter attachment de mão; cada requisito será comprovado antes de alegar executabilidade.
- Avatar incompatível, animação ausente, caminho inacessível, disputa de slot ou mudança de agenda não podem produzir falso sucesso, espera infinita ou prop/reserva residual.
- Se o clip não estiver disponível pelo fluxo oficial e não houver equivalente local adequado, a execução visual real fica bloqueada e não será substituída por idle como evidência.

## Requirements

### Functional Requirements

- **FR-001**: A entrega MUST implementar no máximo uma atividade profissional nova; preferir o ID existente `fish` se um clip real adequado e os requisitos do destino forem confirmados.
- **FR-002**: A atividade MUST usar as fontes canônicas de catálogo, receita e agenda e os sistemas existentes de resolução, execução, navegação, animação, Smart Objects, Schedule Editor e Debug Monitor.
- **FR-003**: A atividade MUST poder reservar e ocupar um ponto compatível, deslocar e alinhar o NPC, reproduzir um loop de trabalho com ferramenta visível na mão e terminar dentro da janela agendada.
- **FR-004**: Término, cancelamento, falha, timeout e desativação MUST limpar animação, ferramenta e reserva sob ownership da própria execução.
- **FR-005**: Schedule Editor MUST derivar a disponibilidade da configuração executável existente; Debug Monitor MUST mostrar os estados efetivamente observados.
- **FR-006**: Uma rotina salva de NPC ativo MUST demonstrar a atividade e uma atividade conhecida antes ou depois, sem alterar templates compartilhados ou protagonistas inadvertidamente.
- **FR-007**: Mudanças de código MUST limitar-se à extensão mínima requerida pelos contratos existentes; não adicionar framework de equipamento, IK, importador genérico, scheduler, inventário ou refatoração abrangente.
- **FR-008**: A origem, licença, caminho e compatibilidade real do clip e prop MUST ser registrados; não adquirir conteúdo pago nem usar créditos Tripo AI.
- **FR-009**: O relatório MUST separar evidência de inspeção, testes automatizados e Play Mode real, e classificar cada caso P01–P09 como aprovado, falhou, bloqueado ou não executado.
- **FR-010**: O resultado MUST incluir passos reproduzíveis pelo Schedule Editor/Debug Monitor e guia de 5–8 passos para cadastrar atividade semelhante.

### Key Entities

- **Atividade**: ID e tipo de destino no catálogo canônico, associada a uma receita de execução.
- **Receita**: sequência de operações existente que reserva, navega, alinha, anima, limpa e libera recursos.
- **Ponto de interação**: slot de Smart Object com abordagem navegável, pose e capability compatíveis.
- **Configuração de animação e ferramenta**: clip real ligado por binding semântico e prop alinhado a um attachment configurado no NPC.
- **Compromisso**: intervalo salvo no JSON canônico de um NPC ativo.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Um NPC ativo inicia a atividade pela agenda salva e completa um loop visível em Play Mode no cenário real.
- **SC-002**: Ao fim da janela, ferramenta é removida, reserva liberada e a próxima atividade começa sem reinício repetido do compromisso.
- **SC-003**: A mesma configuração pode ser aplicada a segundo NPC compatível sem código específico por personagem.
- **SC-004**: Schedule Editor e Debug Monitor identificam a atividade configurada e reportam os dados observados sem duplicar sistemas.
- **SC-005**: Código novo e limitações ficam registrados; a atividade usa o menor conjunto possível de mudanças além dos assets e dados de configuração.
- **SC-006**: Nenhum comportamento não executado em Unity Play Mode é apresentado como validado.

## Assumptions

- `fish` já está catalogado, mas é preciso confirmar seu suporte executável e o destino físico no checkout antes de fixar a escolha.
- O pacote Human Crafting Animations FREE será obtido apenas via Asset Store/My Assets autenticado; sem intervenção manual, pode ser necessário aguardar o proprietário.
- A cena principal, o NPC ativo, os IDs de destino e o horário da demonstração serão escolhidos após inspecionar os contratos e o estado real da Unity.
- Se a pesca for inviável devido ao clip ou destino, outra atividade só será escolhida se um clip real local ou importável e o destino correspondente forem comprovadamente mais simples; caso contrário, documentar o bloqueio.
