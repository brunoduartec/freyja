# Feature Specification: Botão "Publicar" no Studio

**Feature Branch**: `155-studio-publish-button`
**Created**: 2026-12-05 · **Status**: Aprovada em 05/12/2026; implementada, aguardando validação no Unity real
**Input**: "salvei de novo a ação, como faço pra ela aparecer no Unity quando eu salvo? Eu queria algo mais simples, tipo um botão no Studio para publicar e aparecer no Unity."

## Problema (fatos observados no código)
Salvar no Studio só grava o JSON da ação (`/api/actions`, ETag/`If-Match`). Para ela aparecer no Unity hoje são **três etapas separadas**:
1. **Importar**: nada na tela do Studio faz isso. Só existe `POST /api/actions/:id/import` (usado pelo MCP), que escreve `action-import-request.json` em `Freyja/Library/FreyjaStudioBridge/`. O monitor do Editor (`StudioProofApplicationMonitor`) o processa sozinho, sem menu, e o `StudioProofActionImporter` grava o asset em `Studio/Actions/Definitions/` e atualiza `StudioActionLibrary.asset`. Recusa em Play Mode; prazo de 180 s.
2. **Publicar**: só no Unity, menu `Freyja/Studio Proof/Publicar ação como atividade` (`StudioActionPublisherWindow`): o autor digita ID da atividade, modelo (`in_place`/`at_slot`) e capability; `StudioActionPublisher.Plan/Apply` grava `activities.json` e `execution/recipes.json` com rollback atômico.
3. **Reaparecer nas telas**: o catálogo do editor de pontos (`interaction-catalog.json`) e a lista "não publicadas" (spec 152) só mudam depois das etapas 1 e 2.

Salvar de novo muda a revisão: a receita publicada fica com a revisão antiga e o autor não percebe.

## User Stories
1. **Publicar com um clique (P1)**: na tela Ação, o botão **Publicar** salva (se houver rascunho), importa no Unity e publica como atividade, mostrando o andamento ("Salvando → Importando → Publicando → Publicada: `studio_sentar_banco`, rev `ab12…`"). Ao fim, a atividade aparece no Schedule Editor e a ação sai da lista "não publicadas".
2. **Republicar sem perguntar (P1)**: se a ação já tem receita (`source.actionId`), o botão reaproveita ID, modelo e capability já publicados e só atualiza a revisão. Receita editada à mão (hash divergente) bloqueia com o motivo, como hoje.
3. **Primeira publicação (P1)**: um painel curto pede só o que não dá para saber: **ID da atividade** (sugerido: `studio_` + nome em minúsculas sem acento, p. ex. `studio_sentar_banco`, editável), **modelo** (sugerido `at_slot` se a ação tem aproximação/pose; senão `in_place`) e **capability** (só para `at_slot`; sugerida a partir do alvo de interação da ação, se houver; senão pedida). O diff do Plan aparece antes de confirmar.
4. **Falhas legíveis (P2)**: revisão desatualizada, ação obsoleta, Unity fechado/ocupado/Play Mode e receita recusada mostram a causa e o que fazer; nada fica pela metade.

## Requisitos
- **FR-001** Botão **Publicar** na tela Ação, junto de Salvar; desabilitado sem ação salva válida.
- **FR-002** Novo endpoint no servidor (`POST /api/actions/:id/publish`, corpo: `revision`, `activityId`, `template`, `capability`) que orquestra: valida a revisão atual (409 se mudou, mesma regra do import), valida compatibilidade de catálogo (spec 131; 422 com motivo), pede a importação pela ponte existente e, ao confirmar `applied`/`already-applied`, pede a publicação por **um novo pedido da ponte** (`action-publish-request/response.json`, mesmo padrão e TTL do import, um pedido por vez). Consulta de andamento por `GET .../publish/:requestId`.
- **FR-003** O monitor do Editor consome o pedido e chama `StudioActionPublisher.Plan` + `Apply` com a ação **da biblioteca importada** (nunca o JSON do navegador), reaproveitando validação com os loaders do jogo e a escrita atômica; faz `AssetDatabase.Refresh`. Sem regra nova de receita.
- **FR-004** Recusar com diagnóstico: Play Mode, compilação em andamento, outro pedido da ponte ativo, revisão importada diferente da pedida, `activity_id_in_use`, `recipe_manually_edited`, `loader_refused`.
- **FR-005** Idempotência: publicar a mesma revisão de novo devolve `noop` sem tocar arquivos.
- **FR-006** O rascunho não salvo é salvo primeiro com `If-Match`; conflito de revisão (outra aba/MCP) interrompe antes de importar.
- **FR-007** Depois de publicar, o Studio atualiza o estado "publicada rev X" da ação e a lista "não publicadas" (152); sem alterar schema de ação, perfil ou receita.
- **FR-008** O menu e a janela atuais do Unity continuam funcionando (caminho avançado).

