# Relatório: spec 150 · Auditoria e aviso de altura de raiz (UAL1/UAL2)

**Branch**: `150-ual-root-height-audit` (derivada da 149) · **Estado**: US1 e US2 entregues; US3 (bake por clip) aguarda a decisão do autor. Sem commit.

## O que mudou

- **Classificador** (`StudioRootHeightClassifier`): limiar de 4 cm e 50%; arco por `Jump|Roll|Dash|Ninja|Leap`; gera o texto do aviso.
- **Sonda** (`StudioClipHeightProbe`): `RootT.y` início/fim e quadril em 11 amostras, avaliado com `applyRootMotion = false` (mesmo método da 149).
- **Relatório** (`StudioClipHeightReport`, menu "Freyja/Studio Proof/Relatório de altura de raiz"): `Tools/FreyjaStudioProof/validacao-manual/altura-raiz-ual.{json,md}`.
- **Catálogo**: campos novos e opcionais `heightClass` e `heightWarning` no item; `StudioProofExporter` roda a sonda após o preparo (try/catch; falha só gera `LogWarning`). O `diagnostic` e o `state` não são tocados.
- **Studio**: `animation-catalog-state.js` repassa o aviso; `animation-picker.js` (+ `.picker-warning`) o mostra junto ao clip, sem alterar seleção.

## Evidência

| Verificação | Resultado |
|---|---|
| Edit Mode (assembly `Freyja.StudioProof.EditModeTests`) | **221/221** (inclui 9 do classificador e 2 da sonda) |
| `node --test` | **499/499** (494 + 5 novos) |
| Relatório | 86 clips, 0 erros: **69 ok · 12 perde-altura · 5 arco** |
| Trio Sitting e `Fixing_Kneeling` | `ok` |
| Prova de ponta a ponta | `Death01` preparado: aviso "perde ~80 cm de altura; o personagem pula nos cortes"; `Idle_Loop` sem aviso; `state` ready |
| `previewHash` | mudou só em `Sitting_Enter`/`Sitting_Exit` (spec 149) |

### Clips que perdem altura (a decidir na US3)

`Death01` (~0,80 m), `LayToIdle` (~0,82), `Slide_Start`/`Slide_Exit` (~0,65), `Hit_Knockback` (~0,50), `Sword_Regular_A/A_Rec/B/B_Rec/C` (0,09–0,31), `Melee_Hook`/`Melee_Hook_Rec` (~0,2). **Arcos** (a altura deve vir do jogo): `Jump_Start/Land`, `Roll`, `NinjaJump_Start`, `Shield_Dash`.

## Desvios e limitações

1. Classificação testada em Edit Mode (C#) em vez de Node (plano). O Node cobre repasse e exibição.
2. O Haiku usou `GetComponent<Animator>()` na sonda; o Animator do Ivo está num filho, e os 2 testes da sonda falharam até eu trocar para `GetComponentInChildren`.
3. A "perda" é `Δraiz − |Δquadril|` (Sitting_Enter antigo daria ~17 cm, enquanto o degrau visível no corte é ~25 cm). Serve de ordem de grandeza; a classe não depende disso.
4. `Roll` casa por substring, então nomes como "Scroll" virariam arco; nenhum clip UAL é afetado hoje.
5. Os previews do Docker só mostram o aviso no seletor depois de reconstruir a imagem (o `animation-picker.js` está na imagem). A exibição está coberta por teste Node, mas **não foi vista no navegador**.
6. O catálogo `Studio/Prepared/Animations/animations.json` não recebe os campos novos (só o `source-catalog.json` lido pelo Studio recebe).
7. Console do Unity: só avisos antigos do UnityGLTF ("has no meta file").
