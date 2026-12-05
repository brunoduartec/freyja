# Tasks: Interaction Point Editor 09C

**Status**: implementação de código e testes automáticos concluída (03/12/2026) por pedido explícito do usuário, **antes** da aceitação da 133; as provas reais (T004–T009) aguardam validação humana. A feature **não** está concluída (SC-004). **Regra de progresso**: marcar cada task `[X]` com evidência curta.

## Phase 1: Gate e inventário

- [~] T001 Confirmar a 133 aceita e na `main`; inventariar as ferramentas MCP existentes e as pendências da 116 aplicáveis (T003/T015/T016: imagem aberta no cliente real); registrar em `quickstart.md`. — PARCIAL: gate da 133 dispensado pelo usuário; inventário das 22 ferramentas existentes e das pendências da 116 em `quickstart.md`

## Phase 2: MCP de perfis (US1)

- [X] T002 [P] Testes do servidor MCP e smoke: buscar objetos/ações/perfis, contrato e revisões, criar/editar perfil e slots, validar, exportar, conflito 412, erros por campo, paginação. — `mcp-server.test.mjs` 15 casos (33 ferramentas, delegação, If-Match, 412, validação, captura, aplicação, busca) e `mcp-profiles.smoke.mjs` 13/13
- [X] T003 Implementar as ferramentas MCP de perfil sobre a API (sem escrita paralela) e a captura contextual identificada (revisão, geração, slot, instante) com a preparação compartilhada. — 11 ferramentas em `mcp-server.mjs`; rota `POST /api/interaction-profiles/:id/capture` com `renderInteraction` (preparação compartilhada); PNG 960×640 conferido
- [~] T004 Abrir a imagem de uma captura no cliente MCP real (Codex ou Claude Code) e registrar a evidência; se não houver suporte, documentar o caminho mínimo. — PARCIAL: imagem devolvida pelo cliente MCP real do SDK (stdio) no smoke; abrir no Codex/Claude Code fica com o usuário

## Phase 3: Fluxos reais (US2)

- [~] T005 Fluxo A: humano cria o perfil na interface → agente revisa/altera pela API → Studio mostra a revisão nova; edição simultânea e conflito. — PARCIAL: conflito 412 e edição simultânea provados pelo smoke; "humano cria na tela → agente revisa" depende do Studio real
- [ ] T006 Fluxo B: agente cria o perfil por MCP → captura → humano revisa → aplicação pelo controle Unity → execução pela agenda; evidência de jogo. — PENDENTE: aplicação pelo controle Unity e execução pela agenda alteram o projeto real; plano em `report.md`
- [ ] T007 Jogo: dois perfis (manual e programático) pelo mesmo pipeline, várias instâncias, competição por slot, caminho inacessível, cancelamento/desativação/troca de rotina; Player. — PENDENTE: evidência de jogo (dois perfis, instâncias, disputa, Player); testes Unity da 132/133 seguem verdes, sem mudança de C# na 134

## Phase 4: Catálogo e documentação (US3)

- [ ] T008 Catálogo real mínimo de perfis (banco, poço, cais) com Composer, attachments e agenda; assets ausentes e diferenças de proporção registrados. — PENDENTE: perfis reais banco/poço/cais na biblioteca do usuário; plano em `report.md`
- [ ] T009 Medir passos/tempo de autoria (MCP, interface, Inspector), chamadas, retrabalho e tokens se disponíveis; limites de fidelidade do preview. — PENDENTE: medição de passos/tempo; linha de base da interface na spec 141
- [~] T010 Documentação (README de autoria manual e programática, exemplos, troubleshooting, rollback), `report.md` com regressão consolidada 132–134 e "Para o plano de testes manuais", roadmap e estado da antiga etapa 10, próximo foco; `git diff --check`. — PARCIAL: README (MCP de perfis), `quickstart.md`, `report.md` e roadmap atualizados; regressão Unity consolidada reusa a evidência da 133 (sem C# novo)

## Dependências

Gate → Phase 2 → Phase 3 → Phase 4. Se a execução real não puder ser feita, listar os testes pendentes e não marcar a feature como concluída.
