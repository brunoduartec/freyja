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

Branch `114-action-lifecycle`. Automação verificada em 01/12: npm 90/90, Edit Mode 113/113, Play Mode 27/27, navegador 16/16, Player OK. Relatório: `specs/arquivo/114-action-lifecycle/report.md`.

- [ ] **Avaliar as 8 decisões fora do plano** listadas no `report.md` (principalmente: desanexo automático no corte; pedido de término ignorado em `once`/`count`; v4 aceita vários pares attach/detach mas a UI edita um).
- [x] **Preview — término**: no Composer, abrir/criar ação com Entrada, Execução `até a agenda pedir término` e Saída; reproduzir 3 iterações; clicar "Pedir término" no meio de uma iteração com prazo 5 s → a saída começa no fim da iteração; repetir com prazo 0,5 s → corte imediato para a saída. — **validado 01/12** (por mim): `Artifacts/validacao-manual/114-ciclo/20a`–`20e`: com prazo de 5 s a Saída começa no fim da iteração em curso (≈ 4,88 s, esperado ≈ 4,83 s) e com prazo de 0,5 s o corte é imediato (Saída 0,05 s depois do pedido); a linha vermelha tracejada marca o pedido e o prop fica "Solto".
- [x] **Preview — cancelamento**: "Simular cancelamento" com o prop na mão → prop some e volta à pose inicial. — **validado 01/12** (por mim): `Artifacts/validacao-manual/114-ciclo/21a`, `21b`: "Simular cancelamento" → "Cancelado · prop oculto e pose inicial"; o estado se mantém em instantes posteriores.
- [x] **Preview — busca**: buscar instantes em cada fase e iteração e voltar; a imagem e o indicador fase/iteração devem coincidir. — **validado 01/12** (por mim): `Artifacts/validacao-manual/114-ciclo/22a`–`22e`: Entrada, Execução (iterações 1 e 3) e Saída com o rótulo de fase correto; ao voltar à iteração 1 a imagem tem o mesmo hash da primeira visita.
- [x] **Conflito 412 (T011)**: abrir a mesma ação em duas abas, salvar numa e depois na outra → a segunda mostra conflito sem perder o rascunho. — **validado 01/12** (por mim): `Artifacts/validacao-manual/114-ciclo/23a`, `23b`: a segunda página mostra "A ação mudou em outra sessão. Seu rascunho foi mantido" e o rascunho continua; o servidor fica com a primeira gravação.
- [ ] **Compatibilidade**: abrir e salvar uma ação v1, v2 e v3 sem mexer em fases → continua na mesma versão. — **parcial 01/12** (por mim): `Artifacts/validacao-manual/114-ciclo/24-v2*`, `24-v3*`: v2→v2 e v3→v3 sem mudança. A **v1 é gravada como v2** (a tela avisa antes de salvar: "será gravada como v2"); decidir se esse upgrade anunciado é aceitável.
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

