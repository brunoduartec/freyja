# Tarefas · Usabilidade do Freyja Studio

**Execução iniciada.** Evidências e limitações são registradas em [report.md](report.md).

## Base

- [x] T001 Conferir estado do Git, spec, análise e destinos reais em `specs/104-studio-usabilidade/report.md`. Registrar limites e estado da T021 sem sobrescrever seu trabalho em `101-studio-catalogo-pesca`.
- [x] T002 Registrar uma linha de base dos sete cenários possíveis no editor atual em `specs/104-studio-usabilidade/report.md`, separando observação do usuário de ensaio do agente.
- [x] T003 Definir fixture isolada com duas pastas, dois props, dois clips e subassets, incluindo incompatibilidade e nomes iguais em `specs/104-studio-usabilidade/quickstart.md`.

## US2 · Descoberta por pastas

**Aceite independente:** selecionar pastas, encontrar dois recursos de cada tipo e atualizar após acrescentar um arquivo, preservando identidade e configuração após reabrir.

- [x] T004 [P] [US2] Persistir seleção das pastas Unity como GUID e permitir reselecionar origens inválidas em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofExporter.cs` e `Freyja/ProjectSettings/FreyjaStudioFolders.json`.
- [x] T005 [US2] Enumerar pastas recursivamente com AssetDatabase e subassets AnimationClip, retornando GUID/localFileId, nome, caminho e diagnóstico em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofExporter.cs`.
- [x] T006 [US2] Preparar as seleções e publicar manifesto e GLBs completos por geração, com progresso e falha isolada por item, reutilizando exportação atual em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofExporter.cs`.
- [x] T007 [P] [US2] Expor catálogo por identidade e estado de preparação mantendo as amostras R4 e API MCP em `Tools/FreyjaStudioProof/server.mjs` e `Tools/FreyjaStudioProof/mcp-server.mjs`.
- [x] T008 [US2] Integrar seleção das pastas, atualização, busca, desambiguação, progresso e incompatibilidades em `Tools/FreyjaStudioProof/index.html`, `Tools/FreyjaStudioProof/app.js` e `Tools/FreyjaStudioProof/styles.css`.
- [x] T009 [US2] Verificar subassets, persistência, renomeação com metadados, arquivo inválido, pasta ausente, falha parcial e recuperação da última geração em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/Tests/EditMode/` e `Tools/FreyjaStudioProof/server.test.mjs`.

## US1 · Ajuste visual

**Aceite independente:** com catálogo de fixture, ajustar posição, rotação e escala nas duas mãos, revisar dois instantes, desfazer/refazer e reabrir os mesmos valores.

- [x] T010 [P] [US1] Reorganizar a tela em fluxo de seleção, prévia e ajuste, com modo ativo, controles em português, campos precisos, unidades e funções avançadas acessíveis em `Tools/FreyjaStudioProof/index.html` e `Tools/FreyjaStudioProof/styles.css`.
- [x] T011 [US1] Melhorar gizmo, realce, tamanho e seleção dos eixos e implementar escala uniforme e por eixo em `Tools/FreyjaStudioProof/preview-scene.js`.
- [x] T012 [US1] Integrar os modos, histórico por gesto, pausa/retomada de animação, vista da mão e do personagem e estado sincronizado em `Tools/FreyjaStudioProof/app.js` e `Tools/FreyjaStudioProof/authoring-state.js`.
- [x] T013 [US1] Diferenciar tamanho preparado do modelo e escala do encaixe e mostrar referência visual de Ivo em `Tools/FreyjaStudioProof/app.js` e `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofPropScale.cs`.
- [x] T014 [US1] Marcar mudanças de clip e prop como pendentes, criar decisão única de salvar/descartar/continuar e manter contexto em falha em `Tools/FreyjaStudioProof/app.js`.
- [x] T015 [US1] Implementar aviso de saída e rascunho recuperável com revisão base, reconciliação e comparação de rotação em graus considerando equivalência em `Tools/FreyjaStudioProof/app.js` e `Tools/FreyjaStudioProof/authoring-state.js`.
- [x] T016 [US1] Conferir foco visível, rótulos de eixo, contraste e navegação por teclado em 1280 × 720 e janela abaixo de 900 px em `Tools/FreyjaStudioProof/styles.css` e `Tools/FreyjaStudioProof/index.html`.
- [x] T017 [US1] Verificar comportamento de gizmo, ambas as mãos, escalas, histórico, mudanças isoladas de seleção, falhas e recuperação de rascunho em `Tools/FreyjaStudioProof/authoring-state.test.mjs` e `specs/104-studio-usabilidade/report.md`.

## US3 · Salvar e usar no jogo

**Aceite independente:** salvar uma definição, reabri-la e aplicar a revisão escolhida em dois destinos isolados, conferindo que o primeiro não muda.

