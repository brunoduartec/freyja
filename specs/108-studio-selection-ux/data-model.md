# Modelo de dados: biblioteca e aplicação no Unity

## Asset de projeto

- **Identidade**: GUID + local file ID preservados durante moves.
- **Categoria de produção**: personagem, animação, prop de gameplay, template de ambiente, material, textura ou suporte compartilhado.
- **Origem**: pasta/caminho visível; asset de terceiro conserva a pasta do fornecedor.
- **Compatibilidade**: rig/personagem aplicável quando o item é uma animação.
- **Invariante**: a categoria não é inferida só do nome; templates e materiais não são candidatos a props de mão.

## Configuração de pastas

- **Fonte de animações / props**: identidade e caminho da pasta Unity usada para descoberta.
- **Saída do catálogo de animações / props**: pasta Unity separada por categoria, por padrão `Assets/_Project/Studio/Prepared/Animations/` e `Props/`.
- **Diagnóstico**: pasta ausente, inválida, ampla demais ou sem recursos.
- **Invariante**: fontes e saídas precisam estar sob `Assets`; a interface mostra origem e saída separadamente. Conteúdo de terceiros pode ser fonte sem ser movido.

## Recurso preparado

- **Identidade e tipo**: identidade Unity estável e categoria `animation` ou `prop`.
- **Dados comuns**: nome, caminho original, status, diagnóstico e identidade da geração.
- **Animação**: perfil do personagem, assinatura do rig, duração, loop, ossos e caminho para GLB da prévia.
- **Prop**: dimensões, escala de preparação, baseline e caminho para GLB da prévia.
- **Estados**: `not-prepared`, `pending`, `ready` ou `failed`.
- **Invariante**: somente item pronto entra na prévia. Falha mantém metadados/preview anterior válido quando disponível.

## Catálogo de saída por categoria

- **Tipo**: índice JSON de animações ou de props preparados.
- **Conteúdo**: geração, categoria, itens selecionados/prontos, origem, identidade, compatibilidade e referência à prévia do Studio.
- **Destino**: pasta de saída configurada daquela categoria.
- **Invariante**: publicar atomicamente; uma saída não contém item da outra categoria; erro não remove a última versão válida.

## Definição de encaixe

- **Identidade**: UUID imutável e revisão.
- **Referências**: personagem, animação, prop, rig e mão (`RightHand`/`LeftHand`).
- **Transformação**: posição, rotação, escala e pivot local da mão.
- **Amostra**: `collect_water` ou `fish`.
- **Persistência**: JSON versionável em `Assets/_Project/Studio/Attachments/<uuid>.json`.
- **Invariante**: salvar valida as referências contra o manifesto/generation antes de gravar por rename atômico; IDs Unity continuam strings.

## Pedido de aplicação

- **Identidade**: UUID do pedido, ID do documento e revisão exata salva.
- **Destino**: amostra/atividade e binding de `world_ivo`; não recebe caminho arbitrário.
- **Estados**: `pending`, `applied`, `already-applied`, `conflict`, `failed` ou `expired`.
- **Resultado**: revisão, destino, diagnóstico e, no conflito, estado atual do binding para comparação.
- **Invariantes**: uma revisão antiga não atualiza o status de revisão nova; conflito não modifica o binding até escolha explícita; o mesmo request/revision é idempotente.

## Estado de conexão e aplicação

- **Connection**: Editor disponível, Edit Mode, cena correta e sem alterações pendentes que seriam salvas incidentalmente.
- **Apply status**: `saved`, `pending`, `applied`, `conflict`, `failed` ou `expired`.
- **Invariante de interface**: mostrar `applied` somente após confirmação do Editor para o mesmo document ID, revision e destination.
