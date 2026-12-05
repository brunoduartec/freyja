# Plano · 154 Botão de interação contextual

**Spec** [spec.md](spec.md) · **Escopo aprovado** banco (US1+US2). US3 fica fora.

## Abordagem

Módulo novo e isolado no jogador, em `Assets/_Project/Scripts/Prototype/` (Assembly-CSharp, já enxerga `Freyja.SmartObjects.Runtime`). O código de NPC (`NpcUnityActivityPorts`, `NpcWorldRuntimeDriver`) não é alterado (FR-008). Reutiliza-se apenas a API do registro.

1. **Seleção** — `PlayerInteractionSelector` (lógica pura + testes EditMode): consulta `SmartObjectRegistry.FindCandidates(posição, activityIds jogáveis)`, descarta slots não livres, escolhe o alvo por distância/frente com histerese (alvo atual só troca se o novo for ≥ 0,25 m mais próximo). Consulta a ~5 Hz, não por frame.
2. **Sessão** — `PlayerInteractionController` (MonoBehaviour no jogador), máquina de estados `Idle → Approaching → Entering → InUse → Leaving → Idle`:
   - `TryReserve` + `TryOccupy` via `SmartObjectReservationOwner` do jogador; falha cancela sem estado parcial.
   - `ControlEnabled=false`; caminhada automática até `Approach` (`CharacterController.Move`, timeout 5 s); alinha a `Pose` (posição e rotação, tolerância da pose existente).
   - Sentado: animação `sit` e prompt "Levantar". Levantar: volta à posição `approach`, `Release`, `ControlEnabled=true`.
   - Cancelamento por teleporte/`ResetTo`/objeto desativado/handle inválido libera tudo.
3. **Animação do jogador** — risco principal. A tarefa T1 é um spike: o `Animator` do jogador (`PlayerWalkAnimation`: Idle/Walk/Run/Jump/StairAscent) não tem estado de sentar; o clipe `sit_idle` está no perfil de NPC `SharedResidentProfile.asset`. Decidir em T1 entre (a) adicionar um estado `Sit` ao controller do jogador com o clipe existente, ou (b) tocar o clipe via `PlayableGraph`. Sem criar clipe novo.

   **Decisão T1 (2026-12-05):** opção (a). O `SharedResident.controller` já tem os estados `Base Layer.Sitting_Idle_Loop` e `Base Layer.Sitting_Exit` (binding `sit_idle`/`stand_up` do `SharedResidentProfile`). Replicar esses dois estados, com os mesmos clipes, no `Protagonista.controller` do jogador por script de Editor/MCP, e chamar `CrossFadeInFixedTime` (0,12 s). A confirmação de que o clipe serve no rig do protagonista fica para o Play Mode (M3). Se não houver clipe compatível com o rig, registrar a limitação e entregar com pose estática alinhada.
4. **Prompt e entrada** — `PlayerInteractionPrompt` (uGUI `Text`, mesmo estilo de `controlsText`) em posição fixa. Ação `Interact` no `InputSystem_Actions.inputactions` (E / gamepad sul), clonada como `CaisSessionController` faz. Rótulo pelo dispositivo ativo.
5. **Cena** — adicionar os componentes ao jogador e ao Canvas na `Ilha_Principal`; atividades jogáveis lidas dos `ActivityIds` (`sit`) em lista configurável, nada de ID fixo de objeto (FR-007).
6. **Pausa** — o prompt não aparece com diálogo/modal aberto (`CaisSessionController.IsModalOpen`) nem sem captura.

## Verificação

Testes EditMode do seletor (histerese, slot ocupado/desabilitado, desempate) e da máquina de estados com doubles; Play Mode na `Ilha_Principal` por `validacao-manual.md` (M1–M11); compilação e Console limpos; testes existentes de `SmartObjects085` e `NpcScheduling` verdes.

## Delegação

Haiku (`implementer`) implementa T2–T6 uma tarefa por vez; Sonnet revisa e o `validator` confere no Editor. T1 (spike) é feito em sessão principal.
