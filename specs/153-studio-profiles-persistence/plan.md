# Plan 153
- `compose.yaml`: remove o `tmpfs` de `/studio-data`; bind `${STUDIO_DATA_HOST:-./studio-data}`; `STUDIO_REQUIRE_PERSISTENT_DATA=1`. `.gitignore`: `studio-data/`.
- `storage-status.mjs` (`persistentMount(mountinfo, path)`): lê /proc/self/mountinfo; mount próprio que não seja tmpfs/ramfs = persistente.
- `server.mjs`: `GET /api/interaction-profiles` devolve `storage: { persistent }` (null fora do Docker).
- `interaction-editor-view.js`/`interaction.js`: `connectionText(storage)` avisa na linha de conexão quando `persistent === false`.
- README: onde ficam os perfis, backup, variável.
