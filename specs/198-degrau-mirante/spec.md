# Spec 198 — Degrau de 0,41 m no caminho do mirante da ilha v3

**Branch:** `198-degrau-mirante` (sobre `197-v3-inicio-jogo`, pilha local, sem push nem merge) · **Data:** 12/12/2026 · **Estado:** rascunho, aguardando aprovação do Bruno
**Origem:** achado do teste a pé da spec 197.

## Problema
No percurso cais → largo → igreja → ruína → mirante, com o `CaisPlayerController` real e input simulado, o jogador chega sem travar até ≈ (12,9; 46,0) (coordenadas locais da v3; mundo x + 400) e para contra um degrau de terreno de ≈ 0,41 m no trecho entre o ponto (14,5; 45,5) e o mirante (10,5; 47,5). O `stepOffset` do personagem é 0,40 m, então o degrau passa por pouco. A spec 174 registrava o mirante alcançado (posição final (10,1; 25,5; 49,5)), logo o relevo ou o ponto mudou depois dela. Esta entrega não tocou no terreno.

## Objetivo
Dar ao jogador um acesso contínuo ao mirante, sem degrau acima de 0,25 m no percurso e sem mexer no resto do relevo.

## Passos
1. Medir o degrau: perfil de altura do terreno e colisores ao longo de `rota_fundos`/`trilha_leste` entre (12; 44) e (10; 50), e qual mudança (spec 175, 183 ou outra) o criou.
2. Corrigir na origem: o gerador `BuildTerrain174` (patamar ou rampa do mirante, lido de `layout.json`) em vez de editar o terreno à mão, para que rodar de novo dê o mesmo resultado.
3. Refazer o teste a pé até o mirante e anotar o tempo.

## Aceite
1. Cais → largo → igreja → ruína → mirante a pé, sem travar, escorregar nem recuperar, com o controle real e input simulado.
2. Nenhum degrau acima de 0,25 m entre (12; 44) e o mirante, medido por raio vertical a cada 0,25 m.
3. Resto do terreno inalterado: alturas dos 21 lotes e do largo com o mesmo desvio da spec 174 (≤ 0,10 m de planicidade).
4. Console sem erros novos.

## Fora de escopo
Nova rota, mudança de posição do mirante, visual dos degraus, push e merge na `main`.
