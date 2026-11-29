# Roteiro de validação

## Fixture isolada

Use um projeto temporário/copied Unity com Ivo e o package GLTF do projeto. Não salve alterações na cena principal. Configure estas raízes:

| Raiz | Conteúdo de aceitação | Resultado esperado |
|---|---|---|
| `Assets/__StudioFixture/Animations` | Subpastas `Importados` e `Clips`; pelo menos dois `AnimationClip` humanoides, um como subasset de um FBX e outro asset independente. Incluir dois clips com o mesmo nome em caminhos diferentes e um clip incompatível. | IDs GUID/localFileId distintos, caminho visível, diagnóstico de incompatibilidade e identidade estável após mover/renomear com o `.meta`. |
| `Assets/__StudioFixture/Props` | Subpastas `Ferramentas` e `Recipientes`; dois prefabs/modelos válidos, com dimensões e pivôs diferentes, e um arquivo inválido. Repetir um nome em dois caminhos. | Busca desambigua pelo caminho, escala preparada registrada, prévia para os itens válidos e falha isolada para o inválido. |

Use dados de fixture do próprio teste HTTP para criar as mesmas duas animações e dois props publicados (GLBs pequenos). As duas raízes e saídas temporárias são independentes das pastas de produção. Destrua a fixture de Unity e os volumes temporários ao terminar; preserve somente os relatórios de teste.

## Roteiro

1. Registrar versão do Unity, navegador, duas raízes configuradas e a linha de base do editor existente. Marcar observações do usuário separadamente do ensaio automatizado.
2. Selecionar as pastas, preparar dois pares, filtrar recursos, acrescentar um item e atualizar. Renomear com `.meta`, testar item inválido e indisponível. Verificar a persistência das pastas e preservação da última geração válida.
3. No navegador, ajustar ambos os lados e três modos com o gizmo, comparar tamanho uniforme e por eixo, campos, desfazer/refazer, reprodução, diferentes instantes, detalhe e corpo inteiro. Revisar teclado e janela estreita.
4. Salvar uma definição em `Assets/_Project/Studio/Attachments/`, verificar o JSON e `.meta`, reabrir e resolver concorrência, saída e recuperação de rascunho. Importar uma definição R5 em fixture.
5. Aplicar revisões separadas em `collect_water` e `fish` no Unity isolado. Conferir diff, Undo, estado, mão e TRS, falha recuperável e regressão do primeiro vínculo. Conferir compilação, Console e Play Mode do fluxo alterado.
6. Executar os sete cenários de [avaliação](analise-usabilidade.md#avaliação-com-o-usuário) com o usuário. Registrar tempos, dificuldades e resultados, corrigir os problemas observados e repetir as partes afetadas.
7. Executar testes pertinentes de Node e Edit Mode descritos em `tasks.md`, registrar evidências e limitações e integrar a entrega validada à main.
