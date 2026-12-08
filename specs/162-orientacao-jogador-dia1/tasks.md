# Tarefas · 162 Orientação do jogador no Dia 1

Legenda: `[ ]` pendente · `[~]` em curso · `[x]` concluída com evidência. Fluxo: um papel por tarefa; eu reviso e rodo os testes.

- [x] T1 Contrato de `guidance` (`schema-guidance.md`): campos, regras de ativação, exemplo.
- [x] T2 Autoria (`game-designer`): `objectives`, `leads`, `immediate`, `openAtStart` em `dia1-texto.json`, com dossiê curto das propostas.
- [x] T3 Motor `src/guidance.mjs` + validação no loader + repasse em `build-dia1.mjs` + `tests/guidance.test.mjs`.
- [x] T4 Grafo (`immediate`) e `verify_clue_graph.py` (aviso de início sem pista imediata); regenerar `case-dia1.json`. Verificador: aviso `slow_start` (testado por mutação); grafo marca E02 e E03 como imediatas.
- [x] T5 Interface: painel de objetivo e dica, "Pessoas para procurar", brilho com marcador textual, filtro com "Mostrar todos", log `lead`.
- [x] T6 `tests/dia1.guidance.content.test.mjs`: seguir só os encaminhamentos (≤14 ações), ignorá-los (continua resolvendo), referências válidas. Jogador focado no objetivo cura em 8 ações; jogador sem foco (pior caso) em 17; limites do teste 14 e 19.
- [ ] T7 Partida no navegador (início guiado, encaminhamento seguido, dica após 3 ações, "Mostrar todos"); evidência em `evidencias/`.
- [ ] T8 Atualizar `docs/playtest/protocolo-dia1.md`, `relatorio-dia1.md` e `Tools/MysteryWeb/README.md`.
- [ ] T9 `validator`: revisão independente (testes, diff sem `Freyja/`, solucionabilidade preservada).
- [ ] T10 Registrar mudanças e pendências (≤20 linhas) e integrar à `main` após aceite; o playtest da 161 (T13) roda depois.
