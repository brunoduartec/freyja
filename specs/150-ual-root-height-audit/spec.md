# Feature Specification: Auditoria e aviso de altura de raiz nos clips UAL1/UAL2

**Feature Branch**: `150-ual-root-height-audit`

**Created**: 2026-12-05

**Status**: Draft — aguarda aprovação. Nenhum plano, tarefa ou código foi iniciado.

**Input**: achado da spec 149 (Sitting Enter/Exit perdiam ±25 cm de altura porque a descida estava no deslocamento da raiz, descartado com `applyRootMotion = false`). Uma varredura rápida em 05/12/2026 mostrou outros clips do UAL1/UAL2 com o mesmo padrão. Parte da branch da 149 (a correção do bake e o script `glb-hip-height.mjs` nascem lá).

## Problema

Em clips Humanoid do Quaternius, a variação vertical do corpo pode estar em `RootT.y` (raiz) e não na pose do quadril. O Studio e o runtime usam `applyRootMotion = false`; então essa altura se perde, o personagem "salta" em cortes e termina a ação na altura errada. Ninguém percebe até testar o clip. Hoje o catálogo **não avisa**.

Varredura (86 clips; clips com variação de raiz Y > 4 cm cuja altura do quadril **não** acompanha; `raiz` início→fim / `quadril` início→fim, em metros):

| Clip | Raiz | Quadril | Leitura provável |
|---|---|---|---|
| UAL1 Death01 | 0,95→0,12 | 0,93→0,95 | cai/deita: **perde ~0,8 m** |
| UAL2 LayToIdle | 0,08→0,95 | 0,10→0,06 | levantar do chão: perde ~0,9 m |
| UAL2 Slide_Start / Slide_Exit | 0,92→0,22 / 0,22→0,92 | 0,87→0,83 / 0,13→0,17 | perde ~0,7 m |
| UAL2 Hit_Knockback | 0,62→0,11 | 0,64→0,63 | cai: perde ~0,5 m |
| UAL1 Jump_Start, Roll; UAL2 NinjaJump_Start/Land, Shield_Dash | variação 0,3–0,4 m | quase constante | **arco de salto/rolamento**: em geral deve vir do jogo, não do clip |
| UAL2 Melee_Hook(_Rec), Sword_Regular_A/B/C (+Rec) | 0,1–0,3 m | parcial | agachar durante o golpe: perda moderada |

Clips **já usados** em ações salvas: o trio Sitting (corrigido na 149) e `Fishing01_Loop`, `FishingThrow01`, `Interact`, `PickUp_Table` (sem variação de raiz: **não afetados**). `Fixing_Kneeling` também não tem o problema (raiz constante; a altura de pé é a do próprio clip).

## User Scenarios & Testing

### User Story 1 — Saber quais clips perdem altura (Priority: P1)

Um **relatório reutilizável**, gerado no Unity, lista todos os clips das bibliotecas UAL por: variação de `RootT.y`, altura do quadril (início/fim/faixa) avaliada com `applyRootMotion = false`, perda estimada e classe (**perde altura**, **arco de locomoção**, **ok**).

**Independent Test**: rodar o relatório e conferir que o trio Sitting após a 149 aparece como "ok" e `Death01`, `LayToIdle`, `Slide_*` como "perde altura".

**Acceptance Scenarios**:
1. **Given** as bibliotecas UAL1/UAL2, **When** o relatório roda, **Then** todos os 86 clips são classificados, com o mesmo método de medição da 149 (quadril via playable manual, `applyRootMotion = false`).
2. **Given** um clip com bake aplicado, **When** o relatório roda de novo, **Then** ele passa de "perde altura" para "ok" sem alterar os demais.

### User Story 2 — Aviso no Studio ao preparar um clip (Priority: P1)

Ao preparar um clip, o catálogo registra um **aviso não bloqueante** quando a altura de raiz é perdida ("este clip perde ~25 cm de altura; o personagem pula nos cortes") e o seletor de animações do Composer o mostra junto ao clip.

**Independent Test**: preparar `Death01` e ver o aviso no seletor; preparar `Idle_Loop` e não ver aviso; `Sitting_Enter` corrigido não tem aviso.

