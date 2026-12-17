# 219 · Categoria de pega "alça"

**Branch**: `219-categoria-alca` · **Data**: 17/12/2026 · **Status**: concluída e avaliada em 17/12

## Problema

Cada template guarda um prop. Balde, cesto e regador são segurados do mesmo jeito, mas pedem templates e ajustes separados, e um objeto novo recomeça do zero.

## Proposta

- A **categoria "alça"** guarda, uma única vez, a mão e como a alça assenta nela.
- Cada **objeto** guarda só a categoria e o ponto de pega (onde fica a alça e para que lado é "cima" e "frente").
- Um **template de categoria** junta animação e categoria, e vale para todo objeto dela.

## Uso no Studio

1. Na tela Template, escolho a categoria "alça", uma animação e um objeto para a prévia.
2. Ajusto a mão. O ajuste vale para os três objetos, e troco o objeto da prévia para conferir.
3. Se só um objeto ficar torto, ajusto o ponto de pega dele, sem mexer nos outros.

## Escopo do teste

- Objetos: balde, cesto e regador.
- Três templates compartilhados: **pegar**, **segurar parado** e **caminhar**.
- Mão padrão da categoria: **esquerda**, a do ajuste já calibrado "Pegar balde", que serve de ponto de partida.

## Requisitos

- **R1.** Mudar o ajuste da categoria atualiza os três objetos, sem editar template por template.
- **R2.** Mudar o ponto de pega de um objeto não altera os demais.
- **R3.** Incluir um objeto de alça novo pede só categoria e ponto de pega. Os três templates passam a valer para ele.
- **R4.** O que o Studio mostra é o que o Unity mostra, inclusive o limite de tamanho do prop.
- **R5.** Templates, ações e pontos atuais continuam abrindo e funcionando como hoje.

## Aceite

- Com um ajuste de categoria e um ponto de pega por objeto, os três ficam com a alça na mão nas três animações, no Studio e em Play Mode. A avaliação visual é sua.
- "Pegar balde" fica visualmente igual ao de hoje.
- Um quarto objeto de alça (de teste) funciona sem template novo.

## Fora do escopo

- Outras categorias (cabo longo, item pequeno, caixa) e categorias de estação.
- Ações pedirem "um item de alça" em vez de um prop específico.
- Ajustes próprios de objeto, como regar com o regador.
- Apagar ou converter os templates que já existem para balde, cesto e regador. Ficam como estão.
- Segunda mão e correção por IK.
