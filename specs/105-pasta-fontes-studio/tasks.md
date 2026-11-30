# Tasks: Seleção de pastas e pivot no Freyja Studio

**Input**: Design documents from `/specs/105-pasta-fontes-studio/`

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/fluxo.md`, `quickstart.md`

**Organization**: Tasks are grouped by user story and ordered by dependency. No separate test-authoring tasks are included; validation is listed as acceptance work.

## Phase 1: Setup

**Purpose**: Confirm the existing editor and runtime paths this feature extends.

- [x] T001 Confirm the current source-folder and attachment flows in `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofExporter.cs`, `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofSourceCatalog.cs`, `Tools/FreyjaStudioProof/app.js`, and `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofAttachmentApplier.cs` against `specs/105-pasta-fontes-studio/contracts/fluxo.md` before editing. Baseline: Unity 6000.3.25f1 open on clean `Assets/_Project/Scenes/Ilha_Principal.unity`; folder picker currently only in Unity's Studio Proof exporter.

---

## Phase 2: Foundational

**Purpose**: Establish the isolated handoff that lets the web UI request a native Unity folder picker.

- [x] T002 Add the bounded writable bridge mount for `Freyja/Library/FreyjaStudioBridge/` in `Tools/FreyjaStudioProof/compose.yaml`, without mounting the Unity project tree; `docker compose config -q` passes.
- [x] T003 [P] Implement authenticated folder-selection request creation, status lookup, expiry, and atomic files in `Tools/FreyjaStudioProof/server.mjs` using the contract in `specs/105-pasta-fontes-studio/contracts/fluxo.md`. Verified by server tests and validator review.

**Checkpoint**: The local service can create and track a folder request without direct container access to Unity assets.

---

## Phase 3: User Story 1 - Escolher pastas de recursos (Priority: P1) 🎯 MVP

**Goal**: Replace the text-only “Buscar animações e objetos” field with direct folder selection for animations and props.

**Independent Test**: Select two fixture folders, confirm their paths and catalog contents, cancel a replacement, then reopen Studio and confirm the chosen folders persist.

### Implementation for User Story 1

- [x] T004 [P] [US1] Make `StudioProofApplicationMonitor` consume one validated bridge request at a time in the Unity Editor main thread, open the existing folder panel, persist the chosen `Assets/` folder through `StudioProofSourceCatalog`, and return selected/cancelled/failed status in `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofApplicationMonitor.cs`. Both categories were selected in the Unity Editor; see report for limits.
- [x] T005 [P] [US1] Replace the single `sourceSearch` field with separate animation-folder and prop-folder selection controls and visible selected paths in `Tools/FreyjaStudioProof/index.html` and `Tools/FreyjaStudioProof/styles.css`.
- [x] T006 [US1] Wire the two folder controls to the request/status endpoints, handle pending/cancelled/expired/unavailable states, and refresh the source catalog after selection in `Tools/FreyjaStudioProof/app.js`.
- [x] T007 [US1] Keep asset discovery, duplicate-name disambiguation, and catalog selection usable after removing the combined text search field in `Tools/FreyjaStudioProof/app.js`.
- [ ] T008 [US1] Validate both categories, subfolders, persistence, empty folders, cancellation, timeout, and preservation of an unsaved edit using `specs/105-pasta-fontes-studio/quickstart.md`; record results in `specs/105-pasta-fontes-studio/report.md`.

**Checkpoint**: Folder selection can be demonstrated independently before pivot editing is added.

---

## Phase 4: User Story 2 - Ajustar o pivot do prop (Priority: P1)

**Goal**: Let users change the prop’s pivot in the preview and preserve the adjustment when reopening and applying the attachment.

**Independent Test**: Move the pivot of an asymmetric prop, rotate and scale around it, save and reopen, then compare the applied Unity transform with the preview.

### Implementation for User Story 2

- [x] T009 [US2] Add a pivot parent/helper to the prop preview and preserve the rendered mesh position when its pivot moves in `Tools/FreyjaStudioProof/preview-scene.js`.
- [x] T010 [US2] Add a distinct pivot-edit mode with clear status and controls, and include pivot changes in undo, redo, pending edits, save, and reopen flows in `Tools/FreyjaStudioProof/index.html`, `Tools/FreyjaStudioProof/app.js`, `Tools/FreyjaStudioProof/authoring-state.js`, and `Tools/FreyjaStudioProof/styles.css`. UI pivot movement and Undo were manually confirmed; persistence acceptance remains open in T013.
- [x] T011 [US2] Serialize and validate optional `localPivot` in `Tools/FreyjaStudioProof/attachment-transform.js`, `Tools/FreyjaStudioProof/authoring-state.js`, and `Tools/FreyjaStudioProof/server.mjs`; interpret missing legacy values as zero and keep `localPosition` as the effective Unity root position.
- [ ] T012 [US2] Confirm the saved effective position, rotation, and scale reproduce the pivoted preview when imported, retain Undo behavior, and do not alter the source model in `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofAttachmentImporter.cs` and `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofAttachmentApplier.cs`.
- [ ] T013 [US2] Validate pivot movement with uniform and non-uniform scale, multiple rotations, legacy documents without `localPivot`, save/reopen, Unity application, and Play Mode using `specs/105-pasta-fontes-studio/quickstart.md`; record results in `specs/105-pasta-fontes-studio/report.md`.

**Checkpoint**: Pivot editing can be demonstrated and applied without modifying the source prop.

---

## Phase 5: Polish & Cross-Cutting Concerns

**Purpose**: Verify regression safety and update the user guide.

- [x] T014 Run `npm test` in `Tools/FreyjaStudioProof/`, recompile Unity, run the relevant EditMode tests, inspect the Unity Console and changed `.meta` files, and record results in `specs/105-pasta-fontes-studio/report.md`.
- [x] T015 Update `Tools/FreyjaStudioProof/README.md` with folder selection, Unity Editor availability requirements, cancellation recovery, and pivot behavior; finish `specs/105-pasta-fontes-studio/quickstart.md` and `specs/105-pasta-fontes-studio/report.md` with the observed acceptance results.

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; establishes the existing paths and contract.
- **Foundational (Phase 2)**: Depends on T001; T003 implements the API against the contract; T002 must exist before running the bridge through Docker.
- **User Stories (Phase 3+)**: US1 depends on T002–T005. US2 preview work can start after T001 and proceed alongside US1's Editor work, but its UI/state tasks use `app.js` after T006 to avoid overlapping edits. It is scheduled after US1 for one-user incremental delivery.
- **Polish (Phase 5)**: Depends on both user stories.

### User Story Dependencies

- **US1 (P1)**: MVP; depends on the request/response API and Unity bridge. It does not depend on pivot work.
- **US2 (P1)**: Its preview pivot helper can proceed independently after setup. Browser controls and save-state integration depend on the existing `app.js` changes from US1 being complete; it has separate save/reopen and Unity-application acceptance.

### Parallel Opportunities

- T003 and T004 touch different files and implement opposite ends of the documented bridge contract.
- T005 can be done alongside T003/T004 after the contract is fixed, but T006 requires those endpoints.
- T009 preview internals can proceed alongside T004/T005; T010's `app.js` integration waits until US1 T006/T007 are complete.

## Implementation Strategy

1. Complete setup and the bounded bridge.
2. Deliver US1 as the MVP so both folders are selected from the Studio workflow.
3. Deliver US2 using the saved pivot metadata and unchanged Unity runtime fields.
4. Validate the combined flow using `quickstart.md`, then finish regression checks and documentation.

## Notes

- `[P]` means different files with no dependency on an unfinished task.
- User story labels map directly to `spec.md`.
- Do not begin implementation until this plan and tasks are approved as a set.
