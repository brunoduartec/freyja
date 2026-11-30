# Implementation Plan: Seleção de pastas e pivot no Freyja Studio

**Branch**: `105-pasta-fontes-studio` | **Date**: 2026-11-29 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/105-pasta-fontes-studio/spec.md`

## Summary

Adicionar seletores de pasta de animações e props ao painel web e um controle de pivot por encaixe. Como a descoberta depende da AssetDatabase e de GUIDs, o seletor acionado no Studio será atendido pelo Editor Unity local através de uma fila de requisição e resposta em `Freyja/Library/FreyjaStudioBridge/`, montada isoladamente no serviço Docker. O pivot será metadado local do encaixe, usado pela prévia e convertido em posição efetiva ao salvar/aplicar; os assets-fonte e os campos runtime existentes continuam intactos.

## Technical Context

**Language/Version**: C# do Unity 6000.3.25f1; JavaScript ESM em Node.js 22.16.0; HTML/CSS.

**Primary Dependencies**: Unity Editor e AssetDatabase existentes; Three.js e TransformControls já usados no Studio; Docker Compose já usado para o serviço web.

**Storage**: Pastas escolhidas por GUID em `Freyja/ProjectSettings/FreyjaStudioFolders.json`; mensagens temporárias do seletor em `Freyja/Library/FreyjaStudioBridge/`; definições versionáveis em `Freyja/Assets/_Project/Studio/Attachments/`.

**Testing**: `npm test` do Studio; recompile e EditMode tests via Unity CLI; verificação manual do diálogo de pasta, cancelamento, reabertura da biblioteca, ajuste do pivot, aplicação e Play Mode.

**Target Platform**: macOS local, front-end servido em loopback por Docker e Editor Unity local fora de Play Mode.

**Project Type**: Ferramenta local composta por front-end web, serviço Node e integração de Editor Unity.

**Performance Goals**: Abrir o seletor sem espera perceptível; atualizar o catálogo após a escolha sem recarregar toda a página.

**Constraints**: Não montar a árvore inteira do Unity no container; o seletor só escolhe pastas sob `Assets`; diálogo nativo só pode ser apresentado pelo Editor; alterações de pivot não editam meshes nem prefabs fonte; documentos antigos sem pivot devem continuar válidos.

**Scale/Scope**: Dois tipos de pasta, requisições locais serializadas do seletor, e pivot independente por documento de encaixe. Sem nova cena, pacote, formato de asset ou painel Unity separado.

## Constitution Check

- **Decisões do GDD**: Não altera jogo, narrativa, assets, câmera ou cena principal. Passa.
- **Unity MCP e artefatos**: Implementação e validação ocorrerão no projeto Unity existente; os únicos dados persistentes novos são configuração de pastas e pivot do encaixe. Passa.
- **Preservação de fontes e GUIDs**: Reutiliza GUID/localFileId para identidade de origem, mantém metadados visíveis e não modifica os modelos-fonte. Passa.
- **Revisão verificável**: Quickstart cobre seletor, estados de erro, persistência, pivot, compatibilidade de documentos e aplicação. Passa.

## Design

### Seleção de pastas

O front-end deixa de usar “Buscar animações e objetos” como campo de texto e oferece ações separadas para escolher a pasta de animações e a pasta de props. O Node valida a categoria, cria uma requisição com ID e grava-a atomicamente na pasta bridge. O `StudioProofApplicationMonitor` a consome no loop do Editor, abre o `EditorUtility.OpenFolderPanel` na thread principal e valida que a escolha está sob `Assets`. Reutiliza `StudioProofSourceCatalog` para persistir GUID/caminho e descobrir recursos. O Editor escreve resultado e diagnóstico; o front consulta o estado e recarrega o catálogo. Cancelar conserva a pasta ativa.

No Compose, somente `Freyja/Library/FreyjaStudioBridge/` será montada com leitura e escrita. O container não recebe acesso à árvore Unity. A rota usa a autenticação local existente, aceita apenas os dois nomes de categoria e IDs gerados pelo serviço; respostas são limitadas e expiradas. Se o Editor estiver indisponível, em Play Mode ou não responder dentro do prazo, a interface informa a causa e mantém o estado anterior.

### Pivot

O documento de encaixe ganha `localPivot`, vetor local do prop; sua ausência equivale ao pivot zero. A prévia usa um nó de pivot que contém o modelo com deslocamento inverso. Mover o pivot preserva a posição visual atual do mesh; ao mover, girar ou escalar em torno do pivot, a posição efetiva do root é recalculada para manter o mesmo resultado que a hierarquia Unity. O arquivo serializado mantém `localPosition` como a posição efetiva aplicada hoje e guarda `localPivot` à parte. O importador aplica os campos runtime atuais, sem alterar prefab ou mesh. Operações de transformação preservam a reflexão de coordenadas Three.js/Unity existente.

### Compatibilidade e falhas

- Documentos anteriores sem `localPivot` carregam com `[0, 0, 0]` e salvamento posterior inclui o valor explícito.
- Validação rejeita vetores não finitos ou com dimensão incorreta.
- Respostas de seleção não aceitam caminhos arbitrários do navegador; o caminho é devolvido pelo Editor somente depois da validação de AssetDatabase.
- Requisição cancelada ou expirada não altera `FreyjaStudioFolders.json` nem a edição atual.

## Project Structure

### Documentation (this feature)

```text
specs/105-pasta-fontes-studio/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/fluxo.md
└── tasks.md
```

### Source Code

```text
Freyja/Assets/_Project/Editor/FreyjaStudioProof/
├── StudioProofApplicationMonitor.cs
├── StudioProofExporter.cs
├── StudioProofSourceCatalog.cs
├── StudioProofAttachmentApplier.cs
└── Tests/EditMode/

Tools/FreyjaStudioProof/
├── index.html
├── app.js
├── preview-scene.js
├── attachment-transform.js
├── server.mjs
├── server.test.mjs
└── compose.yaml
```

**Structure Decision**: Modificar os módulos existentes de descoberta, monitor Unity, serialização/importação, prévia web e serviço local. Evitar projeto, pacote, cena ou hierarquia Unity adicional. O Compose monta apenas a pasta bridge necessária para a comunicação do seletor.

## Complexity Tracking

Sem violações da constituição. A pasta bridge é necessária para que um seletor nativo Unity seja acionado a partir da interface web Docker sem dar ao container acesso à árvore do projeto.
