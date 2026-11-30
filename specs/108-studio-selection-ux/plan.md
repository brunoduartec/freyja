# Implementation Plan: Biblioteca organizada e atualização direta no Unity

**Branch**: `108-studio-selection-ux` | **Date**: 2026-11-30 | **Spec**: [spec.md](./spec.md)

**Input**: Spec revisada aprovada pelo usuário: seleção por categoria, aplicação direta do encaixe ao salvar, organização da arte e destinos configuráveis para catálogos preparados.

## Summary

Completar a seleção personagem → animação compatível → prop de gameplay; organizar assets próprios por função e separar templates ambientais de itens de mão; publicar catálogos JSON de animação e prop em destinos configurados no Unity; ao salvar um documento, solicitar a aplicação da mesma revisão ao binding suportado de `world_ivo` e apresentar confirmação, conflito ou falha.

O fluxo reutiliza o bridge, o documento versionável em `Assets/_Project/Studio/Attachments/` e as validações existentes no importer. O JSON do encaixe e os catálogos de saída são artefatos do projeto; GLBs e `source-catalog.json` continuam no cache privado de prévia do Studio. A aplicação automática não usa a seleção corrente do Editor: resolve explicitamente o binding de gameplay da amostra e recusa cena suja, Play Mode, rig divergente ou alteração local sem decisão.

## Technical Context

**Language/Version**: C# no Unity 6000.3.25f1; JavaScript ES modules no Node.js 22.

**Primary Dependencies**: Unity Editor/AssetDatabase/Undo/EditorSceneManager e Newtonsoft.Json já usados; Node HTTP server, browser vanilla JavaScript, Three.js já usados. Nenhuma dependência nova planejada.

**Storage**: Configuração versionável em `Freyja/ProjectSettings/FreyjaStudioFolders.json`; anexos em `Freyja/Assets/_Project/Studio/Attachments/`; catálogos de saída sob `Freyja/Assets/_Project/Studio/Prepared/{Animations,Props}/`; bridge em `Freyja/Library/FreyjaStudioBridge/`; previews temporários em `Tools/FreyjaStudioProof/previews/`.

**Testing**: `npm test` existente; `node --check`; Unity recompile/Console; Edit Mode para catalogação, identidade e importer; cenário no Editor/Play Mode para água e pesca; roteiro manual da spec, incluindo retry/conflito e validação sem README por cinco participantes.

**Target Platform**: Mac/Unity Editor local e browser local; Studio também executável em Docker ARM64 sem montar a árvore completa de `Assets`.

**Project Type**: Ferramenta de autoria web local integrada ao Unity Editor e conteúdo versionado do jogo.

**Performance Goals**: Preparar somente os recursos selecionados, máximo atual de oito por request; mostrar status de aplicação tão logo Unity responda, expirando com recuperação em até três minutos.

**Constraints**: Preservar GUID, `.meta`, refs e mudanças locais; mover somente assets próprios de `_Project/Art`; manter terceiros em suas pastas; outputs e requests atômicos; caminhos vêm de configurações validadas do Editor, nunca do browser; não declarar aplicação sem confirmação da mesma revisão e destino; não salvar a cena quando estiver suja por mudanças não relacionadas.

**Scale/Scope**: Três jornadas: seleção e descoberta; salvar/aplicar duas atividades existentes; taxonomia de arte, pastas de templates ambientais e dois catálogos JSON. Rigs arbitrários, novas atividades e runtime de templates permanecem fora do escopo.

## Constitution Check

- **Decisões e propostas**: decisão aprovada de aplicação automática e reorganização está registrada na spec; o destino `world_ivo`/atividades existentes é o alvo suportado. Mapeamentos de pasta permanecem decisões de design do plano e migração.
- **Fidelidade do jogo**: a entrega é ferramenta de autoria, não acrescenta narrativa ou pistas. Categorias e nomes devem ser claros sem se confundir com estados narrativos.
- **Assets**: conteúdo próprio fica em `Assets/_Project/`; conteúdo third-party não é movido; preservar `.meta` e GUID; atualizar caminhos literais identificados.
- **Unity**: respeitar versão 6000.3.25f1, Built-in e pacotes; não alterar dependências.
- **Segurança de gravação**: gravar primeiro o documento, aplicar por revisão identificada, proteger divergência por hash e só confirmar após salvar e reler o estado no Editor.
- **Gate**: aprovado. Não há nova dependência, novo serviço ou mudança de runtime necessária; a operação de aplicação é limitada a bindings/amostras já suportados.

