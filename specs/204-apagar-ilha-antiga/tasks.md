# Tarefas — 204

Revisadas em 15/12/2026. Nenhuma tarefa de remoção foi executada; a medição preliminar está na spec.

- [X] T1 Spec aprovada; decisões sobre `SmartObjects_Demo`, ordem com a 199 e cenas-protótipo registradas
- [ ] T2 (NÃO feita; ver registro) Fechar os aceites abertos da 199: luminárias (T006), geração em cópia sem raízes antigas (T009), determinismo (T010, T011)
- [X] T3 Fase 1: desligar só as 6 raízes realmente antigas (sem as migradas) e jogar a rodada completa (dois percursos, conversas, coletáveis, dia acelerado e noite); anotar dependências
- [X] T4 Medir de novo os assets exclusivos por `AssetDatabase.GetDependencies` e GUID (cenas, prefabs, materiais, scripts) e gerar `evidencias/apagar.txt`, incluindo a decisão sobre a `SmartObjects_Demo`
- [X] T5 Fase 2: apagar as 6 raízes antigas da cena, salvar e conferir Console e Play Mode
- [X] T6 Fase 3: apagar só os exclusivos provados (um commit só), com os `.meta`
- [X] T7 Remover os scripts e menus que só leem a antiga; compilar e conferir o Console
- [X] T8 Gerar a v3 de novo (spec 199) e rodar os testes de EditMode e Play Mode
- [X] T9 Atualizar `docs/ai/project-context.md`, `AGENTS.md` e o inventário de interiores; registrar o que saiu, com tamanhos
- [X] T10 Commit local próprio da remoção, sem push nem merge; avisar o Bruno


## Evidências parciais (14/12/2026, cópia isolada — não é a cena do repositório)

- Somente na cópia isolada do projeto foram desligadas `Island023`, `Luzes noturnas da vila`, `Vegetação 032`, os dois barcos antigos e `Waypoints da ilha`. As raízes de coletáveis e gaivotas e os bancos, pesca e poço já posicionados na v3 permaneceram ativos, assim como `Coastal Sun` e o controlador v3. Nenhuma raiz foi apagada ou desativada na cena do repositório.
- [Varredura de referências](evidencias/referencias.txt) por [SerializedObject](evidencias/auditoria.cs.txt): os quatro sistemas apontam para componentes compartilhados, v3 ou coletáveis migrados; nenhum MonoBehaviour fora das seis raízes aponta para objetos nelas. Não é análise de dependências de assets nem de todos os tipos de componente.
- [Play Mode isolado](evidencias/playmode.xml): 2/2 passaram, incluindo smoke de diálogos e inventário por chamadas diretas e [verificação](evidencias/runtime.cs.txt) de um driver pronto, 15 hosts ativos e sem rejeições, sem erro/exception/assert capturado durante três segundos. O smoke e sua fonte estão na evidência da 203. Isso não valida input ou uma rodada completa.
- [Câmera principal de dia](evidencias/camera-dia.png) e [às 20h](evidencias/camera-20h.png): vistas amplas do cais e da vila v3; a segunda mostra luzes acesas e céu de entardecer. Não demonstram a legibilidade das interações ou a noite inteira.
- Simulação acelerada completou [24,0001 h](evidencias/dia-concluido.txt) em 360,05 s reais, com `cycleSeconds=3600`, `timeScale=10` e [instrumentação](evidencias/dia-instrumentacao.cs.txt) adaptada da 202. [Amostras](evidencias/dia-amostras.tsv), [eventos](evidencias/dia-eventos.tsv) e [movimento](evidencias/dia-movimento.tsv) registram 1.999 eventos, uma falha `path_unreachable` de Joaquim para `front_A3`, nenhum frame com agente ativo fora do NavMesh e maior imobilidade em caminhada de 5,172 s. Isso não estabelece a causa da falha nem valida colisões e quedas continuamente por observação visual.
- A variação vertical de 21,09 m de Joaquim coincide com a passagem prevista da mina: [amostras dos três saltos](evidencias/joaquim-mina.tsv) mostram agente e renderers desligados no extremo, seguidos pelo reaparecimento no outro; [referências](evidencias/referencias.txt) identificam os dois marcadores. `IslandWaypointWalker` usa `Warp(mineExit)` após a espera. Os dados são consistentes com a travessia nos dois sentidos, sem excluir quedas em outros momentos.
- Permanecem pendentes a rodada completa com input, os dois percursos, interação e inspeção visual durante a noite. A 202 e a 203 mantêm validações abertas; portanto a fase de remoção permanece pendente.
- Revisão independente identificou também um frame de sobreposição estimada entre as cápsulas de Mauro e Duda em `dia-movimento.tsv`. A ocorrência não foi confirmada visualmente.


## Registro de 15/12/2026 (execução)

Decisões do Bruno em 15/12: manter `SmartObjects_Demo` e os assets que ela usa; fechar a 199 antes da Fase 3; cenas-protótipo fora. Editor principal em `.../Projects/Freyja/Freyja`, branch `204-apagar-ilha-antiga`.

