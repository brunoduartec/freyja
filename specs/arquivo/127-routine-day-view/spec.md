# Feature Specification: Rotina do dia no Studio

**Feature Branch**: `127-routine-day-view`

**Created**: 2026-12-01

**Status**: Draft — planejada; implementação aguarda autorização explícita do usuário

**Input**: Nível 2 do estudo [`docs/freyja-studio/ACTION_TIMELINE_VISUAL_STUDY.md`](../../../docs/freyja-studio/ACTION_TIMELINE_VISUAL_STUDY.md) (mockup `action-timeline-mockup.png`). Absorve o item "Migração do Schedule Editor" de `specs/backlog/action-composer/backlog-interaction-point-schedule-editor.md`. Depende da 117 (timeline da ação em faixas, para onde a rotina leva ao clicar numa ação).

## User Scenarios & Testing

### User Story 1 — Ver o dia de todos os NPCs (Priority: P1)

O autor abre a tela **Rotina** do Studio e vê uma linha por NPC e as horas do dia na horizontal, com os blocos de agenda já resolvidos (template + agenda do NPC + overrides) para um contexto de dia escolhido (dia da semana, clima, evento). Atividades existentes aparecem em cinza; ações publicadas pelo Studio (`studio_*`) aparecem com a miniatura das fases (entrada · repetições · saída).

**Why this priority**: Hoje só dá para entender a rotina lendo JSON ou a lista do Schedule Editor; não há como ver de uma vez quem está onde e quando.

**Independent Test**: Com os dados atuais do projeto, abrir a Rotina para um dia útil sem chuva e conferir, para Ivo, Helena e Luana, que blocos e horários batem com o que o `ScheduleResolver` do Unity devolve para os mesmos minutos; trocar para domingo e ver o override do mercado.

**Acceptance Scenarios**:

1. **Given** os dados de agenda do projeto, **When** o autor escolhe um contexto de dia, **Then** cada NPC mostra seus blocos com início, fim, atividade e destino, exatamente como o resolvedor do jogo calcula.
2. **Given** uma atividade `studio_*`, **When** aparece na rotina, **Then** o bloco mostra a miniatura das fases proporcional à ação (com a repetição preenchendo o meio) e o nome da ação.
3. **Given** dados alterados no projeto (agenda, atividade ou receita), **When** o autor atualiza a Rotina, **Then** a vista reflete a nova versão sem reiniciar o Studio e indica a data dos dados.

### User Story 2 — Encontrar problemas na agenda (Priority: P1)

Blocos com problema aparecem em vermelho com o motivo: sobreposição, buraco no dia, atividade sem receita, destino não resolvido, ação Studio ausente da biblioteca ou com revisão diferente da publicada, NPC sem Avatar humanoide para executá-la.

**Why this priority**: Os erros de agenda hoje só aparecem como diagnóstico no Console ou no Schedule Editor, longe da visão do dia.

**Independent Test**: Com uma cópia de teste dos dados contendo um bloco sobreposto, uma atividade sem receita, um destino inexistente e uma ação `studio_*` ausente, abrir a Rotina e ver os quatro marcados com motivo; com os dados reais, nenhuma marca.

**Acceptance Scenarios**:

1. **Given** um diagnóstico do loader/validador, **When** a Rotina é exibida, **Then** o bloco (ou o NPC, se não houver bloco) fica marcado e o motivo aparece ao passar o mouse e no inspetor.
2. **Given** dados válidos, **When** a Rotina é exibida, **Then** nenhum bloco é marcado e há um resumo "0 problemas".

### User Story 3 — Navegar para a ação e acompanhar o jogo (Priority: P2)

Clicar num bloco `studio_*` abre a ação na timeline em faixas (117); clicar num bloco comum mostra receita e destino no inspetor. Com o Unity em Play Mode, uma linha marca a hora atual do jogo e cada NPC mostra a atividade e o estado em execução (preparando, executando, saída, falha).

**Why this priority**: Liga o planejamento (rotina) à autoria (ação) e ao que o jogo está de fato fazendo.

**Independent Test**: Clicar em "Pescar e lançar" na linha de um NPC e chegar à ação `a6d89b19…` no Composer; em Play Mode com relógio acelerado, ver a linha de hora andar e o estado mudar.

**Acceptance Scenarios**:

1. **Given** um bloco `studio_*`, **When** clicado, **Then** abre a ação no Composer (`/avancado`) já carregada, na timeline em faixas quando a 117 estiver integrada.
2. **Given** o Unity em Play Mode, **When** a Rotina está aberta, **Then** a linha de hora e o estado de cada NPC atualizam em até 2 s; fora do Play Mode a linha some e aparece "jogo parado".

## Edge Cases

- Unity fechado: a Rotina mostra o último retrato exportado com data e aviso, ou pede para abrir o Unity se não houver nenhum.
- NPC sem agenda no contexto escolhido; agenda com buraco.
- Override condicional (chuva, evento de história) que só vale em alguns contextos.
- Ação `studio_*` publicada cuja ação foi apagada ou cuja revisão mudou depois da publicação.
- Muitos NPCs (30 moradores no GDD): rolagem vertical e filtro por nome.
- Horários sempre em minutos do dia do jogo (0–1440), sem fuso real.

## Requirements

### Functional Requirements

- **FR-001**: O Unity é a fonte da resolução: exporta um **retrato do dia** por contexto com, para cada NPC, os blocos resolvidos (id, início, fim, atividade, destino, origem template/NPC/override) e os diagnósticos do `ScheduleDataLoader` e do validador do Schedule Editor. O Studio não reimplementa a resolução.
- **FR-002**: O retrato inclui, para atividades `studio_*`, a forma da ação (durações de entrada, iteração e saída, modo de repetição), lida da biblioteca de ações, e a marca de ação ausente/desatualizada.
- **FR-003**: O Studio pede o retrato pela ponte existente (`Library/FreyjaStudioBridge`) com o contexto (dia da semana, clima, flags); a resposta fica em cache com data e é mostrada mesmo com o Unity fechado.
- **FR-004**: Tela **Rotina** no Studio: linhas por NPC, régua de 24 h, blocos por tipo, miniatura de fases para `studio_*`, marcas de problema com motivo, inspetor, filtro por NPC e seletor de contexto; acessível por teclado.
- **FR-005**: Somente leitura nesta entrega. A edição da agenda (arrastar horário, soltar ação num bloco, diff e gravação pelo caminho validado) fica para a entrega seguinte, registrada no backlog.
- **FR-006**: Em Play Mode, o Unity publica o estado em execução (hora do jogo, atividade e estado de cada NPC) e a Rotina mostra a linha de hora e o estado; fora do Play Mode, nada é inventado.
- **FR-007**: Clique em `studio_*` abre a ação no Composer, e na timeline em faixas quando a 117 estiver integrada.
- **FR-008**: Evidência: teste Edit Mode do exportador contra o resolvedor, testes Node do layout, check no navegador e Play Mode com a linha de hora andando.

### Key Entities

- **Contexto do dia**: dia da semana, clima e flags usados pelo resolvedor.
- **Retrato do dia**: blocos resolvidos por NPC + diagnósticos + forma das ações Studio, com data e hash dos dados.
- **Estado ao vivo**: hora do jogo e, por NPC, atividade e estado de execução atuais.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Para os NPCs atuais e 3 contextos (dia útil, domingo, chuva), 100% dos blocos exibidos coincidem com o resolvedor do Unity (teste automatizado).
- **SC-002**: Os quatro problemas de teste aparecem marcados com motivo; dados reais mostram "0 problemas".
- **SC-003**: Com 30 NPCs de teste, a Rotina renderiza em < 200 ms no navegador do check e rola sem travar.
- **SC-004**: Em Play Mode, linha de hora e estado atualizam em ≤ 2 s.

## Assumptions

- O retrato é gerado sob demanda pelo Unity (pedido na ponte); não há serviço de agenda novo.
- A miniatura das fases usa a janela de 3 iterações do estudo quando a repetição é "até a agenda".
- Interaction Point Editor continua no backlog; a edição da agenda é o próximo item após esta entrega.
- Atualização 01/12: 117, 118 e 129 já estão na `main`; o clique em `studio_*` abre a timeline em faixas. A validação no Unity (01/12) mostrou que `studio_zzu_vara` na agenda do Ivo não executou (defeito aberto no plano de testes). A Rotina mostra o que está agendado e o estado reportado pelo jogo; se a atividade não executar, o estado ao vivo deve evidenciar isso, não escondê-lo.
