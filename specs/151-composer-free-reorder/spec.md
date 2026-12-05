# Feature Specification: Reordenação livre de clips no compositor

**Feature Branch**: `151-composer-free-reorder` (ainda não criada)
**Created**: 2026-12-05 · **Status**: Aprovada em 05/12/2026 com as duas recomendações (fase segue a posição; loop fora da Execução é recusado).
**Input**: "Quero que o drag and drop me permita posicionar onde eu quiser a animação e que seja possível ir subindo e descendo as animações o quanto eu quiser" (tentativa de pôr um idle no começo e outro no fim da ação "Sentar no banco").

## Problema
Hoje `moveSequenceSegment` recusa qualquer movimento que quebre a ordem Entrada → Execução → Saída (`assertPhaseOrder`). Um clip novo nasce em Execução; para pô-lo antes de um segmento de Entrada o autor precisa antes trocar o seletor de Fase, e a recusa aparece só numa linha de status fácil de perder. Arrastar e Subir/Descer parecem "não funcionar".

## Proposta (a decidir)
**A fase passa a seguir a posição.** Mover um clip nunca é recusado por causa da ordem das fases; o sistema recalcula a fase do clip movido:
- antes do primeiro segmento de **Execução** → **Entrada**;
- depois do último segmento de **Execução** → **Saída**;
- entre segmentos de Execução → **Execução**.
O seletor de Fase continua como atalho e a regra "sequência não decrescente" segue valendo no documento salvo (nada muda no formato nem na API).

## User Stories
1. **Arrastar para qualquer posição (P1)**: na timeline e na lista, o clip pode ser solto em qualquer ponto; uma linha de destino mostra a posição e a fase resultante ("vai virar Entrada") antes de soltar.
2. **Subir/Descer sem limite (P1)**: os botões e as setas movem uma posição por vez até as pontas; cada passo atualiza a fase e avisa quando ela muda.
3. **Recusa explicada no lugar (P2)**: o que continua inválido (clip em loop fora da Execução; ação v1–v3 sem fases; limite de 6) mostra a razão junto ao clip, não só na barra de status.

## Regras e casos de borda
- Clip **em loop** só é aceito em Execução: soltar fora dela é recusado com a razão (o clip volta ao lugar). Para idle de começo/fim, use clip sem loop.
- Se o clip movido é o único em Execução, ele mantém Execução (a ação precisa de ao menos uma).
- Segmentos "Ir até" seguem as regras atuais (sem dois seguidos).
- Ações v1–v3 (sem fases) reordenam livremente como hoje.
- Desfazer a mudança de fase junto com a posição não precisa de histórico novo: o rascunho é só reordenado.

## Requisitos
- **FR-001** `moveSequenceSegment` aceita qualquer índice e devolve a sequência com a fase do clip movido recalculada; função pura e testada.
- **FR-002** Drag (timeline e lista), setas e botões chamam a mesma operação.
- **FR-003** Indicador de destino com a fase resultante durante o arrasto.
- **FR-004** Regras de loop, "Ir até" e limite continuam, com mensagem junto ao clip.
- **FR-005** Sem mudança no schema da ação, na API, no catálogo ou no Unity.

## Critérios de sucesso
- **SC-001** "Sentar no banco" ganha um idle no começo e outro no fim com 2 arrastos (ou 2 sequências de Subir/Descer), sem tocar no seletor de Fase.
- **SC-002** Testes Node cobrem as três regiões, o único Execução, o loop recusado e v1–v3; suíte sem regressão; check de UI atualizado.

## Decisões (aprovadas)
1. A fase segue a posição; o seletor de Fase continua como atalho.
2. Clip em loop solto fora da Execução é recusado com a razão.
