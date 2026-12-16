# Research: Prop e eventos na ação

## R1 — Estado e dependências das etapas anteriores

- **Evidência observada**: 106 está no código e aceita apenas schema v1 com exatamente um segmento. `StudioAction` e `NpcAnimatorBindings` também representam um clip; `TryBeginAction` controla Playables, root motion, identidade da execução e limpeza.
- **Evidência observada**: 107/08.2 tem spec/plano/tasks aprovados para planejar, mas ainda não está implementada nesta branch. Prop/even­tos precisam de segmento ordenado e relógio global determinístico.
- **Evidência observada**: 108 tem commit de implementação em `108-studio-selection-ux`, mas T019 e T020 de `specs/108-studio-selection-ux/tasks.md` seguem pendentes e a branch não está integrada a `main`.
- **Decisão**: 107 e os aceites 108 são gates de entrada antes da implementação de 109. Se 107 for abandonada ou o caso real dispensar sequência, reavaliar a necessidade de C antes do plano de implementação.

## R2 — Versão do documento e compatibilidade

- **Evidência observada**: `Tools/FreyjaStudioProof/server.mjs` valida schema v1 com um segmento e campos exatos. O importador C# igualmente exige v1 e um segmento. 107 especifica v2 para sequências, com IDs estáveis por segmento.
- **Decisão**: definir v3 para acrescentar prop/eventos à sequência. Leitura, validação, exportação e importação v1/v2 continuam preservadas. Uma versão desconhecida ou campos extras são rejeitados.
- **Alternativa rejeitada**: acrescentar propriedades em v2. O contrato v2 estrito já tem outra spec e leitores podem rejeitar campos novos ou interpretá-los de modo diferente.

## R3 — Catálogo e configuração do prop

- **Evidência observada**: o catálogo do Studio publica itens `prop` por GUID/localFileId, geração e estado; 108 acrescenta categoria, pasta de origem e saída preparada. O serviço já valida que o item existe e está `ready`.
- **Evidência observada**: a definição de encaixe existente guarda referência do prop, bone semântico/path e transform local (posição, quaternion, escala e pivot). O preview atual já anexa um GLB a um osso e oferece controles de transform.
- **Decisão**: v3 grava snapshot versionado do prop, anchor e transform local, usando as regras/campos do modelo de encaixe já existente. A ação não depende de um documento de encaixe que possa ser alterado depois.
- **Alternativa rejeitada**: repetir a identificação por nome/caminho ou resolver a configuração de encaixe atual em runtime; nomes não são identidade e uma revisão externa poderia mudar silenciosamente uma ação salva.

## R4 — Propriedade e reserva no runtime

- **Evidência observada**: `NpcUnityActivityPorts` guarda props por `ExecutionId`, exige claim/reserva antes de `equip_prop`, remove o objeto em `unequip_prop`/`CleanupExecution` e possui os caminhos de término da operação. `ActivityExecution` já distingue espera `schedule_end` de expiração/interrupção em outros passos.
- **Decisão**: a porta da atividade conserva a reserva e a posse do objeto. `NpcAnimatorBindings` conserva a autoridade temporal e envia eventos da mesma operação à porta; não deve instanciar um segundo scheduler nem compartilhar objeto entre execuções.
- **Alternativas rejeitadas**: pôr reserva no asset `StudioAction` ou instanciar/destroir props sem passar pela porta e pelo claim da atividade, pois ambos são estado por execução e o runtime atual já fornece proprietário/cleanup.

## R5 — Eventos e busca determinística

- **Evidência observada**: o preview existente tem um `AnimationMixer`/`AnimationAction` e seek para um clip; a função de sequência e fronteiras ainda é planejada em 107.
- **Decisão**: cada evento se ancora a `segmentId` estável e a tempo local finito; o tempo global é calculado pela soma das durações anteriores. Preview recompõe o estado filtrando a sequência de eventos até o tempo pedido. Runtime entrega todos eventos cruzados por frame, em ordem, sem duplicação.
- **Regra temporal proposta**: eventos do fim do segmento anterior precedem eventos no zero do próximo segmento. Dois eventos da mesma instância no mesmo tempo global são inválidos. No fim da ação, o evento final é processado antes do cleanup normal.
- **Alternativa rejeitada**: reproduzir eventos simulando apenas a partir do estado anterior durante seek. Esse método depende do caminho de reprodução e diverge ao buscar para trás ou repetir a busca.

## R6 — Semântica visual e limite do ciclo

- **Decisão**: `attach` mostra/prende o prop ao anchor e aplica o transform local; `detach` remove a associação visual e oculta o prop. Nenhum deles simula física, cria um drop no mundo, transfere inventário ou executa efeito de gameplay.
- **Decisão**: a sequência conclui no término normal; cleanup da atividade também cobre `schedule_end`. Cancelamento/interrupção, falha e desativação limpam imediatamente. Fases configuráveis e término suave com prazo ficam fora.
- **Racional**: a vertical prova que a definição e o preview representam uma interação mínima e que um único objeto/reserva tem ciclo de vida seguro, sem criar sistema de efeitos ou segundo relógio.

## Gates registrados na implementação (T001 e T002)

- **T001 (107 aceita e integrada)**: implementação `b0cc0e7` (feat: action sequence authoring), integrada à `main` pelo merge `07f2966`; validação em 01/12/2026 em `specs/arquivo/107-action-sequence-authoring/quickstart.md` (T022 playback 39/39; T032 API 17/17; Edit Mode 89/89; Play Mode 17/17). Gate atendido.
- **T001 (108)**: T019 com evidência parcial (fluxo Salvar→Aplicar corrigido em `c5998e3`). T020 (aceite com cinco pessoas) é humano e permanece pendente. Decisão do responsável: T020 não bloqueia a 109; a pendência fica registrada em `specs/108-studio-selection-ux/tasks.md` e no `report.md` da 109.
- **T002 (prop pronto)**: item `prop` `ready` `Assets/_Project/Art/Props/Tools/FishingRod.prefab`, `preparedDimensionsMeters` [0.486, 0.225, 0.750], geração `5ff25ade84c9423eb80485164a934338` (`Freyja/Assets/_Project/Studio/Prepared/Props/props.json`). Identidade: GUID `a9f6c24c6df9c4116935f548b73be357`, localFileId `2304344848807131956`, id de catálogo `a9f6c24c6df9c4116935f548b73be357:2304344848807131956`. Compatibilidade do anchor: o encaixe `ivo-fishing-rod` (`Tools/FreyjaStudioProof/data/attachment-fish.json`, specs 098/101) já usa `RightHand` com nodePath `IvoBatista/IvoBatistaRig/mixamorig:Hips/.../mixamorig:RightHand` do rig Ivo (GUID `1c7454b1464f64940a8585f7c956067e`, localFileId `2265145618601765656`). O segundo candidato, `WaterBucket` (GUID `826ebb9a2405a464499eea74d99b54b9`, localFileId `9157383773947639731`), fica como reserva.
- **Limitação registrada**: o item `prop` não traz `rigSignature`; a compatibilidade com o rig é verificada pelo anchor contra `bones` do clip do catálogo.
