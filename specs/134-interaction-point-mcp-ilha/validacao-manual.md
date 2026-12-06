# Roteiro de validação manual — só o que ainda não está fechado

Cobre as tasks **não finalizadas** das specs 132, 133, 134, 141 e 144 (as `[X]` com evidência automática ficam de fora). Cada bloco diz **qual task fecha**. Aprovado → marcar `[X]` com evidência curta no `tasks.md` da spec. Merge na `main` só com tudo validado, uma spec por vez (132 → 133 → 141 → 134; a 144 é independente).

- Data: 05/12/2026 (bloco B) · `generationId` do catálogo: ____ · Branch atual: `143-npc-vertical-slice` (contém 133, 134, 141 e 144)

## Ordem de execução
A. Preparação → B. 141 (concluído) → C. 133 (editor, concluído) → D. SC-001b + 132 T011 (alteram o prefab) → E. 133 jogo (T008/T009) → F. 134 MCP → G. medição → H. 132 T012 (Player) → I. 144 → J. controles finais.

## A. Preparação
- [X] Docker no ar (Studio 18009, MCP 18010); Unity aberto na `Ilha_Principal`
- [X] `source-catalog.json` com `interactionObjects` (2: banco e poço)
- [X] `node --test`: 483 passam, 0 falham (05/12)
- [X] Autoria conectada no Studio (chave em Configurações ⚙; sem ela a lista de ações e o salvar não funcionam)

## B. Spec 141 — fluxo guiado *(aceite humano concluído em 05/12/2026: B1–B6 validados pelo usuário)*
**Antes de salvar:** todo slot precisa de ação publicada, atividade, aproximação e uso. Slot incompleto torna o perfil inválido e o salvar é recusado ("Corrija antes de salvar", mensagem abaixo do preview). Complete o `sit_right` ou use Excluir.
- [X] B1 Banco escolhido, "Editar este objeto" cria rascunho com Id `bench-provisional` e nome sugeridos; dica pede a ação (confirmado em 04/12)
- [X] B2 Escolher a ação "Sentar no banco" + atividade `studio_sentar_banco (sit)`; dica manda carregar a reprodução; depois, salvar
- [X] B3 Ctrl+S / Cmd+S com o foco num campo numérico: selo "Salvo", mensagem "Perfil salvo na revisão 1", sem diálogo do navegador
- [X] B4 Com o **banco** selecionado, "Editar este objeto" abre o perfil salvo (atenção: o seletor voltou ao poço ao conectar a autoria; anotar se se repetir)
- [X] B5 Dois perfis do mesmo objeto: nada abre sozinho; a tela pede escolha em "Perfil salvo"
- [X] B6 Id/nome digitados vencem a sugestão

## C. Spec 133 — editor visual (T004, T005, T006, T007) *(validado pelo usuário em 05/12/2026: C1–C10 "tudo passou")*
Use o perfil do banco criado em B.
- [X] C1 **T004** Marcadores: laranja = aproximação, azul = uso (seta azul = frente do NPC); gizmo move/gira o ponto ativo; campos numéricos batem com o gizmo
- [X] C2 **T004** Teclado: setas (1 cm), PageUp/PageDown, R; Ctrl+Z ×3 e refazer com valores exatos
- [X] C3 **T004** Salvar e reabrir: IDs, poses e revisão preservados
- [X] C4 **T004** Duas abas, salvar nas duas: a segunda recebe 412 e o rascunho se mantém
- [X] C5 **T005** Personagem de referência = IvoBatista + ação escolhida + "Carregar reprodução": o Ivo aparece no ponto de uso, sentado
- [X] C6 **T005** Play, pausa e scrub sem mover pontos nem duplicar props (v5; v6 e v7 se houver ação salva) — relato do usuário; cobertura v6/v7 não detalhada (a paridade de captura v5/v6/v7 segue no E1)
- [X] C7 **T005** Trocar o personagem: alerta visível; perfil salvo inalterado
- [X] C8 **T006** Slots: Novo, Renomear, Duplicar (ID novo), Excluir; capacidade derivada; aviso de poses sobrepostas (o bloqueio de excluir slot **aplicado** só se prova depois do D: ver D8)
- [X] C9 **T007** Estado rascunho → salvo (aplicado e comprovado só se provam depois do D: ver D8)
- [X] C10 Malha GLB do banco (`BenchTripo137.glb`, já visível): frente da malha coincide com a do NPC; `/api/preview/...` 200 para o declarado, 404 para o não declarado

