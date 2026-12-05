# Plano: Altura do quadril nos clips Sitting Enter e Exit (spec 149)

**Branch**: `149-sit-clips-hip-height` (derivada da 145) · **Spec**: [spec.md](spec.md)

## Abordagem

1. **Medir antes de mudar** (gate): script reutilizável que lê a altura do `mixamorig:Hips` nos GLBs de preview (Studio) e, no Unity, amostra o quadril do NPC no Play Mode.
2. **Corrigir na importação**: no `UAL1_Standard.fbx.meta`, nos clips `Armature|Sitting_Enter` e `Armature|Sitting_Exit`, ligar **Root Transform Position (Y) → Bake Into Pose** (`loopBlendPositionY: 1`), mantendo `keepOriginalPositionY: 1` (Based Upon: Original, altura absoluta). Só esses dois clips; o Idle e todos os outros ficam como estão.
3. **Regerar** os GLBs de preview dos dois clips pelo publicador do Studio (`StudioProofExporter`, Edit Mode) e remedir.
4. Só se o jogo (gate) continuar com degrau depois do bake: decidir compensação explícita (volta para aprovação, FR-006).

## Decisões

- **Por que bake e não compensação**: Enter/Exit são clips que descem/sobem o corpo; o runtime e o exportador usam `applyRootMotion = false`, então movimento só na raiz é descartado. Bake de Y leva a altura para a pose do quadril, que **é** aplicada nos dois. Não exige mudar C#, schema nem UI.
- **Script de medição** (`Tools/FreyjaStudioProof/glb-hip-height.mjs` + `.test.mjs`): Node puro (sem three), lê GLB, acha `mixamorig:Hips`, multiplica pela escala do nó do rig (100) e devolve altura por tempo; função `boundaryStep(clipA, clipB)` e `sequenceReport(ids)`. Reaproveita o parsing já usado na investigação (accessors de `translation`).
- **Medição no Unity**: teste Play Mode em `NpcAnimation091/Tests/PlayMode` (ou script de Editor via MCP) que roda a ação do banco e registra a altura do quadril por quadro em JSON mínimo; só leitura.
- **Varredura (FR-005)**: o mesmo script percorre os clips Sitting*/Stand*/Lie* dos GLBs preparados (UAL1 e UAL2) e lista degraus > 2 cm em `report.md`, sem corrigir.
- **Identidade preservada**: `guid:localFileId` dos clips não muda (só parâmetros de importação); `previewHash` dos clips não tocados não muda (verificar por diff do catálogo).

## Riscos

- Bake de Y pode também alterar a altura **absoluta** do Enter/Exit em relação ao chão (`heightFromFeet`); medir e, se preciso, ajustar só esse parâmetro nos dois clips.
- O Unity precisa estar aberto em Edit Mode; sem ele T001/T004 não rodam. O restante (script, teste, docs) roda offline.
- Se a hipótese estiver errada (a descida não existe nem na fonte), o bake não resolve: nesse caso parar e voltar à spec com opção 3 (clips do UAL2) ou compensação.

## Verificação

`node --test` (≥ 491 + novos), medição antes/depois dos três clips e do corte entre eles, Play Mode da ação do banco no Unity, captura lateral no Studio (Enter fim × Idle início), Console do Unity sem erros, diff do catálogo/IDs.
