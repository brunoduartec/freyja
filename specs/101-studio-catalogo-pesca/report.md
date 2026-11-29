# Relatório de implementação · Freyja Studio R4

**Branch:** `101-studio-catalogo-pesca`\
**Data:** 29/11/2026\
**Estado:** implementação e fluxo principal validados. T015 concluída com schedule efêmero de teste; T021 permanece aberta por não haver uma base comparável para dez medições.

## Entregue

- Importada a vara `TripoAi/vara/tripo_convert_4750f858-e0a1-4dda-9787-e30e59022c6e.glb` para `Assets/_Project/Art/Props/Fishing/TripoFishingRod.glb`. O SHA-256 da fonte e da cópia Unity é `ec001153cbf2e253cbfbff5d995c27e3fd5484a339a976478e24cc974402e3c4`. O prefab `StudioFishingRod` preserva o pivô `GripPivot` e o submodelo Tripo.
- Exportada a geração de pesca `823a4022a22b4e91a078cce9ad627808`. O GLB contém a animação `HumanF@Fishing01 - Loop`, autorizada pelo usuário para a prévia local. O manifesto tem identidades GUID/fileID, ambas as mãos e integridade SHA-256 válida. A coleta mantém seus caminhos e preview existentes.
- O Studio separa `collect_water` e `fish` na interface, nos documentos, ETags, capturas e observações Unity. A seleção de pesca usa a vara nova e seu documento independente.
- Gerações fish são imutáveis. `compatibleGenerations` permite reabrir ajustes quando identidade do personagem, clipe, prop, rig e caminhos das mãos permanecem compatíveis. Ao abrir, o documento é exposto na geração atual; ao salvar, essa geração passa a ser persistida. Exportação grava a geração antes de trocar o catálogo atomicamente e remove gerações incompletas.
- O importador aplica prefab, mão e TRS em campos próprios da pesca, com diff, revalidação, transação Undo e confirmação independente. A revisão local foi aplicada a Ivo na cena principal, na mão direita, com posição zero, rotação identidade e escala 1; Undo e Redo restauraram os estados esperados.
- O encaixe do balde segue separado. O serviço informa referências ausentes e mantém a última publicação funcional quando uma geração parcial não chega ao catálogo.

## Validação executada

- Node: `npm test` passou **16/16**, incluindo renomeação com identidade estável, gerações compatíveis, falha antes da publicação, invalidação exclusiva de pesca e recuperação da coleta.
- Unity 6000.3.25f1: `StudioProofAttachmentImporterTests` passou **15/15 Edit Mode**; compilação concluída sem erros ou warnings.
- A rota local serviu a geração fish, reabriu o documento anterior pela lista de compatibilidade e retornou o documento na geração nova. O GLB publicado contém o clip declarado no manifesto.
- O importador preparou e aplicou o documento salvo, e Undo/Redo passou. Em Play Mode na cena principal, um schedule criado somente em memória iniciou `fish/fish` em Ivo e chegou ao estado `Executing`, operação `wait`; `StudioFishingRod(Clone)` ficou ativo sob `mixamorig:RightHand`. `CancelExternal` encerrou a atividade; na avaliação seguinte o snapshot e o prop já tinham sido removidos. O schedule temporário desapareceu ao sair do Play Mode, sem editar o schedule versionado. O Editor terminou parado.
- Console Unity: **0 erros**, **1 warning** no estado final. A captura visual não foi usada como substituto da verificação de estado.
- `node --check` passou em `server.mjs`, `app.js` e `preview-scene.js`; `git diff --check` passou.
- Na revisão visual da R4, a amostra de pesca mostrava a vara sem o Ivo porque a vista de contexto enquadrava também o prop anexado à mão. O cálculo agora exclui o prop e mede só as malhas do personagem; contexto mostra Ivo com a vara, e detalhe enquadra a mão e a vara. Rótulos do gizmo também usam “prop” nas duas amostras. Revalidado visualmente e `npm test` passou 16/16.
- Commit `abcddf2` (`Implement Freyja Studio R4 fishing catalog`) integrado à `main` por fast-forward local. O diff inclui o GLB e o prefab com `.meta`; anexos `.codex-attachments` foram preservados fora do commit.

## Limites pendentes

- O schedule versionado de `world_ivo` permanece sem atividade `fish`. Para não alterar a rotina do jogo, o ciclo foi iniciado com schedule efêmero em Play Mode. Foi confirmado equipar/cancelar e a limpeza da vara; a coleta completa com balde não foi repetida em Play Mode. O fluxo de água e seu encaixe ficaram cobertos pelas regressões automatizadas e não foram modificados pela configuração independente de pesca.
- Em T021 foram executados **10 ciclos completos** de alternância água↔pesca no Studio. A revisão exibida para pesca coincidiu com o Unity: posição `(0,0,0)`, rotação `(0,0,0)` e escala `(1,1,1)`. A API de inspeção do navegador não expõe `performance.memory` nem os recursos ativos do Three.js; sem uma medição confiável dessas duas métricas, T021 continua aberta. A aba antiga do R3 estava desconectada; a medição foi feita na R4 iniciada em porta local isolada.
- O documento de encaixe em `Tools/FreyjaStudioProof/data/attachment-fish.json` e as gerações exportadas ficam locais e ignorados pelo Git, como os dados de autoria da amostra de água. A cena versionada contém o prefab e o ajuste aplicado; cada ambiente cria seu próprio documento ao salvar no Studio.

## Próximo passo sugerido

Para fechar T021, usar uma fonte de profiling que exponha memória e recursos ativos por amostra durante as alternâncias, sem modificar o schedule de jogo. Os dez ciclos e a paridade de TRS já foram verificados.

Como melhoria para futuras importações, preparar uma referência de escala por prop que registre dimensões de origem, fator aplicado e dimensões finais em unidades Unity.
