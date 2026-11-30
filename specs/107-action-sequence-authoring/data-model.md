# Modelo de dados — Sequência simples de ações

## ActionDefinition v1 (compatibilidade)

O contrato da 106 permanece válido: `schemaVersion: 1`, `id`, `name`, `revision`, `catalogGenerationId`, `rig` e exatamente um `segment`. Clientes podem continuar lendo, validando, exportando e importando esse formato. A v1 não passa a aceitar múltiplos segmentos.

## ActionDefinition v2

```json
{
  "schemaVersion": 2,
  "id": "UUID da ação",
  "name": "Nome apresentado ao autor",
  "catalogGenerationId": "geração validada do catálogo",
  "rig": {
    "guid": "GUID Unity em hexadecimal minúsculo",
    "localFileId": "ID Unity decimal em string",
    "signature": "fingerprint da hierarquia compatível"
  },
  "segments": [
    {
      "id": "UUID estável do segmento",
      "clip": { "guid": "...", "localFileId": "..." },
      "durationSeconds": 1.25,
      "playback": "once",
      "speed": 1
    }
  ],
  "revision": "SHA-256 do conteúdo canônico sem este campo"
}
```

### ActionDefinition v2 — regras

- `segments` contém de um a três itens; a ordem do array é a ordem de playback.
- `id` da ação e `id` de cada segmento são UUIDs. IDs de segmento são únicos e permanecem com o clip ao reordenar.
- `guid` e `localFileId` identificam o asset/subasset Unity original; ambos permanecem strings para preservar a faixa completa do ID.
- Todos os clips devem estar prontos na mesma geração do catálogo, apontar para o mesmo rig e ter duração compatível com essa fonte. Clips em loop não são aceitos nesta etapa.
- Cada segmento toca o clip integral, uma vez, a velocidade 1, sem trim, overlap ou crossfade.
- Referências de clip podem repetir apenas em segmentos com IDs próprios; uma repetição não reutiliza o ID de outro segmento.
- Mudança da ordem, referência, duração, nome, geração ou lista altera a revisão. Objetos usam a mesma canonicalização e hash da API da 106; a ordem dos arrays não é normalizada.
- Versão desconhecida, campos extras, lista vazia/maior que três, IDs duplicados, valores numéricos não finitos, duração inválida, rig diferente ou referência de catálogo obsoleta são rejeitados.

## Relógio da sequência

`totalDuration = sum(segment.durationSeconds)`. Cada segmento ocupa o intervalo acumulado do anterior ao seu fim. Instantes dentro de um intervalo mapeiam para aquele segmento e `localTime = absoluteTime - segmentStart`. Um tempo exatamente igual a uma fronteira escolhe o segmento seguinte em `localTime = 0`. O instante `absoluteTime == totalDuration` escolhe o último segmento em seu final. Playback em loop e velocidade variável não são definidos.

O índice do segmento corrente, relógio absoluto, tempo local, estado de pausa e handle do grafo são transitórios por instância de preview/execução. Não são gravados na definição nem partilhados entre NPCs.

## Projeção importada no Unity

Uma ação importada contém ação/revisão/generation/rig e uma coleção ordenada com o ID, GUID, local file ID, duração e referência direta `AnimationClip` de cada segmento. A importação v1 continua produzindo uma ação efetiva de um segmento e assets v1 já serializados mantêm fallback para o campo legado. A v2 usa sua lista serializada como fonte de verdade. O runtime não resolve GUID nem usa `AssetDatabase`.

## Execução por NPC

Estado transitório isolado por `NpcId` e `ExecutionId`: estado da operação, segmento corrente, elapsed e recursos de playback. A operação conserva uma única identidade desde o primeiro clip até conclusão/cancelamento/falha. Conclusão, cancelamento repetido e desativação liberam os recursos e restauram controle de Animator. Agenda, reservas, movimentação e outros efeitos continuam sob as portas já existentes do jogo.
