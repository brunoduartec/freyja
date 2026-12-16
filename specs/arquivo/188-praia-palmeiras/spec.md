# Spec 188 — Praia da ilha v3 sem pedras e com coqueiros

**Branch:** `188-praia-palmeiras` (a partir de `187-casa-neves`) · **Data:** 10/12/2026 · **Status:** entregue, aguardando avaliação

## Pedido
Bruno (10/12): "quando terminar quero que ajuste a praia. Não quero aquelas pedras. Quero que tenha umas palmeiras".

## Contexto (observado)
- O gerador `BuildTerrain174` punha 48 pedras do kit 020 ("Pedras da costa") na linha d'água de toda a costa baixa; 11 delas na praia grande do sul (polígono `beach`), brancas e grandes sobre a areia.
- A ilha atual tem um coqueiro (`BeachPalm`, Nature032, "Praia — coqueiro"); é o único modelo de palmeira do projeto.

## Requisitos
1. A ilha v3 deixa de gerar as pedras da costa (flag `GerarPedrasCosta = false`); o sorteio continua igual para não mudar arbustos e flores.
2. Coqueiros `BeachPalm` na faixa seca da praia, em grupos soltos de 1 a 3, longe da água, das ruas, dos lotes e do cais; 6 a 8 m de altura.
3. Tronco com colisão (cápsula de 0,22 m), copa sem; a praia continua inteira caminhável.
4. Menu `Freyja/Terreno 174/Refazer só a praia da ilha v3 (spec 188)` para refazer só a praia.

## Decisões
- As pedras saem de toda a costa da v3, não só da praia: todas ficavam sobre areia (a areia cobre a costa baixa inteira). As pedras da travessia na maré baixa ficam.
- 10 coqueiros, para "umas palmeiras"; com 17 a praia virava uma fileira fechada.

## Fora do escopo
Pedras e coqueiro da ilha atual; outras plantas de praia; mudar o relevo ou a areia.
