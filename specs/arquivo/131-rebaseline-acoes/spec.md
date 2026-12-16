# Feature Specification: Re-baseline de ações (compatibilidade de geração do catálogo)

**Feature Branch**: `131-rebaseline-acoes`

**Created**: 2026-12-02

**Status**: Draft — aprovada pelo usuário em 02/12 ("Faça o rebaseline"); implementação em seguida

**Input**: Risco registrado no relatório da 130: cada publicação do catálogo pelo Unity (inclusive a cada 5 clipes de um lote de preparação) muda o `generationId`, e toda ação salva vira "Referência obsoleta" (422 ao editar, duplicar, capturar ou importar) até ser salva de novo, o que muda a revisão e desatualiza a atividade já publicada.

## Problema

Hoje a validade de uma ação exige `catalog.generationId === action.catalogGenerationId`. A geração muda com qualquer publicação do catálogo, mesmo que nenhum ativo usado pela ação tenha mudado. Efeito observado em 02/12: a ação "Pescar: lançar a vara e pescar" ficou obsoleta ao preparar clipes; regravá-la com a geração nova mudou a revisão (`b812…` → `e9e2…`) e exigiu reimportar e republicar.

## User Scenarios & Testing

### User Story 1 — Ações salvas continuam utilizáveis depois de preparar clipes (Priority: P1)

O autor prepara novos clipes (ou adiciona uma pasta de animações) e as ações que já tinha continuam abrindo, editando, duplicando, capturando e importando, sem "Referência obsoleta", com a **mesma revisão**.

**Independent Test**: Salvar uma ação, preparar outros clipes (a geração do catálogo muda), e conferir que a ação não aparece obsoleta, abre, duplica, captura e importa no Unity, com a revisão inalterada; depois a ação continua publicada sem diferença.

**Acceptance Scenarios**:

1. **Given** uma ação cujos clipes, props e rig continuam prontos e idênticos no catálogo novo, **When** a geração do catálogo muda, **Then** a ação é compatível: não é obsoleta, todas as operações funcionam e a revisão não muda.
2. **Given** uma ação cujo clipe foi removido, trocou de duração/loop, deixou de estar pronto ou cujo prop ou rig mudou, **When** a geração muda, **Then** a ação é obsoleta com o motivo específico (qual segmento/prop/rig).
3. **Given** a mesma geração, **When** nada mudou, **Then** o comportamento é idêntico ao atual.
4. **Given** uma ação nova, **When** salva, **Then** grava a geração atual do catálogo como hoje.

### User Story 2 — O Unity aceita a mesma ação em outra geração (Priority: P1)

A importação (`request_action_import`) e a publicação aceitam uma ação cuja geração difere da publicada no catálogo do Unity quando os ativos que ela usa são compatíveis, com a mesma regra do servidor.

**Independent Test**: Importar no Unity uma ação gravada numa geração anterior (com clipes ainda prontos) → `applied`; remover o clipe do catálogo → recusa com o motivo.

## Edge Cases

- Catálogo regenerado com a mesma identidade (GUID+fileID) mas clipe reimportado com duração diferente: obsoleta com motivo.
- Ação com segmentos de deslocamento (128): sem clipe, não afetam a compatibilidade.
- Ação v7 com várias instâncias de prop: cada instância é conferida.
- Capacidades de tempo (velocidade/trecho, 118): continuam presas à geração e ao rig da medição (fora desta spec; documentado).
- Preview/captura: usa os `previewPath` da geração atual para os mesmos ativos; ação compatível captura normalmente.
- Catálogo indisponível: continua um erro claro, sem presumir compatibilidade.

## Requirements

### Functional Requirements

- **FR-001**: Um predicado único de compatibilidade `catalogCompatibility(action, catalog)` (Node e C#, mesmos testes): compatível se `catalog.generationId === action.catalogGenerationId` **ou** (a assinatura do rig do modelo de referência é igual à da ação **e** cada clipe de segmento de clipe existe no catálogo atual com a mesma identidade, `status` `ready`, mesma duração (±1e-4) e mesmo `loop` **e** cada prop existe com a mesma identidade e `ready`). Retorna também o motivo quando incompatível.
- **FR-002**: O servidor troca as comparações de igualdade de geração (validação de ação, aplicação de template, captura, exportação, importação e o indicador `stale` da biblioteca) pelo predicado; o documento salvo **não** é reescrito (a geração armazenada e a revisão continuam as mesmas).
- **FR-003**: O importador do Unity (`StudioProofActionImporter`) e o publicador usam o mesmo predicado contra o catálogo publicado (`ValidateCatalog` deixa de exigir igualdade de geração).
- **FR-004**: Mensagens de obsolescência dizem o que mudou ("clipe X ausente/alterado", "rig mudou", "prop Y indisponível") na UI, na API e no MCP.
- **FR-005**: Ações novas e salvas depois de editar gravam a geração atual; salvar uma ação compatível sem alterá-la não muda a revisão.
- **FR-006**: Nenhuma ação, template ou atividade publicada existente muda de revisão; v1–v7 inalterados.

## Success Criteria

- **SC-001**: Depois de uma publicação de catálogo que não altera os ativos usados, as ações existentes têm `stale: false`, abrem, duplicam, capturam e importam, e as revisões são idênticas às de antes.
- **SC-002**: Remover do catálogo um clipe usado, ou mudar a duração dele, torna a ação obsoleta com o motivo.
- **SC-003**: Teste no Unity: importar uma ação de geração anterior compatível → `applied`; incompatível → recusada com o motivo.
- **SC-004**: Testes de regressão do Node (301) e do Unity (240 Edit, 57 Play) continuam passando.

## Assumptions

- Identidade do ativo é GUID+fileID; conteúdo do clipe é considerado igual quando a duração e o loop coincidem (a regeneração só reimporta/prepara o que mudou).
- Esta spec não muda o formato do catálogo nem a revisão das ações.
