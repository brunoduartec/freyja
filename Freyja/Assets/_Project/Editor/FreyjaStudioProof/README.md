# Freyja Studio Proof exporter

Open **Freyja > Studio Proof > Export sample**. Export the water sample by selecting Ivo, the bucket prefab and its two source `AnimationClip` assets. Export the catalog to publish the water entry and an animated fish generation using `HumanF@Fishing01 - Loop`. The fish entry uses the new rod prefab and its independent attachment document. Each export creates an isolated preview scene and a temporary AnimatorController; fish generations are immutable. Temporary scene objects and controllers are removed in `finally`; source assets and the open scene are not changed.

The exporter uses UnityGLTF 2.25.1. The water AnimatorController contains the two selected clips; the fish controller contains only the authorized fishing loop. UnityGLTF samples each through Ivo's Animator with root motion disabled. The manifest records GUIDs and signed local file IDs as decimal strings and identifies both Humanoid hand paths. Fish manifests carry `compatibleGenerations` when the previous generation retains the same character, clip, prop and rig identities. Each GLB has a SHA-256 digest. `manifestPayload` hashes the exact pretty JSON bytes with the `integrity` property removed; `generation` hashes generationId plus both GLB hashes and that payload hash, separated by newlines. The local service verifies these hashes before serving a manifest or accepting a document.

The prop GLB exports the bucket geometry with only the temporary instance root set to identity. The approved attachment reference stays separately in `baselineTransform`: position `(0, -0.0007, 0)`, rotation XYZ `(270, 0, 0)`, and scale `(0.01, 0.01, 0.01)`. The test document keeps that baseline unchanged while `localPosition`, `localRotation`, and `localScale` hold the edited transform.

## Preparar a escala de um prop

Abra **Freyja → Studio Proof → Export sample** e localize **Escala dos props**. O balde e a vara aparecem na tabela. Use **Outro modelo** para medir um prefab ou modelo estático importado. As colunas mostram X/Y/Z antes e depois do fator uniforme em unidades Unity. A porcentagem compara a maior dimensão final com a altura de Ivo em pose de referência.

1. Edite o fator e pressione Enter para confirmar a edição. **Guardar fator** associa o valor à identidade do modelo no projeto. Na próxima abertura, a tabela recupera o fator salvo e mede o asset disponível. Um modelo sem perfil começa em 1×.
2. Use **Exportar…** na linha do prop. Escolha caminhos novos para o prefab preparado e o GLB. O prefab conserva a origem de pega e tem escala 1 na raiz. O fator está na hierarquia visual interna. Se o GLB precisar de material neutro para a prévia, o material temporário é usado durante a exportação.
3. Para experimentar o prefab preparado numa amostra, selecione-o no campo do balde ou da vara e exporte pelo fluxo R4 correspondente. Faça a primeira revisão em uma cópia local da amostra, porque o prefab preparado tem identidade própria. Tamanho na mão depende também do rig e do ajuste do gizmo.

Os fatores são gravados em `ProjectSettings/FreyjaStudioPropScales.json` após o primeiro salvamento. Use **Atualizar medidas e perfis** para reler o arquivo e recalcular as dimensões durante a sessão. A tabela mede malhas estáticas ativas e ignora objetos com tag `EditorOnly`.

## Apply and measure the saved attachment

Use **Freyja > Studio Proof > Apply attachment and report**, or run:

```sh
unity command script run --project-path "$PWD/Freyja" \
  --file "Assets/_Project/Editor/FreyjaStudioProof/StudioProofAttachmentApplier.cs" \
  --entry "Freyja.StudioProof.Editor.StudioProofAttachmentApplier.RunFromCommandLine"
```

The command checks manifest hashes, current or explicitly compatible generation, GUID/fileID, rig signature, Humanoid hand mapping and finite, normalized transforms before it opens a temporary `PreviewScene`. The existing water proof evaluates both selected clips at start, middle, last frame before wrap/end, peak RightHand reach sampled at 30 Hz and a reproducible 0.371-duration point. It writes `previews/attachment-report.json`; no Play Mode, persistent scene or source-asset write is used.

The bucket prefab is one mesh without separately named handle landmarks. The report records local AABB top/bottom support points and marks CS-02 partial; it does not present them as handle points. It also records the effective Unity hierarchy scale beside the document local scale. The report compares the edited transform to the saved Unity baseline only. It does not establish browser-to-Unity visual equivalence or recommend changing the approved baseline.

Known limits from the local smoke export:

- The source bucket's material reference is missing in this worktree. The exporter assigns a temporary neutral Built-in Standard material to the preview instance so its mesh remains visible; it does not create or modify a material asset.
- This is an export proof, not the Unity-side pose measurement or attachment round trip. It does not validate visual fidelity, root-motion equivalence, or the saved adjustment against an instance in a scene.
- The fishing preview uses `HumanF@Fishing01 - Loop` from the existing Kevin Iglesias animation asset, authorized for the local Studio preview. The Ivo world schedule currently has no `fish` entry, so normal Play Mode does not enter fishing for this NPC; the saved prop override is exercised by the importer and the fish activity selector is covered by Edit Mode tests.

## Pastas do Studio e modelos

`FreyjaStudioFolders.json` guarda as origens `models`, `animations` e `props` e as saídas `animationOutput` e `propOutput` (configurações antigas sem `models` continuam válidas). A ponte (`StudioProofApplicationMonitor`) aceita a categoria `models` e recusa a raiz `Assets` para modelos e props. Pedidos de preparação com animações trazem `characterId`; `StudioProofExporter.ResolvePreparationCharacter` resolve o modelo pela pasta de modelos ou pelo prefab de Ivo da amostra, e `PrepareSourceAnimation` exporta o clip com esse modelo. `PrepareSourceModel` grava assinatura do rig, mãos, altura e um GLB em pose de bind; o catálogo `models.json` é publicado na saída de animações. Uma seleção de pasta cancelada no Studio é descartada quando o painel nativo fecha.

