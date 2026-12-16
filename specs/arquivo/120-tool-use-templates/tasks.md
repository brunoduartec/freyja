# Tasks: Templates de uso de ferramenta

**Input**: `specs/120-tool-use-templates/`. **Status**: em implementação. Este arquivo foi escrito depois do início do código (falha de processo, corrigida a pedido do usuário); as evidências abaixo foram registradas na mesma sessão.

## Phase 1: Setup

- [x] T001 Branch `120-tool-use-templates`, pasta `specs/120-tool-use-templates/` e `.specify/feature.json` conferidos.
- [x] T002 spec.md, plan.md e tasks.md.

## Phase 2: Assets e pastas fixas (US3)

- [x] T003 Props movidos para `Art/Props/Tools/` (WaterBucket.prefab `826ebb9a…`, FishingRod.prefab `a9f6c24c…`, GUIDs preservados). Evidência: `AssetDatabase.MoveAsset` retornou vazio, sem erro.
- [x] T004 Duplicatas removidas: `CollectWater/WaterBucket.prefab` (sem referências) e `StudioProof/WaterBucket.fbx` (referenciado só pelo catálogo gerado). Ambos recuperáveis pelo Git.
- [x] T005 Clips `.anim` em `Art/Animations/Tools/`: PickUp_Table (0,833 s), Interact (2 s), Fishing01_Loop (4 s, loop), FishingThrow01 (1,3 s), todos `isHumanMotion=True`.
- [x] T006 Origens fixas em `StudioProofSourceCatalog`; `BucketPath` e `FishingRodPath` atualizados no exportador.
- [x] T007 `ToolUseAutoPrepare` (pós-processador e menus). Evidência: `PrepareAll()` preparou 6 itens; o catálogo contém só Ivo, 4 animações e 2 props, todos `ready`.

## Phase 3: Formato e Unity (US2)

- [x] T008 `ToolUseTemplate`, `ToolUseTemplatePlayer` (asmdef `Freyja.Studio.ToolUse`) e `ToolUseTemplateImporter`. Compilação sem erros; o Console só mostra os erros antigos de `.meta` do pacote UnityGLTF.
- [x] T009 Importação verificada: `Pescar_com_vara.tooluse` virou `ToolUseTemplate` com clip, prop, mão e posição iguais ao Studio.
- [x] T010 Template em metros no referencial da mão, com compensação da escala do osso (≈100 nos rigs Mixamo do Ivo, da Helena e da Teresa) no Studio e no `AttachProp`.

## Phase 4: Studio (US1)

- [x] T011 `tool-templates.mjs` e rotas em `server.mjs`; volume de templates no `compose.yaml`.
- [x] T012 Tela `templates.html/.css/.js` e `tool-template-state.js`; Studio anterior em `/avancado`.
- [x] T013 Testes `tool-templates.test.mjs` (6) e suíte completa `node --test`: 53/53 antes da conversão em metros, mais o teste novo de conversão.
- [x] T014 Navegador: criar, arrastar a alça, salvar e reabrir `Pescar_com_vara.tooluse` com os mesmos valores; Salvar fica desativado sem alteração.
- [x] T015 Correção da prévia quebrada (`findNode` com sufixo `_N`) e do polling 404 em `app.js`.

## Phase 5: Validação e entrega

- [x] T016 Segundo template salvo pela tela: `Pegar_balde.tooluse` (PickUp_Table + WaterBucket, mão direita, posição `[0, 0.12, 0]` m: balde pendurado abaixo da mão). Pega ainda não refinada artisticamente.
- [x] T017 Play Mode na `Ilha_Principal` com `ToolUseTemplatePlayer`: HelenaBatista + `Pescar_com_vara` (vara ~0,9 m, escala de mundo 1, animação de pesca) e Teresa + `Pegar_balde` (balde 0,27 m a 0,16 m da mão). Capturas pela câmera do jogo em `Artifacts/120-tool-use-templates/playmode-helena-teresa.png` e `playmode-teresa-balde.png`. A primeira tentativa (antes da T010) mostrou o prop 100× maior, o que levou à conversão em metros. Limitação: na captura o balde da Teresa fica do lado oposto à câmera; a posição foi conferida numericamente.
- [x] T017b `ToolUseTemplatePlayer.Play()` avisa no Console quando não há template, em vez de lançar NullReferenceException.
- [~] T018 Studio anterior (`/avancado`), parcial. Causas encontradas: (1) osso não encontrado por causa do nome deduplicado `IvoBatista_1`, corrigido em `findNode`; (2) prop 100× maior no encaixe novo, corrigido (tamanho inicial ÷ escala da mão; o campo mostra 0,01). **Pendente:** a prévia do `/avancado` ainda aparece gigante após o atalho, com carregamentos concorrentes abortados (`ivo.glb` da amostra carrega no meio). Não resolvido nesta entrega; a tela antiga saiu do fluxo principal.
- [x] T019a README do Studio com a seção "Templates de ferramenta"; `git diff --check` sem problemas; `node --test` 54/54; Unity compila sem erros.
- [x] T019b Aprovado pelo usuário; commit `858ff96` e merge `fc467c3` na `main` (leva junto 112, 113 e as specs 114–119, com confirmação do usuário). Conteúdo da `main` idêntico ao da branch 120.
