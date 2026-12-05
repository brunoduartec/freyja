# Especificação · 10.1 Runtime Integration Audit

**Branch** `142-runtime-integration-audit`  
**Data** 2026-12-03  
**Estado** Rascunho para aprovação  
**Entrada** Markdown fornecido para a 10.1 e [auditoria da base](auditoria-da-base.md).

## Cenários e testes

### US1 — Ver na Ilha a atividade produzida no Studio (P1)

Como autor, quero aplicar um perfil de interação ligado a uma ação do Studio, agendá-la para um NPC e vê-lo executá-la na Ilha.

1. Com a ação simples existente e um perfil salvo, o autor publica ou confirma a publicação, aplica o perfil e atribui a atividade a uma instância pela agenda atual. Em Play Mode na `Ilha_Principal`, o NPC chega ao bloco pela agenda normal, resolve a instância correta, reserva um slot, navega, alinha, ocupa, reproduz a ação e libera o slot. A rotina seguinte pode executá-lo novamente.
2. Com conteúdo existente compatível, o mesmo percurso executa uma ação do Composer com encaixe de prop em slot de perfil aplicado. O prop aparece no ponto e na fase previstos, sai no encerramento e fica com zero instâncias residuais. Sem combinação compatível demonstrável com os recursos atuais, registrar a dependência e usar a pesca existente como prova complementar parcial.
3. No banco, a pose de uso deve deixar o NPC voltado para fora do encosto, observado pela câmera do jogo. Se houver divergência com a revisão correspondente do Studio, reproduzir e corrigir a origem da diferença que afete o caso.

### US2 — Recuperar a rotina diante de falha ou interrupção (P2)

Como autor, quero saber por que uma atividade parou e ver o NPC continuar conforme a política vigente.

1. Com slot indisponível ou caminho inválido, o NPC entra em fallback ou falha com motivo em tempo limitado pelo fluxo atual.
2. Quando o bloco expira, o agendamento usa o relógio do mundo. Fases, eventos de prop e prazo de saída seguem os segundos previstos pela animação e pela política existente. Registrar os dois domínios na prova.
3. Com interrupção ou perda do alvo em entrada, execução ou saída, o NPC conclui a limpeza conforme a política vigente. O próximo comportamento permitido pode iniciar e recurso liberado pode ser reutilizado. Reusar a cobertura existente e reproduzir os casos ignorados de perda do alvo ocupado.

### US3 — Reaplicar conteúdo com segurança (P2)

Como autor, quero repetir importação e publicação ou receber uma recusa clara, preservando os dados válidos.

1. Reaplicar a mesma revisão da ação e do perfil e republicar a mesma atividade mantém IDs, referências, quantidade de assets e vínculos.
2. Referência ausente ou versão incompatível deve ser recusada com motivo e preservar o conteúdo anterior. Em falha entre o salvamento da ação e seu registro na biblioteca, conferir ação e biblioteca após recarga do disco. Reaproveitar as provas existentes de rollback onde cobrirem a mesma fronteira.

## Requisitos

- **FR-001** — Usar o fluxo vigente de autoria, publicação/importação, biblioteca por ID, aplicação de perfil, agendamento e execução. Vincular o ID e a revisão da ação, a origem do encaixe quando houver, a revisão aplicada do perfil, o bloco de agenda, o NPC, a instância e o slot à evidência da mesma execução.
- **FR-002** — Demonstrar a prova principal pela agenda habilitada na cena real. Registrar o ciclo de navegação e ocupação até a saída, a limpeza e a retomada. Usar uma ação simples e uma com prop se houver combinação compatível com os assets e o caminho de aplicação atuais.
- **FR-003** — Verificar expiração por horário, eventos em segundos de animação, cancelamento, destino indisponível e timeout de navegação. Registrar estado, motivo e limite efetivo de espera em evidência compacta de transições.
- **FR-004** — Verificar idempotência, recusa de referências e versões inválidas e ausência de gravação parcial nos limites auditados. Conferir o estado persistido depois da falha pós-salvamento.
- **FR-005** — Reaproveitar cenas, NPCs, assets, clipes, ferramentas de debug e testes aplicáveis. Reproduzir a lacuna antes de corrigi-la e manter a correção no menor ponto responsável.
- **FR-006** — Entregar mapa do fluxo real, rastreabilidade das provas anteriores, lacunas, correções realizadas, cenários executados e pendentes e decisão do gate com recomendação para uma eventual avaliação da 10.2. Usar `implementer` para a implementação aprovada e `validator` para a verificação independente.

### Entidades

- **Ação e encaixe** — Conteúdo do Composer com ID, revisão, fases, clipes e referência de prop quando aplicável.
- **Atividade e agenda** — Identidade publicada, destino e janela do relógio do mundo que despacha a execução do NPC.
- **Perfil, instância e slot** — Revisão de autoria aplicada a um objeto da Ilha, com aproximação, pose, capacidade e estado de ocupação.

## Critérios de sucesso

- **SC-001 — Prova principal.** Ao menos uma atividade do Studio é disparada pela agenda de um NPC na `Ilha_Principal` e completa o ciclo no slot aplicado. Câmera do jogo e registro de estado mostram orientação, execução, liberação e retomada.
- **SC-002 — Prop.** Em um caso combinado compatível, registrar encaixe e retirada no mesmo ciclo de ocupação. Se só houver provas separadas, registrar cobertura parcial e a dependência concreta para concluir a integração com prop.
- **SC-003 — Recuperação.** Em indisponibilidade, caminho inválido e interrupção, observar término ou fallback dentro dos limites vigentes, com razão identificável, zero recursos órfãos e retomada permitida.
- **SC-004 — Persistência.** Duas aplicações da mesma revisão resultam em zero duplicatas. Entradas inválidas e falha injetada na fronteira auditada preservam os dados anteriores após recarga.
- **SC-005 — Gate 10.1.** Relatório aponta a reprodução em Play Mode, estado do Console e evidência por cenário, incluindo os testes pendentes. A prova principal é obrigatória. Qualquer requisito de execução conjunta com prop ainda pendente fica explícito no estado do gate.

## Premissas e escopo

- O caso inicial é `studio_sentar_banco` com Ivo e destino por instância. Usar um bloco de verificação reversível na agenda. A pesca `in_place` é candidata à prova de prop complementar. O poço é candidato ao caso combinado se for possível compor e publicar com clips, encaixe e perfil atuais. A coleta legada serve de controle.
- A auditoria reaproveita evidências anteriores que identifiquem o mesmo caminho e requisito. Prévia, documento salvo, projeção aplicada e execução em jogo têm evidências próprias.
- Fora de escopo: novo executor, relógio, GOAP, redesign de API, IK, economia, calendário web, conversão do catálogo, novos assets de arte ou clipes, redesign de interface e paridade geral de captura. A etapa 10.2 depende de novo pedido.
