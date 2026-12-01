# Backlog · Crossfade entre segmentos (adiado da spec 118)

**Status:** adiado para o backlog por decisão do usuário (01/12/2026). Não faz parte da entrega da 118.
**Origem:** spec `118-segment-timing`, User Story 2 (P2), tarefas T012 e T013.

## Escopo

1. **Sobreposição no ciclo.** Hoje o ciclo (`action-lifecycle-state.js` e `StudioActionLifecycle.cs`) supõe sequência sem sobreposição: fases, offsets e janela de eventos. Um crossfade de duração `d` faz o início do segmento `k` cair em `fim(k−1) − d`, com janela `[início(k), início(k)+d]` e fronteira lógica no meio da janela. Precisa entrar no cálculo de duração total, no cursor de segmento e na entrega de eventos.
2. **Mixer de dois inputs no runtime.** `NpcAnimatorBindings.cs` troca de um `AnimationClipPlayable` para um `AnimationMixerPlayable` de dois inputs, por execução, só quando a transição for crossfade. Pesos lineares na janela.
3. **Pesos na prévia.** `preview-scene.js` aplica os mesmos pesos (`AnimationAction` com peso) na janela, com o mesmo tempo efetivo.
4. **Medição.** Mesmo método do gate de velocidade e trecho (`gate-118-equivalence.check.mjs`): mão direita em 5 instantes, no meio da janela, com critério relativo ao caso sem transição (acréscimo ≤ 2 mm e ≤ 0,5°, fronteira ≤ 1 quadro).
5. **Capacidade.** Só ligar `crossfade` em `Freyja/Assets/_Project/Studio/Actions/timing-capabilities.json` se a medição passar, com a evidência registrada.

## Restrições já definidas (spec 118, mantidas)

- `d` não passa da metade de nenhum dos dois segmentos.
- Crossfade não é aceito no primeiro segmento de uma fase.
- Crossfade não cruza fases nem a primeira iteração (última → primeira da execução).
- Nenhum evento pode cair dentro da janela de mistura; isso é recusado com diagnóstico.
- Root motion fica desligado durante a ação; sem escala a validar.

## Estado atual (liberado nesta entrega)

- Capacidade `crossfade` **desligada** em `timing-capabilities.json`, sem evidência.
- A API recusa crossfade **sempre**, com `code: "unsupported_timing_capability"` e a mensagem "Crossfade adiado: o runtime de mistura ainda não existe (backlog)", mesmo que a capacidade seja ligada no arquivo.
- O importador Unity recusa crossfade com "runtime de mistura ainda não implementado".
- A forma (`transitionIn`, duração e regras de janela) já está validada no servidor e coberta por testes em `server.test.mjs`. Isso permanece para o backlog reaproveitar.

## Não inclui

- Curvas de velocidade, keyframes, layers e blend trees (fora de toda a série 118).
