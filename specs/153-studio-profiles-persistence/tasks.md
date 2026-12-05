# Tasks 153
- [X] T001 `compose.yaml` sem o tmpfs de /studio-data, com bind `./studio-data` e `STUDIO_REQUIRE_PERSISTENT_DATA=1`; `.gitignore` ignora `studio-data/` (`git check-ignore` confirmou)
- [X] T002 `storage-status.mjs` + `storage-status.test.mjs` (bind persistente; tmpfs, ramfs, sem mount e vazio não)
- [X] T003 `server.mjs`: `storage` na listagem de perfis; teste em `server.test.mjs` (null fora do Docker); harness copia o módulo novo
- [X] T004 `connectionText` + teste; `interaction.js` usa na linha de conexão
- [X] T005 `node --test` 514/514; Docker recriado: mountinfo mostra bind (fakeowner), marcador sobreviveu a `up -d --force-recreate studio`, `storage.persistent: true` (05/12)
- [X] T006 README e report
- [ ] T007 Validação humana: salvar um perfil em `/interacao`, rodar `docker compose up -d --build` e reabrir (do usuário)
