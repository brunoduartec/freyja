# Plano de implementação · Freyja Studio R2

**Branch** `main`\
**Data** 28/11/2026\
**Spec** [spec.md](spec.md)

## Resumo

Estender a amostra R1 para persistir a mão escolhida junto da transformação local do balde, aplicar essa definição ao vínculo de coleta de água de Ivo no Unity e expor conflitos e reversão. A atividade seleciona mão e transformação por configuração própria do balde, preservando a configuração de pesca e o ciclo de execução existente.

## Contexto técnico

**Linguagens e versões** C# no Unity 6000.3.25f1; JavaScript ESM em Node; Three.js 0.181.2.

**Dependências existentes** UnityGLTF 2.25.1 para a amostra; Humanoid Animator e Activity Ports para execução; servidor HTTP local e interface Three.js da R1.

**Persistência** Documento de encaixe JSON com revisão otimista; o componente de execução da cena conserva a configuração aplicada. Nenhum banco de dados.

**Validação** Simulador .NET existente para o contrato e ciclo de atividade, testes de Edit Mode para validação/aplicação/Undo e Play Mode para coleta nas duas mãos e regressão da pesca.

**Plataformas** macOS para autoria local e Unity Editor; o conteúdo de runtime permanece multiplataforma.

**Escopo e restrições** Um personagem, um prop e uma atividade. Posição, rotação e escala são locais à mão selecionada. IDs Unity são preservados como strings. O Unity continua dono da configuração consumida pelo jogo. Nenhuma alteração ao executor de pesca é necessária.

## Decisões de projeto

1. Reusar o exportador, manifesto, viewer, serviço e documento R1. Incluir as duas mãos Humanoid disponíveis no manifesto e validar a mão escolhida contra esse catálogo. Usar `TransformControls` da versão Three.js já instalada para mover, girar e escalar o prop e sincronizar as alterações com os campos numéricos.
2. Estender o documento R1 com identidade semântica/caminho da mão. O serviço continua a validar entrada e usar revisão/ETag existente, sem novo armazenamento ou protocolo.
3. Aplicar a revisão por um fluxo explícito no Unity Editor ao componente de execução identificado. Validar o documento e destino, mostrar antes/depois, aplicar o prefab, a mão e o TRS específicos do balde como uma operação com Undo e registrar a revisão aplicada.
4. Deixar as configurações de prop genérico e de pesca intactas. O coletor consulta a configuração própria do balde somente para `collect_water`.
5. Verificar os bindings do pacote 097 e a saída R1 na `main` antes de codificar. Os artefatos exportados locais ficam em `Tools/FreyjaStudioProof/previews/` e os documentos em `Tools/FreyjaStudioProof/data/`.

## Constituição

- Usar Unity Editor para alterações e validação de jogo.
- Manter fontes próprias em `Assets/_Project/` e seus metadados.
- Preservar a cena principal e assets originais, usando Undo para importação.
- Registrar teste e evidência em `specs/099-studio-encaixe-no-jogo/`.

**Gate** Aprovado. A mão esquerda precisa existir no Humanoid do mesmo Avatar. Se não existir, o importador e a UI desabilitam essa opção com diagnóstico, preservando a mão direita.

## Estrutura de projeto afetada

```text
Freyja/Assets/_Project/Editor/FreyjaStudioProof/  importação, validação e Undo
Freyja/Assets/_Project/Scripts/NpcScheduling/Unity/  mão e transformação por atividade
Freyja/Assets/_Project/Scenes/Ilha_Principal.unity  revisão aplicada ao binding de Ivo
Tools/FreyjaStudioProof/  manifesto, UI, serviço e documento
Tools/NpcScheduleSimulator/  validação do contrato e regressão de atividade
specs/099-studio-encaixe-no-jogo/  contratos, guia e resultados
```

## Complexidade adicional

Não foi introduzida nova plataforma, serviço, armazenamento ou migração de rotinas. O assembly Edit Mode do Studio usa reflexão para testar os scripts Unity que permanecem nos assemblies pré-definidos do projeto; isso evita migrar o runtime ou o importador para novos assemblies apenas para permitir referências dos testes. As fixtures guardam as identidades e caminhos da amostra Ivo/balde usada pela feature.
