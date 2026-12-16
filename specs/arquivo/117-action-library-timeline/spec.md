# Feature Specification: Biblioteca de ações e timeline visual

**Feature Branch**: `117-action-library-timeline`

**Created**: 2026-12-01

**Status**: Draft — planejada; implementação aguarda autorização explícita do usuário

**Input**: Partes adiadas de 08.1 (listar/pesquisar/duplicar), 08.2 (drag-and-drop, stop) e 08.3 (marcadores movíveis, intervalos de presença); rascunho AC-4. Depende da 114 (fases para exibir). Pós-MVP: pode ser antecipada se a falta de lista atrapalhar a autoria.

## User Scenarios & Testing

### User Story 1 — Encontrar, abrir e duplicar ações (Priority: P1)

O autor vê as ações salvas com nome, número de segmentos, rig, modo de repetição e data da revisão; pesquisa por nome; abre; duplica (novos IDs de ação, segmentos e eventos). Trocar de ação com rascunho pendente pede confirmação.

**Why this priority**: Hoje a área Ação só abre colando o UUID.

**Independent Test**: Com 5 ações salvas, encontrar uma por nome em ≤ 3 interações, duplicá-la, editar a cópia e confirmar que a original não mudou.

**Acceptance Scenarios**:

1. **Given** ações salvas, **When** o autor abre a área Ação, **Then** vê a lista vinda de `GET /api/actions` com filtro por nome.
2. **Given** uma ação, **When** duplica, **Then** a cópia é válida e independente (IDs novos, mesma estrutura) e referências obsoletas aparecem marcadas.
3. **Given** rascunho não salvo, **When** troca de ação, **Then** escolhe salvar, descartar ou continuar.

### User Story 2 — Timeline em faixas com arrastar e soltar (Priority: P2)

> Formato definido no estudo [`docs/freyja-studio/ACTION_TIMELINE_VISUAL_STUDY.md`](../../../docs/freyja-studio/ACTION_TIMELINE_VISUAL_STUDY.md) (mockup `action-timeline-mockup.png`): faixas paralelas **Fase · Animação · Prop · Eventos** sob uma régua comum, com iterações do Loop esmaecidas, pedido de término e inspetor do item selecionado.

Segmentos aparecem proporcionais à duração, agrupados por fase, com playhead único. Reordenar por arrastar e por teclado dá o mesmo resultado. Marcadores de attach/detach são arrastáveis ou editáveis por número, sempre presos a segmento + tempo local. A faixa do prop mostra o intervalo de presença. Botão **Parar** volta ao início.

**Why this priority**: É a interação pedida no prompt 08.2/08.3; a lista acessível já cobre o essencial.

**Independent Test**: Reordenar por arrastar e por teclado e comparar a revisão canônica; mover marcador para fora do segmento e ver recusa; reordenar segmentos e conferir que os eventos acompanham.

**Acceptance Scenarios**:

1. **Given** uma sequência, **When** o autor arrasta ou usa teclado para reordenar, **Then** o documento resultante é idêntico (mesma revisão canônica) e há anúncio acessível.
2. **Given** um marcador, **When** arrastado para fora do segmento ou da fase permitida, **Then** é recusado com explicação; **When** solto dentro, **Then** o tempo local é atualizado com a precisão de 1 ms.
3. **Given** eventos do prop, **When** a timeline é exibida, **Then** a faixa mostra o intervalo de presença derivado (mesma função do preview).
4. **Given** reprodução em andamento, **When** clica Parar, **Then** volta ao tempo 0, pausa e mantém o rascunho.

## Edge Cases

- Lista vazia; ação com referência obsoleta (geração antiga); muitas ações (paginação).
- Arrastar segmento entre fases (proibido se quebrar contiguidade).
- Marcador solto exatamente na fronteira.
- Duplicar ação com conflito de nome.

## Requirements

### Functional Requirements

- **FR-001**: `GET /api/actions?query=&cursor=&limit=` (já criado na 116, versão mínima) passa a devolver também rig, modo de repetição, data da revisão e marca de referência obsoleta.
- **FR-002**: `POST /api/actions/{id}/duplicate` (criado na 116) é usado pela UI; confirmar que gera IDs novos de ação, segmentos, prop e eventos, preservando vínculos.
- **FR-002a**: Excluir ação: `DELETE /api/actions/{id}` com `If-Match` da revisão atual; recusa (409) se a ação estiver publicada como atividade (receita com `source.actionId`) ou importada como asset no Unity; remove o JSON e seu `.meta`. Ferramenta MCP `delete_action` com a mesma regra. UI pede confirmação.
- **FR-003**: Lista, busca e duplicação disponíveis na UI e (via 116) no MCP com a mesma rota.
- **FR-004**: Timeline em faixas paralelas (Fase, Animação, uma faixa por prop, Eventos) sob régua comum; Loop com selo de repetição e iterações 2..N esmaecidas (só leitura, janela da prévia); playhead único e linha de pedido de término atravessando as faixas; inspetor de uma linha com valores exatos do item selecionado; botão Parar.
- **FR-005**: Reordenação por arrastar e por teclado usam a mesma operação de modelo; contiguidade das fases é preservada.
- **FR-006**: Marcadores arrastáveis/numéricos ancorados a segmento + tempo local; recusa fora dos limites.
- **FR-007**: Faixa de presença do prop derivada pela mesma função pura do preview.
- **FR-008**: Nenhum evento perdido silenciosamente em reordenar, duplicar ou mover.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Abrir uma ação sem saber o UUID em ≤ 3 interações.
- **SC-002**: Arrastar e teclado produzem documentos idênticos (teste automatizado).
- **SC-003**: 0 eventos perdidos em reordenar/duplicar/mover (teste automatizado).
- **SC-004**: Verificação no navegador cobre lista, duplicar, arrastar, marcador e Parar.

## Assumptions

- Sem nova biblioteca de drag-and-drop: Pointer Events nativos.
- O Composer fica em `/avancado` (desde a 124); lista e timeline entram lá.
- Velocidade/trim (118) e vários props (119) só serão exibidos quando existirem.
