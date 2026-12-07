# Plano · 161 Protótipo web e playtest do Dia 1

**Spec** [spec.md](spec.md) · **Natureza** protótipo web em `Tools/MysteryWeb` e documentos de playtest. Nenhum arquivo em `Freyja/` muda (SC-006).

## Abordagem

O motor da 009 tem cerca de 1000 linhas (`src/investigation.mjs`, `case-loader.mjs`, `validation.mjs`, `app.mjs`, três views). Ele modela evidências, interações, hipóteses e cenários de perda, mas não tem relógio, entrega, pôr do sol nem log. A estratégia é **estender por camada**, sem alterar o comportamento do caso atual (SC-003).

1. **Caso do Dia 1** — `data/case-dia1.json` no mesmo contrato. Um script `scripts/build-dia1.mjs` lê `docs/design/grafo-pistas-dia1.json` e gera o esqueleto (evidências, origens, conclusões como hipóteses, `requires` como condições de interação). O texto autoral das falas e dos locais é escrito à mão em `data/dia1-texto.json` (fonte única do texto) e mesclado pelo script. Assim o grafo continua sendo a verdade estrutural.
2. **Camada de partida** — novo módulo `src/day.mjs` (lógica pura, testável em Node): relógio por ações (padrão 24; examinar e falar consomem 1; abrir o caderno e dialogar não consomem), estado da lagarta (`escondida`, `em posse`, `escapou`), `deliver(state, characterId)`, `resolveSunset(state, seed)` com sorteio entre as vítimas vivas (Raul, Lídia, Marina) por semente gravada, e fim do Dia 1 (cura ou morte).
3. **Extensões do contrato**, todas opcionais para não quebrar a 009: `case.clock { actions }`, `case.victims[]`, `case.caterpillar { foundBy: [evidenceIds], location }`, `case.possessed`. `validateCase` aceita e verifica essas chaves quando existem.
4. **Interface** — `app.mjs` ganha um seletor de caso (carrega `case.json` ou `case-dia1.json`), contador de ações, botão "Entregar a lagarta" quando ela está em posse e uma tela de pôr do sol. Nova view `views/notebook.mjs` com abas fato, depoimento e hipótese e confronto de duas peças; a lista de evidências da 009 permanece no caso antigo.
5. **Log de sessão** — `src/session-log.mjs` registra eventos (ação, pista, hipótese, entrega, resultado, semente) e exporta JSON sem dados pessoais; botão "Exportar sessão".
6. **Verificação** — `tests/day.test.mjs` e `tests/dia1.content.test.mjs` (Node `--test`): conclusões alcançáveis por duas rotas disjuntas no jogo (reusando `findSolution`/`validateCasePaths` onde servir), entrega errada não encerra, entrega certa cura, pôr do sol sorteia só entre as vítimas, semente reproduz, log sem campos pessoais. Rodar também o verificador do grafo.
7. **Playtest** — `docs/playtest/protocolo-dia1.md` (consentimento, instrução sem spoiler, pensar em voz alta, 6 a 8 perguntas, planilha) e `docs/playtest/relatorio-dia1.md` (modelo). Sessões conduzidas pelo usuário; eu consolido os logs no relatório.
8. **Backlog** — enxugar `specs/backlog/prototipo-playtest-dia1.md` (promoção, FR-009) e atualizar `specs/README.md` e `docs/ROADMAP.md`.

## Decisões de método

- **Grafo como fonte estrutural.** Mudanças de rota entram primeiro no JSON do grafo e passam pelo verificador; o script regenera o caso.
- **Texto separado da estrutura.** Falas em `dia1-texto.json` marcadas `author_proposal: true` quando novas, para o dossiê.
- **Sem dependências.** Só Node e Python da 009 (`node --test`, `python3 -m http.server`).
- **Regra do protótipo (aprovada na spec):** Artur não curado até o pôr do sol morre uma vítima e encerra o Dia 1; o jogador recomeça. Não é cânone.
- **Determinismo.** A semente do sorteio é gravada no log; o botão de reinício gera outra; testes usam semente fixa.

## Verificação

- `node --test Tools/MysteryWeb/tests/*.test.mjs` passa (testes da 009 e os novos).
- `node Tools/MysteryWeb/scripts/validate.mjs --case Tools/MysteryWeb/data/case-dia1.json` retorna ok.
- `python3 -I Tools/Design/verify_clue_graph.py docs/design/grafo-pistas-dia1.json` retorna ok.
- Partida completa no navegador (cura e morte) com capturas em `specs/161-prototipo-dia1-playtest/evidencias/`.
- `git diff --stat main` sem caminhos em `Freyja/`.

## Delegação

Sessão principal: levantamento do motor e decisões. `implementer` (Haiku): uma tarefa por vez para `day.mjs`, `build-dia1.mjs`, views e testes. `game-designer`: texto das falas e questionário. `validator`: revisão independente e jogo completo. Sonnet revisa cada entrega do `implementer`.

## Riscos

- Estender o motor sem quebrar a 009: cada extensão é opcional e coberta pelos testes antigos.
- Texto autoral fraco pode mascarar um bom desenho; o questionário separa texto de regra.
- Poucos testadores: o relatório declara o tamanho da amostra e não conclui o gate com menos de 5.
