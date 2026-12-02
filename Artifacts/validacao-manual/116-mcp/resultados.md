# Resultados · 116-mcp

Execução: 2026-12-01T21:51:16.719Z

- **00-limpeza** delete_action de ação ZZ116 residual 2a403a96-733d-4c00-a78c-ef0345a8e162: **PASSOU**
  - {"status":200,"etag":null,"id":"2a403a96-733d-4c00-a78c-ef0345a8e162","deleted":true}
- **26a** validate_action do rascunho v5 (entrada Interact, execução Fishing01_Loop, saída FishingThrow01): **PASSOU**
  - {"status":200,"etag":null,"valid":true}
- **26b** create_action (ação de teste v5 ZZ116): **PASSOU**
  - {"status":201,"etag":"\"f1a29336637b220e9930a229b34a212c4d7921df29b0093d784bc4384c314015\"","schemaVersion":5,"name":"ZZ116 agente cria acao","catalogGenerationId":"5ff25ade84c9423eb80485164a934338","rig":{"guid":"1c7454b1464f64940a8585f7c956067e","localFileId":"2265145618601765656","signature":"33bbd75698a97580ee67350c67ace831b961aa982280979ee2e41993d41e3b48"},"segments":[{"id":"a743ebef-5b06-41d6-b274-68a23391e17f"
- **26c** add_template_to_action modo prop com Pescar com vara: **PASSOU**
  - {"status":200,"etag":"\"eb27f6540c199e2d93d117ef157358efc2b3bf4c04c5b62572017843f36d8e6a\"","schemaVersion":5,"name":"ZZ116 agente cria acao","catalogGenerationId":"5ff25ade84c9423eb80485164a934338","rig":{"guid":"1c7454b1464f64940a8585f7c956067e","localFileId":"2265145618601765656","signature":"33bbd75698a97580ee67350c67ace831b961aa982280979ee2e41993d41e3b48"},"segments":[{"id":"a743ebef-5b06-41d6-b274-68a23391e17f"
- **26d** update_action com eventos attach (0 s) e detach (3 s) do prop na execução: **PASSOU**
  - {"status":200,"etag":"\"a479a1eeefc6b7f53f47ea17d44363c5f79af71bb88bda307305a2703e4c99b8\"","schemaVersion":5,"name":"ZZ116 agente cria acao","catalogGenerationId":"5ff25ade84c9423eb80485164a934338","rig":{"guid":"1c7454b1464f64940a8585f7c956067e","localFileId":"2265145618601765656","signature":"33bbd75698a97580ee67350c67ace831b961aa982280979ee2e41993d41e3b48"},"segments":[{"id":"a743ebef-5b06-41d6-b274-68a23391e17f"
- **26e** validate_action da ação final (v5 com prop e eventos): **PASSOU**
  - {"status":200,"etag":null,"valid":true}
- **26f** abrir a ação por ID em /avancado e capturar a timeline: **PASSOU**
  - nome na tela: ZZ116 agente cria acao · erros de página: 0
  - Imagens: `01-ui-acao-v5-aberta.png`

Ação de teste v5 (para limpeza): 1e85fec0-910f-4a0a-b63a-a8da94340825
- **27.1** capture_action entrada / context: **PASSOU**
  - fase enter, iteração ?, tempo 0.2 s
  - Imagens: `02-entrada-context.png`
- **27.2** capture_action entrada / detail: **PASSOU**
  - fase enter, iteração ?, tempo 0.2 s
  - Imagens: `03-entrada-detail.png`
- **27.3** capture_action iteracao2 / context: **FALHOU**
  - {"status":503,"etag":null,"error":"Renderização indisponível: page.evaluate: Error: O instante da captura está fora da janela da ação.\n    at PreviewScene.captureSequence (http://studio:8009/preview-scene.js:598:13)\n    at window.renderAction (http://studio:8009/capture-preview.js:22:26)\n    at async eval (eval at evaluate (:370:30), <anonymous>:4:16)\n    at async <anonymous>:381:23","field":"document","code":"re
- **27.4** capture_action iteracao2 / detail: **FALHOU**
  - {"status":503,"etag":null,"error":"Renderização indisponível: page.evaluate: Error: O instante da captura está fora da janela da ação.\n    at PreviewScene.captureSequence (http://studio:8009/preview-scene.js:598:13)\n    at window.renderAction (http://studio:8009/capture-preview.js:22:26)\n    at async eval (eval at evaluate (:370:30), <anonymous>:4:16)\n    at async <anonymous>:381:23","field":"document","code":"re
- **27.5** capture_action saida / context: **FALHOU**
  - {"status":503,"etag":null,"error":"Renderização indisponível: page.evaluate: Error: O instante da captura está fora da janela da ação.\n    at PreviewScene.captureSequence (http://studio:8009/preview-scene.js:598:13)\n    at window.renderAction (http://studio:8009/capture-preview.js:22:26)\n    at async eval (eval at evaluate (:370:30), <anonymous>:4:16)\n    at async <anonymous>:381:23","field":"document","code":"re
- **27.6** capture_action saida / detail: **FALHOU**
  - {"status":503,"etag":null,"error":"Renderização indisponível: page.evaluate: Error: O instante da captura está fora da janela da ação.\n    at PreviewScene.captureSequence (http://studio:8009/preview-scene.js:598:13)\n    at window.renderAction (http://studio:8009/capture-preview.js:22:26)\n    at async eval (eval at evaluate (:370:30), <anonymous>:4:16)\n    at async <anonymous>:381:23","field":"document","code":"re
- **27.7** capture_action iteracao0-2s-alternativo / context: **PASSOU**
  - fase execute, iteração 0, tempo 4 s
  - Imagens: `08-iteracao0-2s-alternativo-context.png`
- **27.8** capture_action iteracao0-2s-alternativo / detail: **PASSOU**
  - fase execute, iteração 0, tempo 4 s
  - Imagens: `09-iteracao0-2s-alternativo-detail.png`
- **27c** update_action corrigindo o detach de 3 s para 1 s (If-Match): **PASSOU**
  - {"status":200,"etag":"\"f6a6605e64543c928f1a1ad41c6886bfbf7ab96a8261f10b95b73266f8bafadd\"","schemaVersion":5,"name":"ZZ116 agente cria acao","catalogGenerationId":"5ff25ade84c9423eb80485164a934338","rig":{"guid":"1c7454b1464f64940a8585f7c956067e","localFileId":"2265145618601765656","signature":"33bbd75698a97580ee67350c67ace831b961aa982280979ee2e41993d41e3b48"},"segments":[{"id":"a743ebef-5b06-41d6-b274-68a23391e17f"
- **27d** nova captura após a correção: **FALHOU**
  - {"status":503,"etag":null,"error":"Renderização indisponível: page.evaluate: Error: O instante da captura está fora da janela da ação.\n    at PreviewScene.captureSequence (http://studio:8009/preview-scene.js:598:13)\n    at window.renderAction (http://studio:8009/capture-preview.js:22:26)\n    at async eval (eval at evaluate (:370:30), <anonymous>:4:16)\n    at async <anonymous>:381:23","field":"document","code":"re
- **27e** mesmo instante alternativo (iteração 0, 2,0 s, detail) após a correção; comparação com o antes: **PASSOU**
  - antes 7a399f2857e320ee · depois 1fdae622b4b3b711 · diferentes
  - Imagens: `11-iteracao0-2s-alternativo-detail-depois.png`
- **diag-saida-janela1** diagnóstico capture_action {"phase":"exit","localTime":0.1} com iterationLimit 1: **PASSOU**
  - {"status":201,"etag":"\"f6a6605e64543c928f1a1ad41c6886bfbf7ab96a8261f10b95b73266f8bafadd\"","schemaVersion":1,"actionId":"1e85fec0-910f-4a0a-b63a-a8da94340825","revision":"f6a6605e64543c928f1a1ad41c6886bfbf7ab96a8261f10b95b73266f8bafadd","catalogGenerationId":"5ff25ade84c9423eb80485164a934338","point":{"phase":"exit","localTime":0.1},"timeSeconds":6.1,"iterationLimit":1,"resolved":{"phase":"exit","iteration":null,"se
- **diag-execucao-iter0** diagnóstico capture_action {"phase":"execute","iteration":0,"localTime":2} com iterationLimit 2: **PASSOU**
  - {"status":201,"etag":"\"f6a6605e64543c928f1a1ad41c6886bfbf7ab96a8261f10b95b73266f8bafadd\"","schemaVersion":1,"actionId":"1e85fec0-910f-4a0a-b63a-a8da94340825","revision":"f6a6605e64543c928f1a1ad41c6886bfbf7ab96a8261f10b95b73266f8bafadd","catalogGenerationId":"5ff25ade84c9423eb80485164a934338","point":{"phase":"execute","iteration":0,"localTime":2},"timeSeconds":4,"iterationLimit":2,"resolved":{"phase":"execute","ite
- **28a-ui** salvar o nome pela página (ZZ116 pagina 1): **PASSOU**
  - Salvo · revisão b391c9ff671b.
- **28a-mcp** update_action do agente com a ETag anterior à gravação pela página: **PASSOU**
  - {"status":412,"etag":"\"b391c9ff671bc97e73e9912488b0b45bf72f5e9abaf489a111a0ee98df3db4ac\"","error":"Revisão obsoleta.","field":"If-Match","revision":"b391c9ff671bc97e73e9912488b0b45bf72f5e9abaf489a111a0ee98df3db4ac","document":{"schemaVersion":5,"id":"1e85fec0-910f-4a0a-b63a-a8da94340825","name":"ZZ116 pagina 1","catalogGenerationId":"5ff25ade84c9423eb80485164a934338","rig":{"guid":"1c7454b1464f64940a8585f7c956067e"
- **28a-ui** UI após o 412 do agente (página ainda mostra a gravação anterior): **PASSOU**
  - Salvo · revisão b391c9ff671b.
  - Imagens: `13-conflito-agente-412-ui.png`
- **28b-mcp** update_action do agente enquanto a página está aberta: **PASSOU**
  - {"status":200,"etag":"\"4896bfa2cb9c132e8d9a646d67da3a7c94070c50fa89f32aa33685c55931286e\"","schemaVersion":5,"id":"1e85fec0-910f-4a0a-b63a-a8da94340825","name":"ZZ116 agente 2","catalogGenerationId":"5ff25ade84c9423eb80485164a934338","rig":{"guid":"1c7454b1464f64940a8585f7c956067e","localFileId":"2265145618601765656","signature":"33bbd75698a97580ee67350c67ace831b961aa982280979ee2e41993d41e3b48"},"segments":[{"id":"a
- **28b-ui** salvar pela página com a revisão antiga: mensagem de conflito da UI: **PASSOU**
  - A ação mudou em outra sessão. Seu rascunho foi mantido; abra a revisão atual em outro momento.
  - Imagens: `14-conflito-pagina-ui.png`
- **29a** create_action de ação de teste v4 (cópia da referência, só para a importação): **PASSOU**
  - {"status":201,"etag":"\"1655886dca55176ca72bbae81235d74fca954a19802b14926f6438fff3fee143\"","schemaVersion":4,"name":"ZZ116 v4 importacao (teste)","catalogGenerationId":"5ff25ade84c9423eb80485164a934338","rig":{"guid":"1c7454b1464f64940a8585f7c956067e","localFileId":"2265145618601765656","signature":"33bbd75698a97580ee67350c67ace831b961aa982280979ee2e41993d41e3b48"},"segments":[{"id":"536e6908-5095-45ca-80f3-ff077a95
- **29b** request_action_import (Unity aberto): **PASSOU**
  - {"status":202,"etag":"\"1655886dca55176ca72bbae81235d74fca954a19802b14926f6438fff3fee143\"","requestId":"55969b7f-bc10-42cb-9c05-72937b8e175e","actionId":"94d5c75a-6974-4ec9-8bcf-d1d07617943f","revision":"1655886dca55176ca72bbae81235d74fca954a19802b14926f6438fff3fee143","destinationPath":"Assets/_Project/Studio/Actions/Definitions/94d5c75a-6974-4ec9-8bcf-d1d07617943f.asset","resultStatus":"pending"}
- **29c-0** get_action_import (resultStatus=pending): **PASSOU**
  - {"status":200,"etag":"\"1655886dca55176ca72bbae81235d74fca954a19802b14926f6438fff3fee143\"","requestId":"55969b7f-bc10-42cb-9c05-72937b8e175e","actionId":"94d5c75a-6974-4ec9-8bcf-d1d07617943f","revision":"1655886dca55176ca72bbae81235d74fca954a19802b14926f6438fff3fee143","destinationPath":"Assets/_Project/Studio/Actions/Definitions/94d5c75a-6974-4ec9-8bcf-d1d07617943f.asset","resultStatus":"pending"}
- **29c-1** get_action_import (resultStatus=applied): **PASSOU**
  - {"status":200,"etag":"\"1655886dca55176ca72bbae81235d74fca954a19802b14926f6438fff3fee143\"","requestId":"55969b7f-bc10-42cb-9c05-72937b8e175e","actionId":"94d5c75a-6974-4ec9-8bcf-d1d07617943f","revision":"1655886dca55176ca72bbae81235d74fca954a19802b14926f6438fff3fee143","diagnostic":"A ação foi importada e registrada na biblioteca.","destinationPath":"Assets/_Project/Studio/Actions/Definitions/94d5c75a-6974-4ec9-8bcf-d1d07617943f.asset","observedAtUtc":"2026-12-01T21:51:54.9239920Z","resultStatus":"applied"}
- **30-teste v5** delete_action da teste v5 1e85fec0-910f-4a0a-b63a-a8da94340825: **PASSOU**
  - {"status":200,"etag":null,"id":"1e85fec0-910f-4a0a-b63a-a8da94340825","deleted":true}
- **30-teste v4** delete_action da teste v4 94d5c75a-6974-4ec9-8bcf-d1d07617943f: **FALHOU**
  - {"status":409,"etag":null,"error":"Ação importada como asset no Unity. Não é possível excluir.","field":"imported","code":"stale_revision_or_generation"}
- **30-real** delete_action da ação real a6d89b19 (deve ser recusada: publicada): **PASSOU**
  - {"status":409,"etag":null,"error":"Ação publicada como atividade: a receita ainda a referencia. Não é possível excluir.","field":"published","code":"stale_revision_or_generation"}

## Limpeza e observações finais (executadas após o script)

- Importação (29): a ação de teste v4 importada ficou como asset no Unity (`Studio/Actions/Definitions/<id>.asset` e `.asset.meta`). Esses arquivos foram removidos, `StudioActionLibrary.asset` foi restaurado com `git checkout`, e só então a ação foi apagada pelo MCP. A exclusão direta antes da limpeza dos assets foi recusada com 409 `imported`, o que é o comportamento esperado.
- Limpeza das ações de teste ZZ116: nenhuma restou (`list_actions` com "ZZ116" devolve 0). A ação real a6d89b19 não foi alterada nem apagada.
- Em `Studio/Actions/Definitions/` observaram-se, durante a execução, quatro arquivos de outra validação (ZZ114: `320db170…`, `4f8f6c61…`, `5d9696e9…`, `61b39c9e…`). Eles não foram criados nem removidos por este roteiro e não estavam mais presentes ao final da limpeza.
- Imagens de execuções anteriores (09 e 10 de UI) foram substituídas por 13 e 14 nesta execução.