- [x] **Subir tudo**: `cd Tools/FreyjaStudioProof && docker compose --env-file .env.studio up -d` → `docker compose ps` mostra `studio` e `mcp` healthy. — **validado 01/12** (por mim): `docker compose up -d --build` com `studio` e `mcp` healthy; `/health` 200, 401 sem chave, 403 com Host externo (conferido na 116 e de novo em 01/12).
- [ ] **Conectar seu cliente**: configurar Claude Code e/ou Codex pela URL `http://127.0.0.1:18010/mcp` com o header Bearer (instrução no README); listar ferramentas (20).
- [x] **Agente cria ação**: pedir com o prompt curto do README uma ação com entrada/loop/saída e a vara; abrir em `http://127.0.0.1:18009/avancado` (campo "Abrir ação por ID"). — **validado 01/12** (por mim): cliente do SDK por HTTP, 22 ferramentas; ação v5 criada com entrada/loop/saída e a vara pelo template (`add_template_to_action`), validada e aberta em `/avancado` (`Artifacts/validacao-manual/116-mcp/01-ui-acao-v5-aberta.png`).
- [ ] **Agente vê**: pedir `capture_action` em 3 instantes e nas câmeras contexto/detalhe; confirmar que o cliente mostra a imagem. Pedir correção de um evento e nova captura. — **parcial/falhou 01/12** (por mim): `Artifacts/validacao-manual/116-mcp/02`, `03`: a captura da entrada funciona nas duas câmeras, mas **falha** (503 "fora da janela da ação") em instantes da 2ª iteração e da saída com janela de 2 iterações, e a câmera "detalhe" mostra pernas e botas em vez da mão. Ver "Defeitos encontrados".
- [x] **Conflito**: editar a mesma ação na página e pelo agente; o segundo a salvar recebe conflito. — **validado 01/12** (por mim): `Artifacts/validacao-manual/116-mcp/13`, `14`: agente com ETag antiga recebe 412; a página mostra "A ação mudou em outra sessão. Seu rascunho foi mantido…".
- [ ] **Importar pelo agente**: `request_action_import` com o Unity aberto → asset criado e na biblioteca; com Unity em Play Mode → recusa; com Unity fechado → pendente/expirado sem alteração. — **parcial/falhou 01/12** (por mim): com o Unity aberto o pedido vai de `pending` a `applied` (asset criado em `Studio/Actions/Definitions/` e entrada na biblioteca; removidos depois). Recusas (Play Mode, Unity fechado) não foram testadas aqui.
- [ ] **Aceite T015**: publicar a ação manual e a do agente como atividades, colocar na agenda de um NPC (mesmo item da 115) e ver as duas em Play Mode.
- [x] **Limpeza**: apagar ações de teste em `Freyja/Assets/_Project/Studio/Actions/Definitions/` (não há exclusão pela API). — **validado 01/12** (por mim): `Definitions/` termina só com a ação real e `PescarLancar.asset`; a exclusão passou a existir pela API e pelo MCP (117).
- [x] **Decidir**: incluir exclusão de ações (API/MCP) na 117. — **validado 01/12** (por mim): resolvido: a exclusão foi implementada na 117 (API, UI e `delete_action`).

## 117 · Biblioteca de ações e timeline

Branch `117-action-library-timeline`. Automação verificada em 01/12: npm 150/150, `ui-action-timeline` 18/18, smoke MCP 12/12. Relatório: `specs/arquivo/117-action-library-timeline/report.md`.

- [ ] **Avaliar as 6 decisões fora do plano** no `report.md`.
- [x] **Biblioteca**: buscar por nome, Abrir, Duplicar (abrir a cópia), "Carregar mais" com muitas ações. — **validado 01/12** (por mim): `Artifacts/validacao-manual/117-biblioteca/08a`–`08e`; paginação (Carregar mais), busca, Abrir e Duplicar.
- [x] **Excluir**: excluir uma cópia (confirmação, some da lista); tentar excluir "Pescar: lançar a vara" → mensagem de publicada, nada apagado. — **validado 01/12** (por mim): `09a`–`09c`; a cópia sai da lista e a ação real é recusada com "publicada como atividade".
- [x] **Rascunho**: alterar uma ação e trocar para outra → Continuar / Descartar / Salvar funcionam. — **validado 01/12** (por mim): `10-dialogo-stay/discard/save`; Continuar, Descartar e Salvar funcionam.
- [ ] **Timeline com mouse**: arrastar clips dentro da fase (fora da fase é recusado); arrastar Attach/Detach (fora do clip mostra "Recusado"). — **parcial 01/12** (por mim): `Artifacts/validacao-manual/117-timeline/11b`–`11f`: soltar fora da fase é recusado ("quebraria a ordem das fases") e o marcador Attach move dentro do clip e é recusado fora. **Não consegui testar** arrastar um clip dentro da fase (a fase de Execução ficou sem espaço livre) — falta esse caso.
- [x] **Timeline só com teclado**: Tab até um clip, ←/→ reordena e o leitor de tela anuncia; marcadores pelo campo numérico do inspetor. — **validado 01/12** (por mim): `Artifacts/validacao-manual/117-timeline/12a`, `12b`: Tab foca o clip, → move para a posição 3 de 4 ("movido para a posição 3 de 4") e ← desfaz; campo numérico do marcador no inspetor.
- [x] **Parar**: durante a reprodução volta ao início, pausa e mantém o rascunho. — **validado 01/12** (por mim): `Artifacts/validacao-manual/117-timeline/13a`, `13b`: o cursor volta a 0,000 s, o botão volta a "Reproduzir" e o rascunho continua.
- [ ] **Visual**: comparar com `docs/freyja-studio/action-timeline-mockup.html` em telas de 1280 e 1600 px. — **parcial 01/12** (por mim): `Artifacts/validacao-manual/117-timeline/14a-1280x800.png` e `14b-1600x1000.png`: em 1600 px as fases e os clips cabem inteiros; em 1280 px os nomes ficam cortados. Decisão visual é sua (o mockup tem legenda e barra do item selecionado, a tela real tem só uma linha de inspetor).

