# Quickstart: MCP de perfis de interação (spec 134)

## Inventário (T001, 03/12/2026)
- Ferramentas MCP existentes: 9 de encaixe + 12 de ação (`add_template_to_action` incluída). A 134 soma 11 de perfil: total 33 (`mcp-server.test.mjs`, `mcp-http.test.mjs`).
- Pendências da 116 aplicáveis: abrir no cliente real o PNG de uma ação (T003/T015/T016 da 116) segue pendente; esta spec repete o teste com o PNG de perfil.
- Gate: a 133 ainda não foi aceita; o usuário pediu a implementação mesmo assim.

## Smoke automatizado
```bash
cd Tools/FreyjaStudioProof
node mcp-profiles.smoke.mjs /caminho/evidencias   # servidor próprio, dados temporários, Chrome; exit 2 = sem previews
```
Cobre: busca de objetos, contrato, validação, criação, lista, capturas (contexto e slot), erros por campo, edição com ETag, 412 com o documento atual, captura de revisão antiga e exportação.

## Cliente real (T004)
Com o serviço `mcp` no ar (`docker compose --env-file .env.studio up -d --build`), no Codex ou Claude Code:
1. `search_interaction_objects {"query":"bench"}`; `get_interaction_catalog`.
2. `create_interaction_profile` com o documento do banco (slots do Unity + ação `sit`).
3. `capture_interaction_profile {"id":"…","revision":1,"slotId":"sit_left","width":960,"height":640}` e abrir a imagem: conferir revisão, geração, slot e instante no texto.
