# Feature Specification: Nome da ação no seletor do editor de pontos

**Feature Branch**: `152-interaction-action-names` (ainda não criada)
**Created**: 2026-12-05 · **Status**: Aprovada em 05/12/2026 (as duas partes: nomes e lista de salvas não publicadas; nome vindo do servidor do Studio).
**Input**: na tela `/interacao`, o seletor "Ação publicada" mostra `864d3158-… · sit`; o autor não reconhece "Sentar no banco" e não entende por que suas ações salvas não aparecem.

## Problema
`fillCatalogSelects` (`interaction.js`) monta cada opção como `${id} · ${capability}` com o id GUID vindo do catálogo de interação, que só traz `{revision, capability}` por ação. Nome, versão e o motivo de uma ação não estar na lista não aparecem em lugar nenhum.

## User Stories
1. **Reconhecer a ação (P1)**: cada opção mostra o **nome** da ação ("Sentar no banco · sit"); o id fica no tooltip e permanece o valor gravado no perfil. Ação sem documento no Studio (ou sem nome) cai para o id curto (`864d3158…`) em vez de ficar em branco.
2. **Entender o que falta (P2)**: perto do seletor, uma linha explica de onde vem a lista ("só ações publicadas como atividade no Unity") e lista, com o nome, as ações **salvas no Studio que não estão publicadas** ("Buscar Água: aplicar no Unity e publicar como atividade"), sem permitir escolhê-las.
3. **Compatível com o slot (P2)**: ação sem `capability` (ex.: Pescar, "no lugar") aparece marcada "sem alvo — não serve para slot"; continua escolhível só se a validação atual o permitir (nenhuma regra nova).

## Decisão técnica proposta (a aprovar)
O nome vem do **servidor do Studio**, não do Unity: `GET /api/interaction-catalog` passa a devolver, por ação, `name` (e `publishedInUnity: true`) lendo o documento salvo da ação (`readAction`), e uma lista `unpublished` com as ações salvas que não estão no catálogo. O campo é opcional, o arquivo do Unity e o formato do perfil não mudam. Alternativa descartada: adicionar `name` no C# do catálogo (exigiria reexportar pelo Unity e testes Edit Mode).

## Requisitos
- **FR-001** Função pura e testada que monta os rótulos (nome, id curto, capability, "sem alvo") a partir do catálogo enriquecido.
- **FR-002** `GET /api/interaction-catalog` enriquece `actions[id].name` e `unpublished[]`; ação sem documento mantém só id/revisão/capability; falha ao ler uma ação não derruba o endpoint.
- **FR-003** Seletor, tooltip e linha de ajuda na tela; o valor gravado no perfil continua o id.
- **FR-004** Sem alteração em Unity, no schema do perfil, na API de perfis ou na validação.

## Critérios de sucesso
- **SC-001** No banco, o seletor mostra "Sentar no banco · sit" e a lista de não publicadas cita "Buscar Água".
- **SC-002** Testes Node cobrem rótulo, ação sem nome, sem capability e o enriquecimento do endpoint (incluindo falha de leitura); `node --test` sem regressão; `ui-interaction-editor.check.mjs` atualizado.

## Fora do escopo
Publicar ou regenerar o catálogo pelo editor de pontos (continua no Unity: Freyja → Studio Proof → Publicar ação como atividade); mudar o que o Unity considera "publicada".

## Decisão (aprovada)
US1 e US2 entram juntas.
