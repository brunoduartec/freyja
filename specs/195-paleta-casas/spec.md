# Spec 195 — Paleta e materiais das casas modulares da ilha v3 (Etapa 1)

**Branch:** `195-paleta-casas` (sobre `194-casa-marcal-raul`, pilha local, sem push) · **Data:** 11/12/2026 · **Pedido:** Bruno, no cartão de decisão de 11/12 ("B · Por família, em 2 etapas"; estudo em `.utmp/estudo-vida-ilha/casas.json`). Esta spec trata só da Etapa 1.

## Objetivo
Hoje as 10 casas modulares usam o mesmo reboco creme, as mesmas portas e venezianas azul-petróleo e a mesma telha laranja. A ideia é dar a cada família uma combinação própria de reboco, cor de porta/veneziana, telha e chaminé, mantendo a paleta creme/terracota/verde, PS1 e Built-in.

## Variantes
- **Reboco** (6 texturas de 32 a 64 px, filtro Point): creme atual, caiado branco, ocre, rosa pálido, terracota clara e pedra aparente no térreo. Matizes (esverdeado, manchado, gasto) e a barra pintada saem da mesma textura, com cor ou faixa no térreo.
- **Porta/veneziana:** azul-petróleo (atual), verde, vermelho-óxido e madeira natural. `madeira_escura` já existe e entra só na Nogueira.
- **Telha:** laranja (atual), tostada ou com musgo. **Chaminé:** posição atual, no lado oposto ou retirada.

## Combinação por família
| Casa | Reboco | Porta/veneziana | Telha | Chaminé |
|---|---|---|---|---|
| Gomes | pedra no térreo, creme gasto em cima | madeira natural | musgo | lado trocado |
| Neves | creme esverdeado | madeira natural | laranja | atual |
| Batista | ocre | verde | tostada | lado trocado |
| Costa | caiado | azul-petróleo | laranja | sem |
| Nogueira | terracota clara | escura | tostada | atual |
| Seixas | pedra no térreo, creme em cima | vermelho-óxido | musgo | atual |
| Faria (Teresa) | rosa pálido | verde | laranja | lado trocado |
| Moura (Cecília) | caiado | verde | tostada | sem |
| Marçal (Artur) | caiado com barra azul | azul-petróleo | laranja | atual |
| Marçal (Raul) | creme manchado | vermelho-óxido | tostada | lado trocado |

Contam como vizinhas as casas a até 20 m uma da outra: Raul–Artur, Artur–Gomes, Moura–Faria (Teresa), Moura–Nogueira, Batista–Neves, Batista–Costa e Neves–Costa. Em todos esses pares o reboco é diferente.

## Implementação
- Os materiais e as texturas novos ficam em `Assets/_Project/` e são versionados com os `.meta`. Eles reaproveitam os shaders atuais do kit, e nenhuma peça recebe material embutido.
- A aplicação será feita por um script Editor reaplicável, com uma tabela por casa e troca por instância ou prefab. Rodá-lo de novo não muda nada.
- Interiores, volumes, lotes e prédios que não são casas modulares não mudam.

## Aceite
1. As 10 casas ficam com a combinação da tabela, e nenhuma vizinha repete a combinação nem o reboco.
2. Quadros com a câmera do jogo, antes e depois, da rua (16) e do mirante (02).
3. Console sem erros novos depois da compilação e no Play Mode.
4. Custo-alvo de até 25 pts do limite de 5 h.

## Fora de escopo (Etapa 2)
Volumes novos, objetos do ofício, props e mudanças de lote, começando pela Batista. Também ficam de fora push e merge na `main` antes da avaliação do Bruno.

## Resumo da entrega (11/12)
- As 10 casas foram alteradas por prefab. O gerador da ilha v3 instancia esses prefabs, e o script `Tools/PaletaCasas195/Aplicar.cs` pode ser reaplicado com o mesmo resultado.
- A face externa das paredes e empenas foi separada em cópias das malhas. Por dentro o reboco continua creme. Portas e venezianas são uma peça só, então a cor nova aparece também pelo lado de dentro.
- A `Casa_Marcal_173` também está na `Island023` antiga e muda junto.
- O Console não mostrou erros novos, e no Play Mode não houve erros. Os quadros de antes e depois estão em `evidencias/`. O custo em pontos não foi medido exatamente: o limite de 5 h estava em 86% ao fim.
