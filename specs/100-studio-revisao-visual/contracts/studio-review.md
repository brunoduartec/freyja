# Contrato local · Revisão, confirmação e captura

## Revisão de documento

- `GET /api/document` retorna o documento válido com `ETag` e `Cache-Control: no-store`. Aceita `If-None-Match` para responder `304` quando a representação não mudou.
- `PUT /api/document` mantém a criação com `If-None-Match: *` e alteração com `If-Match`. Um ETag vencido retorna `409` e a versão atual sem substituir o rascunho local do browser.
- A UI compara mão e transformação por campo. Para manter o rascunho, uma nova base exige confirmação explícita e a gravação subsequente usa o ETag que a originou.

## Confirmação observada do Unity

- `GET /api/unity-application` retorna o snapshot local do Editor, seu horário de observação, identidade do destino, nome da cena, id/revisão/geração comparados, estado de disco da cena, estado de verificação e motivo de indisponibilidade. A resposta usa `Cache-Control: no-store`.
- O snapshot é válido por até 5 s. Ausência, erro, expiração ou revisão diferente significam `unavailable` ou `not_applied`. Nunca mostram o selo aplicado.
- O Unity Editor grava `Tools/FreyjaStudioProof/data/unity-application-status.json` com escrita atômica. A rota não recebe comandos ou caminhos de saída.
- O selo só corresponde quando GlobalObjectId, binding `world_ivo/collect_water`, revisão/geração/id do documento e hash do estado aplicado coincidem.

## Captura local

- A solicitação ao serviço fornece um snapshot completo do documento, sua origem (`saved` ou `draft`), geração, clip, tempo em segundos, preset (`detail` ou `context`) e dimensões entre 320 × 320 e 1920 × 1080, até 2 megapixels.
- Para `saved`, o servidor relê o documento e exige que id/revisão/geração confiram. Para `draft`, valida todos os campos e confirma o snapshot contra o manifesto atual.
- O renderer da prévia gera o PNG na dimensão pedida e envia PNG mais metadados para `POST /api/captures`. O serviço verifica assinatura PNG, payload até 8 MiB, referências de revisão/geração e grava sob `previews/captures/`.
- A resposta identifica o id da captura, SHA-256, origem, id/revisão ou hash do rascunho, geração, clip, instante, preset de câmera, dimensões e horário. O PNG e o sidecar ficam recuperáveis pela rota de preview existente em `GET /api/preview/captures/<id>.png` e `GET /api/preview/captures/<id>.json`. O cliente não fornece caminho de destino.
- Falha de validação, contexto WebGL, arquivo excessivo, documento alterado ou geração trocada retorna erro específico e não registra captura como bem-sucedida.
