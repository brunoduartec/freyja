# Plan 152

## Servidor (server.mjs)
- `enrichInteractionCatalog(catalog)` usado **só** na rota `GET /api/interaction-catalog` (a validação de perfil continua lendo `readInteractionCatalog()` sem alteração): para cada id de `catalog.actions`, lê a ação salva (`readAction`) e acrescenta `name`; falha ao ler uma ação não derruba o endpoint (só fica sem nome). `unpublished`: `[{ id, name }]` das ações salvas (diretório de ações) cujo id não está em `catalog.actions`, ordenadas por nome.

## Tela (interaction-editor-view.js, interaction.js, interaction.html)
- `actionOptionLabel(id, entry)`, `actionOptions(catalog)` e `unpublishedHelp(catalog)` puras: rótulo "Nome · capability" (id curto sem nome; "sem alvo — não serve para slot" quando `capability` é nula); tooltip com o id; linha de ajuda `#actionHelp` sob o seletor com a origem da lista e as não publicadas ("Buscar Água: aplicar no Unity e publicar como atividade"). O valor da opção continua o id.

## Fora do escopo
Unity (C#), schema/validação do perfil, publicar ou regenerar o catálogo pela tela.

## Verificação
Testes Node (rótulos, enriquecimento do endpoint, falha de leitura), `node --test`, `ui-interaction-editor.check.mjs`, Docker reconstruído e plano manual no `report.md`.
