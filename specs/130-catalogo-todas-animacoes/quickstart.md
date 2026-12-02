# Quickstart: catálogo de animações (spec 130)

Registro do T001 (parte Unity), feito em 02/12/2026 no Editor Unity 6000.3.25f1.

## Gate

- `main` contém a spec 128 (`664fab5c feat(128)`, incorporada pelo merge `64d98a22` na branch 119). A branch de trabalho é `130-catalogo-todas-animacoes`.
- As duas pastas de pacotes existem no projeto Unity.

## Pacotes (contagem real no Editor)

| Pasta | FBX | Clipes reais | Prévias `__preview__` ignoradas | FBX sem clipe | FBX humanoides |
|---|---|---|---|---|---|
| `Assets/ThirdParty/Kevin Iglesias/Human Basic Motions FREE` | 119 | 118 | 118 | 1 (`HumanM_Model.fbx`, ignorado) | 119 |
| `Assets/Kevin Iglesias/Human Animations` | 9 | 9 | 9 | 0 | 9 |
| `Assets/_Project/Art/Animations/Tools` (`.anim`) | 0 | 4 | 0 | 0 | não aplicável (clipes `.anim`) |

Total esperado no catálogo com as três pastas ativas: **131 clipes** (118 + 9 + 4). Cada FBX de pacote tem um clipe real e um `__preview__` criado pelo importador, que é ignorado.

## Configuração atual (antes da spec 130)

`ProjectSettings/FreyjaStudioFolders.json` (arquivo do usuário, não versionado pela spec):

- `models`: `Assets/_Project/Art/Characters/Residents`
- `animations`: `Assets/ThirdParty/Quaternius/Universal Animation Library` (campo único; o Unity sobrescrevia para `Tools` pela regra fixa da spec 120)
- `props`: `Assets/_Project/Art/Props/Gameplay`
- `animationOutput`: `Assets/_Project/Studio/Prepared/Animations`
- `propOutput`: `Assets/_Project/Studio/Prepared/Props`

Estado do catálogo antes da mudança: 4 clipes em `Tools`, todos `ready`.

## Verificação de varredura (Edit Mode, `StudioProofAnimationCatalogTests.RealProjectScanCountsAllAnimationFolders`)

- Clipes: 131 (`ready` 4, `not-prepared` 127).
- Primeira varredura: 257 ms; segunda: 7 ms (limite: 10 s).
- Relatório gravado em `$TMPDIR/freyja-130-real-scan.txt` pelo teste.

## Sugestões do pedido de pastas

Varredura rasa retornou `Assets/ThirdParty/Quaternius/Universal Animation Library` (1 FBX humanoide) além dos dois pacotes Kevin Iglesias, que são sugestões conhecidas.
