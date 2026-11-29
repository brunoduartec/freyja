# Tarefas · Referência de escala para props

**Branch** `102-studio-escala` · [Spec](spec.md) · [Plano](plan.md) · [Roteiro de validação](quickstart.md)

## Fase 1 · Preparação

- [x] T001 Abrir o projeto Unity correto, identificar balde, vara e Ivo pelos campos do exportador em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofExporter.cs` e registrar a base da validação em `specs/102-studio-escala/report.md`. Projeto e cena principal confirmados, com as três referências de assets presentes.

## Fase 2 · Base comum

- [x] T002 [P] Medir os vértices das malhas estáticas na base de preparo, com pivô e escala interna preservados. Medir Ivo em pose fixa e liberar as instâncias temporárias em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofPropScale.cs`. Ivo medido em 1,77 e limites dos dois props confirmados.
- [x] T003 [P] Implementar leitura e gravação atômica dos fatores por GUID e ID local, com idempotência, validação de fator e diagnóstico de perfis ilegíveis em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofPropScaleProfiles.cs`, usando `Freyja/ProjectSettings/FreyjaStudioPropScales.json`. Fatores recuperados em nova instância, após renomeação e com identidades independentes.

## Fase 3 · US1 · Consultar, guardar e reusar a escala (P1)

**Aceite independente.** O balde e a vara exibem medidas e proporção em relação a Ivo. A reexportação usa o fator salvo. Um terceiro modelo começa com seu próprio fator. As medidas da tabela batem com o prefab e o GLB preparados.

- [x] T004 [P] [US1] Exibir tabela com balde, vara, modelos com perfil e modelo selecionado, deduplicados por identidade. Ligar fator, dimensões finais, altura de Ivo, avisos e ação **Guardar fator** em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofExporter.cs`. Janela e dimensões conferidas na captura do Editor.
- [x] T005 [P] [US1] Preparar o derivado com raiz neutra e escala abaixo da raiz. Preservar pivô, materiais e escala importada, validar destinos e limpar somente saídas parciais da tentativa em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofPropScale.cs`. Dimensões do derivado, pivô de raiz e rollback verificados.
- [x] T006 [US1] Ligar **Preparar e exportar** ao fluxo UnityGLTF existente, aplicar a mesma política de materiais da amostra do balde e devolver os caminhos do prefab e do GLB em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofExporter.cs`. GLBs avulsos e geração R4 conferidos com limite de 1% por eixo.
- [x] T007 [US1] Executar o roteiro em cópia descartável, comparar medidas dos dois props, reabrir e reexportar um fator salvo, incluir um terceiro modelo e conferir entradas inválidas. Verificar a variante no navegador e o diagnóstico para o encaixe de outra identidade. Registrar evidências em `specs/102-studio-escala/report.md`. Prévia, gesto do gizmo, gravação e reabertura confirmados na cópia.

## Fase 4 · Documentação e integração

- [x] T008 Atualizar o guia em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/README.md`, registrar compilação e Console em `specs/102-studio-escala/report.md` e integrar a entrega validada à `main`. Guia atualizado, compilação e integração local verificadas.

## Dependências e estratégia

T001 antecede a base. T002 e T003 podem avançar juntas. T004 e T005 podem avançar juntas após a base. T006 reúne a tabela e o preparo. T007 e T008 fecham o fluxo após T006.

O MVP é a US1 e termina com uma exportação reaproveitando o fator salvo. A prova com a R4 usa uma cópia descartável para confirmar que o mesmo prefab alimenta a prévia. O GLB avulso atende modelos sem atividade associada.
