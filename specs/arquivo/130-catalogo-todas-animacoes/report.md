# Relatório: catálogo com todas as animações dos pacotes (spec 130)

**Branch**: `130-catalogo-todas-animacoes` · **Data**: 2026-12-02 · **Estado**: implementada e verificada; aguarda avaliação e aprovação do merge.

## Causa e solução

Só apareciam 4 animações porque a pasta de animações era **uma só e fixa no código** (spec 120): `Assets/_Project/Art/Animations/Tools`. Agora a configuração é uma **lista de pastas** (`animationFolders[]`, migração do campo antigo), o catálogo varre todas as ativas expandindo cada FBX em clipes, e o seletor de clipes virou uma lista **pesquisável, filtrável e agrupada** no Template Editor e no Composer, com preparação em lote.

## Resultado real (Unity, 02/12)

Com as quatro pastas ativas o catálogo lista **174 animações**: Kevin Iglesias Basic Motions 118, Human Animations (pesca) 9, Quaternius Universal Animation Library 43 e Projeto · Tools 4. Primeira varredura 257 ms, segunda 7 ms. Um lote real preparou 3 clipes (Fishing 01 · Begin, Idle 01 e um do Quaternius) e eles viraram `ready` (7 prontos no total).

## O que foi entregue

- **Unity**: `animationFolders[]` com migração e sugestões de pacote; varredura multi-pasta com dedupe; `package`, `group`, `displayName`, `state`, `diagnostic` por clipe; pedido de pastas (`animation-folders-*`, com modo de leitura `query`) e preparação em lote (`animation-prepare-batch-*`, progresso por clipe e cancelamento) pela ponte, um por vez e sem diálogos.
- **Studio**: `animation-catalog-state.js` (busca sem acento, filtros, grupos, janela), `animation-picker.js/css` (seletor com teclado e ARIA, "Preparar este"/"Preparar visíveis" com progresso e cancelamento), painel "Pastas de animação" em Configurações, rotas `/api/source-folders` e `/api/animations/prepare`, `toolLibrary` com os campos novos, MCP `search_action_sources` com `group`/`state`.
- **Compatibilidade**: catálogos e templates antigos continuam válidos.

## Verificação (02/12)

- Node 301/301; `ui-animation-catalog` 33/33 (150 itens, busca em 0,4 ms); regressão de UI verde (`ui-action-goto` 21/21, `ui-action-multiprop` 16/16, `ui-shell` 17/17, `ui-workspaces` 32/32, `ui-template-in-action` 15/15 depois de ajustar o check ao comportamento da 119, e os demais `ui-action-*`).
- Edit Mode 240/240 e Play Mode 57/57 (reexecutados por mim).
- **Ponta a ponta**: o clipe `Fishing 01 · Begin` do pacote Human Animations entrou num template e numa ação, e a ação foi importada no Unity com o clipe resolvido (0,50 s, humanoide) e o prop. Imagem: `Artifacts/validacao-manual/130-pacotes/01-acao-com-clipe-de-pacote.png`.
- Build do Player: ver `tasks.md` (T013).

## Decisões fora do plano (para avaliação)

1. **Leitura de pastas sem alterar** (`query: true`): o Studio lê as pastas com um pedido sem lista; o Unity passou a responder com a lista atual (antes recusava).
2. **"Preparar ferramentas"** (`ToolUseAutoPrepare`) continua só na pasta Tools, para o menu não preparar centenas de clipes.
3. **Configuração do projeto**: `ProjectSettings/FreyjaStudioFolders.json` agora tem as quatro pastas (inclusive Quaternius, que a configuração antiga já apontava).
4. **Clipes em loop** aparecem como incompatíveis no Composer (sequências aceitam loop só pelo template, regra da 129) e clipes preparados para outro modelo também, com o motivo.
5. A **sugestão de pastas** inclui qualquer pasta fora de `_Project` com FBX humanoide (apareceu o Quaternius).

## Risco que precisa de decisão

**A geração do catálogo muda a cada publicação do Unity** (inclusive a cada bloco de 5 clipes de um lote). Ações salvas referenciam a geração e passam a "Referência obsoleta" (422 ao duplicar/editar) até serem salvas de novo com a geração atual (o PUT com a geração nova funciona). Foi o que aconteceu com "Pescar: lançar a vara e pescar" nos testes (a revisão mudou e republiquei a atividade). Com o lote de preparação isso vai ocorrer com frequência. Proposta: re-baseline automático da ação quando todos os ativos que ela referencia continuam prontos e iguais na geração nova (sem mudar a revisão de conteúdo). Fica como pendência/spec seguinte.

## Limitações

- Nomes de clipes do Quaternius vêm como `Armature|A TPose` (limpeza de nome específica do pacote não feita).
- A classificação `incompatible` só considera humanoide; a checagem de rig acontece na preparação.
- Sem teste isolado para os estados `ignored` e `ready`; testes do Unity escritos depois do código (T002 fora de ordem).
- A data da última geração do catálogo não aparece no seletor.

## Para o plano de testes manuais

Ver a seção "130 · Catálogo de animações" em `specs/backlog/action-composer/plano-de-testes-manuais.md`.
