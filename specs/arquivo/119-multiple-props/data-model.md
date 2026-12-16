# Modelo de dados: vários props (schema v7)

## Documento v7

```json
{ "schemaVersion": 7,
  "props": [
    { "id": "uuid-a", "asset": { "guid": "…", "localFileId": "…" },
      "anchor": { "semanticId": "LeftHand", "nodePath": "…" },
      "fit": { "localPosition": [0,0,0], "localRotation": [0,0,0,1], "localScale": [1,1,1], "localPivot": [0,0,0] },
      "source": { "template": "Pegar_balde.tooluse", "revision": "…" } },
    { "id": "uuid-b", "asset": { … }, "anchor": { "semanticId": "RightHand", … }, "fit": { … }, "source": { … } }
  ],
  "events": [
    { "id": "…", "propInstanceId": "uuid-a", "type": "attach", "segmentId": "…", "clipTimeSeconds": 0.0 },
    { "id": "…", "propInstanceId": "uuid-a", "type": "transfer", "segmentId": "…", "clipTimeSeconds": 1.2,
      "toAnchor": { "semanticId": "RightHand", "nodePath": "…" }, "toFit": { … } },
    { "id": "…", "propInstanceId": "uuid-a", "type": "detach", "segmentId": "…", "clipTimeSeconds": 2.0 }
  ] }
```

- `props`: 2 a 3 instâncias com `id` únicos (uma instância continua gravando `prop` em v3–v6). `schemaVersion: 7` só quando há mais de uma instância; remover até restar uma volta a gravar v5/v6 conforme o resto do documento. Eventos em tempo de clip como na v5.
- `source` é informativo (arquivo do template e revisão no momento da cópia); nunca altera a ação sozinho.
- v1–v6 inalterados; um documento v7 com uma só instância é inválido.

## Regras

1. Cada evento referencia uma instância existente; as regras de attach/detach da 109/114 valem **por instância** (attach antes de detach, uma vez por iteração, sem acúmulo).
2. Duas instâncias não podem estar anexadas ao mesmo `anchor` ao mesmo tempo (derivado da linha do tempo).
3. `transfer` exige instância anexada, `toAnchor` mão diferente da atual e compatível com o rig, `toFit` válido; não pode coincidir no mesmo instante com attach/detach da mesma instância; só aceito se a capacidade `transfer` estiver habilitada (`timing-capabilities.json`, mesmo gate da 118).
4. Eventos no mesmo instante: ordem estável `detach` < `transfer` < `attach`, depois `propInstanceId` (texto, ordinal).
5. Até 3 instâncias.

## Estado derivado por instância

`{ attached, anchor, fit, lastEventId }` por `propInstanceId`; o preview mantém mapa instância → objeto; o runtime mantém `Dictionary<string, GameObject>` por `ExecutionId` e a limpeza remove todas (idempotente).
