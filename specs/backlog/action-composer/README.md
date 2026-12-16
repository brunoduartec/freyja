# Action Composer (fase 08) · roteiro de implementação

**Atualizado:** 01/12/2026 · **Estado:** todas as etapas especificadas, planejadas e com tasks; **nenhuma implementação iniciada**. Começar somente quando o usuário autorizar.

Fonte: `freyja-action-composer-prompts.zip` (SHA-256 `ac0d3a53…eb74689f7`), avaliado em [ACTION_COMPOSER_ARCHITECTURE_REVIEW.md](../../../docs/freyja-studio/ACTION_COMPOSER_ARCHITECTURE_REVIEW.md). Os rascunhos `01-…`–`06-…` desta pasta foram promovidos às specs numeradas abaixo e ficam como histórico.

## Specs e cobertura do ZIP

| Ordem | Spec | Prompt | Schema | Depende de | Branch |
|---|---|---|---|---|---|
| ✔ | [106 · Action Foundation](../../arquivo/106-action-foundation/spec.md) | 08.1 | v1 | — | entregue |
| ✔ | [107 · Sequência simples](../../arquivo/107-action-sequence-authoring/spec.md) | 08.2 (parte) | v2 | 106 | entregue, validada 01/12 |
| 1 | [109 · Prop e eventos](../../109-action-prop-events/spec.md) | 08.3 + 08.4 (parte) | v3 | 107 | `109-action-prop-events` |
| 2 | [114 · Ciclo de vida](../../arquivo/114-action-lifecycle/spec.md) | 08.4 | v4 | 109 | `114-action-lifecycle` |
| 3 | [115 · Ação na rotina](../../115-action-in-routine/spec.md) | 08.5 | — | 114 | `115-action-in-routine` |
| 4 | [116 · MCP e aceite ponta a ponta](../../116-action-mcp-e2e/spec.md) | 08.6 | — | 115 | `116-action-mcp-e2e` |
| 5 | [117 · Biblioteca e timeline](../../arquivo/117-action-library-timeline/spec.md) | 08.1/08.2/08.3 (adiados) | — | 114 | `117-action-library-timeline` |
| 6 | [118 · Tempo do segmento](../../118-segment-timing/spec.md) | 08.2 (adiado) | v5 | 114 (+115) | `118-segment-timing` |
| 7 | [129 · Templates no Composer e reprodução da ação](../../129-template-in-composer/spec.md) | pedido do usuário (01/12) | — | 117, 118 | `129-template-in-composer` |
| 8 | [127 · Rotina do dia no Studio](../../arquivo/127-routine-day-view/spec.md) | estudo de visualização | — | 117 | `127-routine-day-view` |
| 9 | [128 · Passo de deslocamento (goto)](../../arquivo/128-action-goto/spec.md) | pedido do usuário (01/12) | v6 | 114, 115, 117 | `128-action-goto` |
| 10 | [119 · Vários props](../../arquivo/119-multiple-props/spec.md) | 08.3 (adiado) | v7 | 109, 114 | `119-multiple-props` |

**MVP do composer** = 109 → 114 → 115 → 116. As 117–119 fecham os itens que o ZIP pediu e o roadmap adiou; 117 pode ser antecipada (só depende da 114) se a falta de lista de ações atrapalhar.

As branches 114→119 foram criadas em cadeia a partir da 113; cada uma contém os documentos das anteriores. Ao implementar, atualizar a branch da vez a partir da `main` integrada (rebase/merge) antes do T001.

## Como orquestrar cada etapa

1. Usuário autoriza a etapa.
2. Selecionar a branch, atualizar com a `main`, conferir `.specify/feature.json` (`specs/<NNN>-…`).
3. Executar o T001 (gate). Se falhar, parar e reportar sem alterar código.
4. Executar `tasks.md` na ordem das fases, marcando cada tarefa com evidência (arquivo, teste, captura).
5. Validar no Unity (Edit Mode, Play Mode, Player quando houver referência nova) e no navegador (`ui-*.check.mjs` contra o Studio Docker); MCP no Docker quando a etapa tocar o contrato.
6. Criar `report.md`, apresentar para avaliação, integrar à `main` após aprovação e só então seguir para a próxima.

## Versões do documento de ação

| Versão | Acrescenta | Spec |
|---|---|---|
| 1 | um segmento | 106 |
| 2 | 1–3 segmentos ordenados | 107 |
| 3 | um prop, attach/detach | 109 |
| 4 | fases e repetição; até 6 segmentos | 114 |
| 5 | velocidade, trecho, transição; eventos em tempo de clip | 118 |
| 6 | passo de deslocamento (goto), trechos | 128 |
| 7 | vários props, transfer | 119 |

Todas as versões anteriores continuam válidas e com o mesmo significado. Se 118 e 119 forem implementadas fora de ordem, a numeração v5/v6 segue a ordem de entrega e esta tabela deve ser atualizada.

## Pendências herdadas que afetam o início

- **109 T001** exige 107 aceita (validada em 01/12) e T019/T020 da 108. T020 (cinco participantes) depende do usuário; decidir se ela bloqueia a 109 ou fica registrada como pendência de UX.
- **108**: cada "Salvar" de encaixe gera revisão nova mesmo sem mudança (registrado em `specs/108-studio-selection-ux/tasks.md`).
- **112 T015/T031**: seletor de pasta nativo e teste com Unity fechado precisam de interação humana.

## Ordem de execução atual (01/12/2026)

118 (fechando) → **129 Templates no Composer e reprodução** → 127 Rotina do dia → 128 goto → 119 Vários props. Backlog: crossfade; edição da agenda na Rotina e Interaction Point Editor. As linhas 127 e 128 da tabela estão nas suas branches e entram aqui no merge.

## Próximo passo depois da 127

- **Edição da agenda na Rotina**: arrastar horários, soltar uma ação num bloco, diff e gravação pelo caminho validado (hoje a tela é só leitura). Entra junto com o Interaction Point Editor (`backlog-interaction-point-schedule-editor.md`).
