# Plano R5 · Autoria visual por agente

**Branch** `103-studio-autoria-mcp` · [Spec 103](spec.md)

**Retomada.** Iniciar a implementação após o usuário trocar o modelo e liberar a execução.

## Resumo

Ligar um agente local ao Studio pelo MCP, usando o mesmo catálogo, serviço de autoria e visualizador. Demonstrar com Ivo e o balde, sujeito à autorização para inspeção pelo cliente, e entregar a revisão escolhida pelo autor ao importador Unity.

## Contexto técnico

| Área | Desenho proposto |
|---|---|
| Serviço | Node.js 22 e módulos ES em `Tools/FreyjaStudioProof`. Adaptador MCP por stdio, voltado à API HTTP local. Confirmar SDK compatível no Mac antes de fixar a dependência. |
| Autoria | Evoluir `server.mjs` para IDs próprios, mantendo os dois documentos legados. Validar snapshots e gravar condicionalmente no serviço único. Expor seleção de documento na interface atual. |
| Captura | Reusar Three.js 0.181.2, conversão e `PreviewScene.capture`. Usar contexto isolado de Chromium via Playwright e verificar WebGL no ambiente real. Iniciar com PNG de 640 × 480 e limites existentes. |
| Aplicação | Unity 6000.3.25f1, usando diff, validação de identidade e operação do importador existente. Acrescentar seleção explícita do JSON de exportação e manter os menus legados. |
| Validação | Sonda antecipada de imagem no cliente real, casos de contrato do serviço, duas vistas comparáveis e round trip no Unity em ambiente isolado. |

## Constituição e escopo

O Studio referencia assets e atividades existentes. A validação registra a revisão, as imagens vistas e o resultado do importador. Usar o MCP Unity no Editor de validação e documentar qualquer fallback. Conferir a pega na câmera do jogo se a verificação envolver aparência. O desenho preserva a direção visual e as fontes de autoria do jogo. A T021 da R4 segue em paralelo.

## Ordem de entrega

1. Validar conexão stdio, exibição de PNG sintético e WebGL no Mac. Confirmar amostra autorizada antes de entregá-la ao cliente.
2. Acrescentar autoria por ID e fechar os limites de acesso no serviço.
3. Entregar P1 com as duas capturas abertas pelo agente e a correção apoiada pela primeira imagem.
4. Entregar P2 com seleção do documento no Studio, exportação escolhida pelo autor e aplicação no Unity.
5. Registrar evidências e integrar à main após validação.

[Pesquisa](research.md) · [Dados](data-model.md) · [Contrato](contracts/mcp.md) · [Validação](quickstart.md) · [Tasks](tasks.md)
