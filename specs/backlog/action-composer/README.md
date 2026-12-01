# Backlog · Action Composer (fase 08)

**Criado:** 01/12/2026 · **Estado:** propostas para avaliação; nenhuma spec numerada, branch ou plano reservado.

Fonte: `freyja-action-composer-prompts.zip` (SHA-256 `ac0d3a53…eb74689f7`, o mesmo avaliado em [ACTION_COMPOSER_ARCHITECTURE_REVIEW.md](../../../docs/freyja-studio/ACTION_COMPOSER_ARCHITECTURE_REVIEW.md)), confrontado com o que as specs 106, 107 e 109 já entregaram ou especificaram. Cada item abaixo vira uma spec numerada pelo fluxo do Spec Kit (`create-new-feature.sh` + branch própria) somente quando for a próxima entrega aprovada. Até lá, estes textos são rascunhos de escopo: podem ser cortados, fundidos ou reordenados pela evidência da entrega anterior.

## O que o ZIP pediu e onde está

| Prompt | Já coberto | Pendente → spec proposta |
|---|---|---|
| 08.1 Foundation | 106: contrato v1, API CRUD/validate/export, ETag, importação de um clip, Play Mode e Player | Listar/pesquisar/duplicar ações pela API → [AC-4](04-biblioteca-e-timeline/spec.md) |
| 08.2 Sequencer | 107: até três clips, cortes secos, ordem por teclado, playback/seek, importação e execução | Lista de ações, drag-and-drop, stop → [AC-4](04-biblioteca-e-timeline/spec.md); velocidade, trim, crossfade → [AC-5](05-tempo-do-segmento/spec.md) |
| 08.3 Attachment & events | 109 (spec aprovada, não implementada): um prop, attach/detach, seek determinístico | Vários props, transferência entre sockets, marcadores movíveis → [AC-6](06-varios-props/spec.md), [AC-4](04-biblioteca-e-timeline/spec.md) |
| 08.4 Lifecycle | 109: só término normal e cancelamento imediato | Fases Enter/Execute/Exit, repetição, saída no próximo limite seguro → [AC-1](01-ciclo-de-vida/spec.md) |
| 08.5 Runtime | 106/107/109: execução por fixture/teste, não por rotina | Atribuição pelo Schedule Editor, rotina real, dois NPCs, equivalência preview/Unity → [AC-2](02-acao-na-rotina/spec.md) |
| 08.6 MCP & E2E | 103: MCP de encaixes e captura | Ferramentas MCP de ações, captura por instante/fase, aceite ponta a ponta → [AC-3](03-mcp-ponta-a-ponta/spec.md) |

## Ordem proposta

1. **109 · Prop e eventos** — já especificada; é a próxima a implementar (vertical C).
2. **AC-1 · Ciclo de vida da ação** — depende da 109.
3. **AC-2 · Ação na rotina do NPC** — depende de AC-1; fecha a ida Studio → Unity → NPC.
4. **AC-3 · MCP e aceite ponta a ponta** — depende de AC-2; fecha o MVP do composer (vertical D).
5. Pós-MVP, em qualquer ordem decidida pelo uso real: **AC-4** (biblioteca e timeline), **AC-5** (tempo do segmento), **AC-6** (vários props).

AC-4 pode ser antecipada em paralelo à AC-1 se a falta de lista de ações atrapalhar a autoria; AC-5 e AC-6 só entram com um caso real que precise delas, conforme a regra de continuidade do roadmap.

## Regras herdadas

- Cada spec é curta, aprovada antes de plan/tasks/implement e validada no Unity (Edit Mode, Play Mode e, quando houver referência nova de asset, Player).
- Preview não substitui o Unity; agenda, alvos, reservas e efeitos continuam no jogo; eventos são tipados, nunca código.
- Uma capacidade sem prova no runtime não é persistida como suportada: é rejeitada com diagnóstico pela API.
