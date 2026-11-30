# Contrato de runtime: eventos attach/detach

## Relógio e entrega

- A ação conserva uma única identidade de operação/NPC da 107. O relógio acumulado da sequência é a única fonte de tempo.
- O runtime detecta eventos no intervalo `(previousTime, currentTime]`; eventos em zero são entregues ao iniciar antes do primeiro avanço. Se um frame atravessar mais de um evento, entregar todos em ordem crescente de tempo global.
- Processar evento no fim de segmento antes de inicializar o próximo segmento. Evento no fim total é processado antes do estado `completed`.
- Um evento só pode ser entregue uma vez por `executionId`. Reentrada, polling repetido ou cleanup repetido não duplicam attach/detach.
- O preview calcula estado ao seek direto do início da sequência. Busca para trás não reaplica efeitos em cena/runtime; apenas reconstrói o estado visual solicitado.

## Ownership e efeitos

- A operação de atividade conserva reservation/claim. A porta Unity é dona da instância visual por `executionId`; bindings de animação encaminham IDs/eventos e não se tornam um segundo proprietário.
- `attach` valida claim e prop desta execução, associa a instância ao anchor resolvido e aplica o fit local.
- `detach` remove a associação visual e oculta o prop. Não instancia física, drop, inventário ou efeito de gameplay.
- Nenhuma execução pode usar o prop visual de outra execução; claims inválidos impedem o evento e falham a operação sem indicar sucesso.

## Estados terminais

| Resultado | Efeito requerido |
|---|---|
| Sequência concluída normalmente | Entregar evento final válido, remover/ocultar prop, destruir grafo e restaurar root motion/estado anterior. |
| Scheduler alcança `schedule_end` | Usar cleanup normal da execução; liberar prop/claim e recursos remanescentes, sem concluir artificialmente evento ainda não atingido. |
| Cancelamento/interrupção em outro passo | Encerrar imediatamente e executar cleanup idempotente; não aguardar saída suave ou temporizador. |
| Erro de referência ou callback de evento | Marcar operação falha, limpar objeto/claim/graph de sua execução e restaurar controle anterior. |
| NPC desativado/destruído | Cancelar operação e liberar apenas recursos pertencentes àquele NPC/execução. |

O estado do asset compartilhado não muda durante execução. `schedule_end` permanece semântica do scheduler; eventos da ação não avançam o relógio da agenda.
