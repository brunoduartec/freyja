# Resultados · 118-timing

Execução: 2026-12-01T21:44:49.366Z

- **15** Conversão para v5 pela UI mostra a prévia dos eventos e deixa a ação em v5: **PASSOU**
  - botão de conversão visível antes: true; prévia (diálogo nativo, capturado antes de confirmar): "Converter a ação para a v5 (velocidade e trecho)? / Eventos (tempo do clip, igual ao efetivo nesta conversão): / - anexar em 0.000 s do segmento 2 / - soltar em 2.000 s do segmento 2"; campos de velocidade após conversão: 3; botão oculto depois: ; status: "Ação convertida para v5. Ajuste velocidade e trecho; salve para gravar.". Observação: o diálogo nativo (window.confirm) não aparece na captura de tela; o texto foi lido pelo evento de diálogo antes de aceitar.
  - Imagens: `15a-v4-antes-da-conversao.png`, `15b-acao-em-v5.png`
- **16** Velocidade 2× em Interact e trecho de 0,2 s em FishingThrow01 (duração e bloco): **PASSOU**
  - Velocidade 2× (Interact, 2,000 s do clip): duração total lida "3.133 s" (esperado 3,133 s); bloco de Interact "Interact · 1.000 s" (esperado 1,000 s, duração 2,000/2). Salvo: "Salvo · revisão 2fe0b4b682be.". Trecho 0,2 s em FishingThrow01 (1,300 s do clip): duração total lida "2.933 s" (esperado 2,933 s = 0,833 + 1,000 + 1,100); bloco de FishingThrow01 "FishingThrow01 · 1.100 s" (esperado 1,100 s = 1,300 − 0,2). Salvo: "Salvo · revisão ca157d3d4248.".
  - Imagens: `16a-velocidade-2x.png`, `16b-trecho-0-2s.png`, `16c-salvo-apos-trecho.png`
- **17** Evento fora do trecho torna a ação inválida e o salvar é recusado: **PASSOU**
  - aviso ao mover o início do trecho de Interact para 0,5 s: "Ação inválida até corrigir o evento: Evento fora do trecho do segmento: reancore ou remova o evento."; botão Salvar habilitado: true; resposta ao salvar: "Evento fora do trecho do segmento: reancore ou remova o evento. Campo: events[1].clipTimeSeconds.". Rascunho não salvo (a API mantém a revisão anterior).
  - Imagens: `17a-evento-fora-do-trecho.png`, `17b-recusa-ao-salvar.png`
- **18** Crossfade é recusado pela API (adiado para o backlog): **PASSOU**
  - segmento 2 (Execução): HTTP 422, {"error":"Crossfade não cruza fases nem a primeira iteração.","field":"segments[1].transitionIn"} | segmento 3 (Saída): HTTP 422, {"error":"Crossfade não cruza fases nem a primeira iteração.","field":"segments[1].transitionIn"} · revisão da ação inalterada: true. Observação: a UI não tem controle de crossfade; testado só por PUT com If-Match.
- **19** Prévia da ação v5: tempo máximo e dois instantes: **FALHOU**
  - tempo máximo da prévia (#time.max, janela padrão de 3 iterações): 4.933333444595337 s (esperado 2,933 s). Decomposição: 0,833 (entrada) + 3 × 1,000 (Interact a 2×) + 1,100 (saída) = 4.933 s. Instantes lidos: 1.404 s (19a-instante-1-2s.png), 2.635 s (19b-instante-2-5s.png).
  - Imagens: `19a-instante-1-2s.png`, `19b-instante-2-5s.png`
- **19c** Prévia com janela de 1 iteração: tempo máximo: **PASSOU**
  - tempo máximo com "Janela do preview" = 1: 2.9333334445953367 s (esperado 2,933 s). Diagnóstico complementar do 19, não substitui o resultado do 19.
  - Imagens: `19c-janela-1-iteracao.png`

## Nova parte · 2026-12-01T21:45:32.436Z

- **18b** Crossfade dentro da mesma fase (Execução, 2.º segmento) é recusado com 'adiado': **PASSOU**
  - controle sem crossfade criado com HTTP 201 (fixture v5 válida). PUT com crossfade de 0,2 s no 2.º segmento de Execução: HTTP 422 {"error":"Crossfade adiado: o runtime de mistura ainda não existe (backlog).","field":"segments[2].transitionIn","code":"unsupported_timing_capability"}
