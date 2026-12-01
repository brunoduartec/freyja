# Research: Seletores de pasta para modelos, animações e props

## R1 — Como a prévia usa o personagem hoje

- **Fato observado**: `PrepareSourceAnimation` (`StudioProofExporter.cs`) instancia `characterPrefab` (fixo em Ivo), aplica o clipe e exporta um GLB com o personagem já animado. `readSourceManifest` (`server.mjs`) usa o `previewPath` do clipe como GLB do personagem e grava `character: { id: "ivo", name: "Ivo" }` fixo.
- **Decision**: manter o GLB da animação com o personagem embutido, mas exportado com o **modelo escolhido** em vez do prefab fixo. Cada item de animação registra `character`, `characterName`, `characterPath` e `rigSignature` do modelo usado (os campos já existem).
- **Rationale**: preserva o formato de prévia, o encaixe por osso (`bones[].nodePath`) e os documentos de encaixe existentes; não exige retarget humanoide em three.js.
- **Alternatives considered**: (a) exportar o modelo uma vez e aplicar a animação no navegador; exige retarget humanoide no cliente, fora de escopo. (b) variantes por par clipe×modelo com nova identidade; quebra a identidade `guid:localFileId` usada pelas sequências de ação (`server.mjs`, validação de `segment.clip`).

## R2 — Uma animação para vários modelos

- **Decision**: cada animação tem **uma** preparação ativa, vinculada ao modelo usado. Preparar o mesmo clipe para outro modelo substitui a preparação anterior, depois de um aviso explícito no Studio. O servidor passa a aceitar a repreparação de um item `ready` quando o `characterId` informado difere de `item.character`.
- **Rationale**: mantém a identidade do item e o contrato das sequências de ação; cobre o caso de uso atual (um personagem por configuração).
- **Alternatives considered**: variantes múltiplas (ver R1b), adiadas.

## R3 — O que conta como modelo

- **Decision**: `Discover` lê a nova pasta `models` e aceita apenas `GameObject` com `Animator` humanoide (`IsRiggedCharacter`, já existente). A raiz `Assets` é recusada, como para props.
- **Rationale**: o pipeline de animação já exige `animator.isHuman` e `clip.isHumanMotion`; o mesmo critério evita listar props e cenário.
- **Alternatives considered**: aceitar rigs genéricos; exigiria outro critério de compatibilidade (fora de escopo pela spec).

## R4 — Preparação de modelo

- **Decision**: preparar um modelo calcula e grava no item `rigSignature`, `bones` (mãos) e altura, e exporta um GLB em pose de bind para miniatura/diagnóstico no destino de saída de animações (sem terceira pasta de saída, conforme suposição da spec). O perfil fica disponível mesmo sem animação.
- **Rationale**: o perfil precisa de assinatura de rig para filtrar animações (FR-006) antes de qualquer clipe ser preparado.

## R5 — Compatibilidade exibida no Studio

- **Decision**: com um perfil escolhido, a lista "animação" mostra (1) animações prontas cujo `character` e `rigSignature` correspondem ao perfil e (2) a contagem de animações prontas para outro modelo, com a ação "Preparar para este modelo". O perfil da amostra ativa continua como fallback (FR-005).
- **Rationale**: compatibilidade real depende do GLB exportado com o modelo; a comparação de identidade + assinatura já é usada em `app.js` (linhas ~724–730).

## R6 — Estado por linha e cancelamento

- **Fato observado**: `requestSourceFolder` desativa os quatro botões e escreve num único `#folderSelectionStatus`; a ponte espera até 120 s (TTL) e o painel do Unity (`OpenFolderPanel`) é modal.
- **Decision**: cada linha ganha um `<output>` de estado próprio; o Studio aceita "Cancelar espera", que chama um novo `DELETE /api/source-folders/select/{requestId}`. O servidor grava resposta `cancelled` e remove o pedido; o monitor do Unity só aplica uma seleção se o pedido ainda existir quando o painel fecha.
- **Rationale**: o painel nativo não pode ser fechado remotamente; descartar o resultado tardio preserva a pasta anterior (FR-009).

## R7 — Compatibilidade de configurações antigas

- **Decision**: `Folders.models` é opcional; `LoadFolders` cria `new Folder()` quando ausente (padrão existente para as demais). Catálogos `schemaVersion: 1` continuam válidos; itens `model` são novos e ignorados por leitores antigos.
- **Rationale**: FR-010 e SC-004 sem migração manual.
