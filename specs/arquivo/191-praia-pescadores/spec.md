# Spec 191 — Praia de pescadores na ilha v3

**Branch:** `191-praia-pescadores` (a partir de `190-casa-costa`) · **Data:** 11/12/2026 · **Status:** implementada, aguardando avaliação

## Pedido
Bruno (10–11/12): "achei que tem muito coqueiro; faça um estudo de como melhorar a estética da praia" e, depois do estudo, "aplique o seu recomendado" (opção B, praia de pescadores).

## Contexto (observado)
- A spec 188 pôs 10 coqueiros numa faixa estreita; sem variação de altura viraram uma fileira, e a areia ficou vazia.
- Estudo com quadros reais do jogo (grama GPU incluída): página privada "Estudo da praia da ilha v3".

## Requisitos
1. 3 coqueiros em 2 grupos (2 + 1), alturas de 0,7× a 1,25× e inclinação de 6° a 18°; tronco com colisão, copa sem.
2. Os 2 barcos do cais (cópias) puxados para a areia, sem `MooredBoat`, com colisão simples.
3. Objetos de pesca provisórios (primitivas): caixas de peixe, rede em estacas, 2 troncos trazidos pelo mar, conchas.
4. Capim de duna: tufos do `CoastalGrass` em manchas na borda areia/grama, num `CoastalGrass` próprio ("Capim de duna") com layout próprio.
5. Menu `Freyja/Terreno 174/Refazer só a praia da ilha v3 (spec 188)` refaz tudo isso sem regerar a ilha.

## Fora do escopo
Areia molhada, textura/cor da areia, borda areia/grama por pintura de terreno, luz e modelagem final dos objetos de pesca (etapa 2 da recomendação).
