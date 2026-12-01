# Feature Specification: Prop nunca maior que o personagem

**Feature Branch**: `125-prop-size-limit`

**Created**: 2026-12-01

**Status**: Draft — aguardando aprovação do usuário

**Input**: "Um prop não pode ser maior que o personagem, então a escala dele tem que garantir que ele é pelo menos menor que o personagem." Decisões já tomadas com o usuário: limite de **100% da altura do personagem**; na tela, a escala **trava** no limite.

## Dados disponíveis (observados no catálogo atual)

- Altura do personagem de referência (Ivo): `referenceCharacterHeightMeters` = **1,77 m**.
- Tamanho real de cada prop preparado (`preparedDimensionsMeters`, caixa alinhada aos eixos):
  - FishingRod: 0,49 × 0,22 × 0,75 m;
  - WaterBucket: 0,15 × 0,14 × 0,20 m.
- A escala do template já é um multiplicador do tamanho real (1 = tamanho real, desde a 120).

## Regra

- **Tamanho do prop** = diagonal da caixa × escala do template. A diagonal é conservadora: a vara está inclinada dentro da caixa, então a maior aresta (0,75 m) subestimaria o comprimento (diagonal ≈ 0,92 m).
- **Limite:** tamanho do prop ≤ altura do personagem. Escala máxima = altura ÷ diagonal: vara ≈ 1,92×, balde ≈ 6,2×.

## User Scenarios & Testing

### User Story 1 — Não dá para deixar o prop maior que o personagem (P1)

1. **Given** a tela Template, **When** o autor arrasta a alça Tamanho além do limite, **Then** a escala para no limite e o painel de valores mostra o tamanho em cm e em % da altura do Ivo.
2. **Given** um prop que, no tamanho real, já seria maior que o personagem, **When** é escolhido num template novo, **Then** a escala inicial já é a do limite.
3. **Given** um template aberto acima do limite (salvo antes desta regra), **When** é aberto, **Then** a escala é reduzida ao limite e marcada como alteração não salva, com um aviso.

### User Story 2 — A regra vale fora da tela (P1)

1. **Given** um pedido de gravação acima do limite, **When** chega ao servidor, **Then** é recusado com uma mensagem que diz o tamanho e o limite.
2. **Given** um `.tooluse` aplicado a um humanoide mais baixo que o Ivo, **When** o Unity importa ou aplica, **Then** registra um aviso no Console se o prop passar da altura desse personagem. Não reduz sozinho: o template continua igual.
3. **Given** um prop recém-preparado maior que o Ivo no tamanho real (por exemplo, um FBX em centímetros), **When** aparece no painel ⚙, **Then** o item mostra "maior que o personagem · escala limitada nos templates".

## Requirements

- **FR-001**: Função pura `maxTemplateScale(dimensions, heightMeters)` compartilhada pela tela e pelo servidor (mesma conta, com testes).
- **FR-002**: Tela Template: trava da escala durante o arraste e na carga; tamanho em cm e % no painel de valores.
- **FR-003**: Servidor (`buildTemplate`): recusa (422) escala acima do limite, usando o catálogo publicado.
- **FR-004**: Unity: `ToolUseTemplatePlayer` / `AttachProp` registram aviso quando o prop ultrapassa a altura do Animator alvo, medida pelos ossos da cabeça e do pé ou pelos bounds dos renderers.
- **FR-005**: Painel ⚙: rótulo de prop maior que o personagem.

## Success Criteria

- **SC-001**: Testes Node da função e do servidor (dentro do limite aceito, acima recusado).
- **SC-002**: No navegador, arrastar Tamanho até o fim deixa a vara em ≤ 1,77 m (≤ 100%).
- **SC-003**: Testes existentes continuam passando.

## Assumptions

- O personagem de referência continua sendo só o Ivo. A conta usa a altura dele no Studio; no Unity, a do personagem alvo.
- Fora do escopo: limite mínimo de tamanho, e redimensionar automaticamente o asset fonte ou a preparação.
