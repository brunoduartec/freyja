# Research: seleção de pastas e pivot

## Decisões

### Seletor de pastas

- **Decisão**: Fazer o painel do Studio solicitar a escolha ao Editor Unity por uma fila local de arquivos de requisição e resposta, isolada em `Freyja/Library/FreyjaStudioBridge/`. O Editor abre o seletor nativo, valida a pasta sob `Assets`, persiste GUID e caminho pela implementação atual e publica o catálogo atualizado.
- **Evidência**: `StudioProofExporter.DrawFolder` já chama `EditorUtility.OpenFolderPanel`, valida o limite `Assets` e persiste por `StudioProofSourceCatalog.SaveFolders`. O front-end atual (`index.html` e `app.js`) só filtra o catálogo já publicado; não pode consultar a AssetDatabase diretamente. O Compose não monta a árvore Unity.
- **Alternativas consideradas**: `webkitdirectory` no navegador não fornece identidade de assets/subassets Unity nem permite que a AssetDatabase descubra clips importados; montar toda a árvore Unity no Docker amplia acesso e contraria o isolamento atual; manter o seletor somente no Editor não atende ao acesso pedido pela biblioteca web.
- **Consequência**: A interação depende do Editor aberto em Edit Mode. Timeout, cancelamento e Editor indisponível devem preservar seleção e rascunho.

### Pivot do encaixe

- **Decisão**: Guardar um vetor local `localPivot` no documento do encaixe e usar um nó de pivot na prévia. A posição visual do modelo permanece estável ao mover o pivot; o documento também persiste o `localPosition` efetivo consumido pelo Unity. Valores antigos sem pivot equivalem a zero.
- **Evidência**: `PreviewScene.setBone` parenta o GLB diretamente à mão e liga `TransformControls` ao root. `app.js` salva posição/rotação/escala no documento. `StudioProofAttachmentApplier` aplica esses três campos ao objeto Unity e valida a transformação. Nenhum campo de pivot existe hoje no binding de runtime.
- **Alternativas consideradas**: Alterar o pivot do modelo importado modifica asset compartilhado; adicionar uma hierarquia runtime e campo novo ao binding expande a mudança para outros sistemas; omitir o pivot na persistência impede reabrir e continuar editando.
- **Consequência**: O pivot é ferramenta de autoria. No jogo, a transformação efetiva é representada pelos campos runtime já suportados; a conversão deve preservar o resultado geométrico e a convenção Three.js/Unity.

## Riscos a validar no plano de implementação

- O diálogo nativo é modal e deve ser aberto apenas pela thread principal do Unity Editor, sem reentrada enquanto há outra requisição pendente.
- O bind mount da pasta em `Library` pode exigir criação prévia e permissões de escrita no Mac; Compose deve continuar sem montar `Freyja/` inteira.
- A conversão do pivot com escala não uniforme e rotação precisa ser validada nos dois sentidos antes de aplicar uma revisão ao jogo.