## 118 · Velocidade, trecho e transição

Branch `118-segment-timing`. Automação em 01/12: npm 171/171, Edit Mode 158/158, Play Mode 39/39, `ui-segment-timing` 14/14 (salva v5, reabre, importa pela ponte), smoke MCP 12/12. **Velocidade e trecho ligados** pelo critério relativo (acréscimo de erro 0,000 mm); **crossfade adiado** (backlog). Relatório: `specs/118-segment-timing/report.md`.

- [ ] **Avaliar as decisões fora do plano** e a limitação conhecida: a prévia do `FishingThrow01` desvia 8,4 mm / 1,4° do Unity (independente de velocidade e trecho).
- [x] **Conversão para v5**: abrir "Pescar: lançar a vara" em `/avancado`, clicar "Velocidade e trecho (converter para v5)" e conferir a prévia dos eventos antes de confirmar. — **validado 01/12** (por mim): `Artifacts/validacao-manual/118-timing/15a`, `15b`; a prévia dos eventos aparece antes de confirmar ("anexar em 0,000 s do segmento 2 / soltar em 2,000 s") e a ação fica em v5.
- [x] **Velocidade**: `Interact` a 2×; salvar; a duração total e o bloco da timeline encurtam e a prévia toca mais rápido. — **validado 01/12** (por mim): `Artifacts/validacao-manual/118-timing/16a`: com `Interact` a 2× o total vai a 3,133 s e o bloco mostra 1,000 s.
- [x] **Trecho**: início de `FishingThrow01` em 0,2 s → duração total 2,933 s e bloco de 1,100 s. — **validado 01/12** (por mim): `Artifacts/validacao-manual/118-timing/16b`, `16c`: início de `FishingThrow01` em 0,2 s → total 2,933 s e bloco de 1,100 s, como esperado; salvou duas revisões.
- [x] **Evento fora do trecho**: mover o início do trecho depois de um evento → aviso de ação inválida e salvamento recusado. — **validado 01/12** (por mim): `Artifacts/validacao-manual/118-timing/17a`, `17b`: "Ação inválida até corrigir o evento: Evento fora do trecho do segmento", e a API recusa com o campo `events[1].clipTimeSeconds`.
- [x] **Crossfade**: tentar salvar uma transição de crossfade → recusada (adiado). — **validado 01/12** (por mim): sem controle na UI, testado pela API: crossfade entre fases → 422 "não cruza fases"; na mesma fase → 422 "Crossfade adiado: o runtime de mistura ainda não existe (backlog)"; a revisão não muda.
- [ ] **Importar e ver no jogo** (será feito no lote do Unity): importar a ação v5 no Unity e, em Play Mode, ver na câmera real a vara acelerada e o recorte.
- [ ] **Decidir**: investigar a prévia do `FishingThrow01` agora ou deixar como limitação.
- [ ] **Arquivo novo**: `Studio/Templates/Lancar_a_vara.tooluse` apareceu sem commit durante os testes (provável template criado por você na aba Template); decidir se entra no Git.

## 129 · Templates no Composer e reprodução da ação

Branch `129-template-in-composer`. Automação em 01/12: npm 204/204, Play Mode 41/41 (equivalência 0,00 mm / 0,000° nos dois templates), Edit Mode 161/161, smoke MCP 16/16, checks `ui-*` verdes, Player OK. Relatório: `specs/129-template-in-composer/report.md`.

