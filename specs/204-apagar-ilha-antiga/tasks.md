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


## Evidências parciais (14/12/2026, cópia isolada — não é a cena do repositório)

- Somente na cópia isolada do projeto foram desligadas `Island023`, `Luzes noturnas da vila`, `Vegetação 032`, os dois barcos antigos e `Waypoints da ilha`. As raízes de coletáveis e gaivotas e os bancos, pesca e poço já posicionados na v3 permaneceram ativos, assim como `Coastal Sun` e o controlador v3. Nenhuma raiz foi apagada ou desativada na cena do repositório.
- [Varredura de referências](evidencias/referencias.txt) por [SerializedObject](evidencias/auditoria.cs.txt): os quatro sistemas apontam para componentes compartilhados, v3 ou coletáveis migrados; nenhum MonoBehaviour fora das seis raízes aponta para objetos nelas. Não é análise de dependências de assets nem de todos os tipos de componente.
- [Play Mode isolado](evidencias/playmode.xml): 2/2 passaram, incluindo smoke de diálogos e inventário por chamadas diretas e [verificação](evidencias/runtime.cs.txt) de um driver pronto, 15 hosts ativos e sem rejeições, sem erro/exception/assert capturado durante três segundos. O smoke e sua fonte estão na evidência da 203. Isso não valida input ou uma rodada completa.
- [Câmera principal de dia](evidencias/camera-dia.png) e [às 20h](evidencias/camera-20h.png): vistas amplas do cais e da vila v3; a segunda mostra luzes acesas e céu de entardecer. Não demonstram a legibilidade das interações ou a noite inteira.
- Simulação acelerada completou [24,0001 h](evidencias/dia-concluido.txt) em 360,05 s reais, com `cycleSeconds=3600`, `timeScale=10` e [instrumentação](evidencias/dia-instrumentacao.cs.txt) adaptada da 202. [Amostras](evidencias/dia-amostras.tsv), [eventos](evidencias/dia-eventos.tsv) e [movimento](evidencias/dia-movimento.tsv) registram 1.999 eventos, uma falha `path_unreachable` de Joaquim para `front_A3`, nenhum frame com agente ativo fora do NavMesh e maior imobilidade em caminhada de 5,172 s. Isso não estabelece a causa da falha nem valida colisões e quedas continuamente por observação visual.
- A variação vertical de 21,09 m de Joaquim coincide com a passagem prevista da mina: [amostras dos três saltos](evidencias/joaquim-mina.tsv) mostram agente e renderers desligados no extremo, seguidos pelo reaparecimento no outro; [referências](evidencias/referencias.txt) identificam os dois marcadores. `IslandWaypointWalker` usa `Warp(mineExit)` após a espera. Os dados são consistentes com a travessia nos dois sentidos, sem excluir quedas em outros momentos.
- Permanecem pendentes a rodada completa com input, os dois percursos, interação e inspeção visual durante a noite. A 202 e a 203 mantêm validações abertas; portanto a fase de remoção permanece pendente.
- Revisão independente identificou também um frame de sobreposição estimada entre as cápsulas de Mauro e Duda em `dia-movimento.tsv`. A ocorrência não foi confirmada visualmente.
