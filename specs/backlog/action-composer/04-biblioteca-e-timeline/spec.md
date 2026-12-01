# Spec proposta AC-4 — Biblioteca de ações e timeline visual

**Criada:** 01/12/2026 · **Estado:** rascunho de backlog, não aprovado · **Origem:** partes adiadas de 08.1, 08.2 e 08.3 · **Depende de:** 109 (eventos existentes para exibir).

## Problema

A área Ação só abre uma ação colando o UUID, e a sequência é uma lista ordenada por botões. Os prompts originais pediam lista/busca/duplicação de ações, timeline com drag-and-drop e marcadores de evento movíveis; o roadmap adiou esses itens explicitamente, sem considerá-los cumpridos.

## Histórias

### H1 — Encontrar, duplicar e abrir ações (P1)

O autor vê as ações salvas (nome, quantidade de segmentos, rig, última revisão), pesquisa por nome, abre, duplica (novo ID e novos IDs de segmento/evento) e é avisado antes de trocar com rascunho pendente.

**Aceitação:**
1. A lista vem da API (`GET /api/actions` com filtro), não de varredura no navegador.
2. Duplicar gera documento válido e independente; referências obsoletas aparecem marcadas, não somem.

### H2 — Timeline com arrastar e soltar (P2)

Os segmentos aparecem proporcionais à duração, com início, fim e playhead único; reordenar por arrastar **e** por teclado produz o mesmo resultado. Marcadores de attach/detach podem ser arrastados ou editados por valor numérico, sempre presos a segmento + tempo local.

**Aceitação:**
1. Arrastar e teclado geram a mesma ordem persistida; foco visível e anúncio acessível.
2. Mover um marcador para fora do segmento é recusado com explicação; reordenar segmentos leva os eventos junto.
3. A faixa do prop mostra o intervalo de presença derivado dos eventos.
4. Botão **Parar** volta ao início sem perder o rascunho.

## Fora de escopo

Velocidade/trim/crossfade (AC-5), vários props (AC-6), keyframes, layers, blend trees.

## Critérios de sucesso

- **SC-1**: abrir uma ação sem conhecer o UUID em ≤ 3 interações.
- **SC-2**: reordenação por arrastar e por teclado resulta em documentos idênticos (mesma revisão canônica).
- **SC-3**: nenhum evento perdido silenciosamente após reordenar ou duplicar (teste automatizado).
