# Freyja Studio Proof exporter

Open **Freyja > Studio Proof > Export sample**. Export the water sample by selecting Ivo, the bucket prefab and its two source `AnimationClip` assets. Export the catalog to publish the water entry and an animated fish generation using `HumanF@Fishing01 - Loop`. The fish entry uses the new rod prefab and its independent attachment document. Each export creates an isolated preview scene and a temporary AnimatorController; fish generations are immutable. Temporary scene objects and controllers are removed in `finally`; source assets and the open scene are not changed.

The exporter uses UnityGLTF 2.25.1. The water AnimatorController contains the two selected clips; the fish controller contains only the authorized fishing loop. UnityGLTF samples each through Ivo's Animator with root motion disabled. The manifest records GUIDs and signed local file IDs as decimal strings and identifies both Humanoid hand paths. Fish manifests carry `compatibleGenerations` when the previous generation retains the same character, clip, prop and rig identities. Each GLB has a SHA-256 digest. `manifestPayload` hashes the exact pretty JSON bytes with the `integrity` property removed; `generation` hashes generationId plus both GLB hashes and that payload hash, separated by newlines. The local service verifies these hashes before serving a manifest or accepting a document.

The prop GLB exports the bucket geometry with only the temporary instance root set to identity. The approved attachment reference stays separately in `baselineTransform`: position `(0, -0.0007, 0)`, rotation XYZ `(270, 0, 0)`, and scale `(0.01, 0.01, 0.01)`. The test document keeps that baseline unchanged while `localPosition`, `localRotation`, and `localScale` hold the edited transform.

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