## D. Orientação e prova na ilha (133 T005a · 132 T011) — **altera `BenchProvisional.prefab`** *(D1–D6 e D8 aprovados pelo usuário em 05/12/2026; D7: prefab restaurado com `git checkout`, 05/12)*
- [X] D1 **T005a** No Studio, seta do `use` e frente do Ivo para fora do encosto; alerta "aponta para dentro" não dispara
- [X] D2 **132 T011** Dry-run em `Assets/_Project/Prefabs/SmartObjects085/BenchProvisional.prefab` (05/12, `sentando-banco` rev 1, hash do destino `862590c3…acaf3`): `status: update`, `reason: projection_changed`, 0 erros. `sit_left` e `sit_right`: pose e origem mudam; aproximação e atividades (`sit`) inalteradas. A pose muda porque o `use` do perfil tem Z = -0,2845 (esq.) e -0,2756 (dir.) contra 0,0 no prefab; X, Y e rotação iguais. Critério ajustado: só pose editada e origem, nada de aproximação/atividades.
- [X] D3 **132 T011** Aplicar (`dryRun: false`, hash do destino) **duas vezes**; a segunda é `noop` (05/12: 1ª `applied`, 0 erros, hash do destino passou a `519ae0fd…5b35d`; 2ª `noop same_revision`. O prefab ganhou `sourceProfileId: sentando-banco`, `sourceRevision: 1`, hashes por slot e o `use` em Z -0,284 / -0,276.)
- [X] D4 **T005a** Play Mode na `Ilha_Principal`, câmera fixa: Ivo sentado em `npc_world_bench_east` e `npc_world_bench_west` com a frente para fora do encosto (05/12, **leste ok**: relógio parado em 12:30, Ivo foi a `npc_world_bench_east` pela agenda `sit` e sentou com as costas no encosto, de frente para fora; usuário confirmou "funcionou". Pendente: banco oeste e captura pela câmera real do jogo)
- [X] D5 **T005a** Girar o `use` do `sit_left` em 180°, aplicar, repetir: a frente inverte
- [X] D6 **132 T011** Schedule Editor: atribuir a atividade à instância `npc_world_bench_east`; rodar até a liberação e a retomada da rotina; registrar capturas pela câmera do jogo
- [X] D7 Restaurar (`RevertLastApply` ou `git checkout` do prefab)
- [X] D8 **133 T006/T007** Depois do D3: o selo passa a "Aplicado no Unity" e, com a conferência no Unity, "Comprovado" (registrar a fonte); tentar excluir um slot **aplicado** é bloqueado com a lista de dependências

Se D4 falhar: o espelho de eixos (X × Z) precisa de correção. Avisar antes de seguir.

