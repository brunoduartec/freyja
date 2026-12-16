# Modelo de dados · Freyja Studio R2

## Definição de encaixe

Documento JSON local identificado por `id`, `schemaVersion` e `revision`.

| Campo | Tipo | Regra |
|---|---|---|
| `generationId` | string | Corresponde ao manifesto ativo |
| `character` | GUID e file ID em strings | Correspondem ao prefab e Avatar |
| `clip` | GUID, file ID e identificador em strings | Clip da amostra |
| `prop` | GUID, file ID e ID estável | Corresponde ao balde |
| `bone.semanticId` | enum `RightHand` ou `LeftHand` | Mão selecionável disponível no manifesto |
| `bone.nodePath` | string | Caminho exato da mão no rig exportado |
| `localPosition` | três números finitos | Coordenadas locais da mão |
| `localRotation` | quaternion XYZW | Finito, não nulo, normalizado pelo serviço |
| `localScale` | três números finitos positivos | Coordenadas locais da mão |

O serviço rejeita combinações sem par mão/caminho no manifesto. A revisão muda após gravação bem-sucedida. Um ETag identifica a revisão que o cliente leu.

## Vínculo aplicado no Unity

Uma configuração do componente de execução identifica atividade, prefab, mão, TRS e revisão aplicada. Para `collect_water`, o prefab, a mão e o TRS do balde são independentes da mão e do TRS dos props genéricos. A aplicação aponta para o prefab exato resolvido pelo manifesto e é válida somente quando o NPC, Avatar Humanoid e mão correspondem. O fluxo do Editor registra um Undo para reverter prefab, mão e TRS.

## Estados

`rascunho → salvo → validado → pré-visualizado → aplicado`

Gravação concorrente leva a `conflito`. Referência inválida leva a `rejeitado` antes da aplicação. Erro ao aplicar restaura o estado anterior.
