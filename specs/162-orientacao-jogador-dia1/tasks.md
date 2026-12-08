# Tarefas · 162 Orientação do jogador no Dia 1

Legenda: `[ ]` pendente · `[~]` em curso · `[x]` concluída com evidência. Fluxo: um papel por tarefa; eu reviso e rodo os testes.

- [x] T1 Contrato de `guidance` (`schema-guidance.md`): campos, regras de ativação, exemplo.
- [x] T2 Autoria (`game-designer`): `objectives`, `leads`, `immediate`, `openAtStart` em `dia1-texto.json`, com dossiê curto das propostas.
- [x] T3 Motor `src/guidance.mjs` + validação no loader + repasse em `build-dia1.mjs` + `tests/guidance.test.mjs`.
- [x] T4 Grafo (`immediate`) e `verify_clue_graph.py` (aviso de início sem pista imediata); regenerar `case-dia1.json`. Verificador: aviso `slow_start` (testado por mutação); grafo marca E02 e E03 como imediatas.
- [x] T5 Interface: painel de objetivo e dica, "Pessoas para procurar", brilho com marcador textual, filtro com "Mostrar todos", log `lead`.
- [x] T6 `tests/dia1.guidance.content.test.mjs`: seguir só os encaminhamentos (≤14 ações), ignorá-los (continua resolvendo), referências válidas. Jogador focado no objetivo cura em 8 ações; jogador sem foco (pior caso) em 17; limites do teste 14 e 19.
- [x] T7 Partida no navegador (início guiado, encaminhamento seguido, dica após 3 ações, "Mostrar todos"); evidência em `evidencias/`.
- [x] T8 Atualizar `docs/playtest/protocolo-dia1.md`, `relatorio-dia1.md` e `Tools/MysteryWeb/README.md`.
- [x] T9 `validator`: revisão independente (testes, diff sem `Freyja/`, solucionabilidade preservada). Resultado: sem bloqueio. Corrigido: resumo de encaminhamentos só da partida atual (após restart). Aceitos: showNewLeads em render (idempotente), present não conta na dica, objetivo avança sem proposta (decisão consciente). Não verificado: partida completa com guidance, 390 px, SC-003 (playtest). Incidente: as PNGs não rastreadas de docs/design/ilustracoes-interface entraram por engano num commit e foram retiradas (amend); seguem intactas, sem rastreio.
- [ ] T10 Registrar mudanças e pendências (≤20 linhas) e integrar à `main` após aceite; o playtest da 161 (T13) roda depois.

## Registro de encerramento (2026-12-08)

- Entregue: guidance autoral (7 objetivos, 18 encaminhamentos, 2 pistas imediatas, 4 moradores abertos), motor `guidance.mjs`, interface (objetivo, dica, "Pessoas para procurar", selo «Pista», filtro com "Mostrar todos"), log `lead`/`clue`, aviso `slow_start` no verificador. 117/117 testes; verificador do grafo ok; nada em `Freyja/` ou `Source/`.
- Medido: focado no objetivo 8 ações para acusar com prova; sem foco (pior caso) 17.
- Pendente: SC-003 (4 de 5 testadores sabem a quem procurar) só no playtest da 161 (T13), que agora roda sobre esta versão.
- A calibrar: dica após 3 ações, limite 14, quantidade de selos no início, pistas que citam a lagarta abertas desde o início (Rosa, Joaquim).
- Limites: sem capturas de imagem; partida completa com guidance e 390 px não verificados no navegador.
