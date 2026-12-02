# Tasks: Interaction Point Editor 09C

**Status**: planejado; não iniciar sem a aceitação da 133. **Regra de progresso**: marcar cada task `[X]` com evidência curta.

## Phase 1: Gate e inventário

- [ ] T001 Confirmar a 133 aceita e na `main`; inventariar as ferramentas MCP existentes e as pendências da 116 aplicáveis (T003/T015/T016: imagem aberta no cliente real); registrar em `quickstart.md`.

## Phase 2: MCP de perfis (US1)

- [ ] T002 [P] Testes do servidor MCP e smoke: buscar objetos/ações/perfis, contrato e revisões, criar/editar perfil e slots, validar, exportar, conflito 412, erros por campo, paginação.
- [ ] T003 Implementar as ferramentas MCP de perfil sobre a API (sem escrita paralela) e a captura contextual identificada (revisão, geração, slot, instante) com a preparação compartilhada.
- [ ] T004 Abrir a imagem de uma captura no cliente MCP real (Codex ou Claude Code) e registrar a evidência; se não houver suporte, documentar o caminho mínimo.

## Phase 3: Fluxos reais (US2)

- [ ] T005 Fluxo A: humano cria o perfil na interface → agente revisa/altera pela API → Studio mostra a revisão nova; edição simultânea e conflito.
- [ ] T006 Fluxo B: agente cria o perfil por MCP → captura → humano revisa → aplicação pelo controle Unity → execução pela agenda; evidência de jogo.
- [ ] T007 Jogo: dois perfis (manual e programático) pelo mesmo pipeline, várias instâncias, competição por slot, caminho inacessível, cancelamento/desativação/troca de rotina; Player.

## Phase 4: Catálogo e documentação (US3)

- [ ] T008 Catálogo real mínimo de perfis (banco, poço, cais) com Composer, attachments e agenda; assets ausentes e diferenças de proporção registrados.
- [ ] T009 Medir passos/tempo de autoria (MCP, interface, Inspector), chamadas, retrabalho e tokens se disponíveis; limites de fidelidade do preview.
- [ ] T010 Documentação (README de autoria manual e programática, exemplos, troubleshooting, rollback), `report.md` com regressão consolidada 132–134 e "Para o plano de testes manuais", roadmap e estado da antiga etapa 10, próximo foco; `git diff --check`.

## Dependências

Gate → Phase 2 → Phase 3 → Phase 4. Se a execução real não puder ser feita, listar os testes pendentes e não marcar a feature como concluída.
