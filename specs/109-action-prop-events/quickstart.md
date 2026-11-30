# Quickstart de validação: Prop e eventos na ação

Este roteiro é para a implementação futura e não foi executado nesta fase de planejamento.

## Pré-requisitos

- 106/action foundation e 08.2/107 sequencial implementadas, aceitas e disponíveis na branch de integração.
- Branch 108 integrada após concluir T019/T020 ou seu relatório registrar explicitamente o aceite/bloqueio. Catálogo deve expor ao menos um prop pronto, com referência original válida.
- Unity 6000.3.25f1, projeto compilável, Editor em Edit Mode e cena de fixture isolada. Não usar `Ilha_Principal` como fixture.

## 1. Contrato, persistência e conflitos

Na pasta `Tools/FreyjaStudioProof`, executar `npm test` e subir o serviço conforme [README](../../../Tools/FreyjaStudioProof/README.md).

Criar v3 sem prop e v3 com um prop/attach/detach; salvar, reabrir e reiniciar o serviço. Comparar IDs, âncoras, ordem e revisão. Repetir com dois props, ID duplicado, segmento inexistente, tempo fora da duração, detach antes de attach, colisão global de fronteira, prop obsoleto/incompatível e `If-Match` antigo. Esperado: erro acionável e última revisão válida intacta. Repetir leitura/exportação v1 e v2.

## 2. Preview e busca

Na página existente, reproduzir a ação e buscar para início, antes/no/depois do attach, antes/no/depois do detach, fronteira e fim. Fazer seeks em ordem inversa e retornar aos mesmos instantes.

Esperado: estado visual igual no mesmo instante, evento não duplica prop e seek não executa física ou efeito de gameplay. Uma ação sem prop mantém o preview da 08.2.

## 3. Importação e ciclo no Unity

Importar a ação no destino temporário; confirmar GUID/local file ID do prefab, rig, anchor, evento e ajuste local. Reimportar a mesma revisão e confirmar idempotência.

Em Play Mode, executar attach/detach; forçar um frame que cruza ambos, conclusão normal, `schedule_end`, cancelamento antes/depois de attach, falha e desativação. Rodar duas instâncias simultâneas e a atividade legada de prop/reserva.

Esperado: somente a execução dona altera seu prop; nenhum prop, claim, grafo ou root motion fica preso. Confirmar que a atividade usa o mesmo relógio sem nova etapa de agenda.

## 4. Player e evidência

Construir Player com a fixture que referencia os assets originais e confirmar resolução sem `AssetDatabase` em runtime. Registrar revisão, IDs, geração, resultados da API/preview, Console, Edit Mode/Play Mode, build, cena de teste e limitações em `report.md`.

Não executar este roteiro até aprovação da implementação e liberação dos gates anteriores.
