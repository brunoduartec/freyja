# Relatório de execução · Spec 104

## Base observada

Branch `104-studio-usabilidade` parte da main `0fc184d`. A entrega R4 tem uma T021 ainda aberta e uma correção de descarte de esqueletos preservada em `101-studio-catalogo-pesca`, commit `880dee3`. Ela não foi integrada a esta entrega automaticamente.

A revisão anterior da R3 registra uso do editor em 1024 × 768 e testes de edição, estado e reconexão. A análise da 104 identifica os sete cenários e hipóteses de usabilidade por leitura da interface. Nenhuma sessão observada com o usuário foi realizada para esta spec. Não há tempos ou medidas comparáveis para os sete cenários antes da mudança.

### Linha de base dos sete cenários

Registro estático da interface/código anterior à 104, separado de avaliação em uso. A única observação direta do usuário disponível é a insatisfação declarada com os controles de posição, escala e rotação. Não foram medidos tempo, erros humanos ou necessidade de ajuda.

| Cenário | Estado anterior observado | Origem da evidência |
|---|---|---|
| 1 · Encontrar fontes | Catálogo limitado a recursos exportados; configuração exigia apontar recursos no Unity individualmente. | Código anterior do exportador e análise da spec. |
| 2 · Ajustar nas duas mãos | Já havia gizmo e campos numéricos; o usuário declarou que a forma de usar posição, escala e rotação não era satisfatória. | Observação explícita do usuário e interface/código anterior. |
| 3 · Salvar e reabrir | Havia salvamento local e exportação de JSON; persistência versionável no projeto não era o destino normal do botão Salvar. | Interface/código anterior. |
| 4 · Aplicar e identificar | O importador exigia selecionar o JSON no Unity e suportava `world_ivo/collect_water` e `world_ivo/fish`; não havia confirmação contínua da revisão escolhida. | Importador e integração anteriores. |
| 5 · Recuperar falhas | Erros e conflito de revisão existiam, mas a análise identificou mensagens técnicas e recuperação que precisavam de validação. | Análise estática; não observado com usuário. |
| 6 · Trocar seleção ou sair | A troca não indicava todas as mudanças de clip/prop e a análise encontrou mais de uma confirmação na saída/troca. | Análise estática da interface anterior. |
| 7 · Reduzir janela e usar teclado | Layout tinha breakpoint; navegação, foco, contraste e controles de gizmo por teclado não tinham evidência de teste. | CSS/HTML anterior; sem avaliação assistida. |

As hipóteses e referências por cenário estão em [analise-usabilidade.md](analise-usabilidade.md). Os testes automatizados da nova versão não são uma observação do usuário.

O importador mantém os destinos `world_ivo/collect_water` e `world_ivo/fish`. A seleção de pastas gerais já está implementada; a pasta de animações e a pasta de props ainda precisam ser configuradas pelo usuário no Unity. Sem publicação dessa biblioteca, `/api/source-catalog` responde 404 e a interface orienta a configurar/preparar os recursos.

## Progresso técnico

- Os modos **Mover**, **Girar** e **Tamanho** agora ficam numa barra acima da prévia, fora do painel de configuração que rola. A barra mantém escala proporcional e permanece visível ao rolar o painel ou a janela. Captura atual em `Tools/FreyjaStudioProof/previews/spec104-docker-controles-1280.png`.
- Em Playwright, mudar de modo por clique e teclado, foco visível, acesso à barra após rolar o painel e layout em 800 px passaram. Escala uniforme atualiza os três eixos; desfazer, decisão de troca e recuperação após recarga também foram exercitados. Estes ensaios técnicos não substituem avaliação do usuário.
- O Unity enumerou subassets, conservou a identidade da pasta após movimento, preparou uma fixture com quatro recursos (três válidos e um recusado) e manteve a última publicação íntegra após falha. A nova tabela de escala do Unity alimenta o fator e as dimensões exibidos na prévia do Studio.
- `npm test`: 20/20. Unity `recompile`: sem erros. Unity Edit Mode: 23/23 testes `StudioProof`, incluindo identidade/manifesto, rejeição de incompatibilidade, store, conflito, estado, Undo/redo e rollback.
- Docker: Compose e imagens `linux/arm64` com Node 22.16.0 e Chromium 156.0.8078.114; `studio` saudável em `127.0.0.1:18009`. A porta 8009 já era ocupada pelo processo Node PID 33918 e foi preservada. O front respondeu HTTP 200; a raiz do contêiner é somente leitura, previews/status estão em leitura, anexos e capturas têm escrita, `/studio-data` é tmpfs.
- Pelo cliente MCP stdio real no contêiner, catálogo, criação, atualização, conflito de ETag e captura responderam `200`, `201`, `200`, `409` e `201`. Chromium ARM64/SwiftShader retornou PNG válido de 18.847 bytes, aberto e inspecionado. A validação inicial foi repetida com Unity ausente na fixture.
- Na pasta real de anexos, uma criação de prova via MCP escreveu UUID e revisão; o Unity importou o JSON por `AssetDatabase`, gerou `.meta` e o arquivo de prova foi removido por `AssetDatabase.DeleteAsset`. Os testes Edit Mode validam aplicação, Undo e rollback no destino temporário. Ainda falta aplicar uma revisão escolhida pelo usuário a uma atividade e observar o fluxo em Play Mode.

## Pendências de aceite

- T024 e T033: ainda não foi feita aplicação de revisão selecionada e Play Mode nos destinos com os modelos/pastas que o usuário escolherá. As verificações Edit Mode e a importação de arquivo de prova não afirmam essa validação.
- T025: os sete cenários ainda precisam ser executados com o usuário. O pedido mais recente já identificou que os modos ficavam abaixo da rolagem; esse problema foi corrigido com a barra no topo.
- T026: só se aplica depois de registrar os achados dessa sessão e repetir os cenários afetados.
- T028: compilação, testes Node, Edit Mode, Docker, `.meta` e diff local foram conferidos; integração à `main` aguarda os aceites de UX/Unity acima.