**Acceptance Scenarios**:
1. **Given** clip que perde altura, **When** preparado, **Then** o item do catálogo traz o aviso (campo de diagnóstico existente), o estado continua "ready" e o clip pode ser usado.
2. **Given** arco de locomoção (ex.: `Jump_Start`), **When** preparado, **Then** o aviso é informativo ("altura vem do jogo"), sem sugerir correção.
3. **Given** catálogo já preparado antes desta entrega, **When** o Studio abre, **Then** nada quebra; clips antigos recebem o aviso na próxima preparação.

### User Story 3 — Corrigir só os clips que o autor decidir adotar (Priority: P2)

Para cada clip que o autor decidir usar **e** que perca altura (candidatos iniciais: `Death01`, `LayToIdle`, `Slide_Start/Exit`, `Hit_Knockback`), aplicar o bake de altura da raiz na importação (método da 149) só nele, regenerar o preview e remedir. Clips de arco de locomoção ficam de fora por padrão.

**Independent Test**: por clip corrigido, degrau de altura nos cortes ≤ 2 cm e demais clips inalterados (diff de `.meta` só nas linhas do clip).

## Edge Cases

- Bake de Y em clip que **precisa** do movimento de raiz no jogo (pulo, rolamento): proibido por padrão; o autor decide caso a caso.
- Clips não Humanoid ou sem `RootT.y` (sem curva de raiz) são ignorados no relatório.
- Mudar a importação de clip já usado em ação salva: só com medição antes/depois e sem alterar IDs (`guid:localFileId`).
- UAL2 vem da spec 144 (`Slide_*` etc.): corrigir um clip do UAL2 não pode mudar os do UAL1.

## Requirements

### Functional Requirements

- **FR-001**: Ferramenta de Editor (Unity) que mede, por clip das bibliotecas UAL, `RootT.y` início/fim e altura do quadril início/meio/fim com `applyRootMotion = false`, e emite JSON mínimo (`status/processed/errors` + linhas por clip) e uma tabela em Markdown.
- **FR-002**: Classificação por regra documentada e testada: `perde altura` (variação de raiz > 4 cm que o quadril não acompanha em ≥ 50%), `arco de locomoção` (nome/uso: Jump, Roll, Dash, Ninja e semelhantes ou lista explícita), `ok`.
- **FR-003**: O preparo de clip (`StudioProofExporter`/catálogo) grava um aviso não bloqueante no campo de diagnóstico do item quando a classe é `perde altura` ou `arco de locomoção`; sem mudar `state`, IDs nem hashes de clips sem aviso.
- **FR-004**: O seletor de animações do Composer (`animation-picker.js`) mostra o aviso junto ao clip, sem impedir seleção; sem mudança de schema da ação, API ou MCP.
- **FR-005**: Bake de altura só nos clips aprovados pelo autor (US3), com a mesma verificação da 149 (`glb-hip-height.mjs`) e diff mínimo do `.meta`.
- **FR-006**: Testes: Node para classificação e para a exibição do aviso; teste de Editor (Edit Mode) para a medição em 2 clips conhecidos (Enter corrigido = ok; um clip sem bake = perde altura).

### Key Entities

- **Relatório de altura de raiz**: lista por clip (biblioteca, nome, raiz Y início/fim, quadril início/meio/fim, perda estimada, classe).
- **Aviso de clip**: texto curto no diagnóstico do item do catálogo; não altera o estado de preparo.

## Success Criteria

- **SC-001**: O relatório cobre 100% dos clips Humanoid das duas bibliotecas (hoje 86) e reproduz os números da 149 para o trio Sitting (±1 cm).
- **SC-002**: Nenhum clip já usado em ação salva muda de altura (≤ 1 mm) por causa desta entrega.
- **SC-003**: Todo clip classificado como "perde altura" mostra o aviso no seletor do Composer; nenhum clip "ok" mostra.
- **SC-004**: Para cada clip corrigido na US3, degrau de altura nos cortes ≤ 2 cm medido no preview regenerado; `node --test` sem regressão.

## Assumptions

- O método de medição e a correção (bake na importação) são os da spec 149; esta entrega **depende** dela (e, para o merge, da 143/145).
- Quais clips do UAL2 e UAL1 entram em uso é decisão do autor; sem decisão, a US3 não executa e o relatório + aviso já entregam o valor da US1/US2.
- A tabela do Problema é uma varredura rápida e será refeita pela ferramenta (FR-001) antes de qualquer correção.
- Aplicar o bake a clips de arco (pulo, rolamento) e redesenhar a altura no runtime (root motion Y controlado pelo jogo) é outra entrega.
