# 00 — Pré-análise arquitetural e roadmap do Freyja Studio

## Missão do coordenador

Use os sete prompts Markdown do ZIP `freyja-studio-prompts.zip` como proposta inicial e faça uma revisão arquitetural crítica, baseada no repositório real do Freyja, com a banca de quatro subagentes configurada anteriormente. O objetivo é produzir um roadmap revisado para implementação incremental via Spec Kit. Não crie as specs detalhadas nem implemente nenhuma feature nesta tarefa.

## Contexto e objetivos do produto

O Freyja é um jogo Unity que já possui infraestrutura de NPCs, rotinas e ferramentas de autoria/validação. O Freyja Studio será uma aplicação de autoria local para humanos e agentes de IA, com potencial de reaproveitamento em outros jogos. A primeira entrega vertical é visualizar um personagem e uma animação existente, posicionar um prop em um osso, ajustar transformações locais durante o playback, salvar/exportar a configuração e importá-la no Unity com fidelidade verificável. O mesmo fluxo deverá poder ser realizado programaticamente e revisado visualmente por agentes.

A arquitetura proposta inclui React/TypeScript/Three.js, backend NestJS, API-first, Docker Compose, catálogo de assets exportados, arquivos JSON versionados no Git, importação/exportação Unity e MCP para autoria por IA. Considerar sincronização da interface com alterações via API e captura de imagens do preview. Não trate escolhas de framework, transporte, formato ou ordem como incontestáveis: justifique-as com evidências e alternativas. Priorize o fluxo vertical, baixo acoplamento e facilidade de produção. Não transforme o navegador em uma segunda engine nem generalize sem necessidade concreta. Editor de rotinas, diálogos, missões, narrativa e outros módulos ficam fora desta primeira entrega.

## 1. Preparação e contexto comum

- Leia instruções do repositório, constituição/convenções do Spec Kit, estado do Git, documentação e configurações dos agentes. Não sobrescreva alterações do usuário.
- Localize o ZIP anexado ou em caminho indicado pelo usuário. Se inacessível, não invente seu conteúdo: informe o bloqueio e não produza roadmap definitivo baseado em suposições. Se estiver disponível, extraia para diretório temporário seguro ou diretório de documentação explicitamente delimitado; impeça sobrescrita e caminhos externos à extração. Leia README e todos os sete prompts, mantendo os originais intactos. Registre nomes e ordem reais.
- Mapeie de forma direcionada as partes do projeto relacionadas a ações NPC, animações, attachments, schedule, editor atual, ScriptableObjects, GUIDs, APIs/MCP, pipeline de assets e testes. Identifique Unity, pacotes e fontes reais de dados. Não carregue todos os assets/binários nem o repositório inteiro no contexto por padrão.
- Prepare um briefing factual curto e neutro (objetivos, restrições, índice dos prompts, caminhos relevantes e lacunas), sem antecipar sua conclusão. Disponibilize os mesmos materiais aos revisores; cada um deve consultar fontes originais relevantes.

## 2. Revisão independente pela banca

Descubra os identificadores reais dos papéis na configuração/documentação. Os nomes esperados são `architecture_reviewer`, `unity_graphics_reviewer`, `frontend_ux_reviewer` e `pragmatic_reviewer`. Acione os quatro subagentes reais em paralelo, com contexto independente; não simule quatro opiniões na mesma resposta. Se a concorrência for limitada, use lotes sem compartilhar pareceres intermediários. Não substitua silenciosamente um papel que falhe; registre a falha, tente uma recuperação não destrutiva se possível e declare cobertura incompleta se persistir.

Atribua explicitamente as perguntas abaixo a cada agente, além das instruções permanentes. Todos devem avaliar a coerência dos sete prompts em relação a sua especialidade.

### Arquiteto de software

- API-first: fronteiras entre domínio, frontend, backend, bridge Unity e MCP; operações manuais e programáticas equivalentes; contratos, schemas, versionamento e testes.
- Fonte de verdade, identidade estável dos assets (GUID e identificadores de subassets/clips quando cabíveis), persistência JSON, escritas atômicas, concorrência, conflitos de Git e importação idempotente. Evitar duas fontes editáveis divergentes.
- Docker local, volumes e acesso mínimo às pastas, segurança da API, licenças e exposição de assets, observabilidade, sincronização e necessidade real de WebSocket/SSE.
- Separar núcleo reutilizável de adaptadores do Freyja sem introduzir um framework genérico prematuro. Propor ordem de dependências e alternativas.

### Especialista Unity / computação gráfica

- Inspecionar o pipeline atual, rigs, AnimationClips, packs do Itch.io/Low Poly Game e Unity Asset Store, formatos e licenças. Verificar compatibilidade do UnityGLTF ou alternativa com a versão instalada; distinguir suporte documentado de compatibilidade testada.
- Definir a menor prova vertical com uma animação de cada fornecedor (se disponíveis), personagem de referência e um prop real. Avaliar baking/retargeting, caminhos de bones, handedness, eixos, unidades, quaternions, ordem de transformações, escala, root motion e pivôs.
- Definir teste round-trip para posições/rotações locais em diferentes frames, tolerâncias e comparação visual entre browser e Unity, incluindo limitações com diferentes rigs. Verificar captura visual programática e seleção de frames para agentes.
- Reutilizar os modelos e importadores de rotinas/ações/attachments existentes sempre que compatíveis. Não implementar nesta análise; identificar hipóteses que dependem de um spike real.

### Especialista frontend / UX

