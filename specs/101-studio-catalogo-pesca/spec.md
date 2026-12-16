# Especificação · Freyja Studio R4 · Catálogo e segundo encaixe

**Branch** `101-studio-catalogo-pesca`\
**Data** 29/11/2026\
**Estado** Planejamento autorizado. Implementação aguarda troca da sessão para Luna.\
**Base** [Roadmap do Studio](../../docs/freyja-studio/FREYJA_STUDIO_ROADMAP.md#etapas-revisadas) e [entrega R3](../arquivo/100-studio-revisao-visual/report.md)

A R4 prova que o Studio atende duas atividades reais de Ivo. O autor ajusta o novo modelo de vara fornecido pelo usuário e leva a revisão ao jogo pelo mesmo fluxo usado para o balde. A atividade de pesca e sua vara anterior já foram verificadas na [R2](../arquivo/099-studio-encaixe-no-jogo/report.md).

## Cenários de uso e verificação

### US1 · Ajustar a vara e aplicá-la à pesca (P1)

O autor seleciona Ivo, a nova vara e a animação de referência da pesca. Escolhe a mão, ajusta posição, rotação e escala com o gizmo ou campos, revisa em movimento e salva. Depois confere o diff no Unity e aplica a revisão a Ivo na atividade de pesca.

**Verificação independente.** Usar a pega atual como referência, ajustar a nova vara na mão de Ivo e conferir a escala, a orientação e os materiais na câmera do jogo. Confirmar as duas atividades em Play Mode.

1. **Dado** um ajuste salvo, **quando** o autor alterna para o balde e reabre a vara, **então** o Studio recupera a revisão, a mão e a transformação da vara. Se ainda houver rascunho, a troca oferece salvar, descartar ou cancelar.
2. **Dado** um ajuste de vara com mudança visível, **quando** o autor o importa e observa a pesca em Play Mode, **então** Ivo usa o encaixe na mão escolhida, solta a vara ao terminar ou cancelar e libera a reserva. Reaplicar a mesma revisão não gera novo diff.
3. **Dado** o encaixe de balde já aplicado, **quando** o autor aplica, desfaz ou refaz o ajuste da vara, **então** a revisão, a mão e a transformação do balde permanecem iguais e a coleta continua funcionando.

### US2 · Localizar e reexportar as duas amostras (P2)

O autor exporta uma seleção explícita do Unity e filtra a biblioteca por personagem, animação ou prop. A biblioteca mostra as combinações disponíveis e identifica o que falta para revisar uma amostra.

**Verificação independente.** Renomear e depois invalidar um asset de uma amostra de teste, reexportando após cada mudança para conferir o vínculo e o diagnóstico.

1. **Dado** um asset renomeado com o mesmo `.meta` e a mesma identidade do subasset, **quando** o autor reexporta, **então** o rótulo muda e as definições salvas continuam apontando para o mesmo item, sem duplicatas.
2. **Dada** uma referência removida, incompatível ou indisponível para prévia, **quando** o autor revisa o encaixe, **então** o Studio indica qual item causou o problema, preserva o documento e impede a aplicação inválida. A outra atividade continua disponível quando suas referências estão válidas.

### Casos de borda

- Se uma reexportação falhar, a última geração completa continua servindo as amostras válidas. O Studio sinaliza referências desatualizadas e mantém o rascunho.
- Se o destino estiver ausente, duplicado ou tiver mudado desde a revisão, o Unity aponta o problema antes de alterar qualquer encaixe.
- Se o uso local do clip de pesca no Studio não puder ser confirmado, registrar a limitação e levar uma alternativa à aprovação antes de substituir a amostra de aceite.

## Requisitos

- **RF-001.** Disponibilizar o novo modelo da vara no Unity e na prévia do Studio, com materiais e texturas. Exportar uma seleção que cubra Ivo, balde, a nova vara e os clips autorizados de cada atividade. Informar quais combinações de rig, clip, prop e mão podem ser revisadas e listar referências faltantes ou incompatíveis.
- **RF-002.** Buscar e filtrar os itens exportados. Preservar a identidade do asset entre reexportações que mantenham sua identidade no Unity, inclusive quando o nome ou caminho mudar.
- **RF-003.** Manter uma definição e um estado de revisão independentes para cada encaixe. Usar a pega atual da pesca como referência, com ajuste próprio para o novo modelo. Reusar a troca de mão, a prévia animada, o gizmo, os campos de transformação e o fluxo de salvar e reabrir. O estado de aplicação deve identificar o encaixe efetivamente confirmado.
- **RF-004.** Mostrar o diff e aplicar apenas ao destino explícito. Preservar Undo/Redo, reimportação sem mudança e o encaixe já existente do balde.
- **RF-005.** Comparar no Mac a mesma tarefa de criar, revisar e corrigir a pega nos fluxos Studio e Unity atual. Registrar tempo por etapa, passos manuais, retrabalho, custo de exportação e captura local autorizada, tempo de troca e memória durante as trocas.

### Entidades

- **Amostra** reúne personagem, animação, prop e mãos disponíveis para a prévia.
- **Definição de encaixe** guarda a revisão, o prop, a mão e a transformação. Sua aplicação identifica o personagem e a atividade no jogo.

## Critérios de sucesso

- **CS-001.** As duas definições salvas reabrem com os valores gravados. Em Play Mode, Ivo usa o novo modelo na mão escolhida com o ajuste salvo e solta a vara no término e no cancelamento. A coleta mantém a revisão anterior do balde e conclui com sua limpeza normal.
- **CS-002.** Repetir a exportação após renomear uma referência mantém a contagem de itens e o vínculo salvo. Invalidar uma referência gera diagnóstico e bloqueia o encaixe afetado sem alterar a outra definição.
- **CS-003.** Em 10 ciclos completos de troca entre balde e vara, a quantidade de recursos ativos de cena e controles volta à mesma contagem ao retornar à mesma amostra. Registrar também a memória observada e as medições comparáveis dos dois fluxos para decidir se vale ampliar a biblioteca.

## Premissas e limites

- A fonte do novo modelo é o GLB local `TripoAi/vara/tripo_convert_4750f858-e0a1-4dda-9787-e30e59022c6e.glb`, com texturas incorporadas. O arquivo fonte está na pasta ignorada pelo Git. A entrega deve incluir os assets preparados que o Unity precisa para usar a vara em outro checkout.
- O recorte usa o rig existente de Ivo, com a pesca em `world_ivo/fish` e a coleta em `world_ivo/collect_water`. A referência inicial da pesca é o clip de `fish_loop`. A [R1](../098-studio-prova-encaixe/research.md#amostras-e-identidade) registra a pendência de comprovação do uso do clip de terceiros. Prévia e capturas desta entrega são locais e limitadas a conteúdo autorizado.
- O catálogo cobre as duas atividades selecionadas. Catálogo geral, edição de animações, vários props simultâneos e autoria por agente via MCP ficam fora da R4.
