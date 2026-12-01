# Quickstart · 115 Ação do Studio na rotina do NPC

## Inventário de assets (T002)

| Caso | Asset | Caminho | Observação |
|---|---|---|---|
| Entrada/pegar | `PickUp_Table` | `Assets/_Project/Art/Animations/Tools/PickUp_Table.anim` | clip não-loop |
| Interação | `Interact` | `Assets/_Project/Art/Animations/Tools/Interact.anim` | clip não-loop |
| Arremesso | `FishingThrow01` | `Assets/_Project/Art/Animations/Tools/FishingThrow01.anim` | clip não-loop |
| Loop com prop | `Fishing01_Loop` | `Assets/_Project/Art/Animations/Tools/Fishing01_Loop.anim` | loop; substitui a vassoura (não existe no projeto) |
| Prop de loop | `FishingRod` | `Assets/_Project/Art/Props/Tools/FishingRod.prefab` | substituto presente para a vassoura |
| Balde (coleta de água) | `WaterBucket` | `Assets/_Project/Art/Props/Tools/WaterBucket.prefab` | prop do caso real de água |
| Clips de referência em Play Mode | `UAL1_Standard.fbx` (GUID `5e220a3c389264677988ae10c5482184`) | `Assets/ThirdParty/Quaternius/Universal Animation Library/UAL1_Standard.fbx` | fixture da 114 |

Decisões:

- Vassoura e clip de varrer não existem no projeto. Caso "loop com prop" usa `Fishing01_Loop` + `FishingRod` (substituto presente), registrado aqui conforme a spec.
- Caso real de água: `WaterBucket` com pegar/segurar/soltar.

## NPCs humanoides para a cena de teste (T003)

- Ivo Batista (rig de autoria das animações, `IvoBatista`).
- Bento (`Assets/_Project/Art/Characters/Residents/Bento044`), rig diferente, usado para o caso "rig diferente só avisa".
- Teresa, se houver rig humanoide disponível.

A cena de teste não é um arquivo novo: os testes Play Mode montam os dois NPCs em código a partir dos rigs, como a 114 faz em `StudioActionLifecyclePlaybackTests.cs`. Isso evita tocar em cena de projeto. Registrado como decisão fora do plano.

## Evidências a preencher

- Capturas do Schedule Editor (T010): pendentes.
- Capturas do Game View com dois NPCs (T013): pendentes.
- BuildReport do Player (T014): pendente.

## Tolerâncias de equivalência (T003, definidas antes de medir)

Valores da R1 citados na spec (US3), registrados antes de qualquer medição do preview contra o Unity:

- Posição da mão e do prop: 5 mm, em espaço do personagem.
- Rotação da mão e do prop: 1°.
- Escala do prop: 1%.
- Instantes: início e meio de cada fase, fronteiras entre fases e uma iteração intermediária.

Nenhuma medição foi feita nesta entrega. O relatório de equivalência (US3) fica pendente.
