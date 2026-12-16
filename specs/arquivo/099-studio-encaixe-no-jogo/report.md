# Relatório de implementação · Freyja Studio R2

**Data:** 28/11/2026\
**Branch:** `main`\
**Estado:** entrega implementada e validada; tarefas T001–T015 concluídas.

## O que foi entregue

- O manifesto exporta as mãos direita e esquerda de Ivo, com `semanticId` e caminho do osso. O editor oferece seleção de mão, gizmos locais Move/Rotate/Scale e campos numéricos sincronizados. O encaixe mantém a mão escolhida junto do TRS, revisão e referências Unity; o serviço usa ETag para impedir que uma gravação vencida sobrescreva outra.
- O importador do Unity exige selecionar um binding de Ivo na cena principal. Ele valida geração, assets, rig, Avatar, mão, caminho e transformação; mostra o diff do prefab, mão e TRS; registra revisão/hash aplicados; detecta estado local divergente; e oferece Undo. Falha de verificação durante a gravação reverte os valores.
- O `collect_water` usa configuração própria para mão, prefab e TRS do balde. O binding genérico de props usado pela pesca continua separado. A cena [Ilha_Principal.unity](../../../Freyja/Assets/_Project/Scenes/Ilha_Principal.unity) foi salva com o balde atual na mão direita: posição `(0, -0.0007, 0)`, rotação `(270, 0, 0)`, escala `(0.015, 0.015, 0.015)` e revisão `eacd329f-dc40-4871-94ee-f4c4d5e569b8`.

## Verificações

| Verificação | Resultado |
|---|---|
| Unity Edit Mode, `StudioProofAttachmentImporterTests` | **5/5 passaram**: mão ausente no manifesto, transformação inválida, rig/Avatar incompatível, idempotência da revisão e rollback após falha forçada. Executado no Editor conectado pela Unity CLI. |
| Testes locais do viewer/serviço (`npm test`, em `Tools/FreyjaStudioProof`) | **2 testes passaram**, cobrindo conversão Unity/preview, persistência, revisão e conflito ETag. |
| `Tools/NpcScheduleSimulator` (`dotnet run -- --test`) | **183 assertions passaram**, incluindo coleta com balde na esquerda e pesca ainda na mão genérica direita. |
| Recompilação pelo Unity Editor | Concluída; `compilationFailed=false`, sem erros de compilação. |
| Viewer no navegador | Conferidas as duas mãos e as três ferramentas do gizmo. O ciclo de salvar, reiniciar o serviço e reabrir restaurou mão e TRS. |
| Play Mode: `collect_water`, mão direita | Ciclo completo: equipar, coletar, transportar e desequipar. |
| Play Mode: `collect_water`, mão esquerda | Ciclo completo; o balde foi parentado a `mixamorig:LeftHand` com TRS configurado. Cancelar e desativar Ivo durante a atividade desativou o prop e liberou a reserva (`ReservationCount=0`). |
| Play Mode: pesca de Ivo | A vara permaneceu em `mixamorig:RightHand` com a configuração genérica anterior; `fish_begin` e `fish_loop` foram executados. Cancelamento limpou prop e reserva. |
| Importação da cena | A revisão repetida foi reconhecida sem mudanças. Undo/Redo restaurou e reaplicou prefab, mão, TRS e revisão. A cena permaneceu salva e limpa após reabertura. |

## Limitações e observações

- Os testes Edit Mode usam fixtures com as identidades atuais dos assets Ivo e balde. O assembly de teste usa reflexão porque os scripts de produção pertencem aos assemblies pré-definidos do projeto; não foi preciso migrar código de runtime ou editor para novos assemblies.
- A primeira tentativa do roteiro de pesca expirou enquanto Ivo tentava alcançar o píer. Reposicionei o ator numa aproximação navegável e repeti o fluxo; a segunda execução alcançou `fish_begin` e `fish_loop` e confirmou a mão/TRS da vara.
- O Console ainda contém mensagens de rejeição geradas de propósito ao validar destinos/documentos inválidos e o timeout da primeira tentativa. São diagnósticos esperados desses testes manuais; a recompilação e a suíte Edit Mode finais passaram.
- A suíte confirma o fluxo da pesca até o loop e sua limpeza por cancelamento; não simula a espera completa por captura de peixe.

## Integração

A implementação partiu da `main` local e foi registrada na branch `codex/studio-r2-finalizacao` para integração à `main`. Os dados gerados de preview e o documento de autoria ficam no disco local. Os testes usam fixtures versionadas.
