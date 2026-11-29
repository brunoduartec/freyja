# Freyja Studio Proof exporter

Open **Freyja > Studio Proof > Export sample**, select Ivo, the temporary bucket prefab and the two source `AnimationClip` assets, then export. The command creates an isolated preview scene, a temporary AnimatorController asset, and two GLBs plus `manifest.json` under `Tools/FreyjaStudioProof/previews/`. Temporary scene objects and the controller are removed in `finally`; source assets and the open scene are not changed.

The exporter uses UnityGLTF 2.25.1. The temporary AnimatorController contains only the two selected clips; UnityGLTF samples them through the Ivo Animator with root motion disabled. The manifest records GUIDs and signed local file IDs as decimal strings and identifies the Humanoid `RightHand` hierarchy. Each GLB has a SHA-256 digest. `manifestPayload` hashes the exact pretty JSON bytes with the `integrity` property removed; `generation` hashes generationId plus both GLB hashes and that payload hash, separated by newlines. The local service verifies these hashes before serving a manifest or accepting a document.

The prop GLB exports the bucket geometry with only the temporary instance root set to identity. The approved attachment reference stays separately in `baselineTransform`: position `(0, -0.0007, 0)`, rotation XYZ `(270, 0, 0)`, and scale `(0.01, 0.01, 0.01)`. The test document keeps that baseline unchanged while `localPosition`, `localRotation`, and `localScale` hold the edited transform.

## Apply and measure the saved attachment

Use **Freyja > Studio Proof > Apply attachment and report**, or run:

```sh
unity command script run --project-path "$PWD/Freyja" \
  --file "Assets/_Project/Editor/FreyjaStudioProof/StudioProofAttachmentApplier.cs" \
  --entry "Freyja.StudioProof.Editor.StudioProofAttachmentApplier.RunFromCommandLine"
```

The command checks manifest hashes, generation, GUID/fileID, rig signature, Humanoid RightHand mapping and finite, normalized transforms before it opens a temporary `PreviewScene`. It evaluates both selected clips at start, middle, last frame before wrap/end, peak RightHand reach sampled at 30 Hz and a reproducible 0.371-duration point. It writes `previews/attachment-report.json`; no Play Mode, persistent scene or source-asset write is used.

The bucket prefab is one mesh without separately named handle landmarks. The report records local AABB top/bottom support points and marks CS-02 partial; it does not present them as handle points. It also records the effective Unity hierarchy scale beside the document local scale. The report compares the edited transform to the saved Unity baseline only. It does not establish browser-to-Unity visual equivalence or recommend changing the approved baseline.

Known limits from the local smoke export:

- The source bucket's material reference is missing in this worktree. The exporter assigns a temporary neutral Built-in Standard material to the preview instance so its mesh remains visible; it does not create or modify a material asset.
- This is an export proof, not the Unity-side pose measurement or attachment round trip. It does not validate visual fidelity, root-motion equivalence, or the saved adjustment against an instance in a scene.
- The successful smoke run used `Armature|PickUp_Table` from Quaternius and `HumanF@Fishing01 - Loop` from Kevin Iglesias. The window requires the user to choose the two clips explicitly for each export.
