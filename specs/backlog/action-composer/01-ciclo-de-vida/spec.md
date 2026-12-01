# Spec proposta AC-1 — Ciclo de vida da ação

**Criada:** 01/12/2026 · **Estado:** rascunho de backlog, não aprovado · **Origem:** prompt 08.4 · **Depende de:** 109 implementada e aceita.

## Problema

Hoje uma ação é uma sequência linear tocada uma vez (107) e, com a 109, termina normalmente ou é cancelada de imediato. Atividades de rotina como varrer ou pescar precisam de **entrada**, **trabalho repetido** enquanto a agenda durar e **saída**, sem um segundo relógio do jogo e sem duplicar a ferramenta em cada ciclo.

## Histórias

### H1 — Compor entrada, trabalho e saída (P1)

O autor separa a sequência em fases opcionais **Entrada** e **Saída** e uma fase obrigatória **Execução**, que pode tocar uma vez, repetir N vezes ou repetir até o jogo pedir término.

**Aceitação:**
1. Uma ação com entrada, execução em loop e saída é salva, reaberta e mantém fases, modo de repetição e eventos.
2. Ações one-shot e de contagem finita funcionam sem exigir fases artificiais; documentos v1/v2/v3 continuam legíveis.
3. Definições sem progresso (loop de duração zero, contagem ≤ 0, execução vazia) são rejeitadas com o campo apontado.

### H2 — Pedir término e cancelar no preview (P1)

No preview, o autor reproduz algumas iterações, pede término e vê a ação concluir a iteração atual (ou ir ao próximo limite seguro), tocar a saída e terminar. Também simula cancelamento e vê o estado limpo na hora.

**Aceitação:**
1. A linha do tempo mostra uma janela finita de iterações (sem crescer indefinidamente) e indica fase e iteração atuais.
2. Seek dentro de qualquer iteração reconstrói pose e estado do prop de forma determinística.
3. Pedido de término respeita um **prazo máximo** de espera; excedido o prazo, a ação passa à saída (ou cancela, conforme regra fixada no plano).

### H3 — Executar no Unity com o término da agenda (P1)

No jogo, a execução usa o término da agenda (`schedule_end`) como pedido externo; cancelamento, falha e desativação continuam imediatos.

**Aceitação:**
1. Ferramenta anexada na entrada permanece durante as repetições, não é duplicada e é liberada na saída ou no cancelamento.
2. Interrupção em cada fase (entrada, iteração n, saída) não deixa prop, reserva, grafo ou propriedade de Animator.
3. Atividades legadas e ações sem fases mantêm comportamento.

## Regras a fixar (no plano, com testes)

- Segundos de animação ≠ tempo de jogo; o scheduler continua decidindo o término por horário.
- Eventos de entrada/saída disparam uma vez; eventos da execução disparam por iteração; estado de prop que atravessa iterações tem regra explícita.
- Ordem estável de eventos em zero, no fim da iteração e na fronteira entre fases.
- Asset ausente ou falha no meio do ciclo: diagnóstico e limpeza, nunca bloqueio esperando animação.

## Fora de escopo

Branching, planejamento de objetivos, navegação, agenda visual, vários props (AC-6), velocidade/trim (AC-5).

## Critérios de sucesso

- **SC-1**: entrada + loop + saída editados, salvos, reabertos e reproduzidos; término e cancelamento simulados no preview.
- **SC-2**: 0 instâncias duplicadas de prop após ≥ 10 iterações em preview e em Play Mode.
- **SC-3**: interrupção em cada fase coberta por teste Play Mode sem resíduos.
- **SC-4**: contrato de estado documentado e consumido sem adaptação pela AC-2.
