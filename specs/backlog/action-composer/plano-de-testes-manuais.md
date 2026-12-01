# Plano de testes para fechar as specs do Action Composer

**Atualizado:** 01/12/2026 · Mantido pela sessão de planejamento a cada entrega. Lista o que **você** precisa rodar ou decidir para fechar cada spec — testes humanos e verificações que a automação deixou pendentes. Marque `[x]` ao concluir e anote data/observação.

## Preparação comum

1. Unity 6000.3.25f1 aberto no projeto `Freyja/`, **em primeiro plano** (em segundo plano o Editor para de responder ao MCP), sem diálogos abertos e com a cena principal sem alterações.
2. Studio no Docker: `cd Tools/FreyjaStudioProof && docker compose --env-file .env.studio up -d --build studio` → `http://127.0.0.1:18009`. Conectar a autoria com a chave de `.env.studio`.
3. Na branch da spec a fechar (`git switch <NNN>-…`). Ao terminar, voltar a cena com `git checkout -- Freyja/Assets/_Project/Scenes/Ilha_Principal.unity` se algum teste a modificou.
4. Se aparecer erro "has no meta file, but it's in an immutable folder" do UnityGLTF quebrando testes: apagar pastas vazias em `Freyja/Library/PackageCache/org.khronos.unitygltf@*/Runtime/Plugins/UnityGLTF` (cache regenerável).

## 107 · Sequência simples — fechada em 01/12 (automação)

- [ ] **Catálogo atual**: as pastas de origem foram trocadas durante a 109 (`Art/Animations/Tools`, sem `Punch_Jab`) e o catálogo preparado aponta para `.anim` que não existem mais no projeto. Escolher a pasta de animações certa na Biblioteca, preparar de novo e então rodar `ui-sequence-playback.check.mjs` e `api-actions.check.mjs` (adaptando nomes de clip se necessário).

## 108 · Biblioteca e aplicação

- [ ] **T020 · usabilidade com 5 pessoas** sem README: localizar personagem, animação e prop, preparar e salvar/aplicar. Registrar tempo, erros e ajuda por pessoa em `specs/108-studio-selection-ux/report.md`. Sucesso = 5/5 sem ajuda.
- [ ] **Conflito Manter/Substituir**: aplicar um encaixe; mudar à mão a escala do balde em `world_ivo` no Inspector e salvar a cena; salvar outra revisão no Studio → deve aparecer "Conflito"; testar **Manter Unity** (destino não muda) e depois **Substituir** (aplica a revisão).
- [ ] **Cena suja**: mexer em qualquer objeto da cena sem salvar e clicar Salvar no Studio → deve mostrar "Não aplicado · Salve ou descarte…" sem alterar nada.
- [ ] **Editor indisponível**: com o Unity fechado, Salvar → documento salvo, estado "Não aplicado/sem confirmação" e retry funciona ao reabrir.
- [ ] **Decidir**: cada Salvar sem mudança gera revisão nova e regrava a cena. Aceitar ou abrir correção.

## 109 · Prop e eventos

- [ ] **Visual no jogo**: importar uma ação v3 com a vara (FishingRod) e ver no Game View, câmera real, se a vara aparece na mão no attach e some no detach, com pivô/encaixe iguais à prévia.
- [ ] **Escala não uniforme**: decidir se a página deve editar escala por eixo (hoje regrava uniforme ao salvar).
- [x] **Porta de atividade (T021/T022)**: coberta pelos testes Play Mode da 114 em 01/12 (receita com `schedule_end`, posse por `ExecutionId`, dois NPCs, interrupção com prop). Resta sem teste: falha e desativação **com prop anexado**; e o caminho `find_target`/`reserve_slot` com NavMesh.

## 112 · Seletores de pasta

- [ ] **T015**: clicar "Escolher pasta de modelos…" no Studio e escolher a pasta no diálogo do Unity; conferir caminho e "N encontrados". Repetir escolhendo a pasta de props como modelos (nada listado) e `Assets` (mensagem, pasta anterior mantida).
- [ ] **T031**: iniciar uma seleção e clicar "Cancelar espera" (escolher depois no Unity não altera); fechar o Unity e tentar escolher uma pasta → falha/expiração na linha.
- [ ] **T033**: reabrir e aplicar um encaixe e uma ação salvos **antes** da 112 (se existir algum fora desta árvore; senão marcar como não aplicável).

## 114 · Ciclo de vida da ação

Branch `114-action-lifecycle`. Automação verificada em 01/12: npm 90/90, Edit Mode 113/113, Play Mode 27/27, navegador 16/16, Player OK. Relatório: `specs/114-action-lifecycle/report.md`.

