# Guia de validação · Freyja Studio R4

Este roteiro é para executar após implementar a R4.

## Preparação

1. Abrir a raiz Unity `Freyja/` com Unity 6000.3.25f1 e a cena `Ilha_Principal`. Conferir a conexão do Unity MCP seguindo [Tools/MCP](../../Tools/MCP/README.md). Guardar a revisão, mão, TRS e prefab do balde e a pega atual da pesca como referências.
2. Confirmar autorização para prévia local do clip. Partir do GLB da vara definido na spec e dos assets de jogo derivados e versionados. Usar cópia isolada das definições geradas nas verificações que renomeiam, removem ou corrompem arquivos.
3. Em `Tools/FreyjaStudioProof`, rodar `npm ci` se as dependências não estiverem prontas e `npm start`. Abrir `http://127.0.0.1:8009`. Exportar a seleção da R4 no Unity.

## US1 · Editar e jogar

1. Abrir a vara, pausar a pesca e escolher a outra mão. Ajustar posição, rotação e escala pelo gizmo e pelos campos. Cobrir salvar, descartar e cancelar ao trocar com rascunho. Salvar a revisão desejada, reabrir e conferir identidade, TRS, mão e revisão. Conferir um conflito com outra sessão no mesmo documento e uma gravação da outra peça que não cause conflito.
2. Capturar revisões autorizadas das duas amostras. Conferir prop, mão, geração e revisão. Abrir o diff de pesca no Unity, aplicar, reaplicar, desfazer e refazer. Conferir que o selo da água jamais confirma a vara e que os campos e a revisão do balde permanecem iguais.
3. Em Play Mode, chegar à pesca, ver `fish_begin` e `fish_loop` com a vara nova na mão escolhida e observar a câmera do jogo. Reusar o [roteiro da 096](../arquivo/096-npc-first-professional-activity/evidence/test-summary.md) para fim de janela e cancelamento em duas execuções. Checar remoção da vara e liberação da reserva. Executar a coleta com seu balde anterior e verificar a limpeza. Conferir o fallback da pesca sem override em fixture ou estado descartável.

## US2 · Trocar e reexportar

1. Filtrar por Ivo, pelo clip e por cada prop. Renomear um asset preservando a identidade em cópia isolada e reexportar. Conferir contagem, rótulo, identidade e documento reaberto. Se houver nova geração, confirmar revalidação e comparar TRS antes de gravar. Verificar que a outra geração e definição não mudam na reexportação seletiva.
2. Remover uma referência ou provocar incompatibilidade. Conferir qual referência é informada, a preservação do rascunho, o bloqueio de aplicação da amostra e a outra amostra operando. Simular falha de escrita ou exportação, verificar a última publicação válida e recuperar após restaurar o asset.
3. Fazer 10 ciclos completos balde → vara → balde. Registrar tempo de troca, contagens de objetos/mixers/controles ativos, recursos de renderização e memória em repouso após aquecimento. As contagens medidas ao voltar à mesma amostra devem coincidir.

## Fechamento

- No mesmo Mac, usar o mesmo novo prop, mão, instante e ajuste alvo para comparar Studio e Unity. Cronometrar criação, revisão e correção e listar ações manuais e retrabalho. Medir exportação e captura autorizada separadamente. Registrar estado dos editores, versão e método de memória.
- Executar `npm test` na ferramenta, a compilação, o Console e os testes Edit Mode `StudioProofAttachmentImporterTests` pelo Unity MCP ou pela Unity CLI apontada para `Freyja/`. Registrar falhas com a causa observada.
- Reunir resultados, revisões e evidências do jogo em `specs/101-studio-catalogo-pesca/report.md`. Conferir `spec.md` e marcar as tarefas concluídas com suas evidências.
