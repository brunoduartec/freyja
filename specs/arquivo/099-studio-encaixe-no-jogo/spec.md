# Freyja Studio R2 · Aplicar o encaixe do balde de Ivo no jogo

**Branch** `main`

**Data** 28/11/2026

**Estado** Implementada e validada em 28/11/2026 · [relatório](report.md)
**Origem** [Roadmap revisado](../../../docs/freyja-studio/FREYJA_STUDIO_ROADMAP.md#etapas-revisadas), [prova R1](../../098-studio-prova-encaixe/spec.md) e os recortes dos prompts 02, 03, 05 e 06.

**Objetivo.** No Freyja Studio, o autor escolhe em qual mão Ivo segura o balde e ajusta como ele fica preso. O encaixe salvo chega à coleta de água na cena principal. O autor pode conferir o que será aplicado e restaurar o encaixe anterior.

## Cenários de uso e teste

### P1 · Escolher a mão e ajustar o prop no editor

O autor abre Ivo com o balde, escolhe **Mão direita** ou **Mão esquerda** e ajusta posição, rotação e escala nos três eixos locais da mão selecionada. Pode arrastar os eixos, anéis e alças do gizmo ou editar os campos numéricos; os dois controles permanecem sincronizados. A prévia atualiza na hora, com a animação tocando ou pausada. Ao salvar e reabrir, a mão e os valores são restaurados.

### P1 · Salvar o encaixe por um script

O editor e um script local autorizado consultam a mesma definição. O script grava uma mudança conhecida no encaixe. Ao reiniciar o serviço, o autor reabre a revisão e encontra a mão, os valores e as referências gravados. Se dois clientes tentarem atualizar a mesma revisão, a segunda gravação é rejeitada e o primeiro ajuste continua disponível.

### P1 · Conferir, aplicar e desfazer no Unity

O autor escolhe a revisão e o vínculo de Ivo com `collect_water` em `Ilha_Principal`. Antes de confirmar, vê o destino, o prefab do prop, a mão e os valores anteriores e propostos. Após aplicar, o Unity indica a revisão em uso. Reimportar a mesma revisão apresenta zero mudanças. Desfazer restaura o prefab, a mão e os valores anteriores. Se houver edição local desde a última aplicação, o autor vê a divergência e precisa decidir como proceder.

### P1 · Ver o resultado durante a atividade

Em Play Mode, Ivo equipa o balde na mão escolhida com o ajuste aplicado, aproxima-se da fonte, coleta água, libera a fonte, transporta o balde e o desequipa no fim. O cancelamento e a desativação ou destruição do NPC durante a execução também liberam o balde e a reserva sob sua responsabilidade. A pesca continua equipando e soltando a vara como antes.

### Casos de borda

- Versão desconhecida, referência ausente ou ambígua, rig ou osso incompatível, transformação inválida e destino alterado geram diagnóstico específico antes de qualquer aplicação.
- Se a mão selecionada não puder ser resolvida no rig, o editor informa qual mão está indisponível e bloqueia a gravação desse encaixe.
- Se uma falha ocorrer após o início da aplicação, o destino e a revisão aplicada voltam ao estado anterior.
- Um cliente sem autorização ou uma leitura ou escrita fora das pastas permitidas recebe uma recusa e nenhum dado é alterado.

## Requisitos

### Requisitos funcionais

- **RF-01.** Reutilizar o manifesto da amostra e as convenções verificadas na R1. A definição precisa identificar personagem, rig, clip de referência, prop, mão, posição, rotação, escala, versão e revisão. Os identificadores dos assets e subassets precisam sobreviver à ida e à volta sem perda de precisão.
- **RF-02.** Oferecer consulta, validação, gravação condicional e exportação da definição versionável pelo serviço local, com o mesmo contrato para o visualizador e o script autorizado. Os arquivos de prévia são regeneráveis e ficam separados do documento de autoria.
- **RF-03.** Validar as referências no Unity e mostrar uma prévia das mudanças antes de aplicá-las. Registrar a revisão aplicada, detectar divergências locais e permitir desfazer a aplicação. A definição salva é a fonte dos valores importados e a configuração do jogo conserva o prefab e os valores da revisão aplicada.
- **RF-04.** Aplicar o ajuste exclusivamente ao vínculo do balde de Ivo em `collect_water`, incluindo o prefab exato referenciado pelo manifesto, com o ciclo de equipar e desequipar existente. O clip de referência identifica a prévia. As receitas, a animação em jogo e o encaixe da vara conservam seu comportamento.
- **RF-05.** Oferecer no editor a seleção da mão direita ou esquerda de Ivo e controles de posição, rotação e escala por eixo no espaço local da mão. Um gizmo de translação, rotação e escala permite manipular o balde diretamente; seus valores e os campos numéricos ficam sincronizados. A prévia exibe o balde preso à mão selecionada e cada ajuste fica visível durante reprodução e pausa. O documento grava a mão e os valores usados tanto na prévia quanto na aplicação.

### Entidades

- **Definição de encaixe** — Documento de autoria com identidade, transformação e revisão.
- **Vínculo de aplicação** — Destino explícito para o balde de Ivo na coleta de água, com registro da revisão aplicada.

## Critérios de sucesso

- **CS-01.** Uma mudança gravada por script reaparece com os mesmos valores e referências após reiniciar e reabrir. Duas gravações concorrentes da mesma revisão geram um sucesso e um conflito.
- **CS-02.** Uma importação mostra o antes e o depois para prefab, mão e transformação, aplica apenas ao destino confirmado, gera zero mudanças ao repetir a revisão e restaura o estado anterior ao desfazer. Uma referência inválida ou uma falha durante a aplicação deixa o destino íntegro.
- **CS-03.** Duas execuções separadas da coleta na cena principal, uma para cada mão, exibem um único balde na mão configurada com o ajuste importado. O balde e a reserva são liberados conforme a receita no fluxo normal, no cancelamento e na desativação ou destruição do NPC. Uma execução de pesca confirma que a vara continua funcionando.
- **CS-04.** No editor, o autor alterna entre as duas mãos e vê o balde acompanhar a escolhida. Arrastar os controles de mover, girar e escalar, ou editar os campos numéricos, atualiza a mesma prévia e mantém os valores sincronizados. Ao reabrir o encaixe, a mão e os valores conferem com o que foi salvo.

## Premissas e escopo

- A `main` agora contém a coleta de água da 097 e a prova reutilizável da 098, integradas antes da implementação R2. O componente de Ivo na cena principal já referencia o balde de produção.
- O aceite se concentra em um personagem, uma atividade e um prop por execução, com as duas mãos disponíveis como alternativas. A convenção de transformação da R1 é reaproveitada e o mapeamento da mão esquerda é verificado na R2. Catálogo geral, MCP e alterações em rotinas ficam para etapas próprias.
