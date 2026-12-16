# Contrato da API de ações — v1 e v2

## Compatibilidade de versão

- A raiz `/api/actions` e autenticação local continuam iguais à feature 106.
- `schemaVersion: 1` continua representando exatamente um segmento.
- `schemaVersion: 2` representa uma lista ordenada de um a três segmentos. A resposta e o export conservam essa versão.
- A validação de um documento v2 verifica **todos** os segmentos e todos os IDs; não valida apenas o primeiro item.
- A interface do Freyja Studio usa esses mesmos contratos, validação e revisões. Não persiste uma sequência paralela no navegador.

## Operações

| Operação | Comportamento v1/v2 |
|---|---|
| `POST /api/actions` | Cria ação com ID novo/fornecido se ausente. Valida shape, geração, rig e todos os clips antes da gravação. Sucesso `201`, documento e `ETag`; ID repetido `409`; documento/fonte inválidos `422`. |
| `POST /api/actions/validate` | Valida sem gravar; sucesso `200 { "valid": true }`; erro `422` com campo e motivo. |
| `GET /api/actions/{id}` | Retorna documento integral e ETag atual; ausente `404`. |
| `PUT /api/actions/{id}` | Exige `If-Match` com ETag atual. A ordem completa é gravada atomicamente após validar todos os segmentos. Sem precondição `428`; revisão antiga `412` e documento/revisão atual no diagnóstico. |
| `GET /api/actions/{id}/export?revision={revision}` | Exporta somente a revisão atual e só se todos os assets do catálogo continuam compatíveis. Revisão/fonte obsoleta `409`. |
| `GET /api/source-catalog` | A lista da página usa o catálogo já publicado. A UI só permite adicionar itens `animation` `ready`; filtra rig/generation em relação à ação em edição. |

Operações com erro não alteram a última revisão salva. Uma atualização reordena IDs persistentes existentes, remove IDs excluídos e requer IDs únicos para novos segmentos. Se o mesmo ID reaparecer associado a outro clip, rejeitar como identidade alterada; criar outro ID para a nova origem. Reordenar ou adicionar/remover segmentos gera nova revisão.

## Validação v2

O documento possui `schemaVersion`, `id`, `name`, `catalogGenerationId`, `rig`, `segments` e `revision` com os mesmos tipos-base da v1. `segments.length` é 1–3. Cada segmento possui `id`, identidade composta do `clip`, `durationSeconds`, `playback: "once"` e `speed: 1`. IDs precisam ser UUID e únicos; referências GUID/localFileId são strings. Duração deve ser finita, positiva e igual à entrada correspondente do catálogo. Todos os clips devem estar prontos, sem loop, na mesma geração e rig/fingerprint da ação.

Revisão é o SHA-256 da serialização canônica sem `revision`, com a mesma codificação determinística da 106. A ordem do array participa do hash. ETag é a revisão entre aspas. A ordem ou uma única referência/duração alterada invalida ETag anterior.

## Erros e contenção

Manter os erros e o esquema JSON da API de ações v1: status, `field` e mensagem acionável. Não expor caminhos locais fora da raiz de previews ou de autoria. A lista de origem deve vir da geração publicada; caminho, nome ou índice de GLB não substituem GUID/localFileId.

Persistência segue a regra já documentada na 106: uma instância escritora por raiz, seção crítica por ID, conteúdo canônico, temporário único no mesmo volume e substituição atômica. Detectar alterações externas anteriores à validação final; não alegar proteção contra processos externos não cooperantes sem protocolo adicional.

## Exemplos de payload

Documento de sequência (valores ilustrativos; IDs e referências devem existir no catálogo em uso):

```json
{
  "schemaVersion": 2,
  "id": "<uuid-da-acao>",
  "name": "Pegar e guardar objeto",
  "catalogGenerationId": "<geracao-hexadecimal-32>",
  "rig": {
    "guid": "<guid-hexadecimal-32>",
    "localFileId": "<id-decimal-como-string>",
    "signature": "<fingerprint-hexadecimal-64>"
  },
  "segments": [
    {
      "id": "<uuid-segmento-1>",
      "clip": { "guid": "<guid-clip-1>", "localFileId": "<id-clip-1>" },
      "durationSeconds": 0.8,
      "playback": "once",
      "speed": 1
    },
    {
      "id": "<uuid-segmento-2>",
      "clip": { "guid": "<guid-clip-2>", "localFileId": "<id-clip-2>" },
      "durationSeconds": 1.1,
      "playback": "once",
      "speed": 1
    },
    {
      "id": "<uuid-segmento-3>",
      "clip": { "guid": "<guid-clip-3>", "localFileId": "<id-clip-3>" },
      "durationSeconds": 0.9,
      "playback": "once",
      "speed": 1
    }
  ]
}
```

Este exemplo não pode ser enviado diretamente: substitua todos os marcadores, escolha referências da geração publicada e obtenha a revisão retornada ao salvar.
