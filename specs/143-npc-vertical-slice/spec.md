# Especificação · 10.2 NPC Vertical Slice

**Branch** `143-npc-vertical-slice`  
**Data** 2026-12-03  
**Estado** Rascunho para aprovação  
**Entrada** Markdown fornecido para a 10.2. A execução depende da auditoria 10.1 ou de evidência anterior equivalente para o fluxo escolhido.

## Cenários e testes

### US1 — Acompanhar um morador ao longo do dia (P1)

Como jogador, quero reconhecer a rotina de um morador pelo deslocamento, pelo que ele faz e pelos momentos de descanso.

1. Na `Ilha_Principal`, com um NPC existente e a agenda habilitada, iniciar antes do primeiro bloco observado. Deixar o relógio avançar por um dia completo. O NPC se desloca entre locais, realiza duas atividades distinguíveis e tem um período de pausa, sem acionamento manual por atividade.
2. Com ação e slot compatíveis, observar ao menos uma ação composta com prop e uma interação com objeto do cenário. Podem acontecer no mesmo bloco. O prop e a reserva são liberados quando a atividade termina ou é interrompida.
3. Na virada do dia, o scheduler seleciona o bloco correspondente ao novo dia. O próximo bloco de atividade inicia conforme a configuração, com os recursos disponíveis.

### US2 — Observar recuperação quando a rotina é interrompida (P2)

Como autor, quero provocar uma interrupção ou indisponibilidade de slot e verificar que o NPC retoma o comportamento permitido.

1. Com o slot previsto ocupado, a tentativa termina ou passa ao fallback dentro do limite vigente. A evidência identifica o motivo e mostra a mudança seguinte de atividade.
2. Interromper uma atividade ativa pela política existente. Acompanhar a saída e conferir que prop, reserva e execução anterior são liberados. O bloco seguinte elegível inicia sem intervenção adicional.

### US3 — Reproduzir a demonstração a partir dos dados (P2)

Como autor, quero repetir o dia a partir da agenda versionada e identificar o que dificultou a autoria no editor atual.

1. A partir do commit documentado, abrir a cena, carregar a configuração e seguir o roteiro de reprodução. A agenda e os dados são editáveis pelo fluxo de autoria vigente.
2. Em uma execução de diagnóstico, usar a aceleração disponível se ela mantiver as mesmas regras de agendamento. Cada bloco previsto continua observável e a virada é processada pelo relógio do jogo.

## Requisitos

- **FR-001** — Inventariar um NPC elegível e os locais, caminhos, ações, perfis, clipes e props existentes. Escolher uma rotina coerente com o GDD e registrar os IDs usados.
- **FR-002** — Configurar por dados um dia com deslocamento, duas atividades distintas, pausa e virada. Usar o Schedule Editor atual ou o mecanismo de autoria equivalente existente.
- **FR-003** — Usar ação composta com prop e interação com objeto quando houver recursos compatíveis. Se faltar conteúdo, registrar a dependência e usar alternativa existente quando ela preservar o comportamento observável. Uma pausa em local acessível pode substituir o uso de cama ou interior ainda indisponível.
- **FR-004** — Verificar progressão por relógio, duração das atividades, interrupção, slot ocupado, limpeza e retomada. A execução acelerada deve percorrer os blocos previstos e preservar a interpretação do tempo do mundo e do tempo de animação.
- **FR-005** — Entregar agenda versionável, inventário, configuração, roteiro de reprodução, evidências de Play Mode na cena real, limitações de autoria e decisão do gate. Registrar testes pendentes e aprendizados concretos para o Schedule Editor.

### Entidades

- **Morador e agenda** — NPC existente, blocos horários, destinos, atividades e regra para o dia seguinte.
- **Atividade e recursos** — Ação, fases, clipes, encaixe, prop e slot quando aplicáveis.
- **Reprodução** — Cena, commit, configuração de tempo, roteiro, capturas pela câmera do jogo e estados relevantes da execução.

## Critérios de sucesso

- **SC-001** — Na cena real, um morador percorre 24 horas simuladas e começa o próximo bloco ativo do dia seguinte. As duas atividades, a pausa e os deslocamentos são observáveis sem disparos individuais.
- **SC-002** — Conclusão normal e interrupção deixam zero props ou reservas órfãs nos casos observados. Nenhuma transição fica presa esperando um clipe além do limite da política vigente.
- **SC-003** — Um cenário com slot ocupado registra motivo, tempo de resposta e comportamento seguinte. O NPC retoma a rotina quando elegível.
- **SC-004** — A prova identifica a agenda, o NPC, os locais, as ações e os recursos em uso. Inclui evidência do prop e da interação quando disponíveis e identifica os bloqueios que impeçam o aceite correspondente.
- **SC-005** — O roteiro permite reproduzir o dia e a virada em Play Mode. O relatório indica o status do gate e as lacunas de autoria observadas.

## Premissas e recorte preliminar

- **Candidato inicial.** Ivo Batista já tem agenda cobrindo 00h–24h, deslocamento, poço, banco e pausa. Reaproveitar essa base com atividades coerentes para um morador que repara os caminhos da ilha, conforme o GDD. Coleta de água e descanso são candidatos de verificação. A escolha do prop e do perfil depende do resultado da 10.1. [Agenda atual](../../Freyja/Assets/_Project/NpcScheduling/Data/npcs/world_integration/world_ivo.json) · [GDD](../../GDD.md)
- **Ordem proposta.** Primeiro, selecionar os blocos e recursos que já tenham integração comprovada. Em seguida, configurar um dia e observar a virada. Por fim, repetir os casos dirigidos de interrupção e conflito, com validação independente.
- **Papéis na entrega aprovada.** Usar `game-designer` para a coerência da rotina e o aceite jogável, `implementer` para as mudanças aprovadas e `validator` para a reprodução independente.
- **Fora de escopo.** Popular a ilha inteira, criar NPCs para atingir a contagem do GDD, criar ou comprar assets e clipes, usar créditos Tripo, antecipar calendário web, migrar editores, alterar o cânone e adicionar necessidades ou mecânicas produtivas. Atividades ambientais podem compor a rotina quando nenhum efeito de jogo for exigido.
