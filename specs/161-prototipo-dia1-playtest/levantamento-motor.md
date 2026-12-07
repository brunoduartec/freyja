# Levantamento do motor `Tools/MysteryWeb` (T1)

*2026-12-05. Base: leitura de `src/investigation.mjs`, `src/case-loader.mjs`, `tests/fixtures.mjs` e `data/case.json`.*

## Como o motor funciona

- **Estado:** `{scenarioId, knownEvidence, aliveSources, markers, dialogue, history, proposals, completed}`. Funções puras com `structuredClone`.
- **Ações:** `talk`, `present`, `examine`, `advance`, `closeDialogue`, `propose`, `loseSource`. `availableActions` deriva da condição das interações (`allEvidence`, `anyEvidence`, `alive`, `markers`, `notMarkers`).
- **Hipótese:** `alternatives[{evidenceIds, minOrigins}]`; `canPropose` exige as evidências conhecidas, ausência de contradição e `origin_id` distintos.
- **Caso:** `characters`, `origins`, `claims`, `evidence`, `interactions`, `hypotheses`, `scenarios`, `markers`, `assets`.

## O que o Dia 1 não cabe hoje (travas de `validateCase`)

| Trava | Valor atual | Dia 1 precisa |
| --- | --- | --- |
| Personagens | exatamente 3 | 10 (7 interlocutores + vítimas Raul, Lídia, Marina) |
| Evidências | 6 a 9 | 24 |
| Marcadores | no máximo 4 | até 8 |
| Alternativa de hipótese | 2 ou mais evidências, `minOrigins` ≥ 2 | 1 evidência basta em algumas rotas (E15, E13, E14, E24, E25, E18, E19, E05) |
| Retrato | obrigatório, com asset | opcional (iniciais como substituto) |
| Não existe | relógio, lagarta, entrega, pôr do sol, log | novos |

## Decisão de extensão

Um campo `profile` no caso. Sem ele (ou `pilot`), as travas atuais valem e o caso da 009 não muda. Com `profile: "day"`, as travas acima são relaxadas e as chaves novas são validadas: `clock {actions}`, `victims[]`, `possessed`, `caterpillar {foundBy[], location}`.

Os testes da 009 (`content`, `investigation`, `validation`) continuam como rede de segurança.
