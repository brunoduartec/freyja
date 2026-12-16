# Feature Specification: Sequência simples de ações

**Feature Branch**: `107-action-sequence-authoring`

**Created**: 2026-11-30

**Status**: Approved for planning — implementação aguarda aprovação posterior

**Input**: Próxima vertical do Action Composer definida no roadmap: 08.2, sequência simples de clips e autoria por lista.

## User Scenarios & Testing

### User Story 1 — Compor e ordenar clips (Priority: P1)

O autor escolhe clips compatíveis para formar uma ação em sequência, organiza a ordem numa lista acessível e salva a definição. Ao reabrir, vê os mesmos clips, ordem e identidade de cada segmento.

**Why this priority**: A composição de mais de um clip é o valor central da vertical 08.2 e expande a ação de um único segmento entregue na 106.

**Independent Test**: Com um catálogo que contém ao menos três clips compatíveis, criar uma ação com três segmentos, reordená-los, salvar, reiniciar o serviço, reabrir e comparar ordem, identidade e duração.

**Acceptance Scenarios**:

1. **Given** um catálogo com clips compatíveis com o mesmo rig, **When** o autor adiciona até três clips à lista, **Then** cada segmento aparece uma vez, na ordem escolhida, com duração e compatibilidade identificáveis.
2. **Given** uma sequência salva, **When** o autor move um segmento para outra posição e salva, **Then** a nova ordem persiste e os IDs estáveis dos segmentos continuam associados aos respectivos clips.
3. **Given** clip incompatível, referência inválida ou limite de segmentos excedido, **When** o autor tenta adicionar ou salvar, **Then** recebe diagnóstico e a última revisão válida permanece intacta.
4. **Given** que outro cliente salvou uma revisão mais nova, **When** o autor tenta salvar a sua revisão antiga, **Then** o conflito é mostrado e o rascunho local é preservado para comparação.

### User Story 2 — Reproduzir e buscar na sequência (Priority: P1)

O autor reproduz, pausa e busca um instante da sequência composta para revisar a ordem e os cortes entre clips. A prévia identifica o segmento atual e sua posição dentro da ação.

**Why this priority**: A lista só é útil para autoria quando a duração acumulada e os limites entre clips podem ser revisados antes da importação no Unity.

**Independent Test**: Com três clips, comparar a prévia no início, meio, instantes imediatamente antes e depois de cada corte e fim; buscar para frente e para trás e confirmar que segmento e tempo correspondem ao instante pedido.

**Acceptance Scenarios**:

1. **Given** uma sequência válida, **When** o autor inicia a reprodução, **Then** os clips tocam na ordem salva e passam de um ao seguinte sem sobreposição.
2. **Given** um instante dentro da sequência, **When** o autor busca esse instante ou o limite exato entre dois segmentos, **Then** a prévia seleciona deterministicamente o segmento e o tempo correspondente.
3. **Given** uma sequência reaberta, **When** o autor pausa e busca repetidamente para trás e para frente, **Then** o mesmo instante sempre apresenta a mesma pose e segmento.

### User Story 3 — Executar a ação importada no NPC (Priority: P1)

O autor importa a sequência confirmada e a executa num NPC compatível. O NPC toca os clips na ordem indicada e pode concluir ou cancelar a ação sem perder o controle normal de animação.

**Why this priority**: A vertical precisa provar que a sequência persistida é executável pelo jogo e que a prévia não se tornou uma fonte de verdade separada.

**Independent Test**: Importar uma sequência de três clips originais, executá-la num NPC no Unity, verificar cada troca de clip, cancelamento durante o segundo segmento, conclusão de uma segunda execução e regressão de uma atividade legada.

**Acceptance Scenarios**:

1. **Given** uma sequência importada e rig compatível, **When** a ação começa, **Then** cada clip original toca uma única vez na ordem do documento.
2. **Given** a ação no limite entre dois segmentos, **When** o segmento anterior termina, **Then** o seguinte inicia no primeiro instante sem sobreposição nem salto de ordem.
3. **Given** a ação em qualquer segmento, **When** ela é cancelada, concluída ou o NPC é desativado, **Then** os recursos transitórios são limpos e o controle anterior é restaurado.
4. **Given** atividades legadas que usam bindings de animação, **When** são executadas após a nova sequência, **Then** preservam o comportamento existente.

