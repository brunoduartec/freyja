# Roteiro de validação manual — só o que ainda não está fechado

Cobre as tasks **não finalizadas** das specs 132, 133, 134, 141 e 144 (as `[X]` com evidência automática ficam de fora). Cada bloco diz **qual task fecha**. Aprovado → marcar `[X]` com evidência curta no `tasks.md` da spec. Merge na `main` só com tudo validado, uma spec por vez (132 → 133 → 141 → 134; a 144 é independente).

- Data: 05/12/2026 (bloco B) · `generationId` do catálogo: ____ · Branch atual: `143-npc-vertical-slice` (contém 133, 134, 141 e 144)

## Ordem de execução
A. Preparação → B. 141 (concluído) → C. 133 (editor) → D. SC-001b + 132 T011 (alteram o prefab) → E. 133 jogo (T008/T009) → F. 134 MCP → G. medição → H. 132 T012 (Player) → I. 144 → J. controles finais.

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

## C. Spec 133 — editor visual (T004, T005, T006, T007)
Use o perfil do banco criado em B.
- [ ] C1 **T004** Marcadores: laranja = aproximação, azul = uso (seta azul = frente do NPC); gizmo move/gira o ponto ativo; campos numéricos batem com o gizmo
- [ ] C2 **T004** Teclado: setas (1 cm), PageUp/PageDown, R; Ctrl+Z ×3 e refazer com valores exatos
- [ ] C3 **T004** Salvar e reabrir: IDs, poses e revisão preservados
- [ ] C4 **T004** Duas abas, salvar nas duas: a segunda recebe 412 e o rascunho se mantém
- [ ] C5 **T005** Personagem de referência = IvoBatista + ação escolhida + "Carregar reprodução": o Ivo aparece no ponto de uso, sentado
- [ ] C6 **T005** Play, pausa e scrub sem mover pontos nem duplicar props (v5; v6 e v7 se houver ação salva)
- [ ] C7 **T005** Trocar o personagem: alerta visível; perfil salvo inalterado
- [ ] C8 **T006** Slots: Novo, Renomear, Duplicar (ID novo), Excluir (bloqueado se o slot foi aplicado); capacidade derivada; aviso de poses sobrepostas
- [ ] C9 **T007** Estados rascunho → salvo → aplicado (`apply-request`) → comprovado; registrar a fonte de "comprovado"
- [ ] C10 Malha GLB do banco (`BenchTripo137.glb`, já visível): frente da malha coincide com a do NPC; `/api/preview/...` 200 para o declarado, 404 para o não declarado

## D. Orientação e prova na ilha (133 T005a · 132 T011) — **altera `BenchProvisional.prefab`**
- [ ] D1 **T005a** No Studio, seta do `use` e frente do Ivo para fora do encosto; alerta "aponta para dentro" não dispara
- [ ] D2 **132 T011** Dry-run em `Assets/_Project/Prefabs/SmartObjects085/BenchProvisional.prefab`; diff só com campos de origem
- [ ] D3 **132 T011** Aplicar (`dryRun: false`, hash do destino) **duas vezes**; a segunda é `noop`
- [ ] D4 **T005a** Play Mode na `Ilha_Principal`, câmera fixa: Ivo sentado em `npc_world_bench_east` e `npc_world_bench_west` com a frente para fora do encosto
- [ ] D5 **T005a** Girar o `use` do `sit_left` em 180°, aplicar, repetir: a frente inverte
- [ ] D6 **132 T011** Schedule Editor: atribuir a atividade à instância `npc_world_bench_east`; rodar até a liberação e a retomada da rotina; registrar capturas pela câmera do jogo
- [ ] D7 Restaurar (`RevertLastApply` ou `git checkout` do prefab)

Se D4 falhar: o espelho de eixos (X × Z) precisa de correção. Avisar antes de seguir.

## E. Spec 133 — paridade e jogo (T003, T008, T009)
- [ ] E1 **T003** Salvar ações v5, v6 (`goto`) e v7 (dois props) e rodar `STUDIO_PARITY_ACTIONS="<v5>,<v6>,<v7>" node ui-capture-parity.check.mjs <url>` (exit 2 = bloqueio, não falha)
- [ ] E2 **T008** Dois NPCs na agenda do mesmo banco (slots distintos) e terceiro no fallback
- [ ] E3 **T008** Interromper em Enter e Exit; troca de rotina sem resíduos
- [ ] E4 **T009** Prova na ilha com dois NPCs pela agenda; capturas pela câmera do jogo; registrar que nenhum defeito apareceu ou qual foi

## F. Spec 134 — MCP (T001, T004, T005, T006, T007, T008)
- [ ] F1 **T004** Cliente real (Codex ou Claude Code) conectado a `http://localhost:18010`; 33 ferramentas listadas; `capture_interaction_profile` devolve PNG que **abre** no cliente
- [ ] F2 **T005** Perfil criado na tela; o agente lê (`get_interaction_profile`) e altera o `use` em 5 cm com a ETag; revisão nova aparece na tela; salvar na tela com a ETag antiga → 412, rascunho mantido
- [ ] F3 **T006** O agente cria o perfil do poço (`collect_water`, com prop) por MCP e captura; você revisa
- [ ] F4 **T006** `request_interaction_apply` com `dryRun: true`; diff; aplicar com o hash
- [ ] F5 **T006** Schedule Editor atribui a instância; Play Mode do alvo até a liberação
- [ ] F6 **T007** Dois perfis (um manual, um MCP) em instâncias distintas; disputa pelo mesmo slot, caminho inacessível, cancelamento, desativação, troca de rotina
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
