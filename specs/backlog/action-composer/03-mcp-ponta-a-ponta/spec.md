# Spec proposta AC-3 — MCP de ações e aceite ponta a ponta

**Criada:** 01/12/2026 · **Estado:** rascunho de backlog, não aprovado · **Origem:** prompt 08.6 (vertical D) · **Depende de:** AC-2 e o MCP da spec 103.

## Problema

O MCP atual (103) cobre encaixes e captura. Para o princípio de autoria por agente, um cliente MCP real precisa criar, revisar e corrigir **ações compostas** pela mesma API da interface, ver capturas do preview e levar a ação até o Unity.

## Histórias

### H1 — Agente compõe uma ação (P1)

O agente lista clips e perfis compatíveis, cria uma ação (segmentos, prop, eventos, fases), valida e salva. A ação aparece no Studio para o humano revisar.

**Aceitação:**
1. As ferramentas estendem `mcp-server.mjs` existente; nenhuma segunda persistência ou regra de negócio no MCP.
2. Operações de alto nível com schemas pequenos, resultados paginados/filtrados e erros acionáveis.
3. Entrada inválida e conflito de revisão são rejeitados como na API; duas ações diferentes progridem em paralelo.

### H2 — Agente vê o que compôs (P1)

O agente pede capturas da ação por personagem, fase/iteração, instante e câmera (incluindo vista do encaixe) e recebe uma imagem que consegue abrir. Captura é evidência de revisão, não aprovação automática.

**Aceitação:**
1. A captura identifica documento, revisão, geração, instante e câmera.
2. Se o cliente não conseguir abrir a imagem, o gate fica **bloqueado** com alternativa manual registrada.

### H3 — Duas ações percorrem o ciclo completo (P1)

Uma ação criada à mão e outra criada por MCP passam por autoria, validação, importação, atribuição na rotina e execução no Unity, com revisão visual humana.

## Regras

- Acesso restrito às raízes de autoria previstas; sem execução arbitrária, exclusão em massa ou acesso externo por padrão.
- Não introduzir WebSocket se o mecanismo atual de atualização bastar.
- Documentar o pipeline: importar pacote de animação → atualizar catálogo → preparar → compor → validar → importar → atribuir; com prompts curtos de exemplo e diagnóstico.

## Fora de escopo

Agentes autônomos de produção em massa, IA embutida, novos editores (Interaction Point/Schedule), publicação remota, geração de assets.

## Critérios de sucesso

- **SC-1**: cliente MCP real cria/altera ação visível no Studio; inválido e conflito rejeitados.
- **SC-2**: agente abre captura identificada da ação, ou o bloqueio é registrado sem declarar o gate aprovado.
- **SC-3**: duas ações (manual e programática) executadas no Unity com evidência; relatório distingue executado, pendente e bloqueado.
