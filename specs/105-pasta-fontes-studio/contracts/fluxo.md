# Contrato local de seleção de pastas e pivot

## Requisição do seletor

`POST /api/source-folders/select` exige a credencial local atual. Corpo JSON:

```json
{"category":"animations"}
```

`category` aceita apenas `animations` ou `props`. A resposta `202` contém `requestId` e `status: "pending"`. A rota não aceita nem grava um caminho fornecido pelo navegador.

## Consultar resultado

`GET /api/source-folders/select/{requestId}` exige a mesma credencial local. Estados finais:

```json
{"requestId":"<uuid>","status":"selected","folder":{"guid":"<guid>","path":"Assets/Art/Animations"}}
{"requestId":"<uuid>","status":"cancelled"}
{"requestId":"<uuid>","status":"failed","diagnostic":"..."}
```

`pending` inclui `status` sem pasta. Requisições expiradas retornam `expired`. Após `selected`, a interface atualiza o catálogo por `GET /api/source-catalog`.

## Bridge com Unity

O Node grava `requests/{requestId}.json` atomicamente em `Freyja/Library/FreyjaStudioBridge/`. O monitor Unity consome uma requisição por vez no Editor main thread e grava resposta em `responses/{requestId}.json`. Categorias e IDs são validados novamente no consumidor; a pasta escolhida precisa pertencer a `Assets` e ser resolvida pela AssetDatabase. O container recebe apenas bind mount dessa pasta bridge.

## Documento de encaixe

`localPivot` é vetor opcional de três componentes finitos, no espaço local do prop. Ausência significa zero. O serviço rejeita vetores com tamanho incorreto ou valores não finitos. O Unity continua recebendo posição, rotação e escala efetivas existentes; pivot é metadado de edição e não causa mutação do modelo fonte.
