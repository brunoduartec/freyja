# Tarefas · 161

- [x] T1 (levantamento-motor.md) Levantamento do motor (`Tools/MysteryWeb`): contratos, pontos de extensão, testes existentes; registrar em `levantamento-motor.md`.
- [x] T2 (src/day.mjs; 10 testes) `src/day.mjs`: relógio por ações, lagarta, entrega, pôr do sol com semente, fim do Dia 1 + `tests/day.test.mjs`.
- [x] T3 (perfil day em case-loader.mjs; 10 testes; 39/39 verdes, 2026-12-05) Extensões opcionais do contrato (`clock`, `victims`, `caterpillar`, `possessed`) em `case-loader.mjs`/`validation.mjs`; testes da 009 seguem verdes.
- [x] T4 (data/dia1-texto.json; 11 personagens, 24 pistas, 7 conclusões) `data/dia1-texto.json` (falas e locais dos 7 personagens; novas marcadas como proposta) via `game-designer`.
- [x] T5 (scripts/build-dia1.mjs gera case-dia1.json; 35 interações; 50/50 testes; validate.mjs da 009 não se aplica ao Dia 1, coberto por T8) `scripts/build-dia1.mjs` gerando `data/case-dia1.json` a partir do grafo + texto; `validate.mjs` ok.
- [x] T6 Interface: seletor de caso, contador de ações, entrega da lagarta, pôr do sol, `views/notebook.mjs` (fato, depoimento, hipótese, confronto). Evidência: navegador, semente 4029670558 (entrega errada custa 3 ações e a lagarta volta à horta; entrega certa cura) e semente 7 (pôr do sol com morte de Raul); 97/97 testes.
- [x] T7 (session-log.mjs; botão de exportar na interface em T6) `src/session-log.mjs`, botão "Exportar sessão" e teste de log sem dados pessoais.
- [x] T6b (28 pistas; verificador ok; 97/97 testes) Mecânica de conclusão aprovada (docs/design/mecanica-conclusao.md): grafo com E26–E29, `refutedBy`, `signOf`, `reliability`; verificador atualizado; texto das 4 pistas e 3 reações de «Mostrar».
- [x] T6c (confront, isRefuted, canAccuse, deliver com chute) Motor: `confront`, `canAccuse`, entrega com pessoa e peças, custo de chute (padrão 3), log `chute`; testes.
- [x] T6d Interface: sinal de conflito no caderno, Confrontar com «Contradiz», entrega com seleção de pessoa e peças, diálogo Perguntar/Mostrar.
- [x] T8 (tests/dia1.content.test.mjs; 59/59; 17 alternativas alcançáveis; busca dirigida por monotonia, BFS completa estourou memória) `tests/dia1.content.test.mjs`: duas rotas por conclusão no jogo, entrega errada e certa, sorteio só entre vítimas, semente reproduzível.
- [x] T9 Partida completa no navegador (cura, entrega errada, morte) com capturas em `evidencias/`; README de `Tools/MysteryWeb` atualizado. Evidência em texto (`evidencias/percursos-t9.md`); sem imagens, pois a ferramenta não grava capturas.
- [x] T10 `docs/playtest/protocolo-dia1.md` e `docs/playtest/relatorio-dia1.md` (modelo).
- [x] T11 `validator`: revisão independente (testes, partida completa, diff sem `Freyja/`). Resultado: sem bloqueio; corrigidos log sem lista de pistas (`clues` com ação) e divergência da spec (errata). Baixos aceitos: takeDay/deliverDay sem guarda de estado (inalcançável pela UI).
- [x] T12 Promoção do backlog (enxugar `specs/backlog/prototipo-playtest-dia1.md`), `specs/README.md` e `docs/ROADMAP.md`; commit.
- [ ] T13 Playtest com 3 a 5 pessoas (conduzido pelo usuário), consolidar logs e preencher `relatorio-dia1.md`; decisão do gate.
- [ ] T14 Registrar mudanças/pendências (≤ 20 linhas) e integrar à `main` após aceite.

## Registro de encerramento (2026-12-06)

- Entregue: caso Dia 1 gerado do grafo, motor estendido (`profile: 'day'`, relógio, lagarta, confronto, acusação com prova), interface, log exportável, protocolo e modelo de relatório. 98/98 testes; verificador do grafo ok; nada em `Freyja/` ou `Source/`.
- Evidência: `evidencias/percursos-t9.md` (cura sustentada, entrega errada, morte), revisão do validador (T11).
- Pendente: T13, playtest com 3 a 5 pessoas conduzido pelo usuário (`docs/playtest/`); o gate da Fase 1 **não** está declarado. Integrado à `main` com T13 aberto, por decisão do usuário.
- A calibrar no playtest: 24 ações, custo 3 da entrega errada, repetir assunto gasta ação, E17 como crença, relógio após o pôr do sol no dia 3.
- Limites: sem capturas de imagem; Confrontar e proposta de hipótese pela UI e layout 390 px não verificados no navegador.
