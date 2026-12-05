# Feature Specification: Altura do quadril nos clips Sitting Enter e Exit

**Feature Branch**: `149-sit-clips-hip-height`

**Created**: 2026-12-05

**Status**: Draft — aguarda aprovação. Nenhum plano, tarefa ou código foi iniciado.

**Input**: observação do autor na ação "Sentar no banco" (v5, `864d3158-…`): no Studio o personagem "cai" ao passar de **Sitting Enter** para **Sitting Idle Loop**. Parte da branch da 145 (a `main` local não pôde ser usada); numeração 149 porque 144–148 já existem em outras branches.

## Problema (medido em 05/12/2026)

Altura do `mixamorig:Hips` nos GLBs de preview dos três clips do UAL1 (Ivo em pé: 0,97 m):

| Clip | Início | Fim |
|---|---|---|
| Sitting Enter (1,30 s) | 0,93 | **0,85** |
| Sitting Idle Loop (1,67 s) | **0,60** (constante) | 0,60 |
| Sitting Exit (1,03 s) | 0,60 | **0,68** |

- Corte Enter→Idle: **−0,25 m** de uma vez (a "queda" do preview). Corte Idle→Exit: 0, mas o Exit termina a 0,68 e o personagem volta à altura de pé (~0,93): **+0,25 m** no fim da ação.
- As **rotações** dos ossos são contínuas nas fronteiras (≤ 3,6°). Só a altura do quadril está errada.
- As importações dos três clips em `UAL1_Standard.fbx.meta` são idênticas (Humanoid, `keepOriginalPositionY: 1`), e **`applyRootMotion = false`** tanto no exportador de preview (`StudioProofExporter.cs`) quanto no runtime (`NpcAnimatorBindings.cs`). **Hipótese**: a descida/subida vertical dos clips Enter e Exit mora no deslocamento da raiz do clip (não baked na pose do quadril) e é descartada nos dois lugares. O Idle, em pose estacionária, já nasce com o quadril baixo.

Não confirmado: se o **jogo** mostra o mesmo salto (o slot do banco pode compensar parte). Isso é o gate da entrega.

## User Scenarios & Testing

### User Story 1 — Sentar e levantar sem saltos de altura (Priority: P1)

Ao tocar "Sentar no banco" (Enter → Idle → Exit) o quadril desce de ~0,93 m até ~0,60 m ao longo do Enter e sobe de volta ao longo do Exit, sem degraus nos cortes, no Studio e no jogo.

**Independent Test**: medir a altura do quadril nos GLBs de preview regenerados; Enter termina ≈ início do Idle e Exit começa ≈ fim do Idle; Exit termina ≈ altura de pé; no Studio, tocar a ação e ver a descida contínua (captura de lado).

**Acceptance Scenarios**:
1. **Given** a ação "Sentar no banco" no Studio, **When** reproduz Enter→Idle, **Then** a altura do quadril é contínua no corte (diferença ≤ 2 cm).
2. **Given** o Exit, **When** termina, **Then** o quadril volta à altura de pé do personagem (diferença ≤ 3 cm) sem salto ao fim da ação.
3. **Given** a ação já salva (v5, 3 segmentos), **When** os clips corrigidos são regenerados, **Then** a ação abre e toca sem edição e sem nova revisão obrigatória.
4. **Given** outros clips do UAL1 (Idle_Loop, Walk_Loop etc.), **When** a correção é aplicada, **Then** eles não mudam (mesma altura de quadril antes e depois).

### User Story 2 — O jogo reproduz o mesmo resultado (Priority: P1)

O NPC que senta no banco na ilha mostra a mesma descida do preview, sem salto e sem flutuar/afundar no banco.

**Independent Test**: Play Mode com o NPC e o banco (`studio_sentar_banco`): medir a altura do quadril do NPC por quadro no Enter/Idle/Exit; sem degrau > 2 cm nos cortes e quadril sobre o assento no Idle.

