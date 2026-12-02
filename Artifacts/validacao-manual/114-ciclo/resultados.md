# Resultados · 114-ciclo

Execução: 2026-12-01T21:51:13.284Z

- **20a** Pedido com prazo 5 s: a saída começa no fim da 2ª iteração: **PASSOU**
  - iteração antes do pedido: "Execução · iteração 2 · segmento 2" (prop "Anexado"); status após pedido: "Término pedido em 3.833 s. A ação conclui a iteração, se o prazo permitir, e toca a saída."; primeira Saída em 4.883 s (esperado ≈ 4.833 s); prop na saída: "Solto"; Ini: "Execução · iteração 2 · segmento 2"
  - Imagens: `20a-prazo5-iteracao2-antes-do-pedido.png`, `20b-prazo5-pedido-registrado.png`, `20c-prazo5-saida-apos-fim-da-iteracao.png`
- **20b** Pedido com prazo 0,5 s: corte para a saída: **PASSOU**
  - pedido em 3.833 s; primeira Saída em 3.883 s (atraso 0.050 s; prazo 0,5 s); prop na saída: "Solto"
  - Imagens: `20d-prazo05-iteracao2-antes-do-pedido.png`, `20e-prazo05-corte-para-a-saida.png`
- **21** Simular cancelamento com o prop na mão: **PASSOU**
  - antes: "Execução · iteração 1 · segmento 2" / prop "Anexado"; depois: "Cancelado · prop oculto e pose inicial" / prop "Oculto"; em 3.33 s: "Cancelado · prop oculto e pose inicial". Pose inicial conferida na imagem 21b.
  - Imagens: `21a-antes-do-cancelamento.png`, `21b-cancelado-prop-oculto.png`
- **22** Busca por fase e iteração, e retorno ao instante visitado: **PASSOU**
  - 22a-entrada: rótulo "Entrada · segmento 1" (esperado Entrada), prop "Solto" · 22b-execucao-iteracao1: rótulo "Execução · iteração 1 · segmento 2" (esperado Execução · iteração 1), prop "Anexado" · 22c-execucao-iteracao3: rótulo "Execução · iteração 3 · segmento 2" (esperado Execução · iteração 3), prop "Anexado" · 22d-saida: rótulo "Saída · segmento 3" (esperado Saída), prop "Solto" · retorno a 1ª iteração: "Execução · iteração 1 · segmento 2", imagem igual à primeira visita: true
  - Imagens: `22a-entrada.png`, `22b-execucao-iteracao1.png`, `22c-execucao-iteracao3.png`, `22d-saida.png`, `22e-retorno-iteracao1.png`
- **23** Conflito 412: segunda página recusa e mantém o rascunho: **PASSOU**
  - primeira página: "Salvo · revisão 4ae6dbfb4dab."; segunda página: "A ação mudou em outra sessão. Seu rascunho foi mantido; abra a revisão atual em outro momento."; rascunho da segunda preservado: "ZZ114 conflito B"; nome salvo no servidor: "ZZ114 conflito A"
  - Imagens: `23a-primeira-pagina-salva.png`, `23b-segunda-pagina-conflito-412.png`
- **24-v1** Abrir e salvar v1 na UI sem mexer nas fases: **FALHOU**
  - schemaVersion API antes: 1, depois: 2; segmentos iguais: true; fases ao abrir: [execute]; status abrir: "Ação v1 aberta. Ao salvá-la no Composer, ela será gravada como v2 com o mesmo segmento."; status salvar: "Salvo · revisão 17e87e552f01."
  - Imagens: `24-v1a-aberta.png`, `24-v1b-salva.png`
- **24-v2** Abrir e salvar v2 na UI sem mexer nas fases: **PASSOU**
  - schemaVersion API antes: 2, depois: 2; segmentos iguais: true; fases ao abrir: [execute, execute, execute]; status abrir: "Ação aberta. Edite a ordem ou a lista e salve para criar uma nova revisão."; status salvar: "Salvo · revisão c19dc8bbcad9."
  - Imagens: `24-v2a-aberta.png`, `24-v2b-salva.png`
- **24-v3** Abrir e salvar v3 na UI sem mexer nas fases: **PASSOU**
  - schemaVersion API antes: 3, depois: 3; segmentos iguais: true; fases ao abrir: [execute, execute, execute]; status abrir: "Ação aberta. Edite a ordem ou a lista e salve para criar uma nova revisão."; status salvar: "Salvo · revisão 99f103d5aa30."
  - Imagens: `24-v3a-aberta.png`, `24-v3b-salva.png`


## Limpeza
- Ações criadas nesta execução: 4
  - 5d9696e9 apagada pela API (200)
  - 320db170 apagada pela API (200)
  - 4f8f6c61 apagada pela API (200)
  - 61b39c9e apagada pela API (200)
- Ações restantes na API: ["a6d89b19-2376-4715-9bde-2bd8d20c3964","94d5c75a-6974-4ec9-8bcf-d1d07617943f"]
- Definitions: 94d5c75a-6974-4ec9-8bcf-d1d07617943f.json, PescarLancar.asset, PescarLancar.asset.meta, a6d89b19-2376-4715-9bde-2bd8d20c3964.json, a6d89b19-2376-4715-9bde-2bd8d20c3964.json.meta
