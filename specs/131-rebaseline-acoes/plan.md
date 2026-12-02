# Implementation Plan: Re-baseline de ações

**Branch**: `131-rebaseline-acoes` | **Date**: 2026-12-02 | **Spec**: [spec.md](spec.md)

## Summary

Substituir a igualdade de `generationId` por um predicado de compatibilidade por ativos, igual no servidor Node e no importador C#. O documento da ação não é reescrito; a revisão e a atividade publicada ficam intactas.

## Architecture Decisions

1. **Predicado puro** `action-catalog-compat.js` (Node) com `catalogCompatibility(action, catalog)` → `{ compatible, reason, field }`, usado em `validateActionCatalog`, `planActionTemplate` (`server.mjs` ~l.1088, ~1182), captura (~l.1516, 387/392), exportação, importação e `isActionStale` (~l.1344). Espelho em C# (`StudioActionCatalogCompatibility`) usado em `StudioProofActionImporter` (~l.111) e no publicador.
2. **Não reescrever o documento**: a geração armazenada permanece; `readAction`/`PUT` aceitam a ação compatível sem trocar a geração; ação nova grava a geração atual.
3. **Capacidades de tempo (118)** não mudam (continuam por geração+rig, medição fora do escopo).
4. **Mensagens específicas** para obsolescência (segmento, prop, rig).

## Project Structure

```text
Tools/FreyjaStudioProof/
├── action-catalog-compat.js (+ .test.mjs)    # predicado puro
├── server.mjs / server.test.mjs               # uso do predicado, stale, motivos
└── ui-action-rebaseline.check.mjs             # geração muda, ação segue válida e com a mesma revisão

Freyja/Assets/_Project/
├── Studio/Actions/StudioActionCatalogCompatibility.cs   # espelho do predicado
├── Editor/FreyjaStudioProof/StudioProofActionImporter.cs # ValidateCatalog usa o predicado
└── Editor/FreyjaStudioProof/Tests/EditMode/StudioActionCatalogCompatibilityTests.cs
```