## Design Decisions

1. **Taxonomia da arte**: dividir `Art` por função (`Characters`, `Animations`, `Props/Gameplay`, `Environment/Templates/{Walls,Floors,Ceilings}`, recursos compartilhados). Manter pastas de fornecedores fora de `_Project/Art`; configurar as fontes suportadas apontando a subpastas necessárias.
2. **Migração**: inventariar primeiro GUIDs, referências e paths literais; mover assets próprios pelo Unity/AssetDatabase; revisar `.meta`, hard-coded paths, `FreyjaStudioFolders.json`, manifests e referências; só remover diretórios antigos depois que nenhuma referência restar.
3. **Destinos de saída**: `FreyjaStudioFolders.json` mantém, por categoria, fonte e saída. Padrões de catálogo: `Assets/_Project/Studio/Prepared/Animations/animations.json` e `.../Props/props.json`. Saídas validadas dentro de `Assets`; UI apresenta source e output lado a lado. Catálogos contêm somente sua categoria; GLBs e índice consumidos pelo viewer permanecem em `previews/`.
4. **Salvar e aplicar**: a UI salva pela rota existente e, somente após receber confirmação da revisão persistida, chama uma operação autenticada de aplicação. O serviço grava request de ID/revisão/amostra no bridge. Unity relê o documento salvo, valida manifesto/rig/destino, consulta estado local, aplica via rotina existente e só então responde com status e identidade.
5. **Conflito**: se o estado local divergiu, Unity responde `conflict` sem mutação. A página oferece `Manter Unity` ou `Substituir com revisão salva`; ao substituir, Unity compara o hash de base mais uma vez. Se o usuário mantém o destino, o documento continua salvo como não aplicado.
6. **Retry e atraso**: request/revision é idempotente. Unity confirma aplicação repetida sem alterar a cena; resposta atrasada de revisão anterior não pode alterar o status atual.
7. **Cena**: automático somente em Edit Mode com cena principal carregada e limpa. O Editor usa binding explícito de `world_ivo`, valida rig e mãos, altera só os campos da atividade alvo, usa Undo e salva a cena; cena suja, Play Mode ou binding inválido deixam o documento salvo e retornam ação de recuperação.

## Project Structure

### Documentation (this feature)

```text
specs/108-studio-selection-ux/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── preparation-flow.md
│   └── save-and-apply.md
└── tasks.md
```

### Source Code

```text
Freyja/Assets/_Project/
├── Art/                              # assets próprios reclassificados por função
│   ├── Characters/
│   ├── Animations/                   # índices/referências a fontes de fornecedor permanecem externos
│   ├── Props/Gameplay/
│   └── Environment/Templates/{Walls,Floors,Ceilings}/
├── Editor/FreyjaStudioProof/         # catalogação, migração, bridge e aplicação
├── Scenes/Ilha_Principal.unity       # destino verificado; sem alterações fora do binding-alvo
└── Studio/
    ├── Attachments/                  # documentos de encaixe versionáveis
    └── Prepared/{Animations,Props}/  # JSONs separados por categoria

Freyja/ProjectSettings/FreyjaStudioFolders.json  # origens e destinos
Freyja/Library/FreyjaStudioBridge/                # comunicação temporária local
Tools/FreyjaStudioProof/
├── app.js, index.html, styles.css
├── server.mjs, server.test.mjs
└── previews/                         # GLBs e índice internos do viewer
```

**Structure Decision**: Manter a aplicação web e serviço local existentes; ampliar o Editor assembly de `StudioProof`, o servidor e as pastas já destinadas a arte/definições. Não criar projeto, pacote ou processo de backend novo.

## Constitution Check — Reavaliação após design

- O destino de saída, aplicação no Unity e migração de asset estão documentados separadamente e têm estados/validações observáveis.
- Referências serializadas são verificadas por identidade estável; caminhos textuais são atualizados; terceiros permanecem intactos.
- A segurança da cena é preservada por Edit Mode, cena limpa, binding único, hash de divergência, Undo e confirmação somente após salvamento.
- **Gate pós-design**: aprovado, condicionado à execução do inventário de caminhos antes de mover e à validação final no Unity Editor.

## Complexity Tracking

Sem violações da constituição. O plano reutiliza o servidor, bridge, importer, assets de configuração e estruturas de pasta existentes; não adiciona um runtime genérico nem novo serviço.
