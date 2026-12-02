# Quickstart: Templates no Composer e reprodução da ação (spec 129)

## Pré-condições verificadas (T001, 01/12/2026)

- 117 e 118 estão na `main` (commits `77f1ec7`…`1cbdab7`; 118 fechada em `1cbdab7`).
- Branch `129-template-in-composer` parte de `1cbdab7`.
- Linha de base: `cd Tools/FreyjaStudioProof && npm test` = 171/171.
- Leitura feita: `tool-template-state.js` (`templateToBoneLocal` / `boneLocalToTemplate` dividem e multiplicam
  posição e escala pela escala relativa da mão; o pivô não é escalado) e `ToolUseTemplatePlayer.cs` +
  `ToolUseTemplate.AttachProp` (posição = `localPosition / handScale + rotação·(pivô ⊙ escala)`, com o modelo
  deslocado por `-pivô`).

## Templates de teste

Os templates abaixo são do autor e são somente leitura para esta spec. Não editar nem apagar.

| Arquivo | Nome | Clip (animação) | Prop | Mão | Observação |
|---|---|---|---|---|---|
| `Pegar_balde.tooluse` | Pegar balde | `PickUp_Table` | WaterBucket | LeftHand | Escala 1,487832; pivô não nulo (`0, 0.002709, 0.176409`) |
| `Pescar_com_vara.tooluse` | Pescar com vara | `Fishing01_Loop` (loop) | FishingRod | RightHand | Clip em loop: só na fase Execução; pivô não nulo |
| `Lancar_a_vara.tooluse` | Lançar a vara | `FishingThrow01` | FishingRod | RightHand | Mesmo prop de "Pescar com vara"; escala 1 |

Os dois primeiros estão modificados e o terceiro é novo e não rastreado, todos fora do escopo do commit.

## Como usar nos testes

- Na aba Ação, "Adicionar template" com "Pegar balde" na Entrada e "Pescar com vara" na Execução.
- Para testes de gravação que precisem de template próprio, criar um arquivo com nome de teste (ex.: `Teste_129_*.tooluse`) e apagá-lo ao fim.
