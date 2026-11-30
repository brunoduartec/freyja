# Contrato proposto · API de ações v1

Usar a mesma origem, autenticação local, limites de corpo e política de diretórios do serviço existente; validar contenção real e symlinks. Prefixo proposto `/api/actions`. Sem exclusão, duplicação, eventos, UI ou MCP específicos nesta entrega. Rotas devem ser implementadas de modo que ações e encaixes não partilhem ETags, arquivos ou locks indevidamente.

| Operação | Semântica |
|---|---|
| `POST /api/actions` | Cria ID novo ou fornecido com precondição de inexistência; retorna 201, documento e ETag. ID duplicado: 409. |
| `GET /api/actions/{id}` | Retorna 200, documento e ETag; desconhecido 404. |
| `PUT /api/actions/{id}` | Exige `If-Match` atual; relê disco e geração dentro de seção crítica; 200 com novo ETag. Ausência de precondição: 428; conflito: 412 com revisão atual. |
| `POST /api/actions/validate` | Valida rascunho e compatibilidade sem gravar; 200 para válido ou 422 com campos e motivo. |
| `GET /api/actions/{id}/export?revision=...` | Revalida catálogo e revisão persistida; retorna o documento exato. Revisão antiga: 409; referência obsoleta: 409. |

Entradas e saídas seguem [modelo](../data-model.md); IDs e referências são strings, números finitos e listas com exatamente um segmento. Operações inválidas não alteram documento, catálogo nem destino. Respostas de erro identificam operação e campo sem vazar caminhos fora das raízes permitidas. O formato final de status deve ser testado e documentado de forma consistente com clientes existentes.

A revisão é SHA-256 do conteúdo canônico sem o campo `revision`: objetos ordenam chaves por ordem ordinal, arrays preservam ordem e strings/valores usam a codificação JSON compacta. Números são codificados por `N` seguido de 16 dígitos hexadecimais minúsculos dos bits IEEE-754 binário64 em ordem big-endian; `-0` é normalizado para `+0`. Essa representação de hash é interna, não altera os números do JSON, e evita divergências entre a formatação decimal de Node e C#.

## Concorrência e falhas

Uma instância escritora por raiz; lock por ID cobre leitura, verificação de revisão, validação e escrita, com arquivo temporário único no mesmo volume e substituição atômica. Detectar edição externa por comparação da revisão derivada de conteúdo antes da gravação; validar integridade do documento lido. Duas escritas em IDs distintos podem progredir; na mesma revisão somente uma vence. Não afirmar proteção contra outros processos escritores simultâneos sem protocolo adicional. Depois de falha ou interrupção, reinício lê documento anterior completo ou o novo completo, nunca parcial.

## Fronteira Unity

O export inclui identidade, revisão e geração. O importador resolve GUID + local file ID em Editor, confere rig, clip e estado do destino, apresenta diff, pede confirmação e aplica atomicamente com rollback. Reimportação da mesma revisão não duplica nem sobrescreve alteração manual sem reconciliação. A projeção contém referência serializada direta; runtime não chama `AssetDatabase`. Erros e versão não suportada não modificam destino.

## Exemplo de rascunho (dados da geração local selecionada)

```json
{
  "schemaVersion": 1,
  "id": "0561ba65-657c-4835-a2b0-dd82efc7eb51",
  "name": "Pegar objeto",
  "catalogGenerationId": "89b4e81a9cf74efca72652905ff2dbc0",
  "rig": {
    "guid": "1c7454b1464f64940a8585f7c956067e",
    "localFileId": "2265145618601765656",
    "signature": "33bbd75698a97580ee67350c67ace831b961aa982280979ee2e41993d41e3b48"
  },
  "segments": [{
    "id": "02a79029-660a-4ac8-9b6d-f85c5cf134af",
    "clip": { "guid": "5e220a3c389264677988ae10c5482184", "localFileId": "2857599376137209812" },
    "durationSeconds": 0.8333333730697632,
    "playback": "once",
    "speed": 1
  }]
}
```

A resposta de criação inclui `revision`; o valor efetivo deriva do conteúdo canônico e não é inventado aqui. Geração, rig e clip são exemplos da publicação local e devem ser revalidados; catálogo de teste isolado tem seus próprios valores. Exemplos inválidos: `localFileId` numérico (risco de precisão), duas entradas em `segments`, `speed: 0`, `schemaVersion: 2` ou um GUID de clip inexistente. Nenhum pode gerar escrita.