## Critérios de sucesso (mensuráveis)
- **SC-001** "Sentar no banco" editada e salva é publicada com **1 clique + 0 campos** (já publicada antes) em ≤ 10 s com o Editor aberto em Edit Mode; sem abrir menu do Unity.
- **SC-002** Primeira publicação de "Buscar Água" exige no máximo 3 campos pré-preenchidos e 1 confirmação.
- **SC-003** Em 6 cenários de falha (Play Mode, Editor fechado → expira em 180 s, revisão desatualizada, ação obsoleta, ID em uso, receita editada) `activities.json` e `recipes.json` ficam **byte a byte** iguais.
- **SC-004** Testes Node (endpoint, orquestração, sugestões) e Edit Mode (consumidor do pedido) verdes; `StudioActionPublisher` sem regressão.

## Dependências
Specs 115 (publicador), 131 (compatibilidade de catálogo), 152 (lista de não publicadas/nome), ponte `FreyjaStudioBridge`, `StudioProofApplicationMonitor`. Unity Editor aberto no projeto.

## Fora do escopo
Publicar automaticamente a cada **Salvar** (decisão: salvar continua sem efeito no Unity; só o botão publica); atribuir a atividade a NPCs/agenda; mudar modelos de receita ou o formato de ação; Play Mode; excluir/despublicar; apagar atividades antigas.

## Riscos
- **Conflito de revisão**: dois salvamentos/abas; mitigado por `If-Match` e pela revisão enviada no pedido.
- **Play Mode ou Editor ocupado**: ponte só funciona em Edit Mode; o botão informa e permite tentar de novo.
- **Inferência errada de modelo/capability**: é só sugestão editável e o Plan mostra o diff; republicação reutiliza o que já está gravado.
- **Ação obsoleta** (catálogo mudou os ativos): recusa com o motivo da 131, sem publicar.
- **Dois passos na ponte** (import e publish) podem deixar importada sem publicada se o segundo falhar: estado visível, e repetir é idempotente.
- **Escrita em arquivos do jogo** (`activities.json`, `recipes.json`) pode conflitar com edição manual não commitada: o Plan já bloqueia receita editada; avisar também se o arquivo tem alterações do Git não é requisito.

## Perguntas em aberto (preciso da sua decisão)
1. **Salvar publica?** Recomendo **não**: botão separado (acima). Quer que "Salvar" publique quando a ação já está publicada?
2. **Sugestão de capability**: aceitável sugerir pelo alvo de interação da ação, ou prefere sempre digitar na primeira vez?
3. **Escopo do rascunho**: o botão deve também salvar rascunho sujo automaticamente (recomendado) ou exigir Salvar antes?
4. Observação de processo: já existe `specs/152-*` duplicada (duas pastas com o número 152) e o ID 154 está na branch `154-player-interaction-prompt`; esta spec usa **155**. A branch `155-studio-publish-button` está num worktree separado para não mexer na checkout da 154.

## Adendo (05/12/2026) — Publicar também na aba Pontos
**Pedido do usuário:** "A aba Pontos precisa de um publicar também. Eu modifiquei o ponto de aproximação do banco e quero que já apareça no jogo." (escopo pedido diretamente; reaproveita o mecanismo existente da spec 132).

**Fatos:** a tela `/interacao` só tem **Salvar perfil**. A aplicação no Unity já existe (`POST /api/interaction-profiles/:id/apply-request` + `InteractionApplyBridge`): exige a revisão (`If-Match`), um **prefab** de destino e, para aplicar, o `expectedDestinationHash` lido num `dryRun` anterior. O Unity registra perfil→prefab em `previews/interaction-applications.json` (hoje `sentando-banco` → `Assets/_Project/Prefabs/SmartObjects085/BenchProvisional.prefab`). Hoje só o MCP faz isso.

- **US5 (P1)**: na aba Pontos, **Publicar** salva o perfil se houver rascunho, faz o dry-run, aplica no prefab de destino com o hash lido e mostra "Aplicado no prefab X · rev N". O destino é o último prefab registrado para o perfil; sem registro, o painel pede o caminho do prefab (`.prefab` em `Assets/`).
- **FR-009** Endpoint `POST /api/interaction-profiles/:id/publish` `{revision, destinationPath?}` (job + `GET .../publish/:publishId`, mesmo desenho do FR-002) que encadeia dry-run → apply pela ponte existente, sem receita nem JSON enviados pelo navegador.
- **FR-010** Recusas legíveis: revisão desatualizada (412), Play Mode, Unity fechado/expirado, destino divergente do hash (alguém alterou o prefab: mostrar o diff e não sobrescrever), perfil inválido (422), pedido de aplicação já pendente (409).
- **FR-011** O destino padrão sai do registro de aplicações; o navegador só informa `destinationPath` quando não há registro.
- **SC-005** "Sentando-banco" editado no ponto de aproximação e publicado com 1 clique: o prefab do banco muda no Unity (diff de slots), sem menu do Unity.
- **Risco:** a aplicação **reescreve o prefab** de destino (`BenchProvisional.prefab`); alterações não commitadas nele são sobrescritas quando o hash bater com a leitura atual. Validar com o Git limpo no prefab ou conferir o diff.
- **Fora do escopo:** a cena da ilha e a agenda (o banco já usa o prefab); Play Mode.
