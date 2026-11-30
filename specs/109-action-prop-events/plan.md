# Implementation Plan: Prop e eventos na ação

**Branch**: `109-action-prop-events` | **Date**: 2026-11-30 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification in `specs/109-action-prop-events/spec.md`.

## Summary

Estender a ação sequencial do Action Composer com uma instância de prop e um par de eventos `attach`/`detach` ancorados a segmentos. A UI, o cliente programático, o preview e o Unity consomem a mesma definição revisável. Preview deriva o estado visual diretamente do tempo da sequência; Unity dispara os eventos dentro da operação por NPC existente, mantém a reserva sob a atividade do jogo e limpa prop/Animator em todo terminal. Não será criado scheduler ou relógio paralelo.

## Technical Context

**Language/Version**: Node.js ESM no serviço local; JavaScript ES modules e Three.js na página; C# em Unity 6000.3.25f1.

**Primary Dependencies**: Componentes instalados: Node built-ins, Three.js 0.181.2, Newtonsoft.Json e Unity Playables/Editor. Nenhuma dependência nova prevista.

**Storage**: Documento JSON de ação versionado na raiz de autoria já existente; `StudioAction` serializado como asset com referências diretas ao prefab do prop, rig e clips; propriedade transitória e instância visual do prop ficam por execução/NPC.

**Testing**: `node --test` para contrato, revisão e reconstrução temporal; Unity Edit Mode para validação/importação/refe­rências; Play Mode para entrega de eventos, fronteiras, reserva, limpeza e regressão; build Player para referências diretas. Verificação visual no preview existente.

**Target Platform**: Página local do Freyja Studio e Unity Editor/Player do projeto, Built-in Render Pipeline. Usar fixtures isoladas; não alterar `Ilha_Principal` para testes.

**Project Type**: Serviço local/API-first e página web existente, integrados ao Editor e ao runtime Unity.

**Performance Goals**: Disparar todo evento cruzado no primeiro tick que atravessa o instante âncora, em ordem estável, sem duplicação. Seek repetido deve reconstruir o mesmo estado visual independentemente do histórico.

**Constraints**: Exige sequência ordenada 08.2 concluída/aceita. No máximo um prop, um attach e um detach; eventos usam tempo local do segmento. A agenda continua autoridade de duração e encerramento normal. Interrupção é imediata. Sem física, drop no mundo, múltiplos ciclos, múltiplos props, fase configurável ou segunda agenda.

**Scale/Scope**: Uma instância de prop por definição e por execução; nenhum estado mutável é gravado no asset compartilhado. Reutilizar API, página, catálogo, editor de encaixe, importador, atividade e animação já existentes.

## Constitution Check

| Princípio | Decisão e verificação |
|---|---|
| GDD como fonte de decisões do jogo; spec verificável | A spec mantém a capacidade como proposta delimitada; efeitos de gameplay não são inferidos do preview. Casos de uso e critérios estão explícitos. |
| Unity como ambiente de implementação/teste | Referências resolvidas no Editor e executadas no Play Mode/Player; fixtures fora da cena principal. |
| Autoria humana e de agentes; arquitetura API-first | A API/documento v3 é a fronteira compartilhada. UI e cliente programático usam a mesma validação, revisão e erros. |
| Simplicidade operacional e reutilização | Sem novo serviço, scheduler, framework ou pacote. Eventos são apenas attach/detach sobre uma instância; sem lógica específica de história no contrato. |
| Evidência retomável e preservação | Gates registram provas do pré-requisito 08.2, referências, Play Mode, Player e atividades legadas. A cena principal e assets-fonte não são fixtures. |

**Gate**: aprovado sob a dependência bloqueante de 08.2 e dos aceites finais da 108 indicados em [research.md](research.md). Não iniciar implementação enquanto os gates estiverem abertos.

## Architecture Decisions

1. **Versão de contrato explícita**: a API atual aceita schema v1 com um segmento; 107 propõe v2 com sequência. 109 adiciona `schemaVersion: 3` para prop e eventos, preserva leitura/validação/exportação de v1 e v2 e rejeita campos desconhecidos. Não ampliar silenciosamente o significado de v2.
2. **Prop autocontido e estável**: v3 guarda ID estável da instância, GUID/local file ID do asset original, identidade do rig, âncora Humanoid/path e ajuste local de encaixe. Reutiliza controles e regras do editor de attachments existente, mas a ação mantém seu snapshot de encaixe/referências revisável sem depender de outro documento mutável.
3. **Eventos vinculados à sequência**: cada evento guarda ID estável, `propInstanceId`, tipo `attach`/`detach`, `segmentId` e segundos locais. Para o incremento mínimo há no máximo um de cada; `attach` precede `detach`. Eventos de um prop com o mesmo tempo global são inválidos. Na fronteira, evento do fim do segmento anterior ordena-se antes de um evento no zero do próximo segmento; o conflito da mesma instância/instante é rejeitado.
4. **Preview sem histórico**: ao reproduzir, calcular estado quando eventos são cruzados; em seek, reconstruir o estado a partir do início da sequência até o tempo pedido. `attach` mostra o prop no anchor configurado; `detach` o oculta. Nenhum dos dois executa física, reserva ou efeito de jogo.
5. **Uma operação e um dono por NPC**: o relógio sequencial e identidade de execução da 107 continuam no `NpcAnimatorBindings`. A porta de atividade continua dona da reserva e do prop visual por `ExecutionId`; o runtime encaminha eventos para essa porta. Não adicionar scheduler, registry ou loop de atualização paralelo.
6. **Semântica de término**: término normal conclui a sequência e a atividade limpa todo prop da execução no caminho já existente de cleanup/`schedule_end`. Cancelamento, falha e desativação limpam imediatamente. Nenhuma saída suave nem prazo de término é persistido.
7. **Gate de integração anterior**: antes do plano ser executado como implementação, aceitar 08.2/107 e concluir os aceites T019/T020 da branch 108, integrando as bases necessárias. Se a sequência 107 não puder ser entregue, reavaliar necessidade de 109, conforme a regra de continuidade do roadmap.

