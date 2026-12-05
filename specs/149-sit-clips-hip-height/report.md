# Relatório: spec 149 · Altura do quadril em Sitting Enter/Exit

**Branch**: `149-sit-clips-hip-height` (derivada da 145) · **Estado**: correção aplicada e medida; aguardando avaliação. Sem commit.

## Causa (confirmada)

No `UAL1_Standard.fbx`, as curvas Humanoid de raiz mostram a descida: `RootT.y` do Enter vai de 0,945 a 0,697 (−0,248 m), o Idle fica em 0,697 e o Exit sobe de volta. Essa altura estava como movimento de raiz (não baked na pose), e o preview e o runtime usam `applyRootMotion = false`, então ela se perdia: Enter terminava a 0,853 m e o Idle começava a 0,604 m (degrau de −25 cm); o Exit terminava a 0,679 m e a ação voltava a 0,93 m (+25 cm). Avaliando os clips no Ivo com `applyRootMotion = false` (caminho do runtime) o Unity reproduz os mesmos números do preview.

## O que mudou

- `UAL1_Standard.fbx.meta`: `loopBlendPositionY: 1` (Root Transform Position Y → Bake Into Pose) **só** em `Sitting_Enter` e `Sitting_Exit` (diff de 2 linhas).
- GLBs de preview regenerados só desses dois clips (`PrepareAnimationBatch`); IDs de clip iguais; `previewHash` mudou apenas neles.
- Novo `Tools/FreyjaStudioProof/glb-hip-height.mjs` (+ 3 testes): altura do quadril por clip e degrau nos cortes.

## Evidência (altura do quadril, m)

| Clip | Antes (início→fim) | Depois |
|---|---|---|
| Sitting Enter | 0,928 → 0,853 | **0,928 → 0,604** |
| Sitting Idle Loop | 0,604 → 0,604 | 0,604 → 0,604 |
| Sitting Exit | 0,604 → 0,679 | **0,604 → 0,928** |
| Corte Enter→Idle | −24,9 cm | **0,0 cm** |
| Corte Idle→Exit | 0,0 cm | 0,0 cm |

Outros clips medidos no Unity depois da mudança: Idle_Loop 0,928 e Walk_Loop 0,920 (sem alteração; só Enter/Exit foram tocados). `node --test` do Studio: 494/494 (491 + 3 novos).

## Varredura (FR-005, sem corrigir)

Clips Sit/Lie/Crouch/Enter/Exit/Kneel/Stand do UAL1 e UAL2 (altura do quadril início→fim): `Crouch_Idle_Loop` 0,506 e `Crouch_Fwd_Loop` 0,507 (constantes); `Sitting_Talking_Loop` 0,608; `Spell_Simple_Enter/Exit` ±1 cm. **Achados**: `Fixing_Kneeling` fica a 0,928 m (altura de pé) em toda a duração, o que sugere o mesmo problema (ajoelhado sem descer); `UAL2 Slide_Exit` vai de 0,133 a 0,173 m, e não termina na altura de pé (verificar com o par Slide). Não corrigidos.

## Limitações e pendências

1. **Play Mode com o NPC e o banco não foi executado**: a medição foi feita no mesmo caminho de animação do runtime (Ivo humanoide, `applyRootMotion = false`, playable manual). A altura final do Idle é a mesma de antes, então o assento aprovado não deve mudar; confirmar no jogo.
2. **Captura lateral no Studio (T008)** não feita: o autor deve conferir o preview regenerado (os GLBs estão em `Tools/FreyjaStudioProof/previews/`, ignorado pelo Git, montado somente leitura no Docker).
3. `SaveAndReimport` do importador reescrevia 760 linhas do `.meta` (descrição do avatar); a edição foi feita só nas 2 linhas e o diff confirmado.
4. `Studio/Prepared/Animations/animations.json` já estava modificado antes desta entrega; o diff agora mistura mudanças anteriores com o novo `previewHash` do Enter/Exit.
5. Console do Unity: só avisos antigos do UnityGLTF ("has no meta file"), sem relação.