- [ ] **Avaliar as decisões fora do plano**, em especial a **correção do runtime** de props com pivô/rotação de raiz (ações antigas com pivô ≠ 0 mudam para o certo).
- [x] **Usar seus templates**: aba Ação → "Template de ferramenta" → "Pescar com vara", fase **Execução**, "Clip e prop": o encaixe aparece somente leitura; "Editar no Template" abre a aba Template com ele. — **validado 01/12** (por mim): `Artifacts/validacao-manual/129-templates/01a–01d`, `02-aba-template-aberta`; encaixe somente leitura e "Editar no Template" funcionam.
- [x] **Regras**: "Pescar com vara" na **Entrada** é recusado (loop só na Execução); "Pegar balde" numa ação que já tem a vara é recusado com oferta de "só o clip". — **validado 01/12** (por mim): `03a`, `03b`, `03c`; recusas com motivo e oferta "Usar só o clip".
- [x] **Só o prop**: usar o ajuste do template sem inserir o clip e escolher onde vão Attach/Detach. — **validado 01/12** (por mim): `04a`, `04b`; o prop é definido sem segmento novo, mas Attach/Detach ficam vazios até existir um segmento (os tempos são locais ao segmento).
- [x] **Template mudou**: ajustar a posição do template na aba Template, voltar à ação → aviso com Atualizar/Manter; Atualizar reaplica, Manter só registra. — **validado 01/12** (por mim): `05a`–`05c`; aviso Atualizar/Manter e ambos os botões se comportam como descrito; a captura 05a mostra a vara certinha na mão.
- [ ] **Posição no jogo (a prova do seu objetivo)**: importar a ação com "Pegar balde" (mão esquerda) e com "Pescar com vara", rodar em Play Mode e comparar na câmera com a aba Template: o prop deve estar no mesmo lugar e tamanho. — **parcial 01/12** (por mim, Unity): balde **passou** (`Artifacts/validacao-manual/unity/129-u1v2-balde-par.png`, 2,6 mm). Vara **não passou**: `129-u1v2-vara-par.png` mostra a vara da ação em outro ângulo que a do template (medido 8,2 mm, acima dos 5 mm); falta saber se é defeito de encaixe ou da montagem do teste.
- [x] **Tocar a ação**: abrir uma ação pela biblioteca (a prévia carrega sozinha); Reproduzir, Pausar, Parar, Repetir; clicar e arrastar na régua; espaço, Home, End. — **validado 01/12** (por mim): `06a`–`06f`; prévia carrega sozinha, Reproduzir/Pausar/Parar/Repetir, régua e atalhos funcionam. Observação: na ação real "Pescar: lançar a vara" a vara não aparece na mão, porque ela foi criada na 115 com encaixe neutro (antes dos templates); recriar essa ação com o template resolve.
- [x] **MCP**: `add_template_to_action` com `mode: clip` na Execução e `phase: enter` com "Pescar com vara" (deve recusar). — **validado 01/12** (por mim): `mode: clip` na Execução → 200 (v5); `phase: enter` com "Pescar com vara" → 422 "loop só na Execução".
- [ ] **Outro personagem**: o `handScale` só existe para o Ivo; preparar outro modelo e conferir.

## Aguardando o seu aceite (observações da validação de 01/12)

- [ ] **Rótulo "Duração total" × tempo da prévia**: a tela mostra a soma dos segmentos (ex.: 2,933 s), mas a prévia de uma ação "até o término" usa a janela padrão de 3 iterações (4,933 s; com a janela em 1 iteração bate 2,933 s — `118-timing/19c`). Decidir se o rótulo deve mostrar o tempo da prévia ou dizer "uma iteração".
- [ ] **Rascunho persiste entre recarregamentos** da mesma sessão (reapareceu um prop de uma execução anterior). Confirmar se é o comportamento desejado.
- [ ] **Texto de interface cita "119"** ("Até a 119 cada ação aceita um prop"): trocar por texto sem número de spec.
- [ ] **Timeline em 1280 px**: nomes dos clips cortados ("FishingThrow0…"); aceitar ou aumentar a largura mínima/abreviar.
- [ ] **Dois controles de reprodução na tela** (Reproduzir/slider sob a prévia e Reproduzir/Parar/Repetir na timeline): unificar ou manter?
- [ ] **Ação real "Pescar: lançar a vara"**: sem vara visível (encaixe neutro da 115). Recriar com o template "Pescar com vara".

## 127 · Rotina do dia

Branch `127-routine-day-view`. Automação em 01/12: npm 224/224, Edit Mode 170/170, Play Mode 42/42, `ui-routine-day` 35/35. Relatório: `specs/arquivo/127-routine-day-view/report.md`. Evidência: `Artifacts/validacao-manual/127-rotina/`.

