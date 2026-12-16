# Feature Specification: Ajuste de pivot do prop na tela Template

**Feature Branch**: `126-template-pivot`

**Created**: 2026-12-01

**Status**: Draft — aguardando aprovação do usuário

**Input**: "Na tela de template vc tirou a possibilidade de ajustar o pivot do prop." Regressão minha: ao criar a tela Template (entrega 120), o botão **Ajustar pivot** do Encaixe não foi levado junto, e o formato `.tooluse` não guarda o pivot.

## Situação atual (observada)

- `templates.html` tem só Mover, Girar e Tamanho. O Encaixe (`/avancado#encaixe`) ainda tem **Ajustar pivot** (`#modePivot`) e o campo `localPivot` no documento.
- O `.tooluse` não tem pivot. O `ToolUseTemplate.cs` e o importador também não.
- Sem pivot, o template só consegue girar e posicionar o prop em torno do ponto de origem do modelo. Se a origem do modelo não estiver na pega, não há como corrigir sem mexer no asset.

## Regra

- **Pivot** = ponto local do prop, em metros no espaço do prop (antes da escala), que fica na mão. Zero por padrão.
- O arraste do pivot move o prop visualmente no lugar, como no Encaixe: o mesh não se mexe, só o ponto de giro e escala. A posição efetiva do prop = posição do template − pivot × escala × rotação.
- Templates já salvos sem pivot continuam válidos e equivalem a pivot zero.

## User Scenarios & Testing

### User Story 1 — Ajustar o pivot na tela Template (P1)

1. **Given** a tela Template com um prop escolhido, **When** o autor clica em **Ajustar pivot** (quarto modo, ao lado de Mover, Girar e Tamanho), **Then** arrastar a alça move o ponto de giro e o prop continua visualmente no lugar.
2. **Given** um pivot ajustado, **When** o autor salva e reabre, **Then** o pivot volta igual.
3. **Given** um template antigo sem pivot, **When** é aberto, **Then** o pivot é zero e nada muda visualmente.

### User Story 2 — O Unity aplica o mesmo pivot (P1)

1. **Given** um `.tooluse` com pivot, **When** o `ToolUseTemplate` é importado e aplicado com `AttachProp`, **Then** o prop fica na mesma posição que na prévia do Studio.

## Requirements

- **FR-001**: `.tooluse` ganha o campo opcional `localPivot` (3 números, padrão zero). `schemaVersion` continua 1; arquivos sem o campo são válidos.
- **FR-002**: Tela Template ganha o botão **Ajustar pivot**, com o mesmo comportamento do Encaixe (gizmo, prop fixo visualmente).
- **FR-003**: `ToolUseTemplate` guarda o pivot e `AttachProp` o aplica na posição e na escala, com a mesma conta do Studio (`previewTransformToUnity` com pivot).
- **FR-004**: Teste Node: round-trip do pivot (salvar e reabrir) e pivot ausente = zero. Teste EditMode: importação com e sem pivot.
- **FR-005**: O limite de tamanho da 125 continua valendo sem mudança, porque o pivot não altera a escala.

## Success Criteria

- **SC-001**: No navegador, ajustar o pivot e salvar mantém a posição do prop na prévia ao reabrir.
- **SC-002**: No Play Mode, um template com pivot aplicado ao Ivo fica na mesma posição que na prévia (erro menor que 1 cm).
- **SC-003**: Suíte Node, EditMode e os testes de navegador mantidos continuam passando.

## Assumptions

- Não há mais pivot no Encaixe nem nos documentos antigos a ser migrado; esta entrega não mexe no Encaixe.
- Fora do escopo: pivot por osso diferente da mão, e pivot na Biblioteca.