## Edge Cases

- Sequência vazia, com mais de três segmentos, IDs duplicados ou segmentos repetidos por engano.
- Clips inexistentes, removidos do catálogo, incompatíveis com o rig ou com revisão de catálogo obsoleta.
- Busca em zero, exatamente no limite entre segmentos e no término total da sequência.
- Mudança de ordem concorrente, revisão antiga e reabertura após reinício.
- Falha ao iniciar ou trocar de clip, cancelamento repetido e desativação do NPC durante cada segmento.
- Definição da 106 com um segmento continua válida e executável sem migração manual.

## Requirements

### Functional Requirements

- **FR-001**: O autor consegue criar e salvar uma sequência com um a três segmentos ordenados; uma ação de um segmento continua válida.
- **FR-002**: Cada segmento mantém identidade estável ao reordenar a lista e referencia um clip original compatível com o mesmo rig.
- **FR-003**: O autor consegue inserir, remover e reordenar segmentos por controles acessíveis de teclado; a ordem é persistida e reaberta sem alteração.
- **FR-004**: A interface e o cliente programático leem, validam e salvam a mesma definição, com diagnóstico para limite, referência, rig e revisão inválidos.
- **FR-005**: Uma sequência usa cada clip completo, uma vez e na ordem definida; não há sobreposição nem transição entre segmentos nesta entrega.
- **FR-006**: Playback e busca permitem revisar qualquer instante da duração acumulada e apresentam o segmento atual de modo determinístico, inclusive nos limites.
- **FR-007**: Importação e execução usam as referências originais dos clips e o mesmo rig verificados na definição; prévia não substitui validação do Unity.
- **FR-008**: Conclusão, cancelamento, falha e desativação limpam recursos por NPC e restauram o controle anterior; ações e atividades existentes continuam funcionando.
- **FR-009**: Conflito de revisão não descarta o rascunho do autor nem altera a última definição válida.
- **FR-010**: A entrega comprova no Unity os limites entre segmentos, busca, execução/cancelamento e comportamento legado antes de ampliar a composição.

### Key Entities

- **Ação**: definição identificável e revisável que agrupa uma sequência de segmentos compatíveis.
- **Segmento**: parte ordenada da ação com ID estável, clip de origem, rig e duração integral.
- **Rascunho**: alterações ainda não persistidas, preservadas em conflitos até resolução do autor.
- **Execução**: reprodução transitória da sequência por um NPC, isolada de outras instâncias.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Em uma amostra com três clips compatíveis, a ação salva e reaberta preserva os três IDs, referências e ordem; as mudanças concorrentes não substituem silenciosamente a revisão salva.
- **SC-002**: Testes em início, meio, cada limite e fim selecionam sempre o segmento esperado e o instante correspondente, tanto ao reproduzir como ao buscar em qualquer direção.
- **SC-003**: Em Unity, a execução de três clips termina na ordem definida; uma execução cancelada em cada posição possível não deixa operação, grafo ou propriedade de Animator ativos.
- **SC-004**: A ação de um segmento da 106 e uma atividade legada continuam executáveis após a importação de uma sequência.
- **SC-005**: A evidência da entrega inclui persistência/reabertura, importação, preview, Play Mode, build ou prova de referência fora do Editor e limites conhecidos; cada capacidade sem prova permanece explicitamente bloqueada.

## Assumptions

- A feature 106 é a fundação aprovada: define um segmento e a referência original, API de autoria e importador/runtime para um clip.
- A sequência desta vertical limita-se a no máximo três clips não sobrepostos, compatíveis com o mesmo rig e tocados integralmente, uma vez e à velocidade normal.
- O catálogo de teste poderá fornecer três clips válidos para o mesmo rig; se não houver, registrar o bloqueio sem baixar o aceite em silêncio.
- Drag-and-drop, trim, crossfade, velocidade variável, loop, eventos, props, fases e nova política de saída segura ficam fora desta entrega.
- A lista deve permitir ordenação acessível por teclado; interação de arrastar pode ser proposta depois, mas não substitui esse requisito.
- O jogo continua responsável pela agenda e pela seleção do NPC; autoria de sequência não cria um scheduler independente.
