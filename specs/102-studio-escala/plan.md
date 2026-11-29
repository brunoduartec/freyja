# Plano · Referência de escala para props

**Branch** `102-studio-escala` · [Especificação](spec.md)

## Resumo

Adicionar uma tabela à janela **Freyja → Studio Proof → Export sample** do Unity. O autor abre o balde, a vara ou outro modelo importado, vê as dimensões X/Y/Z antes e depois da escala, compara com a altura de Ivo e guarda um fator uniforme por modelo. Ao exportar, pode gerar um prefab preparado e um GLB com a mesma escala. O prefab preparado pode ser selecionado no exportador da R4 para revisar o encaixe no Studio.

## Contexto técnico

| Área | Decisão |
| --- | --- |
| Editor | Unity 6000.3.25f1, C# e IMGUI na janela de exportação existente. |
| Dados | Perfis do projeto em `Freyja/ProjectSettings/FreyjaStudioPropScales.json`, identificados por GUID e ID local do asset Unity. |
| Geometria | Limites X/Y/Z no referencial da raiz do prop, em unidades Unity. O fator uniforme fica abaixo da raiz de encaixe, cuja escala de preparo é 1. |
| Exportação | Reutilizar UnityGLTF 2.25.1 no GLB avulso. O mesmo prefab pode ser escolhido para uma exportação R4. |
| Validação | Unity MCP para conferir janela, Console e medidas. Navegador para conferir um prefab preparado junto ao Ivo. |
| Escopo inicial | Balde e vara como linhas iniciais, com seleção avulsa de um terceiro modelo estático importado. |

## Constituição

O planejamento atende às diretrizes do projeto. O GDD pede conferir escala e pivô durante a produção. A comparação usa o próprio Ivo como referência de proporção. Cada tarefa de execução aponta para o arquivo ou a evidência correspondente.

## Estrutura

| Caminho | Responsabilidade |
| --- | --- |
| `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofExporter.cs` | Tabela, seleção de modelos e entrada para a exportação. |
| `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofPropScale.cs` | Medição e geração do derivado. |
| `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofPropScaleProfiles.cs` | Identidade e persistência dos fatores. |
| `Freyja/ProjectSettings/FreyjaStudioPropScales.json` | Fatores salvos no projeto. |
| `Freyja/Assets/_Project/Art/Props/Prepared/` | Destino padrão sugerido para os prefabs preparados pelo autor. |

## Ordem de entrega

1. Medir o balde, a vara e Ivo. Exibir dimensões antes e depois do fator com diagnósticos de medição e rota para acrescentar outro prop.
2. Salvar e recuperar o fator por identidade do modelo. Recalcular as dimensões após reimportação.
3. Gerar o prefab preparado e seu GLB. Conferir o resultado isolado e selecionar uma variante explicitamente na R4.
4. Validar a reexportação, a independência do terceiro modelo e a leitura dos encaixes existentes. Registrar evidências e integrar após a validação.

## Decisões para revisão

- A tabela mostra tamanho do prop solto. Tamanho efetivo na mão também depende do rig e do ajuste no gizmo.
- Uma variante recebe identidade própria. A R4 sinaliza que o encaixe antigo pertence a outra geração ou prop. A verificação com revisão nova usa uma cópia descartável da amostra.
- Os fatores adequados para balde e vara serão escolhidos visualmente no fluxo. O valor padrão 1× representa a geometria já importada.

[Pesquisa](research.md) · [Dados](data-model.md) · [Contrato](contracts/preparacao.md) · [Validação](quickstart.md) · [Tarefas](tasks.md)
