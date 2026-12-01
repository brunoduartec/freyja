# Feature Specification: MCP de ações e aceite ponta a ponta

**Feature Branch**: `116-action-mcp-e2e`

**Created**: 2026-12-01

**Status**: Draft — planejada; implementação aguarda autorização explícita do usuário

**Input**: Prompt 08.6 (MCP & End-to-End Validation), vertical D do roadmap; rascunho AC-3. Depende da 115 e do MCP da 103 (serviço `mcp` no Docker).

## User Scenarios & Testing

### User Story 1 — Agente compõe uma ação pelo MCP (Priority: P1)

Um cliente MCP real (Codex ou Claude Code), usando o serviço `mcp` do Docker, procura clips e props compatíveis com um rig, cria uma ação (segmentos, fases, repetição, prop e eventos), valida e salva. A ação aparece na área Ação do Studio para o humano revisar.

**Why this priority**: Autoria por agente é princípio do produto; hoje o MCP só cobre encaixes.

**Independent Test**: Pelo cliente MCP real, listar clips compatíveis, criar uma ação v4, abri-la no Studio; enviar uma ação inválida e uma atualização com ETag obsoleta e conferir as recusas.

**Acceptance Scenarios**:

1. **Given** o Studio e o serviço `mcp` no Docker, **When** o agente chama as ferramentas de ação, **Then** elas usam a mesma API `/api/actions` (sem persistência ou validação próprias) e a ação criada abre no Studio.
2. **Given** entrada inválida ou revisão obsoleta, **When** o agente cria/atualiza, **Then** recebe erro com código e campo, e nada é gravado.
3. **Given** dois agentes ou agente + humano editando ações diferentes, **When** salvam, **Then** ambos progridem; na mesma ação, o segundo recebe conflito.
4. **Given** listas grandes, **When** o agente pesquisa, **Then** recebe resultados filtrados e paginados com campos essenciais.

### User Story 2 — Agente vê o que compôs (Priority: P1)

O agente pede capturas da ação salva por instante, fase/iteração e câmera (contexto ou detalhe do encaixe) e recebe um PNG identificado que consegue abrir, para revisar e corrigir.

**Why this priority**: Sem ver, o agente não consegue corrigir encaixe ou tempo de evento.

**Independent Test**: Capturar a ação em três instantes (entrada, meio da iteração 2, saída) e duas câmeras; abrir as imagens no cliente; corrigir um evento e capturar de novo com os mesmos parâmetros.

**Acceptance Scenarios**:

1. **Given** uma ação salva, **When** o agente captura, **Then** a resposta identifica ação, revisão, geração, tempo, fase, iteração e câmera e traz a imagem.
2. **Given** revisão trocada, WebGL indisponível ou captura concorrente, **When** captura, **Then** recebe erro específico.
3. **Given** que o cliente não consiga abrir a imagem, **Then** o gate fica bloqueado e o relatório registra a alternativa manual.

### User Story 3 — Duas ações de ponta a ponta (Priority: P1)

Uma ação criada à mão no Studio e outra criada pelo agente passam por validação, importação no Unity, publicação como atividade (115), atribuição na agenda e execução em Play Mode, com revisão visual humana. O agente pode pedir a importação no Unity pela mesma ponte de arquivos usada para aplicar encaixes.

**Why this priority**: É o aceite integrado do MVP do composer.

**Independent Test**: Executar o roteiro do quickstart com as duas ações e registrar evidências e discrepâncias.

**Acceptance Scenarios**:

1. **Given** duas ações (manual e MCP), **When** percorrem o ciclo, **Then** ambas executam no Unity em Play Mode com evidência.
2. **Given** pedido de importação pelo agente, **When** o Unity está fechado, em Play Mode ou com a cena suja, **Then** o agente recebe o motivo e nada é alterado.

## Edge Cases

- Serviço `mcp` iniciado sem o `studio` em execução; credencial ausente/errada.
- Payload grande (muitos segmentos/eventos) acima do limite.
- Cliente que não renderiza imagens.
- Ação apagada entre leitura e atualização.
- Importação pedida para revisão que não é a atual.

## Requirements

### Functional Requirements

- **FR-000**: O MCP sobe no Docker junto com o Studio, como serviço permanente do `compose.yaml` (`docker compose up -d` sobe `studio` e `mcp`), com transporte Streamable HTTP publicado só em `127.0.0.1` (porta configurável, padrão 18010), healthcheck, autenticação pela mesma chave de autoria (`Authorization: Bearer`) e recusa de Host/Origin fora do loopback. O modo stdio (`docker compose run -T mcp`) continua disponível como alternativa.
- **FR-001**: Estender `mcp-server.mjs` (mesmo serviço Docker) com ferramentas de ação: pesquisar clips/props compatíveis, listar, ler, criar, atualizar (ETag), duplicar, validar, exportar e capturar ações.
- **FR-002**: Ferramentas chamam somente a API do Studio; nenhuma regra de validação duplicada no MCP.
- **FR-003**: Schemas de entrada pequenos, respostas filtradas/paginadas, erros com código estável e campo.
- **FR-004**: Captura de ação por tempo absoluto ou (fase, iteração, tempo local), câmera e tamanho, reutilizando o renderizador headless existente; resposta identifica todos os parâmetros.
- **FR-005**: Pedido de importação no Unity pela ponte de arquivos existente, com as mesmas recusas do importador; sem execução arbitrária.
- **FR-006**: Acesso restrito à raiz de ações e catálogos; sem exclusão em massa nem acesso externo; logs por operação.
- **FR-007**: Documentação do pipeline (pacote de animação → catálogo → preparar → compor → validar → importar → publicar → atribuir) com prompts curtos de exemplo e diagnóstico.
- **FR-008**: Relatório final distingue testes executados, pendentes e bloqueados; backlog separado para Interaction Point Editor e migração do Schedule Editor.

### Key Entities

- **Ferramenta MCP de ação**: operação de alto nível sobre `/api/actions`.
- **Captura de ação**: PNG + metadados (ação, revisão, geração, tempo, fase, iteração, câmera).
- **Pedido de importação**: requisição na ponte Studio→Unity com ação e revisão.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Cliente MCP real cria/altera uma ação que aparece no Studio; inválido e conflito recusados.
- **SC-002**: Agente abre captura identificada da ação, ou o bloqueio é registrado sem declarar o gate aprovado.
- **SC-003**: Duas ações (manual e programática) executadas no Unity com evidência.
- **SC-004**: Relatório final com executados/pendentes/bloqueados e fluxo documentado reproduzível sem depender de uma sessão específica.

## Assumptions

- O serviço `mcp` fica de pé como o Studio (Streamable HTTP em `http://127.0.0.1:18010/mcp`), falando com `studio:8009` na rede interna; clientes (Codex, Claude Code) se conectam pela URL com o Bearer. O stdio por `docker compose run` permanece como alternativa.
- A captura de ação usa a mesma página de preview do Studio (mesma lógica de ciclo da 114).
- Interaction Point Editor e migração do Schedule Editor não são criados aqui.
