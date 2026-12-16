# Feature Specification: Ciclo de vida da ação

**Feature Branch**: `114-action-lifecycle`

**Created**: 2026-12-01

**Status**: Draft — planejada; implementação aguarda autorização explícita do usuário

**Input**: Prompt 08.4 (Action Lifecycle) do `freyja-action-composer-prompts.zip`; rascunho AC-1 em `specs/backlog/action-composer/01-ciclo-de-vida/spec.md`. Depende da 109 (prop e eventos) implementada e aceita.

## User Scenarios & Testing

### User Story 1 — Compor entrada, trabalho e saída (Priority: P1)

O autor marca cada segmento da sequência como **Entrada**, **Execução** ou **Saída** e escolhe como a execução se repete: uma vez, N vezes ou até o jogo pedir término. Ao reabrir, encontra as mesmas fases, o mesmo modo de repetição e os eventos de prop nos mesmos segmentos.

**Why this priority**: Atividades de rotina (varrer, pescar, coletar) têm preparação, trabalho repetido enquanto a agenda durar e encerramento. Sem fases, uma ação só toca uma vez e não ocupa o intervalo da agenda.

**Independent Test**: Criar uma ação com um segmento de entrada, um de execução em `until_stop` e um de saída; salvar, reabrir e comparar; repetir com `once` e `count: 3`; tentar definições sem progresso e confirmar rejeição sem alterar a última revisão válida.

**Acceptance Scenarios**:

1. **Given** uma sequência válida, **When** o autor atribui fases contíguas na ordem entrada → execução → saída e escolhe `until_stop`, **Then** a ação salva e reaberta conserva fases, repetição e política de término.
2. **Given** uma ação sem entrada nem saída, **When** a repetição é `once` ou `count`, **Then** a ação é válida sem fases artificiais.
3. **Given** execução vazia, contagem ≤ 0, fases fora de ordem, prazo de término fora do limite ou prop que acumula entre iterações, **When** o autor valida ou salva, **Then** recebe diagnóstico com o campo e a última revisão válida permanece.
4. **Given** documentos v1, v2 e v3 existentes, **When** são lidos, validados ou exportados, **Then** continuam com o significado anterior (equivalentes a uma execução `once` sem fases).

### User Story 2 — Simular término e cancelamento no preview (Priority: P1)

O autor reproduz uma janela finita de iterações, vê fase e iteração atuais, pede término e vê a ação concluir a iteração corrente (respeitando um prazo máximo) e tocar a saída. Também simula cancelamento e vê o estado limpo na hora.

**Why this priority**: Sem visualizar fronteiras de iteração e o término, o autor não consegue prever onde a ferramenta some ou se a saída fica truncada.

**Independent Test**: Com a ação da US1, reproduzir três iterações, buscar instantes em cada fase e iteração, pedir término no meio de uma iteração e conferir que a saída começa no fim dela; simular cancelamento e conferir prop oculto e pose de repouso.

**Acceptance Scenarios**:

1. **Given** uma ação `until_stop`, **When** o autor abre o preview, **Then** a linha do tempo mostra entrada, N iterações configuráveis (padrão 3, máximo 10) e saída, sem crescer indefinidamente.
2. **Given** qualquer instante da janela, **When** o autor busca diretamente ou chega reproduzindo, **Then** fase, iteração, segmento, tempo local e estado do prop são idênticos.
3. **Given** um pedido de término no meio da iteração k, **When** a iteração termina dentro do prazo, **Then** a saída começa no fim da iteração k; **When** o prazo vence antes, **Then** a ação aplica a regra definida no contrato (corte para a saída) e indica isso.
4. **Given** um prop anexado na entrada, **When** o preview percorre várias iterações, **Then** existe uma única instância visível até o detach da saída.

### User Story 3 — Encerrar pela agenda no Unity (Priority: P1)

Uma receita de atividade toca a ação com repetição `until_stop`; o fim do bloco da agenda (`schedule_end`) vira pedido de término, não cancelamento. Cancelamento, falha e desativação continuam imediatos.

**Why this priority**: Hoje o término da agenda durante uma animação cancela a operação; sem isso a saída nunca é tocada e o prop some no meio do gesto.

**Independent Test**: Em fixture Play Mode, executar a ação `until_stop` por uma receita, avançar o relógio até `schedule_end` e verificar saída completa e limpeza; repetir cancelando em cada fase e com falha/desativação; executar atividade legada depois.

**Acceptance Scenarios**:

1. **Given** uma receita com `play_animation studio:<id>` em modo `until_stop`, **When** a agenda chega ao fim, **Then** a ação termina a iteração atual (até o prazo), toca a saída e conclui a atividade normalmente.
2. **Given** cancelamento, falha ou desativação em entrada, iteração n ou saída, **When** ocorre, **Then** a limpeza é imediata e não restam prop, reserva, grafo ou propriedade de Animator.
3. **Given** ≥ 10 iterações, **When** a execução termina, **Then** nunca houve mais de uma instância do prop e eventos de entrada/saída dispararam uma vez.
4. **Given** atividades legadas (água, pesca, sentar) e ações v1–v3, **When** executadas depois, **Then** mantêm comportamento.

