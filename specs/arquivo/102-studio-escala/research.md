# Pesquisa · Referência de escala para props

## Local e identidade

**Decisão.** Estender a janela Unity de exportação e registrar um fator por GUID e ID local. `StudioProofExporter.OnGUI` já recebe Ivo, balde e vara antes de escrever os GLBs. Os IDs usados pelo R4 sobrevivem a renomeação e movimentação do mesmo asset. Uma planilha avulsa exigiria redigitar valores em cada exportação. Uma tabela no navegador só veria o resultado após exportar.

## Medição

**Decisão.** Medir as malhas estáticas ativas em relação à raiz de preparo, preservando orientação interna, pivô e escala já importada. O `ExternalModelNormalizer.BoundsOf` do WorldBuilder oferece o padrão de converter cada malha para a base da raiz. Para limites confiáveis de filhos rotacionados, calcular os extremos dos vértices na base da raiz. A API do Editor lê a malha do balde mesmo com Read/Write desativado. Medir Ivo em pose de referência com um snapshot temporário das malhas com skin. [MeshUtility.AcquireReadOnlyMeshData](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityeditor/meshutility/acquirereadonlymeshdata) · [SkinnedMeshRenderer.BakeMesh](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/skinnedmeshrenderer/bakemesh)

**Alternativas avaliadas.** Limites de renderer em coordenadas do mundo dependem da rotação da raiz. A normalização completa do WorldBuilder recentraliza pela base e pode adicionar colisor, o que mudaria a pega.

## Escala e exportação

**Decisão.** Aplicar o fator numa camada interna de um prefab preparado, com origem de pega e raiz neutra. Exportar o GLB a partir da mesma hierarquia. O runtime, o aplicador Unity e o Studio usam a raiz para o TRS de encaixe. A vara já tem escala interna de 0,75, que entra na dimensão de origem. Os valores locais 0,01 e 0,015 observados no balde pertencem ao encaixe sob o rig.

**Alternativas avaliadas.** Aplicar o fator só no GLB diverge do prefab Unity. Aplicá-lo só na raiz faz o gizmo ou o equipador sobrescrevê-lo. Editar o prefab original pode mudar a aparência de revisões já aplicadas.

## Reexportação

**Decisão.** Recalcular medidas, reutilizar o fator salvo e gerar a saída em caminho novo. A preparação avulsa é independente do catálogo R4. Quando uma variante for escolhida para uma amostra R4, o manifesto deve referenciar sua identidade real. O encaixe antigo não pode ser reaplicado à nova identidade automaticamente.

**Evidências.** A exportação de água troca a geração legada. A pesca tem uma regra de compatibilidade por identidade, rig e mão que não comprova tamanho equivalente. Preservar a escolha explícita é suficiente para este recorte.

- [Exportador R4](../../../Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofExporter.cs)
- [Medição no WorldBuilder](../../../Freyja/Assets/_Project/WorldBuilder/Editor/ExternalModelNormalizer.cs)
- [Equipar prop no jogo](../../../Freyja/Assets/_Project/Scripts/NpcScheduling/Unity/NpcUnityActivityPorts.cs)
- [Relatório R4](../../101-studio-catalogo-pesca/report.md)
