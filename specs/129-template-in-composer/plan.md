# Implementation Plan: Templates no Composer e reprodução da ação

**Branch**: `129-template-in-composer` | **Date**: 2026-12-01 | **Spec**: [spec.md](spec.md)

## Summary

Duas melhorias na aba Ação (`/avancado`): (1) **Adicionar template** converte um `.tooluse` em segmento + prop + eventos, guardando a origem e avisando quando o template muda; (2) **reprodução de verdade**: prévia carregada ao abrir a ação, controles de transporte e régua clicável na timeline da 117, com cursor único. Nenhum serviço novo.

## Technical Context

**Language/Version**: Node.js 22 / JS + Three.js; C# Unity 6000.3.25f1 (só para a conversão compartilhada e teste de equivalência).

**Storage**: documento de ação (campo `source` no segmento; versão vigente na implementação); templates em `Studio/Templates/*.tooluse` (somente leitura pela aba Ação).

**Testing**: `node --test` (conversão template→ação, origem/desatualização, regra de loop na Execução, estado do transporte); Edit Mode (conversão C# igual à JS por vetores compartilhados); Play Mode (prop da ação vs `ToolUseTemplatePlayer` ≤ 5 mm/1°); navegador `ui-template-in-action.check.mjs` e `ui-action-playback.check.mjs`.

**Constraints**: um prop por ação até a 119; legados e ações existentes inalterados; reaproveitar `tool-template-state.js` (conversão já usada pela tela Template).

## Constitution Check

| Princípio | Decisão |
|---|---|
| API-first | Templates já têm API (`/api/templates`); a ação os referencia; MCP usa o mesmo caminho. |
| Unity como autoridade | Equivalência medida contra `ToolUseTemplatePlayer` em Play Mode. |
| Simplicidade | Reusa conversão da 120, timeline da 117, ciclo da 114. |

**Gate**: 117 e 118 integradas (posição na fila definida pelo usuário: logo depois da 118).

## Architecture Decisions

1. **Conversão compartilhada**: extrair de `tool-template-state.js` a função template→fit (mão, metros no referencial da mão → espaço local do osso, considerando a escala medida do osso Mixamo e o pivô da 126) para um módulo usado pela aba Ação; portar os mesmos vetores para C# (`ToolUseTemplatePlayer` já faz a conta no runtime) e testar igualdade.
2. **Origem**: `segment.source = { kind: "tooluse", templateId, revision }`; na abertura, comparar com `/api/templates` e mostrar aviso; "Atualizar" reaplica clip/prop/fit e reposiciona Attach/Detach só se estavam nas bordas do segmento.
3. **Clip em loop**: relaxar a recusa de loop apenas para segmentos `execute`; o runtime já toca cada segmento uma vez por iteração (114).
4. **Transporte**: `action-timeline.js` ganha estado de transporte puro (tocando, pausado, repetir, término simulado); `app.js` carrega a prévia ao abrir/alterar a ação (debounce) e remove `#previewSequence`; régua com Pointer Events e teclado.

5. **Encaixe somente leitura vindo de template**: a UI mostra posição/rotação/tamanho em texto e "Editar no Template"; a aba Template aceita `?template=<arquivo>` (já suportado pela 120). O editor numérico antigo continua só para ações sem `source`.
6. **Só o prop**: a ação recebe `prop` com mão e ajuste do template e `source`; o autor escolhe segmentos de Attach/Detach no inspetor da timeline.

## Project Structure

```text
Tools/FreyjaStudioProof/
├── tool-template-state.js → template-fit.js (+ test)   # conversão compartilhada
├── server.mjs / server.test.mjs                       # validação de source e loop na execução
├── action-timeline.js (+ test)                        # transporte e régua
├── app.js / index.html / styles.css                   # Adicionar template, aviso, controles
├── mcp-server.mjs                                     # adicionar template à ação
├── ui-template-in-action.check.mjs, ui-action-playback.check.mjs
Freyja/Assets/_Project/
├── Studio/ToolUse/ToolUseTemplatePlayer.cs (conversão exposta) e testes de equivalência
└── Editor/FreyjaStudioProof/StudioProofActionImporter.cs (source; loop na execução)
```

## Complexity Tracking

Nenhuma. A conversão deixa de existir em dois lugares divergentes.