- [x] T018 [P] [US3] Criar armazenamento versionável por UUID e revisão em `Freyja/Assets/_Project/Studio/Attachments/`, com `.meta`, escrita atômica e integração AssetDatabase no Editor em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/`.
- [x] T019 [US3] Ligar escrita e leitura condicional à raiz dedicada, validar referências, acesso real e alterações externas, preservar APIs legadas e MCP em `Tools/FreyjaStudioProof/server.mjs` e `Tools/FreyjaStudioProof/mcp-server.mjs`.
- [x] T020 [US3] Implementar importação explícita de definições R5 sem excluir a origem e manter os encaixes de água e pesca em `Tools/FreyjaStudioProof/server.mjs` e `Freyja/Assets/_Project/Editor/FreyjaStudioProof/`.
- [x] T021 [US3] Listar encaixes por personagem, atividade, prop e mão e indicar rascunho, salvo e aplicado para a revisão correta em `Tools/FreyjaStudioProof/app.js` e `Tools/FreyjaStudioProof/index.html`.
- [x] T022 [US3] Selecionar apenas destinos realmente suportados, prever diff, revalidar e aplicar com Undo por revisão em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofAttachmentImporter.cs` e `StudioProofAttachmentState.cs`.
- [x] T023 [US3] Verificar criação, metadados, persistência após reabrir, conflito de revisão, checkout ou alteração externa, destino inválido, rollback e independência água/pesca em `Tools/FreyjaStudioProof/server.test.mjs` e `Freyja/Assets/_Project/Editor/FreyjaStudioProof/Tests/EditMode/`.
- [ ] T024 [US3] Executar aplicação em Unity isolado, conferir mão, TRS, revisão, Undo e Play Mode dos fluxos afetados, inclusive câmera real na resolução do jogo, registrando em `specs/104-studio-usabilidade/report.md`.

## Avaliação e integração

- [ ] T025 Revisar com o usuário no Mac os sete cenários de `specs/104-studio-usabilidade/analise-usabilidade.md`, registrando sucesso, tempo, erros, ajudas e comentários em `specs/104-studio-usabilidade/report.md`.
- [ ] T026 Corrigir os problemas encontrados e repetir os cenários afetados, documentando resultados e limitações em `specs/104-studio-usabilidade/report.md`.
- [x] T027 Atualizar `Tools/FreyjaStudioProof/README.md` com configuração de pastas, preparação, ajustes, salvamento, aplicação e recuperação.
- [ ] T028 Conferir compilação, Console, regressões, assets e `.meta`, registrar evidências em `specs/104-studio-usabilidade/report.md` e integrar a entrega validada à main.

## Dependências

T001–T003 precedem a implementação. T004–T006 e T007 alimentam T008; T009 valida a história. T010 pode ser preparado em paralelo com T004–T007 em arquivos distintos; T011–T017 completam a edição. T018 antecede T019 e T020; T021 e T022 exigem a base de dados e catálogo; T023–T024 verificam a integração. T025 requer as três histórias utilizáveis e a participação do usuário; T026 depende dos achados. T028 exige evidências e a conclusão de T025–T027. A T021 mencionada na R4 é outra tarefa, independente da T021 desta spec.

## Docker · Front e MCP

- [x] T029 Criar imagens e Compose para o serviço Studio e o adaptador MCP em `Tools/FreyjaStudioProof/Dockerfile` e `Tools/FreyjaStudioProof/compose.yaml`, com dependências fixadas para ARM64.
- [x] T030 Configurar comunicação privada, bind em loopback no Mac, credencial, volumes restritos e variáveis de caminhos em `Tools/FreyjaStudioProof/server.mjs` e `Tools/FreyjaStudioProof/mcp-server.mjs`, preservando a execução local.
- [x] T031 Preparar Chromium para a captura no contêiner e tratar falha de WebGL em `Tools/FreyjaStudioProof/capture-runner.mjs` e `Tools/FreyjaStudioProof/Dockerfile`.
- [x] T032 Validar em volumes de fixture: front no navegador, MCP real por stdio, consulta e edição, conflito, imagem aberta pelo cliente, reinício e ausência de Unity. Registrar em `specs/104-studio-usabilidade/report.md`.
- [ ] T033 Validar volume de autoria com Unity, geração de `.meta` e aplicação da revisão escolhida em `specs/104-studio-usabilidade/report.md`.
- [x] T034 Documentar instalação, inicialização, configuração do Codex, volumes, credenciais e encerramento em `Tools/FreyjaStudioProof/README.md`.

T029–T031 antecedem T032. T033 depende de T032 e da integração de armazenamento da US3. T034 e os aceites Docker devem estar concluídos antes de T028.
