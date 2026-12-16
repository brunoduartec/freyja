# Tarefas — 204

Revisadas em 15/12/2026. Nenhuma tarefa de remoção foi executada; a medição preliminar está na spec.

- [ ] T1 Spec aprovada; decisões sobre `SmartObjects_Demo`, ordem com a 199 e cenas-protótipo registradas
- [ ] T2 (opcional antes da Fase 3) Fechar os aceites abertos da 199: luminárias (T006), geração em cópia sem raízes antigas (T009), determinismo (T010, T011)
- [ ] T3 Fase 1: desligar só as 6 raízes realmente antigas (sem as migradas) e jogar a rodada completa (dois percursos, conversas, coletáveis, dia acelerado e noite); anotar dependências
- [ ] T4 Medir de novo os assets exclusivos por `AssetDatabase.GetDependencies` e GUID (cenas, prefabs, materiais, scripts) e gerar `evidencias/apagar.txt`, incluindo a decisão sobre a `SmartObjects_Demo`
- [ ] T5 Fase 2: apagar as 6 raízes antigas da cena, salvar e conferir Console e Play Mode
- [ ] T6 Fase 3: apagar só os exclusivos provados (um commit só), com os `.meta`
- [ ] T7 Remover os scripts e menus que só leem a antiga; compilar e conferir o Console
- [ ] T8 Gerar a v3 de novo (spec 199) e rodar os testes de EditMode e Play Mode
- [ ] T9 Atualizar `docs/ai/project-context.md`, `AGENTS.md` e o inventário de interiores; registrar o que saiu, com tamanhos
- [ ] T10 Commit local próprio da remoção, sem push nem merge; avisar o Bruno

