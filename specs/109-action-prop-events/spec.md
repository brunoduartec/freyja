# Feature Specification: Prop e eventos na ação

**Feature Branch**: `109-action-prop-events`

**Created**: 2026-11-30

**Status**: Approved for planning — implementação aguarda aprovação posterior

**Input**: Próxima vertical proposta no roadmap do Action Composer: 08.3–08.4, um prop, eventos attach/detach e ciclo mínimo de conclusão/cancelamento.

## User Scenarios & Testing

### User Story 1 — Definir um prop e seus eventos (Priority: P1)

O autor associa no máximo um prop compatível a uma ação e marca quando ele é preso e solto durante a sequência. Ao reabrir a ação, encontra o mesmo prop, os mesmos eventos e os mesmos tempos ligados aos segmentos originais.

**Why this priority**: A composição atual descreve animação, mas não consegue representar uma interação visual mínima com ferramenta ou objeto. Um prop, com eventos limitados e identificáveis, testa esse valor sem introduzir um sistema genérico de efeitos.

**Independent Test**: Depois de concluída e aceita a sequência 08.2, criar uma ação com um prop, definir attach e detach em segmentos/tempos válidos, salvar, reabrir e comparar identidade, ordem e âncoras dos eventos; confirmar que um segundo prop ou uma transição inválida é rejeitada sem substituir a última revisão válida.

**Acceptance Scenarios**:

1. **Given** uma sequência válida e um prop compatível com seu rig, **When** o autor associa o prop e define attach/detach, **Then** a ação reaberta conserva a identidade do prop e cada evento mantém sua identidade e seu tempo local no segmento escolhido.
2. **Given** uma ação que já tem uma instância de prop, **When** o autor tenta associar outra instância, **Then** a ação permanece inalterada e explica que esta vertical aceita no máximo um prop.
3. **Given** uma referência obsoleta, um evento fora da duração, IDs repetidos, attach duplicado ou detach sem attach anterior, **When** o autor valida ou salva, **Then** recebe diagnóstico e a última revisão válida permanece intacta.
4. **Given** um autor humano ou cliente programático, **When** ambos leem ou atualizam a mesma ação, **Then** usam a mesma definição, regras de validação e revisão.

### User Story 2 — Revisar o estado do prop no preview (Priority: P1)

O autor reproduz ou busca pela sequência e vê o prop anexado somente no intervalo definido pelos eventos. Buscar para frente, para trás ou diretamente para um instante reconstrói o estado do mesmo modo, sem disparar efeitos no jogo.

**Why this priority**: Um marcador de evento só é confiável se o autor puder verificar seu efeito na sequência e repetir uma busca sem depender de histórico implícito de reprodução.

**Independent Test**: Com uma ação válida, comparar estado do prop antes do attach, no instante do attach, entre eventos, no instante do detach e nos limites dos segmentos; buscar pelos mesmos tempos em ordens diferentes e confirmar o mesmo segmento, tempo local e estado visual.

**Acceptance Scenarios**:

1. **Given** eventos attach e detach ordenados, **When** a reprodução cruza cada evento, **Then** o preview atualiza a visibilidade/vínculo do prop no instante definido e não cria cópias.
2. **Given** qualquer instante da sequência, **When** o autor busca diretamente para ele ou chega a ele reproduzindo, **Then** o preview reconstrói o mesmo estado de attach/detach.
3. **Given** um evento no fim de um segmento e outro evento no início do segmento seguinte, **When** ambos coincidem no tempo global, **Then** o resultado segue a ordem determinística definida para a fronteira; transições conflitantes para a mesma instância são rejeitadas.
4. **Given** uma ação sem prop, **When** o autor abre ou reproduz o preview, **Then** o comportamento de animação da etapa 08.2 permanece inalterado.

### User Story 3 — Executar e encerrar a interação no Unity (Priority: P1)

O jogo executa a ação com o prop em uma única operação por NPC. Eventos autorizados controlam attach/detach; conclusão normal, interrupção, falha ou desativação liberam o estado transitório sem deixar prop, reserva ou controle de animação presos.

**Why this priority**: Preview isolado não prova posse do Animator, do prop ou da reserva real. A vertical só é utilizável quando a mesma definição executa e encerra corretamente no jogo.

**Independent Test**: Após validar os pré-requisitos, importar uma ação com um prop e eventos, executá-la em um NPC de teste e observar attach/detach; repetir em conclusão normal, `schedule_end`, interrupção durante o período anexado, falha e desativação; confirmar limpeza e regressão de uma atividade legada.

**Acceptance Scenarios**:

1. **Given** uma ação importada, referências válidas e um NPC compatível, **When** a ação começa, **Then** a instância do prop pertence àquela execução/NPC e só muda de estado nos eventos definidos.
2. **Given** que o jogo encerra a agenda normalmente por `schedule_end`, **When** o ciclo mínimo da ação termina, **Then** o prop é liberado e o controle anterior do Animator é restaurado.
3. **Given** interrupção ou cancelamento antes do término normal, **When** a operação é abortada, **Then** a limpeza ocorre imediatamente, sem aguardar uma fase ou temporizador de saída.
4. **Given** falha de evento, cancelamento repetido ou desativação do NPC, **When** a operação termina, **Then** não restam instância duplicada, reserva, grafo ou estado de Animator pertencente à ação.
5. **Given** uma execução de ação ou atividade legada sem prop, **When** ela é iniciada depois da nova ação, **Then** preserva seu comportamento e não compartilha estado transitório com a nova instância.

## Edge Cases