## Edge Cases

- Iteração de duração zero ou execução sem segmentos.
- Pedido de término exatamente na fronteira entre iterações, no tempo zero da execução ou já durante a saída.
- Pedido de término repetido; cancelamento depois de um pedido de término.
- Prazo menor que o tempo restante da iteração; prazo maior que uma iteração inteira.
- Evento de prop no zero ou no fim da iteração; attach na execução sem detach na mesma iteração (acumularia).
- `count` grande com `schedule_end` chegando antes do fim; `once` com `schedule_end` no meio.
- Asset do clip ou do prop ausente após importação; falha ao trocar de segmento no meio de uma iteração.
- Delta de frame grande que cruza várias fronteiras de iteração.

## Requirements

### Functional Requirements

- **FR-001**: Cada segmento pertence a exatamente uma fase (`enter`, `execute`, `exit`); fases são contíguas e ordenadas; `execute` tem ao menos um segmento; `enter` e `exit` são opcionais.
- **FR-002**: A repetição é `once`, `count` (inteiro 1–100) ou `until_stop`; `until_stop` exige política de término com prazo máximo positivo e limitado.
- **FR-003**: Eventos de segmentos de entrada e saída disparam uma vez; eventos da execução disparam a cada iteração em ordem estável; a ordem nas fronteiras (entrada→execução, iteração→iteração, execução→saída) é determinística e documentada.
- **FR-004**: O estado de prop ao fim de uma iteração precisa ser igual ao do início; definições que acumulariam ou deixariam o prop em estado divergente entre iterações são rejeitadas.
- **FR-005**: O tempo de animação (segundos da ação) é separado do tempo de jogo; a ação não cria relógio de agenda próprio; o término por horário vem do scheduler existente.
- **FR-006**: Pedido de término conclui a iteração corrente se ela terminar dentro do prazo; senão segue a regra de corte definida no contrato; depois toca a saída uma vez.
- **FR-007**: Cancelamento, falha e desativação limpam imediatamente, sem esperar animação; repetir limpeza é idempotente.
- **FR-008**: Interface e cliente programático usam o mesmo documento, validação e revisão; v1–v3 continuam válidos com semântica `once` sem fases.
- **FR-009**: O preview mostra janela finita de iterações, fase/iteração atuais, controle de pedido de término e simulação de cancelamento, sem efeitos de jogo.
- **FR-010**: Seek em qualquer fase/iteração reconstrói pose e prop deterministicamente, inclusive após pedido de término simulado.
- **FR-011**: Receitas podem declarar `play_animation` de ação Studio que termina pela agenda; o loader valida essa forma; receitas existentes não mudam de significado.
- **FR-012**: A entrega registra evidência de contrato, preview, Edit Mode, Play Mode (término, cancelamento por fase, falha, desativação, legado) e Player, ou declara cada prova bloqueada.

### Key Entities

- **Fase**: rótulo `enter`/`execute`/`exit` de um segmento, define quantas vezes seus eventos disparam.
- **Política de repetição**: modo, contagem e, para `until_stop`, prazo e regra de corte do término.
- **Iteração**: uma passagem completa pelos segmentos de execução.
- **Pedido de término**: sinal externo (agenda ou preview) que encerra no próximo limite seguro.
- **Estado de ciclo**: fase, iteração, segmento, tempo local e estado do prop derivados de (tempo, instante do pedido de término).

## Success Criteria

### Measurable Outcomes

- **SC-001**: Ação entrada + loop + saída é editada, salva, reaberta e reproduzida; término e cancelamento simulados no preview produzem o estado esperado em 100% dos instantes de teste.
- **SC-002**: Após ≥ 10 iterações, 0 instâncias duplicadas de prop no preview e no Play Mode.
- **SC-003**: Interrupção em cada fase coberta por teste Play Mode sem resíduos; `schedule_end` toca a saída completa em ≤ prazo configurado + duração da saída.
- **SC-004**: Ações `once` e `count` funcionam sem fases artificiais; definições sem progresso são recusadas sem alterar a revisão salva.
- **SC-005**: Atividades legadas e ações v1–v3 continuam passando seus testes existentes.

## Assumptions

- 109 está implementada e aceita: prop único, eventos attach/detach v3, relógio sequencial, limpeza imediata.
- O limite de segmentos sobe de 3 para 6 no total (até 3 por fase) somente para documentos v4; v2/v3 mantêm 3.
- O prazo máximo padrão de término é 5 s e o teto é 30 s; a regra de corte quando o prazo vence é ir direto à saída (sem esperar a iteração).
- A agenda sinaliza término pelo mesmo `schedule_end` já usado por `wait`; nenhum novo evento de agenda é criado.
- Velocidade, trim, transições (118), vários props (119), branching, navegação e agenda visual ficam fora.
