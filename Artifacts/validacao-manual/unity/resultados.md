# Resultados · validação manual Unity · Action Composer

Execução: 2026-12-01/02 (sessão de validação). Editor: Unity 6000.3.25f1, projeto `Freyja/`, cena `Ilha_Principal` (não salva; `isDirty: false` ao final).

## Itens

### U1 · Prop no jogo: template × ação (vara e balde)
- **Vara: PASSOU com ressalva numérica** (visual e rotação iguais; posição relativa à mão 8,22 mm, acima da tolerância de 5 mm do teste existente).
- **Balde: PASSOU** (posição relativa à mão 2,62 mm, dentro de 5 mm; rotação e escala iguais).
- Método (refeito a pedido): pose do corpo copiada do template para a ação via `HumanPoseHandler` (mesmo instante da pose), com os dois `Animator` desligados; props anexados à mão pelos caminhos reais (`ToolUseTemplatePlayer` e `NpcUnityActivityPorts.ApplyActionEvent`).
- Imagens:
  - `unity/129-u1v2-vara-par.png` e `unity/129-u1v2-balde-par.png`: os dois Ivos com a mesma pose, cada um com o prop na mão.
  - `unity/129-u1v2-vara-detalhe-template.png` e `unity/129-u1v2-vara-detalhe-acao.png`: detalhe da vara, enquadramento idêntico (câmera a 0,6 m do centro do prop).
  - `unity/129-u1v2-balde-detalhe-template.png` e `unity/129-u1v2-balde-detalhe-acao.png`: detalhe do balde, idênticas.
- Medidas da vara: `rot rel-mão` (70,08°, 108,01°, 240,60°) igual nos dois; escala 1,09 nos dois; bounds (0,47; 0,98; 0,87) nos dois. A diferença de 8 mm vem de um deslocamento de 0,01 m em Y no encaixe da ação.
- Medidas do balde: `rot rel-mão` (75,67°, 191,74°, 0,00°) igual; escala 1,49; bounds (0,29; 0,38; 0,28) nos dois.
- Imagens antigas (`unity/129-u1-vara-template-x-acao.png`, `unity/129-u1-vara-detalhe-mao.png`) são da primeira tentativa, com pose de corpo diferente e detalhe que não pegou a mão. Não servem como prova.

### U2 · Ação real na rotina (115/114) com agenda de teste: **BLOQUEADO**
- Feito: publicação de "ZZU vara" como `studio_zzu_vara` (modelo `in_place`) pela classe real do publicador, chamada por reflexão (`create`, depois `noop` com `same_revision` ao repetir a mesma revisão).
- Feito: agenda temporária do Ivo (bloco `square_sit` 12:30–14:30 trocado para `studio_zzu_vara` no `village_square`). Após reimportar o JSON, o runtime aceitou a agenda (sem erro de sobreposição).
- Bloqueio: a atividade `studio_zzu_vara` não executou no Ivo. O snapshot do controlador ficou nulo ou não avançou, não há prop na hierarquia do Ivo e a captura `unity/129-u2-ivo-estado-1245.png` mostra o Ivo parado na praça, sem vara. O Console não registrou erro para a atividade (só o erro de sobreposição, já corrigido). Causa não isolada.
- Imagens: `unity/129-u2-ivo-1-chegada.png` e `unity/129-u2-ivo-estado-1245.png` (não mostram a ação executando).
- Não feito: os três instantes pedidos (chegada, loop com a vara, saída). O relógio fica fixo no Editor (`AdvancesAutomatically = False`); a saída foi planejada via `SetHour` após 14:30, mas não chegou a ser capturada.

### U3 · Schedule Editor e publicador: **PARCIAL**
- Feito: Schedule Editor aberto (`Freyja/NPC/Schedule Editor`) e capturado: `unity/129-u3-schedule-editor.png`. A janela mostra a agenda de `world_helena` como RUNTIME/VÁLIDO. Não mostra `studio_zzu_vara`: o seletor para `world_ivo` não foi trocado.
- Feito: publicador "noop" comprovado pela função `Plan`: segunda publicação da mesma revisão retorna `noop` / `same_revision`, `escreve=False`. Não foi capturada a janela do publicador.

### U4 · Outro humanoide (Helena/Luana): **NÃO EXECUTADO**
- Depende do U2, que está bloqueado: o mesmo bloco temporário não rodou no Ivo, então não há base para repetir em Helena/Luana.

### U5 · Legado (`collect_water` e `fish`): **PARCIAL**
- Feito (sem alterar dados, após restaurar): com o relógio em 11:00, o Ivo executou o bloco legado `well_collect_water` (`exec=collect_water`, `op=move_to`, `estado=Moving`). Isso confirma que a atividade antiga segue sendo escolhida pelo runtime.
- Não feito: captura com o balde na mão e a atividade `fish` (vara), que não aparece na agenda do Ivo. A imagem `unity/129-u5-legado-collect_water-1100.png` não mostra o Ivo (a câmera ficou fora do enquadramento porque ele andou), então não serve como prova.

### U6 · Ação v5 a 2x: **NÃO EXECUTADO** (opcional, não iniciado).

## Erros do Console
- Erros registrados são do servidor Pipeline do próprio Unity (`/api/commands`, `SocketException`, `Cannot be changed after headers are sent`), não de código do Studio.
- Durante a tentativa do U2, apareceu `npc_data_invalid: sobreposição entre square_sit e beach_afternoon`. Foi causado pela minha edição temporária (bloco até 18:00); corrigido para 14:30, e o erro não voltou.
- Sem erros de compilação.

## Limpeza e estado
- Ações de teste apagadas da API: `add480db...` (ZZU vara) e `fbabc84d...` (ZZU balde) retornam 404.
- Arquivos gerados em `Freyja/Assets/_Project/Studio/Actions/Definitions/` removidos. A pasta ficou com `a6d89b19...json(.meta)` e `PescarLancar.asset(.meta)`.
- Dados restaurados com `git checkout --`: `world_ivo.json`, `activities.json`, `execution/recipes.json`, `StudioActionLibrary.asset`.
- `git status` não mostra mudança nova em dados, cena, biblioteca ou templates por esta sessão. Os templates `Pegar_balde.tooluse` e `Pescar_com_vara.tooluse` já estavam modificados antes; não foram tocados.
- Play Mode parado; escala de tempo em 1; `Ilha_Principal` com `isDirty: false`.
- Scripts temporários (fora de `Assets/`, sem `.meta`) em `Tools/FreyjaStudioProof/validacao-manual/`: `u1-criar-zzu.mjs`, `u1-importar.mjs`, `u1-cena.cs`, `u1-cena-vara.cs`, `u1-cena-v2.cs`, `u1-v2-vara.cs`, `u1-v2-balde.cs`, `u1-detalhe.cs`, `u2-publicar.cs`.