- 08.2 ainda não foi implementada: sequência, IDs e relógio global não estão disponíveis como base executável.
- O prop foi removido, mudou de identidade ou deixou de ser compatível com o rig/catálogo da ação.
- Attach e detach estão fora da duração do segmento, duplicados ou em ordem inválida.
- Um evento ocorre exatamente em zero, na fronteira entre segmentos ou no fim total da sequência.
- Um evento é repetido, falha parcialmente ou ocorre junto de cancelamento/desativação.
- Duas execuções de NPC usam o mesmo asset-fonte; instâncias, estado e reservas não podem ser compartilhados.
- A ação é encerrada normalmente pelo scheduler antes de um detach explícito, ou é interrompida em qualquer instante.
- O Unity não consegue resolver uma referência original no Editor ou incluir o prop usado pela ação no Player.

## Requirements

### Functional Requirements

- **FR-001**: Uma ação pode associar zero ou uma instância identificável de prop; não pode conter duas instâncias nesta vertical.
- **FR-002**: Quando há um prop associado, o autor pode definir eventos tipados `attach` e `detach`, com IDs estáveis e âncoras de tempo local a um segmento da sequência.
- **FR-003**: Eventos conservam identidade e âncoras quando segmentos são reordenados; uma referência de segmento removida ou substituída é rejeitada ou explicitamente corrigida antes de salvar.
- **FR-004**: Validação rejeita transição inválida, evento fora da duração, referência incompatível/obsoleta, ID duplicado e conflito de eventos na mesma âncora; uma tentativa inválida não altera a última revisão válida.
- **FR-005**: Interface e cliente programático usam a mesma definição persistida, validação e controle de revisão para prop e eventos.
- **FR-006**: Preview aplica visualmente o estado derivado dos eventos ao reproduzir e ao buscar em qualquer direção, sem executar efeitos reais do jogo.
- **FR-007**: Eventos em limites de segmentos têm resultado determinístico e compatível com a regra temporal já aprovada em 08.2.
- **FR-008**: Importação e execução usam as referências originais do prop e do rig; o runtime não depende de caminhos locais ou da identidade do preview.
- **FR-009**: O prop e os recursos de animação pertencem a uma única execução/NPC; repetição de execução não duplica instâncias nem compartilha estado transitório.
- **FR-010**: Conclusão normal, `schedule_end`, cancelamento/interrupção, falha e desativação limpam prop, reserva e propriedade de Animator da ação e restauram o controle anterior.
- **FR-011**: Cancelamento/interrupção encerra imediatamente, sem aguardar saída gradual ou outro relógio; conclusão normal respeita o encerramento da agenda já controlado pelo jogo.
- **FR-012**: Ações da 106, sequências da 08.2 e atividades existentes sem prop continuam legíveis e executáveis.
- **FR-013**: A capacidade de ciclo é limitada ao término normal e ao cancelamento imediato; fases configuráveis, saída segura com prazo, múltiplos props e transferência entre NPCs não são alegados como suportados.
- **FR-014**: A entrega registra evidência de preview, fronteiras, Play Mode, falha/limpeza, atividade legada e inclusão/resolução do prop no Player, ou identifica explicitamente cada prova bloqueada.

### Key Entities

- **Instância de prop**: vínculo identificável entre uma ação e um asset original, com âncora e ajuste de encaixe necessários à exibição.
- **Evento de ação**: transição tipada attach/detach associada à instância de prop, a um segmento e a um tempo local.
- **Estado visual derivado**: estado anexado/desanexado reconstruído a partir da sequência e dos eventos até um instante determinado.
- **Execução**: instância transitória da ação para um NPC, dona do prop e dos recursos de animação até conclusão ou cancelamento.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Uma ação salva e reaberta preserva 100% das identidades do prop/eventos e suas âncoras; ações com dois props ou evento inválido são recusadas sem mudar a revisão salva.
- **SC-002**: Para todos os instantes de teste — antes, no evento, entre eventos, nas fronteiras e no fim — reprodução e busca em ordens diferentes produzem o mesmo estado do prop.
- **SC-003**: Em Play Mode, conclusão normal, `schedule_end`, cancelamento, falha e desativação não deixam prop, reserva, grafo ou propriedade de Animator da ação ativos.
- **SC-004**: Duas execuções simultâneas no mesmo tipo de NPC mantêm instâncias e estados independentes; uma atividade legada continua funcionando depois de cada execução.
- **SC-005**: O Player valida as referências dos assets originais usados e não precisa do preview local para executar a ação.

## Assumptions

- A vertical corresponde a C no roadmap: um prop e attach/detach tipados, reconstrução determinística no preview e ciclo mínimo de conclusão/cancelamento.
- A spec 107/08.2 precisa estar implementada e aceita antes de planejar/implementar esta vertical; ela fornece sequência ordenada, relógio global e regra de fronteira.
- A fundação 106 continua sendo fonte para ação, referência original, API/importação e execução de um clip. A entrega 108 tem commit de implementação na branch própria, mas seus aceites T019/T020 permanecem pendentes; esta spec não a declara concluída.
- O autor escolhe um prop por ação e define um attach e um detach dentro da sequência; se o caso exigir mais ciclos, isso será revisto antes do plano.
- O vínculo usa referências e configuração de encaixe compatíveis com o sistema existente do Studio; não cria um formato paralelo de prop.
- A agenda, os alvos, as reservas e os efeitos de gameplay continuam sob autoridade do jogo. O preview nunca executa efeitos reais.
- `schedule_end` representa conclusão normal da agenda; interrupções em outras fases encerram a operação de imediato.
- Drag-and-drop, múltiplos props, transferência entre personagens, efeitos arbitrários, contagem geral, fases configuráveis e saída segura com duração ficam adiados, não declarados como cumpridos.
