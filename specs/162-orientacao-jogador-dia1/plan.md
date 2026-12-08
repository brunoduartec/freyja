# Plano · 162 Orientação do jogador no Dia 1

**Spec** [spec.md](spec.md) · **Natureza** ajuste do protótipo em `Tools/MysteryWeb`, dados do Dia 1 e verificador do grafo. Nada em `Freyja/` muda (SC-004).

## Abordagem

Orientação é **camada de apresentação sobre o grafo existente**: nenhuma conclusão, rota ou custo muda. A estratégia é guardar a orientação em dados (`guidance` em `dia1-texto.json`), calculá-la num módulo puro e só então desenhá-la.

1. **Dados** — nova seção `guidance` em `data/dia1-texto.json`, repassada por `build-dia1.mjs` ao `case-dia1.json`:
   - `objectives[]`: `{id, text, hint, conclusion}`, na ordem sugerida (C1…C7). O objetivo atual é o primeiro cuja conclusão ainda não foi registrada como sustentada.
   - `leads[]`: `{id, afterEvidence, target: {type: 'character'|'place', id}, text}`. Ativo quando `afterEvidence` é conhecida (ou `null` para o início) e o alvo ainda tem assunto novo ou ponto não examinado.
   - `immediate[]`: ids de pistas entregues ao começar, sem gastar ação.
   - `openAtStart[]`: moradores com assunto aberto no início (os demais abrem por encaminhamento ou por "Mostrar todos").
2. **Motor** — `src/guidance.mjs` (puro, sem DOM): `currentObjective`, `activeLeads`, `idleHint`, `initialKnown`, `openPeople`. A dica de inatividade usa **ações desde a última pista nova ≥ 3** (determinístico e testável; sem timers). O loader valida referências (conclusão, pista, pessoa e lugar existem).
3. **Grafo e verificador** — `docs/design/grafo-pistas-dia1.json` ganha `immediate: true` nas pistas de abertura. `verify_clue_graph.py` passa a avisar quando uma conclusão do início (C1 a C3) não tem pista imediata nem alternativa alcançável em até 2 ações.
4. **Interface** — painel de objetivo (`views/day.mjs`), seção "Pessoas para procurar" no caderno (`views/notebook.mjs`), brilho com marcador textual em `views/map.mjs` e na lista, filtro de assuntos com botão "Mostrar todos os moradores" (`views/dialogue.mjs`), eventos de log `lead` (exibido, seguido, ignorado).
5. **Testes** — `tests/guidance.test.mjs` (funções puras), `tests/dia1.guidance.content.test.mjs` (seguir só os encaminhamentos resolve em ≤14 ações; ignorar todos continua resolvendo; referências válidas; log sem dados pessoais).
6. **Autoria** — `game-designer` escreve objetivos, dicas, encaminhamentos e a lista de imediatas a partir do grafo e da bíblia; tudo marcado como proposta.
7. **Playtest** — acrescentar ao protocolo e ao relatório a anotação do primeiro ponto de dúvida e a pergunta sobre saber a quem procurar.

## Decisões de método

- **Sem bloqueio:** encaminhamentos só realçam; nenhum assunto some de forma definitiva (há "Mostrar todos").
- **Texto separado da estrutura:** `guidance` fica no arquivo de texto; a estrutura continua no grafo.
- **Dica por ações, não por tempo:** reprodutível por semente e testes.
- **Calibragem:** 3 ações sem pista nova e 14 ações para seguir só os encaminhamentos são valores iniciais, ajustados no playtest.
