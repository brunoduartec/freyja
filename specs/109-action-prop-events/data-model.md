# Modelo de dados: Prop e eventos de ação

## Compatibilidade

- **schemaVersion 1**: ação atual da 106, exatamente um segmento. Continua legível, validável, exportável e importável.
- **schemaVersion 2**: sequência ordenada definida pela 107. Continua legível, validável, exportável e importável sem prop/eventos.
- **schemaVersion 3**: sequência v2 com campos explícitos `prop` e `events`. Não reinterpretar documento v1/v2 como v3 nem descartar eventos em leitura/gravação.

O estado implementável desta versão depende da conclusão/aceite da 107, que define segmentos v2 e o relógio sequencial.

## ActionDefinition v3

```json
{
  "schemaVersion": 3,
  "id": "UUID da ação",
  "name": "Usar ferramenta",
  "catalogGenerationId": "geração publicada",
  "rig": { "guid": "...", "localFileId": "...", "signature": "..." },
  "segments": [
    { "id": "UUID segmento", "clip": { "guid": "...", "localFileId": "..." },
    { "id": "UUID segmento", "clip": { "guid": "...", "localFileId": "..." }
  ],
  "prop": {
    "id": "UUID da instância",
    "asset": { "guid": "...", "localFileId": "..." },
    "anchor": { "semanticId": "RightHand", "nodePath": "Rig/Hand.R" },
    "fit": {
      "localPosition": [0, 0, 0],
      "localRotation": [0, 0, 0, 1],
      "localScale": [1, 1, 1],
      "localPivot": [0, 0, 0]
    }
  },
  "events": [
    { "id": "UUID attach", "propInstanceId": "UUID da instância", "type": "attach", "segmentId": "UUID segmento", "localTimeSeconds": 0.4 },
    { "id": "UUID detach", "propInstanceId": "UUID da instância", "type": "detach", "segmentId": "UUID segmento", "localTimeSeconds": 1.2 }
  ],
  "revision": "SHA-256 canônico"
}
```

Exemplo esquemático: valores de identidade precisam resolver no catálogo e nos assets Unity reais; completar campos de segmento v2 conforme [a spec 107](../arquivo/107-action-sequence-authoring/data-model.md).

## Prop e encaixe

- `prop` é `null` quando a ação não contém prop; nesse caso `events` é uma lista vazia.
- A ação contém no máximo uma instância de prop. `id` é UUID estável; mover ou atualizar outros campos não muda a identidade.
- `asset` é identidade do prefab original por GUID e local file ID, ambos strings. `catalogGenerationId` e `rig` são os mesmos usados pelos segmentos.
- `anchor` identifica um osso Humanoid por ID semântico e caminho relativo validado contra a assinatura do rig.
- `fit` usa os valores de encaixe local já conhecidos pelo Studio: posição, quaternion XYZW normalizado, escala positiva e pivot local. Valores são finitos.
- O importador serializa a referência direta do prefab e do anchor no asset Unity. O runtime nunca procura asset por caminho ou chama `AssetDatabase`.

## Evento

- Cada evento tem ID UUID estável, `propInstanceId`, tipo `attach` ou `detach`, `segmentId` e `localTimeSeconds`.
- Esta vertical aceita no máximo um `attach` e um `detach` para o mesmo prop. `attach` ocorre primeiro; a ação termina com o prop desanexado.
- O tempo local está no intervalo fechado `[0, segment.durationSeconds]`. O tempo global é `sum(durations of preceding segments) + localTimeSeconds`.
- Dois eventos da instância não podem ter o mesmo tempo global. No corte, o evento no fim do segmento anterior é ordenado antes do tempo zero do seguinte; combinação conflitante no mesmo instante é inválida.
- Reordenar segmentos preserva IDs e referências de evento. Se um segmento referenciado for removido/substituído, a revisão não pode ser salva até o autor remover ou reancorar explicitamente o evento.
- Os eventos fazem parte da canonicalização/revisão e exportação; eventos em ordem diferente ou tempos diferentes geram outra revisão.

## Estado derivado e execução

- Estado visual inicial é desanexado/oculto. Após `attach` fica anexado/visível até `detach`; depois fica desanexado/oculto.
- O preview deriva o estado de qualquer tempo da sequência sem efeitos no jogo.
- O runtime mantém `executionId`, NPC, cursor de evento, prop instanciado, claim/reserva da atividade e ownership do Animator em estado transitório por execução; nada disso pertence ao `StudioAction` compartilhado.
- Em término normal, cancelamento, falha, cleanup de `schedule_end` ou desativação, remover/ocultar o prop, liberar recursos da ação e restaurar propriedades do Animator. Repetir cleanup é idempotente.
