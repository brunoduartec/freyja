# Tarefas — pontos de rotina v3

Os pontos foram revalidados na cena da spec 202 em um Editor isolado. O [relatório atualizado](../arquivo/202-npcs-v3/evidencias/ids-201-revalidacao.json) registra 28 IDs, 33 resoluções e seis slots válidos. A maior distância medida à malha da v3 foi de 0,000031 m. As coordenadas de venda e cisterna já incluem os ajustes da 202.

## Preparação
- [X] T001 Confirmar aprovação, casa Moura, cisterna e integração de 200 em `specs/201-pontos-rotina-v3/spec.md`.
- [X] T002 Inventariar resolução de IDs, dados e cena em `specs/201-pontos-rotina-v3/research.md`.

## US1 — Locais e atividades das agendas na v3

Aceite: IDs das agendas resolvidos segundo seu tipo, pontos e slots ativos até 0,5 m da NavMesh; agendas sem alterações.

- [X] T003 [US1] Configurar pontos e regiões na rede v3 em `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`, incluindo `front_L4` na casa Moura e água na cisterna.
- [X] T004 [US1] Configurar registry e provider com agendas existentes em `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`.
- [X] T005 [US1] Posicionar dois bancos, pesca no cais e coleta na cisterna, com slots, em `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`.
- [X] T006 [US1] Verificar os IDs, posições e slots no Editor e gerar `specs/201-pontos-rotina-v3/evidencias/ids.json`.

## Finalização
- [X] T007 Verificar ausência de diff nas agendas, compilação, Console e fluxo em Play Mode. A base combinada com a 202 passou na revalidação dos pontos. A [execução isolada](../arquivo/202-npcs-v3/evidencias/dia-pos-ajuste.json) concluiu a coleta de Ivo e o uso dos bancos. Compilação sem falha e estado final do Console com zero erros e avisos. Os problemas gerais de percurso continuam na 202.
- [ ] T008 Revisar diff e integrar à `main` após validação em `specs/201-pontos-rotina-v3/tasks.md`.

Sequência T001→T002→T003→T004→T005→T006→T007→T008. Sem edição paralela da cena.

## Revalidação independente

Em Play Mode, os 15 controladores inicializaram com o registry compatível após restaurar a rede antiga e criar um registry separado para a v3. Porém, `NavMesh.CalculatePath` de cada NPC para o primeiro approach de cada um dos quatro SmartObjects retornou 60 caminhos parciais em 60: os moradores ainda na ilha antiga não alcançam os objetos movidos para a v3. As atividades completas não foram executadas. T007 e T008 permanecem abertas; não integrar como entrega validada enquanto essa regressão estiver presente.

O relatório contém 28 IDs distintos, 33 linhas e seis slots, sem falhas de proximidade; `front_L4` aponta para Moura e água para a cisterna. `home` retorna três pontos na Batista sem seleção individual por NPC. Compilação sem falha; agendas sem diff. Console ao final: zero erros e dois avisos (Graphics Ring Buffer e Account API); antes dos testes foram observados seis erros preexistentes de metadados do UnityGLTF e dois avisos. Editor devolvido ao Edit Mode com cena salva.

Evidência T002–T006: [ids.json](evidencias/ids.json), gerado no Editor por [validar-ids.cs](evidencias/validar-ids.cs): 28 IDs distintos, 33 resultados por tipo e seis approaches de slots, sem falhas de proximidade; provider carrega. `home` não seleciona NPC; registry e walkers antigos foram preservados, e a v3 possui registry/provider separado. Os SmartObjects existem apenas na v3 para evitar IDs duplicados no registry global; as atividades antigas podem não alcançá-los até E5. Testes de Play Mode e Console ficam em T007.