- [ ] **Avaliar as decisões fora do plano** no `report.md` (SC-002 só para NPCs do mundo, retrato sem nome/rótulo, clima só `clear`/`rain`).
- [x] **Dados reais**: abrir `/rotina` com o Unity aberto; Ivo, Helena e Luana sem problema. — **validado 01/12** (por mim): `127-rotina/01-dados-reais.png`; demos aparecem com `recipe_missing`.
- [x] **Problemas**: dados de teste mostram sobreposição, sem receita, destino e ação ausente com motivo. — **validado 01/12** (por mim): `02-problemas-de-teste.png`.
- [x] **Play Mode**: a linha de hora e o estado de cada NPC aparecem. — **validado 01/12** (por mim): `03-play-mode-ao-vivo.png` e `schedule-live.json` com `running` na atividade `studio_pescar_lancar`.
- [ ] **Clicar num bloco de ação Studio**: abre a ação no Composer na timeline em faixas.
- [ ] **Unity fechado**: a tela mostra o último retrato com data e aviso; sem retrato salvo, pede para abrir o Unity.
- [ ] **Teclado/leitor de tela**: Tab pelos blocos e inspetor; avisos de problema anunciados.
- [ ] **Decidir**: tratar os NPCs `demo_*` como fora de escopo ou criar receitas; pôr a pesca na agenda do Ivo (hoje ele coleta água às 10:30).

## 128 · Ir até, pontos e moradores

Branch `128-action-goto`. Automação em 02/12: npm 245/245, Edit Mode 201/201, Play Mode 47/47, `ui-action-goto` 21/21, smoke MCP 21/21. Relatório: `specs/arquivo/128-action-goto/report.md`. Evidência: `Artifacts/validacao-manual/128-pontos/`, `128-goto/`, `128-moradores/`.

- [ ] **Avaliar as decisões fora do plano** no `report.md` (regra extra de repetição, `stroll_to_point`, Bento fora, gancho do Nuno).
- [ ] **Compor "Ir ao cais e pescar"** em `/avancado`: Ir até → local `pier_fishing_point`, depois Lançar a vara e Pescar com vara; salvar, reabrir, ver o bloco tracejado e a confirmação de upgrade para v6.
- [ ] **Recusas**: dois "Ir até" seguidos, "Ir até" com repetição fora da Entrada, `pose` sem aproximação, região como destino (`village_square`).
- [ ] **No jogo**: publicar a ação e pôr na agenda do Ivo com destino `pier_fishing_point`; ver o Ivo andar com a vara na mão e pescar no cais (reimporte o JSON da agenda antes do Play Mode).
- [ ] **Pontos**: no seletor de locais aparecem as 17 frentes, a praia e o poço; o personagem para diante da porta (olhe 2 ou 3 construções).
- [ ] **Moradores andando**: em Play Mode, deixar o relógio correr e ver os 12 moradores em pontos diferentes, sem atravessar construções; Ivo, Helena e Luana iguais.
- [ ] **Diálogo do Nuno**: abrir a conversa com o Nuno e ver a rotina dele pausar e retomar ao fechar.
- [ ] **Decidir**: Bento (rotina de balcão x NavMesh), gestos de repouso perdidos, pôr pesca na agenda do Ivo.

## 119 · Vários props

Branch `119-multiple-props`. Automação em 02/12: npm 273/273, Edit Mode 222/222, Play Mode 57/57, `ui-action-multiprop` 16/16, smoke MCP 21/21. Relatório: `specs/arquivo/119-multiple-props/report.md`. Evidência: `Artifacts/validacao-manual/119-props/`.

- [ ] **Avaliar as decisões fora do plano** no `report.md` (transfer recusado, desempate no mesmo instante).
- [ ] **Montar "Buscar água e pescar"** na aba Ação: adicionar "Pescar com vara" e depois "Pegar balde" (a segunda entra como nova instância); salvar, reabrir, ver "2 props", confirmar o upgrade para v7.
- [ ] **Regras**: terceira instância ok, quarta recusada; mesma mão ao mesmo tempo recusada com oferta "só o clip"; remover uma instância volta a ação para v5.
- [ ] **Preview**: tocar e buscar instantes; as duas props aparecem juntas nas mãos e o rótulo mostra "N de M anexados"; repetir não acumula.
- [ ] **No jogo**: publicar a ação e pôr na agenda do Ivo (destino `pier_fishing_point`); ver as duas props na mão, repetindo sem acumular (reimporte o JSON da agenda antes do Play Mode).
- [ ] **Aviso de template mudou**: editar o template de uma instância e ver o aviso com o botão Atualizar.
- [ ] **Decidir**: habilitar o `transfer` (precisa de UI e medição preview × Unity) ou deixar no backlog.

