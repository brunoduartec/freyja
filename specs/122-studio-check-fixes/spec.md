# Feature Specification: Clips em loop na aba Ação e salvar sem mudança

**Feature Branch**: `122-studio-check-fixes`

**Created**: 2026-12-01

**Status**: Draft — aguardando aprovação do usuário

**Input**: As duas falhas dos testes de navegador registradas na 121 (`ui-workspaces.check.mjs` e `ui-save-apply.check.mjs`).

## Diagnóstico (observado nesta sessão)

1. **Aba Ação: "Pré-visualizar sequência" não habilita.** O teste escolhe o primeiro clip da lista. Depois da 120, esse clip é `Fishing01_Loop` (loop). A aba recusa clips em loop com a mensagem "Clips em loop não são aceitos." e nenhum segmento é adicionado. A lista oferece clips que não podem ser usados e só avisa depois do clique. *Correção do que foi dito na 121: a falha não é anterior à 120; ela veio da mudança de pastas da 120.*
2. **Salvar sem mudança gera revisão nova.** `saveManaged` (`server.mjs`) cria um `revision` novo a cada gravação, mesmo quando o conteúdo é igual. O 2º Salvar reaplica no Unity e grava outra revisão na cena (estado idêntico, mas com diff). Essa pendência já estava anotada na spec 108 (FR-013, idempotência).

## User Scenarios & Testing

### User Story 1 — Lista da aba Ação só deixa escolher o que pode ser usado (P1)

**Acceptance Scenarios**:

1. **Given** clips em loop entre os preparados, **When** o autor abre a lista "Clip preparado", **Then** eles aparecem marcados "(loop · não aceito)" e desabilitados, e a lista seleciona por padrão o primeiro clip aceito.
2. **Given** um clip aceito, **When** o autor o adiciona, **Then** "Pré-visualizar sequência" habilita (comportamento atual mantido).

### User Story 2 — Salvar sem mudança não cria revisão nova (P1)

**Acceptance Scenarios**:

1. **Given** um encaixe salvo e aplicado, **When** o autor salva de novo sem mudar nada, **Then** a revisão continua a mesma, o Unity responde "já aplicado" e a cena não muda.
2. **Given** qualquer mudança real (TRS, mão, prop, clip), **When** salva, **Then** gera revisão nova (comportamento atual mantido).
3. **Given** um conflito de ETag, **When** salva, **Then** continua recusando como hoje.

## Requirements

- **FR-001**: Na lista de clips da aba Ação, clips com `loop` ficam desabilitados e rotulados; a mensagem de recusa continua como proteção.
- **FR-002**: `saveManaged` compara o documento recebido com o gravado (ignorando `revision`). Se forem iguais, devolve o documento e o ETag atuais sem gravar.
- **FR-003**: Testes Node cobrem salvar igual (mesma revisão, mesmo ETag) e salvar diferente (revisão nova).
- **FR-004**: `ui-workspaces.check.mjs` e `ui-save-apply.check.mjs` passam por completo. O segundo altera a cena `Ilha_Principal`; a validação reverte a cena e os documentos de teste no fim, como foi feito na 121.

## Success Criteria

- **SC-001**: `ui-workspaces.check.mjs` sem falhas.
- **SC-002**: `ui-save-apply.check.mjs` 17/17, com o 2º Salvar mantendo a revisão.
- **SC-003**: `node --test` e `ui-library-shortcut.check.mjs` continuam passando.

## Assumptions

- Fora do escopo: aceitar clips em loop em sequências (regra das specs de ação) e tornar o `ui-save-apply` não destrutivo (por exemplo, com uma cena de teste). Se você quiser, isso pode virar uma entrega separada.