## Project Structure

### Documentation (this feature)

```text
specs/109-action-prop-events/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/action-events-api.md
├── contracts/runtime-event-semantics.md
└── tasks.md
```

### Source Code

```text
Tools/FreyjaStudioProof/
├── server.mjs                              # schema v3, catálogo, ETag/revisão, validação
├── server.test.mjs                         # regressão v1/v2 e contrato v3
├── app.js                                  # editor de prop/eventos e sync/conflict
├── index.html / styles.css                 # controles, lista de eventos e estado visual
├── preview-scene.js                        # estado do prop por play/seek
├── action-sequence-state.js                # relógio/segmento (entregue em 107)
└── action-event-state.js                   # reconstrução pura dos eventos (novo)

Freyja/Assets/_Project/
├── Studio/Actions/StudioAction.cs          # v1/v2 legados e dados serializados v3
├── Editor/FreyjaStudioProof/
│   ├── StudioProofActionImporter.cs        # resolver prefab/anchor/eventos e rollback
│   └── Tests/EditMode/StudioProofActionImporterTests.cs
├── Scripts/NpcScheduling/Unity/
│   ├── NpcAnimatorBindings.cs              # cruzar eventos no relógio da ação 107
│   └── NpcUnityActivityPorts.cs            # instância/reserva/cleanup do prop por execução
└── NpcAnimation091/Tests/PlayMode/
    └── StudioActionPlaybackTests.cs        # eventos, isolamento, término/cancelamento/legado
```

**Structure Decision**: Estender serviço, página, `StudioAction`, importador, binding e portas já existentes. A função pura de evento pode ser módulo isolado para compartilhar regras de fronteira e seek com testes Node. Não criar asset store, MCP, serviço ou scheduler nesta etapa.

## Phase 0 — Research

- Confirmar evidência de 08.2/107 e seu contrato v2 antes de implementar; a branch atual contém apenas a spec/plano/tasks de 107, não a sequência executável.
- Revisar a implementação/aceite da branch 108: T019 e T020 estão pendentes no tasks atual; verificar catálogo de props, caminhos reorganizados, configuração, saída e aplicação Unity antes de depender deles.
- Registrar shapes v1 atuais e v2 planejado; justificar schema v3 e compatibilidade, sem migrar documentos silenciosamente.
- Inspecionar `StudioAttachmentDocument`, manifesto/catálogo de prop, resolução por GUID/localFileId, estado e transform do preview, Playables, `equippedProps`, claims/reservas e `CleanupExecution`.
- Fixar semântica de estado inicial, âncora local, evento no zero/fim/fronteira, conflito de eventos e entrega sob delta de tempo que cruza mais de um evento.
- Confirmar comportamento de `wait/schedule_end` versus interrupção durante outra fase e a forma atual de retorno de operação de ação ao scheduler.
- Confirmar que o asset original pode ser incluído no Player por referência direta e selecionar fixture/prop autorizado para Play Mode.

As evidências observadas, limitações e decisões estão em [research.md](research.md).

## Phase 1 — Design

- Modelar ação v3, identidade da instância/eventos, validação temporal e estado transitório em [data-model.md](data-model.md).
- Definir rotas v1/v2/v3, catálogo, revisão/ETag, erros, criação/atualização/exportação em [contracts/action-events-api.md](contracts/action-events-api.md).
- Definir cruzamento de eventos, ordenação na fronteira, busca determinística e lifecycle/ownership em [contracts/runtime-event-semantics.md](contracts/runtime-event-semantics.md).
- Registrar passos de validação de contrato, editor/preview, Play Mode e Player em [quickstart.md](quickstart.md), sem usar a cena principal como fixture.
- Revalidar os gates da constituição e do pré-requisito 08.2. Não produzir detalhes de implementação antes desses gates.

## Complexity Tracking

Não há violação constitucional. O schema v3 é necessário para manter v2 estrito e representar campos/semântica novos de prop e evento; o módulo puro separa o mapeamento determinístico de tempo dos efeitos Unity. Um prop, dois tipos de evento e término/cancelamento simples limitam o custo. O risco remanescente é coordenação entre atividade, reserva e evento temporal; será testado em Play Mode antes de aceitar a entrega.