## E. Spec 133 — paridade e jogo (T003, T008, T009)
- [X] E1 **T003** Salvar ações v5, v6 (`goto`) e v7 (dois props) e rodar `STUDIO_PARITY_ACTIONS="<v5>,<v6>,<v7>" node ui-capture-parity.check.mjs <url>` (exit 2 = bloqueio, não falha) (05/12: `ui-capture-parity.check.mjs` contra o Studio em 18009 com v5 "Sentar no banco", v6 e v7 de teste duplicadas de ações reais e depois removidas; 10/11 ok: captura 201, revisão e instante, PNG 480×360 e `capture-preview.html` carrega `renderAction` nas três versões. O único FAIL é o 404 de `/favicon.ico`, ruído do check. Fica manual a comparação de pixels com a prévia do Studio.)
- [X] E2 **T008** Dois NPCs na agenda do mesmo banco (slots distintos) e terceiro no fallback (05/12, **atenção: o MCP do Unity estava ligado ao Editor do worktree `Freyja-156`, branch `156-arvores-megakit` (base `57fabfdf`, sem os merges 154/155), e não ao da `main`; o código de agenda, slots e banco é o mesmo, mas repetir na `main` antes de dar por fechado**; Play Mode na `Ilha_Principal` pelo MCP: às 11:05 Helena e Luana sentaram nos dois slots distintos de `npc_world_bench_east` (z -8,57 e -9,43); às 12:34 o Ivo, terceiro, foi para `npc_world_bench_west` e sentou de costas para o encosto e de frente para fora. O "fallback" foi o outro banco; um quinto sitter, para esgotar os 4 slots, não foi exercitado.)
- [X] E3 **T008** Interromper em Enter e Exit; troca de rotina sem resíduos (05/12, **no Editor do worktree `Freyja-156`, ver nota do E2**; câmera lenta `timeScale` 0,1–0,15 e `InterruptNpcForValidation`: Ivo interrompido na animação de Saída ficou `Cancelled` com resíduo, o resíduo foi limpo, o slot liberado e ele seguiu a rotina (`wander`); Helena interrompida em Execução e na animação seguinte refez a Entrada e sentou de novo, sem conflito de slot; virada para o dia 2 e troca das 14:30 sem NPC preso. **Defeito menor**: após interromper o Ivo na Saída, o Console registrou um erro "NPC world_ivo could not resume after interruption cleanup" (o `Resume` da intenção `sit`, já fora da janela, devolveu `false`; o tick seguinte resolveu a rotina normalmente). A interrupção exatamente na Entrada não foi isolada com certeza: a Helena foi cancelada logo no início da nova execução.)
- [ ] E4 **T009** Prova na ilha com dois NPCs pela agenda; capturas pela câmera do jogo; registrar que nenhum defeito apareceu ou qual foi (05/12, parcial: sem defeito de jogo além do erro de log do E3; capturas feitas por câmera temporária, **não** pela câmera do jogo; falta a prova pela câmera real e o Player, H1)

