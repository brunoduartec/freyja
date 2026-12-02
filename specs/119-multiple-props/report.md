# Relatório: vários props e transferência entre encaixes (spec 119)

**Branch**: `119-multiple-props` · **Data**: 2026-12-02 · **Estado**: US1 (vários props) implementada e verificada; US2 (transfer) com runtime e importador prontos mas **recusada por capacidade** (decisão abaixo). Aguarda avaliação e aprovação do merge.

## O que foi entregue

- **Schema v7** (`props` 2–3 instâncias, eventos por `propInstanceId`): validação e canonicalização no servidor e no importador do Unity; upgrade 5/6→7 só ao adicionar a segunda instância e volta a v5/v6 ao restar uma; v1–v4 não recebem props múltiplos; v1–v6 inalterados.
- **Studio**: lista de instâncias na aba Ação; "Template de ferramenta" com prop numa ação que já tem outro prop adiciona nova instância (até 3, uma por mão; mesma mão simultânea recusada com motivo e oferta "só o clip"); `source` por instância com aviso "template mudou" e botão Atualizar; confirmação inline do upgrade para v7; preview com mapa instância → objeto (seek = reprodução, repetir não acumula, atravessa o "Ir até"); MCP aceita v7 sem ferramenta nova.
- **Unity**: `StudioAction`/ciclo de vida/importador por instância; `NpcUnityActivityPorts` com mapa de props por execução (cancelamento, falha, desativação e destruição soltam todas); compatível com trechos `#k` e `move_to` da 128.
- **Correção descoberta no jogo**: com ação repetindo, o detach no fim de uma iteração e o attach no início da seguinte caem no mesmo instante e a ordem pelo índice do evento colocava o attach primeiro (`prop_already_attached`). Agora o desempate é detach < transfer < attach, depois o índice (`StudioActionLifecycle.NextDelivery`), com teste de regressão.
- Correções correlatas: `CleanupExecution` cancelava a ação com a chave errada; testes de Play Mode passaram a desligar o `NpcWorldRuntimeDriver` do Ivo (disputava a reserva).

## Verificação (02/12)

- Node 273/273; `ui-action-multiprop` 16/16, `ui-action-goto` 21/21, `ui-action-timeline` 18/18, `ui-shell` 17/17, `ui-action-prop-events` 13/13, `ui-action-prop-preview` 22/22, `ui-action-playback` 17/17, `ui-routine-day` 35/35, smoke MCP 21/21 (relatos do agente do Studio; os dois últimos conferidos por mim).
- Edit Mode 222/222 e Play Mode 57/57 (reexecutados por mim depois das correções).
- **Prova no jogo**: ação v7 "Pescar + balde" (Lançar a vara, Pescar, Pegar balde; vara na mão direita e balde na esquerda) importada e publicada, executada pelo Ivo no cais em Play Mode: as duas props ficam nas mãos, repetem sem acumular e a falha `prop_already_attached` foi corrigida. Imagens e GIF em `Artifacts/validacao-manual/119-props/` (`1-balde-e-vara.png`, `2-segunda-iteracao.png`, `3-sem-acumulo.png`, `dois-props-no-jogo.gif`).
- Build do Player: ver `tasks.md` (T009).

## Decisões fora do plano (para avaliação)

1. **Transfer fica recusado** (`transfer: false` em `timing-capabilities.json`): o runtime e o importador aceitam e há teste Play Mode da transferência balde esquerda→direita, mas a equivalência preview × Unity (≤ 5 mm / ≤ 1°) não foi medida e não há editor de transfer na UI. A API recusa com o motivo. SC-003 cumprido pela opção "recusado com registro do motivo".
2. **Desempate de eventos no mesmo instante** passou a valer também entre iterações (detach da iteração k antes do attach da k+1).
3. O `mcp-capture.smoke.mjs` ainda usa uma ação de referência com fases; com a ação nova (só Execução) ele falha por ambiente de dados, não por defeito (registrado).

## Limitações

- UI de edição do evento `transfer` e habilitação da capacidade ficam no backlog.
- "Repetição sem acúmulo" no navegador é verificada pelo rótulo "N de M anexados", e no jogo pela imagem e pelos testes de Play Mode.
- `Studio/Templates/Pegar_balde.tooluse` está modificado no disco (mão esquerda) por você/agente anterior; o teste de equivalência da 129 passa com essa mão.

## Para o plano de testes manuais

Ver a seção "119 · Vários props" em `specs/backlog/action-composer/plano-de-testes-manuais.md`.
