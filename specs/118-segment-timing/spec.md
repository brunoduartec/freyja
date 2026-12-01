# Feature Specification: Velocidade, trecho e transição de segmento

**Feature Branch**: `118-segment-timing`

**Created**: 2026-12-01

**Status**: Draft — planejada; implementação aguarda autorização explícita do usuário

**Nota (01/12/2026):** crossfade fora desta entrega (User Story 2 e FR-006 de mistura). Vai para o backlog: `specs/backlog/action-composer/backlog-crossfade.md`. A API e o importador continuam recusando crossfade. Velocidade e trecho entregues com o critério relativo do gate (ver `quickstart.md`).

**Input**: Autorizada pelo usuário em 01/12/2026 ("pode seguir para a próxima, que acho que é a 118"). Parte adiada do prompt 08.2 (velocidade positiva, trecho in/out, transição opcional, crossfade só se verificável no runtime); rascunho AC-5. Depende da 114. Pós-MVP: entra quando um caso real precisar.

## User Scenarios & Testing

### User Story 1 — Ajustar velocidade e trecho (Priority: P1)

O autor define velocidade (0,25–4×) e trecho in/out de um segmento. A duração exibida, o seek, as fases/iterações e os eventos passam a usar o tempo efetivo.

**Why this priority**: Clips de biblioteca raramente têm o ritmo e o recorte certos; sem isso, o autor depende de editar animação fora do projeto.

**Independent Test**: Ação com três segmentos em velocidades e trechos diferentes: salvar, reabrir, reproduzir no preview e no Unity e comparar fronteiras e pose em instantes fixos.

**Acceptance Scenarios**:

1. **Given** um segmento, **When** o autor muda velocidade e trecho, **Then** a duração efetiva é `(out − in) / speed` e a duração total/iteração é recalculada.
2. **Given** eventos ancorados no segmento, **When** a velocidade muda, **Then** cada evento continua no mesmo quadro do clip; **When** o trecho exclui o instante do evento, **Then** a ação fica inválida até o autor reancorar ou remover (nunca descarte silencioso).
3. **Given** a mesma ação no Unity, **When** executada, **Then** fronteiras ficam a ≤ 1 quadro (1/30 s) do preview.

### User Story 2 — Transição entre segmentos (Priority: P2)

O autor escolhe corte seco (padrão) ou crossfade com duração limitada entre dois segmentos. O crossfade só é aceito se a comparação preview × Unity tiver sido aprovada para a geração/rig; senão a API recusa com diagnóstico.

**Why this priority**: Cortes secos são visíveis; mas crossfade não comprovado no runtime criaria divergência enganosa.

**Independent Test**: Medir pose no meio de um crossfade no preview e no Unity; aprovar a capacidade; salvar ação com crossfade; reverter a aprovação e ver a recusa.

**Acceptance Scenarios**:

1. **Given** capacidade não aprovada, **When** o autor salva crossfade, **Then** a API recusa com o motivo.
2. **Given** capacidade aprovada, **When** salva, **Then** preview e Unity aplicam a mesma janela de mistura e as fronteiras/eventos seguem a regra documentada.

## Edge Cases

- Velocidade fora de 0,25–4; `in ≥ out`; trecho menor que 1 quadro.
- Crossfade maior que metade de qualquer dos dois segmentos; crossfade entre fases e entre iterações (última→primeira da execução).
- Evento dentro da janela de crossfade.
- Root motion com velocidade ≠ 1.

## Requirements

### Functional Requirements

- **FR-001**: Segmento v5 aceita `speed` (0,25–4), `clipIn`/`clipOut` (segundos do clip, `0 ≤ in < out ≤ duração do clip`) e `transitionIn` (`cut` ou `crossfade` com duração).
- **FR-002**: Duração efetiva e todo o cálculo temporal (107/109/114) usam o tempo efetivo; tempo de evento é armazenado em tempo do clip.
- **FR-003**: Eventos fora do trecho tornam o documento inválido com diagnóstico; nunca são descartados.
- **FR-004**: Cada capacidade (velocidade, trecho, crossfade) tem gate Unity próprio registrado; capacidade sem gate aprovado é recusada pela API.
- **FR-005**: v1–v4 continuam válidos e com o mesmo significado.
- **FR-006**: Importador e runtime aplicam velocidade (Playable speed), trecho (tempo inicial/limite) e crossfade (mixer de dois inputs) por execução.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Ação com três segmentos em velocidades e trechos diferentes salva, reabre e executa no Unity com erro de fronteira ≤ 1 quadro.
- **SC-002**: 0 eventos perdidos silenciosamente após editar velocidade/trecho (teste automatizado).
- **SC-003**: Crossfade só persistido com gate aprovado; comparação registra valores e capturas.

## Assumptions

- Gates aprovados ficam num arquivo versionado de capacidades por geração/rig (`Studio/Actions/timing-capabilities.json`), alterado só após medição registrada.
- Curvas de velocidade, keyframes, layers e blend trees ficam fora.
- A edição usa a timeline em faixas da 117 (largura do bloco = duração efetiva) e o inspetor; o MCP (116) aceita os campos novos pelo mesmo schema, sem ferramenta nova.
- O passo goto (128) ainda não existe; se for implementado depois, usa a versão seguinte de schema e reaproveita o tempo efetivo desta spec.
