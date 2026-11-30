# Quickstart de validação — biblioteca e aplicação direta

## Pré-requisitos

- Branch `108-studio-selection-ux` compilada no Unity 6000.3.25f1; Editor no projeto `Freyja/Freyja`, em Edit Mode, cena principal aberta e sem alterações pendentes.
- Studio local/Docker ativo e bridge acessível; autenticação local válida.
- Amostras de coleta de água e pesca publicadas, uma origem com pelo menos dois clips compatíveis, uma origem com dois props de gameplay e um grupo de templates ambientais de teste.
- Registrar `git status`, identidades dos assets movidos e revisão atual da cena antes do cenário de migração.

## Fluxo principal: categorias e saídas

1. Abra a biblioteca; confirme perfil/personagem disponível, contador, pastas de origem e destinos de saída separados para animações e props.
2. Confirme que nomes iguais exibem tipo e caminho. Sem perfil ou clip compatível, a combinação permanece desabilitada e explica a próxima ação.
3. Selecione e prepare um clip e um prop. Confirme que a prévia atualiza sem reload e que os catálogos JSON por categoria aparecem somente nos destinos configurados.
4. Confirme que GLBs de preview continuam no cache do Studio e que o container não monta a árvore Unity.
5. Abra os grupos de templates `Walls`, `Floors` e `Ceilings`; confirme que não aparecem na lista nem no catálogo de props de gameplay.

## Fluxo principal: salvar e aplicar

1. Escolha a combinação compatível, edite o encaixe e clique uma vez em **Salvar**.
2. Confirme primeiro o estado `Salvo`, depois `Aplicando`, e por fim `Aplicado` com revisão, personagem, atividade e destino `world_ivo`.
3. Reabra a cena/definição e confirme que prefab, mão, posição, rotação e escala correspondem à mesma revisão.
4. Clique Salvar novamente sem alterar valores; confirme idempotência e ausência de nova diferença de cena.

## Conflito, falha e recuperação

- Alterar localmente a configuração do binding após a revisão aplicada; salvar outra revisão no Studio; confirmar `Conflito`, comparar os valores e escolher `Manter Unity`. Verificar que o destino não muda e a revisão fica salva/não aplicada.
- Repetir e escolher substituir; confirmar que o Unity verifica novamente o hash do estado local, aplica exatamente a revisão e salva somente com a cena limpa.
- Com cena suja, Play Mode, binding ausente, rig incompatível ou Editor indisponível, confirmar documento salvo, estado diferente de `Aplicado`, diagnóstico acionável e retry após corrigir a causa.
- Simular resposta atrasada da revisão anterior depois de uma revisão mais nova; verificar que a UI mantém o status da revisão atual.
- Interromper a confirmação após o Unity aplicar; repetir o mesmo request/revision e confirmar reconciliação `already-applied` sem segunda alteração.

## Migração e regressão

1. Comparar a lista de assets e GUIDs antes/depois. Confirmar `.meta` preservados, cenas/prefabs resolvidos, caminhos textuais atualizados e nenhuma migração de fornecedor terceiro.
2. Executar `npm test` em `Tools/FreyjaStudioProof/`.
3. Recompilar scripts no Unity e inspecionar o Console; executar Edit Mode e o cenário de aplicação em Play Mode nas amostras água/pesca.
4. Confirmar funcionamento de aplicar os encaixes existentes de água e pesca, cancelar conflito, desfazer a aplicação e preservar alterações não relacionadas.
5. Pedir a cinco pessoas sem experiência prévia para localizar personagem, animação e prop, preparar a combinação e salvar/aplicar sem README. Registrar tempo, erros, ajuda e resultado de cada uma; sucesso é 5/5 sem ajuda.
