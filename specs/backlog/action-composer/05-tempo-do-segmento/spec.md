# Spec proposta AC-5 — Velocidade, trecho e transição de segmento

**Criada:** 01/12/2026 · **Estado:** rascunho de backlog, não aprovado · **Origem:** parte adiada de 08.2 · **Depende de:** 107; só entra com caso real que precise dela.

## Problema

Hoje cada segmento toca o clip inteiro, uma vez, a velocidade 1, com corte seco (`playback: "once"`, `speed: 1`). O prompt 08.2 pedia velocidade positiva, trecho in/out e transição opcional, com a condição de só persistir o que o runtime comprovar.

## Histórias

### H1 — Ajustar velocidade e trecho (P1)

O autor define velocidade (> 0) e trecho in/out de um segmento; duração exibida, seek e eventos passam a usar o tempo efetivo.

**Aceitação:**
1. Duração total = soma das durações efetivas; seek e fronteiras continuam determinísticos.
2. Eventos ancorados em tempo local do clip permanecem no mesmo quadro do clip após mudar velocidade; eventos fora do novo trecho são sinalizados, nunca descartados em silêncio.
3. Play Mode reproduz o mesmo trecho e velocidade dentro de tolerância definida antes do teste.

### H2 — Transição entre segmentos (P2)

Crossfade opcional, limitado pela duração dos clips, **somente** se a equivalência preview × Unity for medida e aprovada; senão o contrato continua rejeitando transições.

## Regras

- Cada capacidade (velocidade, trim, crossfade) tem gate Unity próprio; a que falhar continua rejeitada pela API com diagnóstico.
- Documentos v2/v3 existentes continuam válidos sem migração.

## Fora de escopo

Keyframes, curvas de velocidade, layers, blend trees, root motion novo.

## Critérios de sucesso

- **SC-1**: ação com três segmentos, velocidades e trechos diferentes salva, reabre e executa no Unity com erro de tempo ≤ 1 quadro nas fronteiras.
- **SC-2**: nenhum evento perdido silenciosamente após editar velocidade/trecho.