- Avaliar fluxo mínimo: catálogo pesquisável, escolher personagem/animação/prop/osso, reprodução/scrub, gizmos local/world, ajustes precisos, feedback de validação, salvar, reabrir e revisar alterações do agente.
- Considerar preview Three.js, seleção e hierarquia de bones, estado da interface, componentes compartilháveis, acessibilidade, erros, atalhos e undo/redo quando justificáveis. Avaliar captura visual via navegador/headless em vez de exigir uma segunda implementação de renderização.
- Identificar a menor interface útil e os itens que podem ser adiados; propor critérios de usabilidade observáveis.

### Revisor pragmático

- Questionar os sete passos, custo de construir a ferramenta versus produzir conteúdo, risco de dependências e duplicação, excesso de abstração, necessidade de backend separado, Docker, WebSocket e MCP em cada momento.
- Comparar alternativas menores que mantenham a autoria humana e programática (por exemplo API local simples antes de transportes extras). Não remover objetivos obrigatórios apenas para simplificar.
- Priorizar prova de compatibilidade, fluxo vertical rápido e uso real no jogo; indicar riscos que bloqueiam o MVP, experimentos de baixo custo e itens a adiar. Avaliar consumo de tokens e manutenção.

### Formato de parecer (todos)

Retorne ao coordenador: veredito; achados numerados com gravidade (bloqueador/alto/médio/baixo), evidência verificável (prompt e caminho/símbolo/linha), impacto, recomendação, alternativa e forma de validar; itens desconhecidos; proposta de ajustes na ordem. Use aproximadamente 1–2 páginas por agente, sem preencher artificialmente. Nenhum agente deve editar arquivos, instalar dependências, iniciar implementações ou consultar a resposta dos demais antes de concluir seu primeiro parecer. Evite delegação adicional e leituras repetitivas desnecessárias.

## 3. Consolidação crítica

Aguarde os quatro pareceres antes de concluir. O coordenador verifica as evidências materiais no repositório e, quando necessário, em documentação oficial compatível com a versão instalada. Classifique cada achado como aceito, rejeitado, adiado ou pendente, com justificativa. Preserve divergências e explicite por que uma alternativa foi escolhida. Não use votação, consenso automático ou confiança do modelo como prova. Se necessário, faça uma rodada curta de contrapontos dirigida a uma divergência concreta, não um debate ilimitado.

Diferencie decisões confirmadas, decisões provisórias e experimentos obrigatórios. Não apresente compatibilidade Unity/Three.js, desempenho, acesso de agentes, licenças ou fidelidade de preview como validados sem evidência. Se a primeira prova não passar, explicite alternativas e condições de mudança de rumo. Dê prioridade a produzir uma atividade utilizável no jogo antes de expansão para outros editores.

## 4. Entregáveis

Use `docs/freyja-studio/` ou caminho equivalente conforme padrão existente. Só o coordenador, com permissão de escrita adequada, pode criar os documentos finais. Caso a análise ocorra em modo read-only, entregue o conteúdo e indique como salvá-lo em uma sessão com escrita autorizada, sem contornar o sandbox.

1. `FREYJA_STUDIO_ARCHITECTURE_REVIEW.md`: resumo do estado real do projeto, inventário de recursos reaproveitáveis, quatro pareceres identificados, matriz de achados, divergências, evidências, decisões e pendências. Registre agentes realmente executados e falhas; não fabrique resultados.
2. `FREYJA_STUDIO_ROADMAP.md`: objetivo e não objetivos, arquitetura proposta com fronteiras e fluxo de dados, fonte de verdade e principais contratos, decisões e justificativas, tabela de etapas revisadas com ID/nome do prompt original, escopo, dependências, entregáveis, exclusões, critérios de aceite verificáveis, riscos e condições de avanço. Se combinar, dividir ou reordenar etapas, mapeie todas as sete originais para a nova sequência. Inclua uma descrição suficiente da primeira feature para iniciar seu `/speckit.specify`, sem escrever a spec agora.
3. Preserve os prompts originais em local de documentação acordado ou registre seus caminhos/nomes para referência; se forem necessárias mudanças, descreva-as no roadmap em vez de alterar os originais silenciosamente. Não inclua binários, assets licenciados ou ZIP no Git sem necessidade/autorização.

## 5. Restrições e encerramento

- Não executar `/speckit.specify`, `/speckit.clarify`, `/speckit.plan`, `/speckit.tasks` ou `/speckit.implement` nesta tarefa. Não criar branches de feature, código, Dockerfiles, schemas executáveis, importadores ou testes de implementação. Não alterar cenas, configurações existentes ou assets.
- A primeira prova de compatibilidade é uma feature posterior, não uma alegação de teste já feito durante esta revisão. Propor testes e suas métricas; não instalar ferramentas nem executar testes com efeitos colaterais nesta tarefa.
- Não modificar a banca ou agentes existentes. Não expor credenciais, assets proprietários, portas públicas ou conceder acesso excessivo. Não fazer commit automático.
- Ao terminar, apresente os caminhos dos documentos, pareceres obtidos, 3–5 decisões mais importantes, alterações em relação à proposta original, riscos bloqueadores e o próximo prompt que deverá ser enviado ao Spec Kit. Liste lacunas e decisões que dependem de validação do usuário. Encerre sem iniciar a implementação.

## Continuidade após aprovação do usuário

Cada etapa terá uma sessão própria, lendo o roadmap, as decisões pertinentes, a constituição Spec Kit, o prompt original/revisado e os resultados da etapa anterior. Só então iniciar `/speckit.specify`, esclarecer quando necessário, planejar, criar tarefas, implementar e validar. Atualizar o roadmap com resultados reais e mudanças de decisão ao final de cada etapa, antes de avançar.