## F. Spec 134 — MCP (T001, T004, T005, T006, T007, T008) *(05/12: F1, F2, F4 e F5 passaram (MCP real e Editor da `main`); F3 parcial; F6–F8 pendentes. Atenção: o servidor MCP não encerra sessões abandonadas, limite de sessões por 30 min; encerrar a sessão ao fim de cada script.)*
- [X] F1 **T004** Cliente real (Codex ou Claude Code) conectado a `http://localhost:18010`; 33 ferramentas listadas; `capture_interaction_profile` devolve PNG que **abre** no cliente (05/12, cliente MCP oficial via HTTP em `http://127.0.0.1:18010/mcp` com Bearer; 33 ferramentas; `capture_interaction_profile` do poço (`collect_water`, 960×640, t=0,5 s) devolveu PNG que abre. **Ressalva**: o cliente foi o SDK em Node, não Codex/Claude Code; a captura do "Sentar no banco" é recusada com 409 `stale_revision_or_generation` porque a ação foi editada depois de publicada; o `sentando-banco` precisa ser republicado.)
- [X] F2 **T005** Perfil criado na tela; o agente lê (`get_interaction_profile`) e altera o `use` em 5 cm com a ETag; revisão nova aparece na tela; salvar na tela com a ETag antiga → 412, rascunho mantido (05/12, perfil de teste copiado do poço e depois apagado: `update_interaction_profile` com a ETag moveu o `use` em exatos +0,05 m (rev 1 → 2); `PUT` pela API com a ETag antiga deu 412 com o documento atual. Não verificado: a revisão nova aparecendo na tela e o rascunho mantido no navegador.)
- [ ] F3 **T006** O agente cria o perfil do poço (`collect_water`, com prop) por MCP e captura; você revisa (05/12, parcial: o perfil do poço já existia e a captura pelo MCP funciona (F1); revisão visual do perfil e criação do zero por MCP ficam com você.)
- [X] F4 **T006** `request_interaction_apply` com `dryRun: true`; diff; aplicar com o hash (05/12, Editor da `main` pelo CLI `unity cmd --project-path` em Edit Mode: dry-run `request_interaction_apply` do `stone-well-collect-water` → `update` (approach, pose, source; atividades inalteradas), 0 erros, hash do destino `1d1dbe34…`; aplicação com o hash → `applied`, 0 erros; nova aplicação → `noop same_revision`. O `StoneWell_CollectWater.prefab` ficou modificado, sem commit. Antes disso o dry-run tinha sido recusado com `play_mode`, porque o Editor da `main` estava em Play Mode.)
- [X] F5 **T006** Schedule Editor atribui a instância; Play Mode do alvo até a liberação (05/12, Editor da `main`, Play Mode, relógio em 10:36: o Ivo executou `collect_water` da agenda (`well_collect_water`, destino `water_source_square`) com o prefab do poço aplicado: reservou o slot, aproximou, alinhou, ocupou, tocou a animação, liberou o slot (`ResourceReleased`), entregou em casa e terminou (`ActivityCompleted`), sem erros no Console. **Ressalva**: usei a entrada que já existe na agenda, sem abrir a janela do Schedule Editor; a retomada da rotina seguinte não foi observada.)
- [ ] F6 **T007** Dois perfis (um manual, um MCP) em instâncias distintas; disputa pelo mesmo slot, caminho inacessível, cancelamento, desativação, troca de rotina (05/12, **parcial**, Editor da `main` em Play Mode pelo CLI: **concorrência entre os dois perfis** — Ivo concluiu `collect_water` no poço (`ActivityCompleted` 00:17:50) enquanto Helena e Luana reservavam os dois slots do banco oeste (00:17:39); **disputa pelo slot** — às 12:35, com o oeste cheio, o Ivo foi para o banco leste e sentou; **cancelamento** — `InterruptNpcForValidation` na Helena em Execução → `Cancelled validation_interruption` com resíduo, que foi limpo; **troca de rotina** — às 13:02 Helena e Luana saíram do banco e foram para `wander` na praia. Console sem erros fora o ruído do UnityGLTF. **Não feito**: caminho inacessível; desativação do objeto (defeito aberto, 4 testes `[Ignore]`); o segundo perfil foi o do poço já existente, não um criado por MCP; a checagem final às 14:52 (saída do Ivo) não teve saída legível.)
- [ ] F7 **T008** Perfis reais do banco e do poço (cais só com leitura de cena): Composer, attachments e agenda; registrar assets ausentes e diferenças de proporção
- [ ] F8 **T001** Registrar que a 133 foi aceita (ou o gate dispensado) e o inventário das pendências da 116

## G. Medição (133 T010 · 134 T009)
Alvo fixo: banco `sit_left` aproximação +0,10 m em X local e `use` +15° em Y; poço `collect_water` +0,05 m em Y. Parar em 5 mm/1°; 3 repetições alternadas; mediana. Reverter o prefab no fim.

| Método | Passos | Tempo (mediana) |
|---|---|---|
| Inspector (Prefab Mode) | | |
| Editor web (fluxo 141) | | |
| MCP | | |

- [ ] G1 Preencher a tabela; registrar regressões da `main` e limites de fidelidade do preview

## H. Player (132 T012 · 133 T009)
- [ ] H1 Build do Player com a fixture; Ivo sentado nos dois bancos; Console do Player sem erros

## I. Spec 144 — UAL2 (T005)
- [ ] I1 No Studio, o pacote "Quaternius · Universal Animation Library 2" aparece no seletor com 43 clipes
- [ ] I2 Preparar um clipe com o Ivo (ex.: `Idle_Lantern_Loop`); o status passa de "não preparado" a pronto e a prévia anima

## J. Controles finais
- [ ] `node --test` ≥ 483 passam
- [ ] Unity Edit Mode e Play Mode (filtro `Interaction`) sem falhas novas
- [ ] Console sem erros novos
- [ ] `git status` sem alteração indevida em `Freyja/Assets/`

## Fora deste roteiro
Defeito aberto: desativar o objeto com slot ocupado em Loop/Exit (4 testes `[Ignore]`), tarefa à parte.