**Acceptance Scenarios**:
1. **Given** o NPC no ponto do banco, **When** executa a ação, **Then** a altura do quadril segue a curva do clip e assenta no valor do Idle.
2. **Given** a compensação já existente do slot (altura/posição do assento), **When** a correção entra, **Then** o resultado final no assento não fica mais alto nem mais baixo que o aprovado na 133/134 (ajustar o slot só se a medição exigir, registrando o valor).

## Edge Cases

- Outros pares Enter/Idle/Exit (UAL2, spec 144; Quaternius de outros pacotes) com o mesmo padrão: **fora de escopo**; esta entrega mede e **lista** os que têm degrau, sem corrigir.
- Clip com `loopTime` (Idle) não pode ganhar emenda de loop diferente.
- Regerar previews não pode mudar `previewHash` de clips que não foram tocados.
- Se a correção na importação não resolver no runtime (que usa `applyRootMotion = false`), a escolha entre baked-into-pose e compensação explícita é decidida no plano com a medição na mão.

## Requirements

### Functional Requirements

- **FR-001** (gate): medir no **Unity (Play Mode)** a altura do quadril do NPC na ação "Sentar no banco" em Enter/Idle/Exit antes de mudar qualquer coisa; registrar se o jogo tem o salto de ~0,25 m. Se não tiver, a entrega se limita ao preview do Studio e o plano é reavaliado.
- **FR-002**: Fazer a descida (Enter) e a subida (Exit) verticais do quadril entrarem na pose dos clips `Armature|Sitting_Enter` e `Armature|Sitting_Exit` do `UAL1_Standard.fbx` (método preferido: bake da altura da raiz na pose nas configurações de importação dos dois clips; alternativas na decisão do plano), **só** nesses dois clips.
- **FR-003**: Regenerar os GLBs de preview dos dois clips e republicar o catálogo do Studio sem alterar IDs de clip (`guid:localFileId`), nome nem ações salvas.
- **FR-004**: Script reutilizável e testado de medição (altura do quadril por clip, início/meio/fim; diferença nas fronteiras de uma sequência) em `Tools/FreyjaStudioProof/`, usado nos critérios abaixo e reaproveitável pela spec 144.
- **FR-005**: Varrer os clips Sitting\* e Stand\*/Lie\* equivalentes do UAL1 e do UAL2 e **listar** no relatório os que têm degrau de altura nas fronteiras (sem corrigi-los).
- **FR-006**: Sem mudança no schema de ação, na API, no MCP, no runtime de NPC nem na UI do Studio, **salvo** se o gate (FR-001) mostrar que o jogo exige compensação; nesse caso a mudança volta para aprovação antes de ser feita.

### Key Entities

- **Clip de sentar**: `Sitting_Enter` / `Sitting_Idle_Loop` / `Sitting_Exit` do UAL1; identidade `5e220a3c…:<localFileId>` usada pela ação "Sentar no banco".
- **Perfil de importação do clip**: parâmetros Humanoid por clip no `.fbx.meta` (altura da raiz, bake).

## Success Criteria

- **SC-001**: Degrau de altura do quadril nos cortes Enter→Idle e Idle→Exit ≤ **2 cm** (hoje ~25 cm), medido no preview regenerado **e** no Play Mode.
- **SC-002**: Quadril do Exit termina a ≤ **3 cm** da altura de pé (hoje ~25 cm abaixo).
- **SC-003**: Zero mudança de altura de quadril (≤ 1 mm) nos demais clips do UAL1; `node --test` do Studio sem regressão; ação "Sentar no banco" abre e toca sem edição.
- **SC-004**: Captura lateral do Studio (Enter fim e Idle início) mostra a mesma altura de cabeça (diferença ≤ 3 px a 1300×650), substituindo a diferença de ~65 px dos prints do autor.

## Assumptions

- A hipótese (altura da raiz fora da pose) é plausível pelos dados e pelo `applyRootMotion = false`, mas **não confirmada na fonte**; o gate FR-001 e uma checagem do FBX original (Blender ou Unity) fecham isso no T001.
- A branch parte da 145 e depende da 143 para o merge; a regeneração de previews exige o Unity aberto em Edit Mode.
- Corrigir o banco na cena (altura do assento) é da 133/134 e só entra aqui se a medição provar defasagem causada por esta correção.