**Desvio assumido:** a T2 (fechar os aceites abertos da 199) **não foi feita antes da Fase 3**. Só removi o que não tem nenhuma referência de código nem de asset pelo gerador (`IlhaCompacta030`, `CasaTripoB1146` e scripts de piloto) e confirmei que o gerador roda depois da remoção (T8). A 199 continua com T006, T009–T012 abertos.

- **T3 — Fase 1** (raízes desligadas em memória, sem salvar): dia de 24 h de jogo (360 s reais, 10×) em [evidencias/fase1](evidencias/fase1): **0 falhas de atividade**, 0 quadros fora do NavMesh, parada máxima em caminhada 0,105 s, sobreposição de cápsulas ≤ 3 quadros (Elisa × Duda), queda de 21,1 m só de Joaquim (travessia da mina). O NavMesh passou de 14.690 para 5.765 vértices (só a v3). Não cobriu os dois percursos a pé nem a noite inteira.
- **Raízes retiradas:** só as 6 antigas (`Island023`, `Luzes noturnas da vila`, `Vegetação 032`, `Bote dos visitantes`, `Barco do pescador`, `Waypoints da ilha` da raiz). **Ficaram** `Gaivotas da enseada`, `Inventário 065 — coletáveis`, os dois `NPC Integration Bench`, `Smart Object - Pier Fishing` e `StoneWell_CollectWater` (já na v3).
- **T5 — Fase 2:** varredura de 26.772 componentes das raízes restantes: **0 referências** às 6 raízes. Cena salva com 12 raízes. Em Play Mode: 3 coletáveis ativos, conversas com Nuno, Luana e Ivo abrem, 3 gaivotas ativas, calendário na v3, 15 hosts, novo jogo no cais da v3, noite às 21h com lampiões acesos. Console sem erro de código (o ruído é a falta de `.meta` do pacote `org.khronos.unitygltf`).
- **T4/T6 — assets:** medição por GUID em `Assets/`. **Apagados (≈ 7,8 MB, com `.meta`):** `Art/Environment/Terrain/IlhaCompacta030` (6,5 MB, 0 referências), `Art/Environment/CasaTripoB1146` e `Prefabs/CasaTripoB1146` (1,3 MB; o prefab não é mais referenciado pela cena e a arte só pelos próprios prefabs). **Mantidos por serem usados:** `Island023Tripo` (kit de casas, `Anexos_Gomes_L3`, cena principal, demo), `Island023` (materiais da `CasaModular145`), `Relevo037` (`Preset_Grama_199`) e, por decisão, tudo o que a `SmartObjects_Demo` referencia (`WorldBuilder/Island023`, `Praca027`, `MeioFio042`, `Percursos040`, `IlhaWaypointNavigation.asset`).
- **T7 — scripts removidos:** `Editor/CaisModularPilot.cs`, `CasaMarcalPilot.cs`, `ArmazemModularPilot.cs`, `CoastalGrassAuthoring.cs` e `.Island.cs`, `WorldBuilder/Editor/Island023.cs` e o menu "Alternar ilha atual × v3" de `BuildTerrain174.cs`. Todos só liam a raiz `Island023`; compilação sem erro.
- **T8 — regenerar a v3:** `BuildTerrain174.Build()` gerou 21 lotes e 87 árvores, sem erro. O resultado **não é idêntico** ao versionado: inclinação máxima 65,7° → 58,1° e 25,8° → 61,0°, desvio máximo 1,059 → 0,198 m, tufos 137.090 → 136.989; o `GramaV3Layout.asset` e o `Terrain174.asset` mudaram. Sem referência a assets apagados, então não atribuo a diferença à remoção. A cena e os dados gerados foram restaurados do git (o gerador recria a raiz da v3 e apagaria NPCs e rotinas colocados à mão).
- **T8 — testes de EditMode:** 328 casos, **10 falham tanto antes quanto depois da remoção** (comparação com `git stash`): `WorldBuilder.IntegrationTests` (6), `StudioProofActionPublishBridgeTests` (3) e `StudioProofInteractionCatalogTests.SelectionHoldsOnlyWellAndBenchWithTheirSlots`. Uma 11ª, `StudioClipHeightProbeTests.SittingEnterComBakeMedeAlturaOk`, passou na primeira rodada e passou a falhar depois do ciclo stash/importação; ela mede o clipe do FBX de terceiros `UAL1`, que não foi tocado. Play Mode: os 6 conjuntos de NPCs da 203 (41 casos, 37 passam, 4 ignorados) rodaram **antes** da remoção; não foram repetidos depois, só o dia de 24 h e as checagens acima.
- **T9 — documentação:** `docs/ai/project-context.md` atualizado; `AGENTS.md` e o inventário de interiores não citavam a ilha antiga.
- **Pendente:** fechar a 199 (T2); decidir o destino da `SmartObjects_Demo` e dos assets que só ela usa (≈ 7 MB no total); corrigir as 10 falhas preexistentes de EditMode; repetir os testes de Play Mode após a remoção; os dois percursos a pé e a noite inteira não foram feitos.
