# Tarefas: Freyja Studio R2 · Aplicar o encaixe de Ivo

**Base** `main` com a atividade 097 e os arquivos integrados da prova 098.\
**Entrada** spec.md, plan.md, research.md, data-model.md e contracts/attachment-api.md.
**Estado** T001–T015 concluídas; resultados em [report.md](report.md).

## Fase 1 · Fundamentos do contrato e da amostra

- [x] T001 [P] [US1] Atualizar `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofExporter.cs` para publicar RightHand e LeftHand resolvidas pelo Avatar Humanoid no manifesto da amostra.
- [x] T002 [US1] Atualizar `Tools/FreyjaStudioProof/server.mjs` e `Tools/FreyjaStudioProof/data/attachment.json` para validar e persistir semanticId e nodePath da mão selecionada, mantendo ETag e referências Unity atuais. Rejeitar mãos ausentes no manifesto.
- [x] T003 [P] [US1] Acrescentar validações de schema, conflito de revisão e par mão/caminho nos testes existentes em `Tools/NpcScheduleSimulator/Tests.cs` ou em teste de contrato local da ferramenta.

## Fase 2 · US1 — Escolher mão, transformar e salvar

**Aceite independente** O autor alterna as duas mãos e ajusta posição, rotação e escala, vê cada mudança no personagem animado e reabre a mesma mão e valores salvos.

- [x] T004 [US1] Atualizar `Tools/FreyjaStudioProof/index.html`, `app.js` e `styles.css` para mostrar as mãos disponíveis, incluir gizmo de mover/girar/escalar e atualizar o attachment e os campos numéricos no mesmo osso escolhido.
- [x] T005 [US1] Atualizar `Tools/FreyjaStudioProof/app.js` e `server.mjs` para salvar e recarregar a mão junto do TRS e rejeitar gravações com ETag vencido sem sobrescrever a revisão corrente.
- [x] T006 [US1] Arrastar cada modo do gizmo nas duas mãos, conferir sincronização dos campos, salvar e reabrir após reiniciar o serviço; registrar o resultado em `specs/099-studio-encaixe-no-jogo/report.md`.

## Fase 3 · US2 — Revisar, aplicar e desfazer no Unity

**Aceite independente** Uma revisão válida é mostrada antes da aplicação, atualiza apenas a configuração de `collect_water`, é idempotente e Undo restaura valores e mão anteriores.

- [x] T007 [US2] Separar a mão do balde da mão genérica em `Freyja/Assets/_Project/Scripts/NpcScheduling/Unity/NpcUnityActivityPorts.cs`; acrescentar a revisão aplicada e consumir mão/TRS específicos apenas em `collect_water`.
- [x] T008 [US2] Implementar `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofAttachmentImporter.cs` com validação completa, destino explícito selecionado no Editor, diff de prefab/mão/TRS, idempotência, Undo e rollback em falha.
- [x] T009 [US2] Acrescentar testes Edit Mode para mão inexistente, transformação inválida, Avatar incompatível, revisão já aplicada e reversão do importador em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/`.
- [x] T010 [US2] Importar uma alteração conhecida no componente da cena `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`; conferir a revisão e os valores persistidos após fechar e reabrir a cena.

## Fase 4 · US3 — Confirmar no jogo e preservar a pesca

**Aceite independente** A coleta usa o balde na mão escolhida, limpa prop e reserva, e o fluxo de pesca continua usando sua configuração atual.

- [x] T011 [US3] Atualizar `Tools/NpcScheduleSimulator/ExecutionTests.cs` para cobrir mão por configuração da coleta e confirmar que o fluxo de fishing continua usando o binding existente.
- [x] T012 [US3] Em Play Mode, executar `collect_water` uma vez em cada mão e verificar equipar, coleta, transporte e desequipar. Repetir cancelando e desativando/destruindo o NPC para verificar cleanup.
- [x] T013 [US3] Em Play Mode, executar a pesca de Ivo e confirmar que mão, posição, rotação e escala da vara permanecem iguais à configuração anterior.

## Fase 5 · Fechamento

- [x] T014 Rodar compilação/Console Unity e os testes determinísticos afetados; registrar resultados reais, limitações e caminhos da cena e dados em `specs/099-studio-encaixe-no-jogo/report.md`.
- [x] T015 Revisar `specs/099-studio-encaixe-no-jogo/plan.md`, contratos e resultados contra a spec; corrigir discrepâncias e registrar a integração já concluída na `main`.

## Dependências

`T001 → T002 → T004/T005 → T006`. T003 pode ser concluída junto a T002. `T007 → T008 → T009 → T010 → T012/T013`. T011 pode ser executada em paralelo a T009. T014 depende de todas as fases de aceite. T015 fecha a documentação.

## Estratégia

Completar primeiro o contrato de mão e o ciclo salvar/reabrir. Em seguida, importar a mesma definição ao binding Unity e fechar com Play Mode e regressão da pesca. A atividade 097 tem tarefas antigas não marcadas como concluídas. Validar apenas os casos exigidos pela spec 099 e registrar diferenças herdadas sem alterar entregas alheias.
