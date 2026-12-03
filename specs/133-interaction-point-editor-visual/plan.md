# Implementation Plan: Interaction Point Editor 09B

**Branch**: `133-interaction-point-editor-visual` | **Spec**: [spec.md](spec.md)

## Summary

Nova área "Pontos de interação" no shell do Studio que reaproveita o preview do Composer e os gizmos do Attachments Editor, acrescenta o grupo de referência do objeto e o anchor do NPC, lista de slots e a mesma preparação de timing/ciclo para playback e captura. No Unity, testes e ajustes de concorrência sobre as reservas existentes.

## Technical Context

**Language/Version**: JS/Three.js (módulos `interaction-editor-*.js`, página `interaction.html`/`interaction.js`), Node.js 22 (API da 132), C# Unity (testes de concorrência).

**Testing**: `node --test` (estado do editor, slots, conversão, paridade de preparação), Playwright (`ui-interaction-editor.check.mjs`: gizmo, teclado, undo, seek sem deslocar âncoras, troca de personagem, 412), `ui-capture-parity.check.mjs` (v5/v6/v7), Edit/Play Mode (dois NPCs, disputa, interrupções por fase).

## Architecture Decisions

1. **Reuso**: shell, câmera, `preview-scene.js`, gizmos, histórico, sequencer e `loadActionPreview` do Composer; módulo novo só para a cena do objeto e os grupos (referência do objeto × anchor do NPC fora do rig animado).
2. **Estado puro** `interaction-editor-state.js` (slots, seleção, rascunho por slot/campo, undo/redo, estados rascunho/salvo/aplicado/comprovado) testado em Node.
3. **Paridade**: extrair a preparação de cena do Composer (timing, ciclo, props, goto) para uma função compartilhada usada pelo playback, pelo editor e pela página de captura (`capture-preview.js`), corrigindo a omissão de timing e a restrição ao v4.
4. **Slots**: lista desde a 132; `slotId` imutável, duplicar gera ID novo, capacidade lida do Smart Object System (sem campo duplicado).
5. **Orientação como gate**: a conversão Unity↔Three (espelhamento Z, 132) é validada contra a geometria do GLB do banco e contra o NPC no Unity antes de aceitar o editor; o preview mostra seta do `use`, frente do NPC e alerta de uso apontando para dentro do objeto.
6. **Concorrência no Unity**: fixture de dois NPCs no banco com testes de reserva, fallback, limite de retry e limpeza em Enter/Loop/Exit.

## Project Structure

```text
Tools/FreyjaStudioProof/
├── interaction.html / interaction.js / interaction.css      # tela
├── interaction-editor-state.js (+ .test.mjs)                # estado puro
├── action-scene-prep.js (+ .test.mjs)                       # preparação compartilhada (playback, editor, captura)
├── capture-preview.js / preview-scene.js / app.js           # usam a preparação compartilhada
└── ui-interaction-editor.check.mjs, ui-capture-parity.check.mjs

Freyja/Assets/_Project/
└── NpcAnimation091/Tests/PlayMode/InteractionSlotsConcurrencyTests.cs
```