- [ ] **Avaliar as 8 decisões fora do plano** listadas no `report.md` (principalmente: desanexo automático no corte; pedido de término ignorado em `once`/`count`; v4 aceita vários pares attach/detach mas a UI edita um).
- [ ] **Preview — término**: no Composer, abrir/criar ação com Entrada, Execução `até a agenda pedir término` e Saída; reproduzir 3 iterações; clicar "Pedir término" no meio de uma iteração com prazo 5 s → a saída começa no fim da iteração; repetir com prazo 0,5 s → corte imediato para a saída.
- [ ] **Preview — cancelamento**: "Simular cancelamento" com o prop na mão → prop some e volta à pose inicial.
- [ ] **Preview — busca**: buscar instantes em cada fase e iteração e voltar; a imagem e o indicador fase/iteração devem coincidir.
- [ ] **Conflito 412 (T011)**: abrir a mesma ação em duas abas, salvar numa e depois na outra → a segunda mostra conflito sem perder o rascunho.
- [ ] **Compatibilidade**: abrir e salvar uma ação v1, v2 e v3 sem mexer em fases → continua na mesma versão.
- [ ] **Game View — agenda**: importar a ação v4, montar uma receita `play_animation studio:<id>` com `until: "schedule_end"` numa atividade de teste, rodar Play Mode até o fim do bloco → o NPC termina a iteração, toca a saída inteira e encerra a atividade, sem prop no ar.
- [ ] **Game View — prop**: durante as iterações a ferramenta fica na mão (pivô/encaixe corretos) e não duplica após várias iterações; some no corte e na saída.
- [ ] **Legado**: depois da ação v4, coleta de água e pesca continuam funcionando no Play Mode.

## 115 · Ação na rotina do NPC

Branch `115-action-in-routine`. Automação verificada em 01/12: npm 109/109, Edit Mode 144/144, Play Mode 36/36, Player OK. Relatório: `specs/115-action-in-routine/report.md`.

- [ ] **Avaliar as 6 decisões fora do plano** no `report.md` (principal: prop sem reserva de objeto no modelo "no local").
- [ ] **Publicador**: no Unity, `Freyja › Studio Proof › Publicar ação como atividade`; publicar de novo `studio_pescar_lancar` → "noop"; `git diff` dos JSON não muda.
- [ ] **Schedule Editor**: abrir e ver `studio_pescar_lancar` listada e válida (captura).
- [ ] **Agenda real (pendência T013)**: escolher um bloco da agenda de um NPC (ex.: Ivo, em `NpcScheduling/Data/npcs`) e trocá-lo por `studio_pescar_lancar` com um local compatível; rodar a ilha em Play Mode e ver o NPC: entrada, interagir em loop com a vara na mão, saída ao fim do bloco, e seguir para a próxima atividade.
- [ ] **Outro humanoide**: atribuir a atividade a um NPC que não seja o Ivo (Teresa/Bento) → executa; no Console aparece o aviso de rig diferente.
- [ ] **Decidir US3**: a comparação preview × Unity (T015–T017) não foi feita. Manter como pendência desta spec ou mover para backlog.

## 116 · MCP de ações e ponta a ponta

Branch `116-action-mcp-e2e`. Automação verificada em 01/12: npm 133/133, Edit Mode 150/150, smoke MCP HTTP 8/8 (ações) e 7/7 (encaixes), containers `studio` e `mcp` healthy. Relatório: `specs/116-action-mcp-e2e/report.md`.

- [ ] **Subir tudo**: `cd Tools/FreyjaStudioProof && docker compose --env-file .env.studio up -d` → `docker compose ps` mostra `studio` e `mcp` healthy.
- [ ] **Conectar seu cliente**: configurar Claude Code e/ou Codex pela URL `http://127.0.0.1:18010/mcp` com o header Bearer (instrução no README); listar ferramentas (20).
- [ ] **Agente cria ação**: pedir com o prompt curto do README uma ação com entrada/loop/saída e a vara; abrir em `http://127.0.0.1:18009/avancado` (campo "Abrir ação por ID").
- [ ] **Agente vê**: pedir `capture_action` em 3 instantes e nas câmeras contexto/detalhe; confirmar que o cliente mostra a imagem. Pedir correção de um evento e nova captura.
- [ ] **Conflito**: editar a mesma ação na página e pelo agente; o segundo a salvar recebe conflito.
- [ ] **Importar pelo agente**: `request_action_import` com o Unity aberto → asset criado e na biblioteca; com Unity em Play Mode → recusa; com Unity fechado → pendente/expirado sem alteração.
- [ ] **Aceite T015**: publicar a ação manual e a do agente como atividades, colocar na agenda de um NPC (mesmo item da 115) e ver as duas em Play Mode.
- [ ] **Limpeza**: apagar ações de teste em `Freyja/Assets/_Project/Studio/Actions/Definitions/` (não há exclusão pela API).
- [ ] **Decidir**: incluir exclusão de ações (API/MCP) na 117.

## 117 · Biblioteca de ações e timeline

Branch `117-action-library-timeline`. Automação verificada em 01/12: npm 150/150, `ui-action-timeline` 18/18, smoke MCP 12/12. Relatório: `specs/117-action-library-timeline/report.md`.

