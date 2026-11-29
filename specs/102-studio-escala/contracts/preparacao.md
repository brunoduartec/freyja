# Contrato da tabela e da exportação

| Ação | Resultado |
| --- | --- |
| Abrir **Freyja → Studio Proof → Export sample** | Tabela de balde, vara e demais modelos com perfil salvo, com dimensões de origem e finais e altura de Ivo para comparação. |
| Selecionar um modelo importado avulso | Linha com medidas próprias e fator padrão 1× enquanto não houver perfil. |
| Editar o fator | Atualiza as dimensões finais. Fator inválido ou geometria indisponível bloqueia aquele preparo e mostra o motivo. |
| Guardar fator | Persiste a escolha por modelo. Reabrir a janela recupera o valor. Renomear o mesmo asset conserva o perfil. |
| Preparar e exportar | Usa o fator exibido e gera prefab em caminho novo e GLB no destino escolhido. Mostra os caminhos após sucesso. Em falha limpa somente os resultados parciais da tentativa. |
| Selecionar o derivado para uma amostra R4 | O exportador identifica o prefab derivado no manifesto e publica o GLB correspondente pelo fluxo existente. O encaixe anterior mantém a identidade do prefab original. |

A medição usa unidades Unity. O GLB avulso pode ser gerado para um prop sem atividade associada. A troca na amostra exige seleção e exportação explícitas pelo fluxo R4.
