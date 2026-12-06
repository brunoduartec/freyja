# Congelamento da ferramentaria

*Spec 159 · 2026-12-05 · Origem: Fase 0 de `docs/ROADMAP.md` (princípio 3).*

## O que fica congelado

Freyja Studio (encaixe de props, catálogo, escala, MCP), Action Composer e Interaction Point Editor (perfis, slots, fluxo guiado). Também a ferramentaria de agenda de NPC (Schedule Editor) e as tarefas de arte de infraestrutura que não bloqueiam um caso de jogo.

## Regra

Só se mexe nessas ferramentas quando **uma entrega de jogo travar por causa delas**, com o bloqueio descrito na spec da entrega. Melhorias de conforto, novos recursos e refatorações vão para `specs/backlog/`.

## Pendências existentes (já em backlog)

- `specs/backlog/action-composer/`: crossfade, edição de interaction point no Schedule Editor, plano de testes manuais.
- `specs/backlog/encontro-com-artur/`: retomada na Fase 2 (core loop).

## Trabalho em andamento fora desta regra

As branches `155-studio-publish-button`, `157-arbustos-crista` e `158-piloto-substituir-casa` foram abertas antes do congelamento. Terminam como estão. Novas specs de ferramenta só com o critério acima.

## Como descongelar

Registrar na spec da entrega bloqueada: o caso de jogo, o ponto exato em que a ferramenta trava, e o menor ajuste que o destrava.
