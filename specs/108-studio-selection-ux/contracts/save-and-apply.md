# Contrato: salvar e aplicar encaixe no Unity

## Navegador e serviço local

- Uma ação do usuário salva a revisão por `POST` ou `PUT` e, somente após receber a revisão persistida, chama a operação autenticada de aplicação para o mesmo `documentId`, `revision` e `sampleId`. Falha dessa segunda etapa não reverte nem faz o Save parecer falho.
- A operação de aplicação retorna request ID/status inicial para polling; `GET` por request ID consulta a resposta terminal no bridge.
- A solicitação de aplicação não aceita caminhos, destino arbitrário, transforms nem IDs de asset do browser; o serviço relê o documento salvo e grava no bridge apenas identidade da definição/revisão/amostra e timestamp.
- `GET` por request ID consulta a resposta correspondente. A autenticação usa `STUDIO_AGENT_TOKEN` já existente.
- Estados observáveis: `saved`, `pending`, `applied`, `conflict`, `failed` e `expired`. Uma resposta de outra revisão não substitui o status atual.
- Retry da mesma revisão é permitido e idempotente; a UI não cria um novo documento quando a operação é apenas retry de aplicação.

## Bridge e Unity Editor

- Requests/responses JSON são atômicos e ficam no bridge existente; nenhuma montagem de `Assets` é adicionada ao container.
- Unity resolve o documento dentro de `Assets/_Project/Studio/Attachments/`, valida UUID e revisão atual, e valida o destino pela amostra (`collect_water` ou `fish`).
- Aplicação requer Edit Mode, cena principal aberta e sem alterações pendentes, binding `world_ivo` único, personagem/rig/mão compatíveis, e a mesma validação de manifesto, hash e identidade usada pelo importer atual.
- Se a revisão já está aplicada com o mesmo estado, retornar `applied` sem alterar a cena.
- Se o estado local difere da revisão previamente aplicada, retornar `conflict` junto com estado/revisão/hash atual e proposto sem modificar o binding.
- Para resolver conflito, o browser solicita `replace` ou `keep` referenciando request, revisão e hash atual. Unity relê e revalida o hash antes de aplicar. `keep` mantém o estado local e deixa a revisão salva como não aplicada.
- O Unity aplica por Undo, valida os valores serializados, salva a cena e só então publica `applied`.
- Erro, Play Mode, cena suja, destino ausente, incompatibilidade ou timeout produz diagnóstico terminal e preserva o documento salvo e estado anterior do destino.

## Estados de interface

- `Salvo`: documento persistido; ainda não indica aplicação.
- `Aplicando`: Editor processando a mesma revisão.
- `Aplicado`: confirmação do Editor inclui a revisão e destino (`world_ivo` e atividade).
- `Conflito`: opções explícitas para manter o Unity ou substituir pela revisão do Studio; cancelar não altera o destino.
- `Falhou/expirou`: explicar motivo, manter a revisão salva e oferecer retry/correção possível.