- [ ] **Avaliar as 6 decisões fora do plano** no `report.md`.
- [ ] **Biblioteca**: buscar por nome, Abrir, Duplicar (abrir a cópia), "Carregar mais" com muitas ações.
- [ ] **Excluir**: excluir uma cópia (confirmação, some da lista); tentar excluir "Pescar: lançar a vara" → mensagem de publicada, nada apagado.
- [ ] **Rascunho**: alterar uma ação e trocar para outra → Continuar / Descartar / Salvar funcionam.
- [ ] **Timeline com mouse**: arrastar clips dentro da fase (fora da fase é recusado); arrastar Attach/Detach (fora do clip mostra "Recusado").
- [ ] **Timeline só com teclado**: Tab até um clip, ←/→ reordena e o leitor de tela anuncia; marcadores pelo campo numérico do inspetor.
- [ ] **Parar**: durante a reprodução volta ao início, pausa e mantém o rascunho.
- [ ] **Visual**: comparar com `docs/freyja-studio/action-timeline-mockup.html` em telas de 1280 e 1600 px.

## 118 · Velocidade, trecho e transição

Branch `118-segment-timing`. Automação em 01/12: npm 171/171, Edit Mode 158/158, Play Mode 39/39, `ui-segment-timing` 14/14 (salva v5, reabre, importa pela ponte), smoke MCP 12/12. **Velocidade e trecho ligados** pelo critério relativo (acréscimo de erro 0,000 mm); **crossfade adiado** (backlog). Relatório: `specs/118-segment-timing/report.md`.

- [ ] **Avaliar as decisões fora do plano** e a limitação conhecida: a prévia do `FishingThrow01` desvia 8,4 mm / 1,4° do Unity (independente de velocidade e trecho).
- [ ] **Conversão para v5**: abrir "Pescar: lançar a vara" em `/avancado`, clicar "Velocidade e trecho (converter para v5)" e conferir a prévia dos eventos antes de confirmar.
- [ ] **Velocidade**: `Interact` a 2×; salvar; a duração total e o bloco da timeline encurtam e a prévia toca mais rápido.
- [ ] **Trecho**: início de `FishingThrow01` em 0,2 s → duração total 2,933 s e bloco de 1,100 s.
- [ ] **Evento fora do trecho**: mover o início do trecho depois de um evento → aviso de ação inválida e salvamento recusado.
- [ ] **Crossfade**: tentar salvar uma transição de crossfade → recusada (adiado).
- [ ] **Importar e ver no jogo**: importar a ação v5 no Unity e, em Play Mode, ver na câmera real a vara acelerada e o recorte.
- [ ] **Decidir**: investigar a prévia do `FishingThrow01` agora ou deixar como limitação.
- [ ] **Arquivo novo**: `Studio/Templates/Lancar_a_vara.tooluse` apareceu sem commit durante os testes (provável template criado por você na aba Template); decidir se entra no Git.

## 129 · Templates no Composer e reprodução da ação

Branch `129-template-in-composer`. Automação em 01/12: npm 204/204, Play Mode 41/41 (equivalência 0,00 mm / 0,000° nos dois templates), Edit Mode 161/161, smoke MCP 16/16, checks `ui-*` verdes, Player OK. Relatório: `specs/129-template-in-composer/report.md`.

- [ ] **Avaliar as decisões fora do plano**, em especial a **correção do runtime** de props com pivô/rotação de raiz (ações antigas com pivô ≠ 0 mudam para o certo).
- [ ] **Usar seus templates**: aba Ação → "Template de ferramenta" → "Pescar com vara", fase **Execução**, "Clip e prop": o encaixe aparece somente leitura; "Editar no Template" abre a aba Template com ele.
- [ ] **Regras**: "Pescar com vara" na **Entrada** é recusado (loop só na Execução); "Pegar balde" numa ação que já tem a vara é recusado com oferta de "só o clip".
- [ ] **Só o prop**: usar o ajuste do template sem inserir o clip e escolher onde vão Attach/Detach.
- [ ] **Template mudou**: ajustar a posição do template na aba Template, voltar à ação → aviso com Atualizar/Manter; Atualizar reaplica, Manter só registra.
- [ ] **Posição no jogo (a prova do seu objetivo)**: importar a ação com "Pegar balde" (mão esquerda) e com "Pescar com vara", rodar em Play Mode e comparar na câmera com a aba Template: o prop deve estar no mesmo lugar e tamanho.
- [ ] **Tocar a ação**: abrir uma ação pela biblioteca (a prévia carrega sozinha); Reproduzir, Pausar, Parar, Repetir; clicar e arrastar na régua; espaço, Home, End.
- [ ] **MCP**: `add_template_to_action` com `mode: clip` na Execução e `phase: enter` com "Pescar com vara" (deve recusar).
- [ ] **Outro personagem**: o `handScale` só existe para o Ivo; preparar outro modelo e conferir.
