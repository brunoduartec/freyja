# Tasks · R5 autoria visual por agente

**Evidências.** [Relatório de aceite](report.md).

## Fase 1 · Sondas e amostra

- [x] T001 Confirmar stdio, descoberta de ferramenta e abertura de um PNG sintético no cliente MCP real. Registrar versão, mecanismo e eventual bloqueio em `specs/103-studio-autoria-mcp/report.md`.
- [x] T002 [P] Confirmar autorização para o cliente inspecionar a amostra e reproduzir uma prévia WebGL em Chromium isolado. Se necessário, usar navegador visível ou outra amostra autorizada. Registrar parâmetros e resultado em `specs/103-studio-autoria-mcp/report.md`.

## Fase 2 · Serviço compartilhado

- [x] T003 Restringir o servidor a recursos publicados, origens permitidas e operações autorizadas, com validação de caminhos reais e raiz de dados isolável em `Tools/FreyjaStudioProof/server.mjs`.
- [x] T004 Implementar criação por UUID, listagem por amostra, leitura, validação e atualização condicional, reutilizando normalização, validação de manifesto e escrita atômica. Preservar os slots legados em `Tools/FreyjaStudioProof/server.mjs`.
- [x] T005 Verificar criação e atualização independentes, conflito de mesma revisão, compatibilidade legada e rejeições de acesso e entrada em `Tools/FreyjaStudioProof/server.test.mjs`.

## Fase 3 · US1 · Agente ajusta olhando a prévia

**Aceite independente.** O cliente cria um encaixe, abre a imagem, corrige um desvio observado e abre a captura da revisão corrigida.

- [x] T006 [P] [US1] Registrar as ferramentas de catálogo, leitura e autoria via stdio e encaminhar as chamadas à API com diagnósticos em `Tools/FreyjaStudioProof/mcp-server.mjs`. Fixar SDK compatível em `Tools/FreyjaStudioProof/package.json` e no lock.
- [x] T007 [P] [US1] Compartilhar o preparo da pose e a captura da R3 com uma página de renderização local em `Tools/FreyjaStudioProof/capture-preview.html` e `Tools/FreyjaStudioProof/capture-preview.js`, mantendo a captura manual em `Tools/FreyjaStudioProof/app.js`.
- [x] T008 [US1] Resolver o snapshot no serviço e executar a captura em Chromium isolado com timeout e limites. Revalidar geração e revisão antes de publicar, inclusive após falha ou mudança concorrente. Integrar `Tools/FreyjaStudioProof/capture-runner.mjs` a `Tools/FreyjaStudioProof/server.mjs`.
- [x] T009 [US1] Entregar PNG e metadados no cliente com `capture_attachment` em `Tools/FreyjaStudioProof/mcp-server.mjs`. Verificar rejeições de referência, revisão, geração e renderização em `Tools/FreyjaStudioProof/server.test.mjs`.
- [x] T010 [US1] Executar a demonstração em cliente real e documentar chamadas, inspeção visual, motivação da correção e revisão antes/depois em `specs/103-studio-autoria-mcp/report.md`.

## Fase 4 · US2 · Autor revisa e aplica

**Aceite independente.** Partir de um documento criado como fixture, abrir, ajustar, exportar e aplicar a revisão escolhida.

- [x] T011 [P] [US2] Exportar um snapshot verificado pelo serviço e pelo adaptador em `Tools/FreyjaStudioProof/server.mjs` e `Tools/FreyjaStudioProof/mcp-server.mjs`.
- [x] T012 [P] [US2] Acrescentar seleção explícita de snapshot no importador preservando o fluxo legado e reaproveitando o diff e a validação de destino em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofAttachmentImporter.cs`.
- [x] T013 [US2] Selecionar o documento por amostra e ID no Studio, reutilizar edição e conflito e baixar a revisão escolhida em `Tools/FreyjaStudioProof/app.js` e `Tools/FreyjaStudioProof/index.html`.
- [x] T014 [US2] Validar exportação de revisão vencida e completar revisão, diff, aplicação e confirmação no Unity isolado. Registrar destino, mão, TRS, revisão, compilação e Console em `specs/103-studio-autoria-mcp/report.md`.

## Fase 5 · Guia e integração

- [x] T015 Documentar instalação, configuração do cliente, exemplo de autoria, aprovação humana e erros em `Tools/FreyjaStudioProof/README.md`.
- [x] T016 Conferir critérios da spec, regressões do fluxo legado e evidências em `specs/103-studio-autoria-mcp/report.md`. Integrar a entrega validada à `main`.

## Dependências e paralelismo

T001 e T002 podem avançar em paralelo. T003 → T004 → T005 preparam as duas histórias. Em US1, T006 e T007 podem avançar em paralelo. T008 exige T007, T009 exige T006 e T008, e T010 exige T001, T002 e T009. Em US2, T011 e T012 podem ser preparadas em paralelo após a base, com T011 após T006 por compartilhar o adaptador. T013 requer T011. T014 requer T012 e T013. A validação de US2 usa um documento de fixture e independe da aprovação visual de US1.

O primeiro incremento é US1, com captura real no cliente. US2 fecha a entrega ao Unity e T016 exige os dois aceites.