## 130 · Catálogo de animações

Branch `130-catalogo-todas-animacoes`. Automação em 02/12: npm 301/301, Edit Mode 240/240, Play Mode 57/57, `ui-animation-catalog` 33/33. Relatório: `specs/arquivo/130-catalogo-todas-animacoes/report.md`. Evidência: `Artifacts/validacao-manual/130-pacotes/`.

- [ ] **Avaliar as decisões e o risco da geração do catálogo** no `report.md` (ações ficam "obsoletas" a cada publicação do Unity).
- [ ] **Template Editor**: abrir `/` e ver o seletor de animações com ~174 clipes agrupados por pacote; buscar "fishing", filtrar por estado e por loop; escolher um clipe a preparar.
- [ ] **Preparar em lote**: "Preparar visíveis" com um grupo pequeno; ver o progresso, cancelar no meio e conferir que os preparados viram prontos.
- [ ] **Pastas**: em Configurações adicionar, desativar e remover uma pasta de animação; remover uma pasta tira só os clipes dela; sugestões só com confirmação.
- [ ] **Usar um clipe de pacote**: criar um template com o clipe (por exemplo Fishing 01 · Begin), usar na aba Ação, salvar, reabrir e importar.
- [ ] **No jogo**: executar no Ivo uma ação com clipe de pacote (agenda temporária) e ver o clipe tocar.
- [ ] **Decidir**: re-baseline automático de ações obsoletas; nomes do Quaternius (`Armature|...`); data da geração do catálogo no seletor.

## 131 · Re-baseline de ações

Branch `131-rebaseline-acoes`. Automação em 02/12: npm 318/318, Edit Mode 258/258, Play Mode 57/57, `ui-action-rebaseline` 9/9. Relatório: `specs/arquivo/131-rebaseline-acoes/report.md`.

- [ ] **Avaliar as limitações** no `report.md` (duração-base e loop não guardados em v5+; `ui-action-lifecycle` 15/16 já existente).
- [ ] **Ações continuam válidas**: salvar uma ação, preparar outro clipe (a geração do catálogo muda) e ver que a ação não aparece como "Referência obsoleta", abre, duplica, captura e importa, com a mesma revisão.
- [ ] **Quando fica obsoleta**: tirar do catálogo (desativar a pasta) o pacote de um clipe usado e ver a ação obsoleta com o motivo ("clipe do segmento N ausente").
- [ ] **No jogo**: a atividade publicada continua executando depois de preparar clipes novos, sem republicar.

## Defeitos encontrados na validação de 01/12 (a corrigir)

- [ ] **Ação com fases + template exige confirmar conversão para v5** por um `window.confirm`; sem aceitar o diálogo o prop não entra (`114-ciclo` / 129). Avaliar se a conversão deve ser mais clara na interface.
- [ ] **Ações v2/v3 mostram "Execução" em todos os segmentos** nos seletores de fase, embora não tenham fases.

