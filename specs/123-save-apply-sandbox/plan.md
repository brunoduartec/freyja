# Plan: `ui-save-apply` sem deixar alterações na cena do jogo

**Spec**: `specs/123-save-apply-sandbox/spec.md` · **Branch**: `123-save-apply-sandbox` (a partir de `main` `d038429`).

## Unity — `Editor/FreyjaStudioProof/StudioProofTestSession.cs` (novo)

Classe própria com `[InitializeOnLoad]` e o seu próprio `EditorApplication.update` (verificação a cada 0,5 s), para não mexer no `StudioProofApplicationMonitor`, que tem 772 linhas.

- **Arquivos** em `Library/FreyjaStudioBridge/`:
  - `test-session-request.json`: `{ requestId, action: "begin"|"end", createdAtUtc }`;
  - `test-session-response.json`: `{ requestId, action, status: "ok"|"refused"|"failed", sceneHash, diagnostic }`;
  - `test-session/state.json`: `{ requestId, startedAtUtc, sceneHash }` e `test-session/Ilha_Principal.unity` (a cópia).
- **Lógica pura e testável** (recebe caminhos): `Begin(bridgeRoot, scenePath, sceneDirty)` e `Restore(bridgeRoot, scenePath, sceneDirty)`.
  - `Begin` recusa se a cena estiver suja ou se já houver sessão aberta. Senão, copia a cena, grava `state.json` e devolve o hash SHA-256.
  - `Restore` recusa se a cena estiver suja (protege edições feitas durante o teste). Senão, copia de volta e confere o hash; em divergência, falha e mantém a cópia. Se der certo, apaga a sessão.
- **Integração com o Editor:** depois do `Restore`, `AssetDatabase.Refresh()` e, se a cena principal estiver carregada, `EditorSceneManager.OpenScene(path, Single)`.
- **Sessão abandonada:** aviso único no Console quando `state.json` tem mais de 15 min, ou ao carregar o Editor. Menus **Freyja › Studio › Restaurar cena do teste** e **Descartar cópia do teste** (este pede confirmação).

## Teste de navegador — `Tools/FreyjaStudioProof/ui-save-apply.check.mjs`

- Antes de abrir o navegador: grava `begin` e espera a resposta (60 s). Se for recusado, encerra com a mensagem do Unity e sem salvar nada.
- Registra o ID de cada documento criado (o parâmetro `document` da URL depois do 1º Salvar).
- `finally`: apaga `Attachments/<id>.json` e `.json.meta` de cada ID registrado, grava `end`, espera a resposta e confere com `git status --porcelain` que a cena e os documentos não aparecem. O resultado entra como verificação.

## Testes

- EditMode `StudioProofTestSessionTests.cs`, com diretório temporário e um arquivo de cena falso: begin → modificar → restore devolve os bytes originais; begin com cena suja é recusado; begin duplo é recusado; restore com cena suja é recusado e mantém a cópia; hash divergente falha.
- Navegador: duas execuções seguidas com 17/17 e `git status` limpo; uma execução encerrada no meio (`kill`), recuperada pelo menu.

## Riscos

- `OpenScene(Single)` fecha cenas aditivas abertas. A sessão registra as cenas carregadas no início e recusa começar se houver mais de uma.
- Se o Editor estiver em Play Mode, `begin` é recusado (a aplicação já exige Edit Mode).
