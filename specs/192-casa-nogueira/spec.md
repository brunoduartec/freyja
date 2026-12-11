# Spec 192 — Casa Nogueira modular na ilha v3

**Branch:** `192-casa-nogueira` (sobre `190-casa-costa`, que já leva a 191 da praia) · **Data:** 11/12/2026 · **Pedido:** Bruno, pela thread do projeto: Casa Nogueira com interior ao lado da padaria (181), mesmo processo das casas 187/189/190.

## Objetivo
Montar a casa de Bento, Joana e Rita Nogueira com interior, a partir da planta `casa-nogueira` (página 9 de `plantas-freyja.pdf`; 5,4 × 7,2 m, dois pisos), no lote "Nogueira" da ilha v3, vizinho da padaria, andável sem bloqueios.

## Planta (design/plantas/casa-nogueira)
- **Térreo:** sala-cozinha num salão só (4,5 × 5,4): sofá na parede esquerda (y 3,6–5,1), aparador com as contas da venda na parede esquerda junto da fachada (objeto de missão), mesa de 3 no meio, pia sob a janela direita, fogão na parede direita, cesto de pão junto do lavabo; escada ao longo do fundo (x 0,9–4,4) subindo para +x; lavabo fechado no canto do fundo à direita. Porta no meio da fachada.
- **Superior:** quarto do casal na frente (5,4 × 3,6: cama de casal com a cabeceira na parede do fundo do quarto, guarda-roupa, criado com despertador), quarto de Rita atrás (4,5 × 2,7: cama ao longo do vão da escada, mesa, cadernos de pedidos na parede esquerda — objeto de missão), circulação à direita (x 4,5–5,4), armário no canto do fundo à esquerda.
- **Janelas:** iguais às da Casa Batista — térreo fachada 0,9 e 4,5, esquerda 2,7 e 4,5, direita 2,7; superior fachada 0,9 e 4,5, esquerda 1,8 e 4,95, direita 1,8.

## Aceite
1. Prefab `Casa_Nogueira_192` com o kit modular; peças novas exportadas sem materiais embutidos.
2. Lote "Nogueira" com a casa ativa (`cabe: true`), menu para voltar à L1.
3. Teste a pé no Play Mode sem bloqueio (térreo, escada, superior, volta por fora); Console sem erros novos.
4. Fotos com a câmera do jogo, inventário (CSV, pranchas, página) e página privada.
5. Sem merge na main e sem push até a avaliação do Bruno.

## Decisões
- Casca (paredes, janelas, escada, lavabo, armário, circulação) igual à da Casa Batista, que tem a mesma planta de paredes.