- [ ] **`capture_action` (116) falha depois da 1ª iteração**: com `iterationLimit: 2`, pedir um instante da 2ª iteração (ou da saída) retorna 503 "O instante da captura está fora da janela da ação"; com `iterationLimit: 1` a saída funciona. Provável divergência entre o servidor (`absoluteTimeAt`) e `PreviewScene.captureSequence` (`preview-scene.js`), que valida o tempo contra a duração da prévia. Evidência: `Artifacts/validacao-manual/116-mcp/resultados.md`.
- [ ] **Câmera "detalhe" da captura aponta para as pernas** (`116-mcp/03-entrada-detail.png`) em vez da mão/prop.
- [ ] **Metadados da captura**: a iteração vem como "?" nas capturas de entrada; o corpo de `get_action_import` usa `status` para o HTTP e `resultStatus` para o estado real (nome confuso).
- [ ] **Sessões do MCP**: limite de 8, 30 min de ociosidade, sem encerramento pela API; clientes que não encerram a sessão bloqueiam novas conexões (503) até reiniciar o container.
- [ ] **Importação** grava o asset em `Studio/Actions/Definitions/<id>.asset`, e não na raiz de `Studio/Actions/` como a documentação sugere: alinhar o texto.
- [ ] **Vara: template × ação divergem no jogo** (129): ver o item "Posição no jogo"; investigar encaixe (deslocamento de 0,01 m em Y) ou montagem do teste.
- [ ] **Ação publicada não executa no NPC** (115, validação Unity 01/12): `studio_zzu_vara` na agenda do Ivo (bloco 12:30–14:30) deixou o NPC parado na praça, sem vara e sem erro no Console; causa não isolada. Bloqueou U2 (ação real na rotina), U4 (outro humanoide), U5 com balde/`fish` e U6. O Schedule Editor (U3) e a janela do publicador também ficaram sem captura da atividade. Evidência: `Artifacts/validacao-manual/unity/resultados.md`.
- [ ] **Prop não aparece ao executar a ação real "Pescar: lançar a vara"** (relato do usuário 01/12): na prévia do Studio (`Artifacts/validacao-manual/prop-real/01.png`, 1,6 s, dentro da Execução, com attach ativo e prop `FishingRod` selecionado) a vara **não aparece**; no jogo (U2) o Ivo não executou a atividade. A ação foi criada antes da 129 e tem encaixe neutro (posição 0, escala 1, pivô 0); as criadas a partir de template mostram a vara. Causa provável: encaixe neutro (escala/pivô do osso); a confirmar. Correção a decidir: refazer a ação a partir do template ou oferecer "aplicar encaixe do template" em ações existentes.

## 145 · Aba Ação simplificada

Só o que depende de você (o automatizado está em `specs/arquivo/145-action-composer-simplify/report.md`):

- [ ] Abrir a aba Ação no Studio em uso: ver nome, "Ações salvas · Abrir…", "+ Adicionar", "Props e eventos", "Repetição" e "Salvar ação" sem rolar. Confirmar que o painel ficou claro.
- [ ] Montar "clip + Ir até + clip" só pelo "+ Adicionar", salvar, reabrir: mesma ação do fluxo antigo.
- [ ] Inserir "Ir até" numa ação v5 e adicionar uma segunda instância de prop: sem confirmação; o rodapé mostra "Documento v6" / "v7". Reabrir uma ação antiga sem esses recursos: versão não muda.
- [ ] Em ação com repetição: "Pedir término" habilita quando deve (ponto relatado como possível bug pré-existente; trocar o modo para "Até o término" e ver).
- [ ] Salvar v5 com velocidade/trecho: depende da aprovação de capacidade de tempo (spec 118, medição Unity). Fechar junto com a 118.
- [ ] Decidir o rótulo do seletor ("Ações salvas · Abrir…" vs. ter um botão "Nova ação").

## 149 · Altura do quadril ao sentar

- [ ] No Studio em uso (recarregar a página; Docker lê os previews novos), abrir "Sentar no banco" e passar pela timeline: o quadril desce de forma contínua no Enter e **não há queda** no corte Enter→Idle; no fim do Exit o personagem volta à altura de pé sem salto. Conferir de lado.
- [ ] No jogo (Play Mode, NPC no banco `studio_sentar_banco`): sentar, ficar e levantar sem salto e sem flutuar/afundar no assento.
- [ ] Decidir sobre os achados da varredura: `Fixing_Kneeling` (quadril em altura de pé) e `Slide_Exit` do UAL2.

## 150 · Aviso de altura de raiz nos clips UAL

- [ ] Reconstruir o Docker (`docker compose --env-file .env.studio up -d --build`) e, no Composer, abrir o seletor de animações: `Death01` mostra "perde ~80 cm de altura…"; `Idle_Loop` e `Sitting_*` não mostram. O clip continua selecionável.
- [ ] Ler `Tools/FreyjaStudioProof/validacao-manual/altura-raiz-ual.md` e **decidir quais clips corrigir (US3)**: candidatos `Death01`, `LayToIdle`, `Slide_Start/Exit`, `Hit_Knockback`; golpes `Sword_*`/`Melee_*` só se forem usar. Pulos e rolamento ficam de fora por padrão.
