# Mapeamento preliminar da Ilha v3

## Evidência

- Unity MCP confirmou projeto `/Users/bruno.duartec/Documents/Projects/Freyja/Freyja`, Unity 6000.3.25f1, editor pronto, cena `Assets/_Project/Scenes/Ilha_Principal.unity` aberta e ativa, sem dirty state.
- O mapeamento restringe-se aos descendentes de `/Ilha v3 — teste`; não considera a ilha antiga ou outros roots. O inventário 184 serve somente como referência histórica de usos/locais, não como contagem atual.
- A busca correlaciona 114 prefabs na pasta PropsInventario199 com as instâncias da hierarquia por nomes semânticos, normalizando acentos, hífens, underscores, números finais e conectivos portugueses. Correspondência nominal é evidência para revisão, não prova da origem da malha.

## Resumo

- 114/114 prefabs têm ao menos um alvo nomeado, somando 789 raízes candidatas. 13 IDs correspondem a estrutura e ficam fora da substituição em lote. Alvos não estruturais: 235 instâncias em 101 IDs.
- Os 9 casos com nomes diferentes foram correlacionados por equivalência semântica com o CSV e confirmados na hierarquia, por exemplo: `utensilios_de_cozinha` → `utensilios_cozinha`, `caixa_de_sementes` → `caixa_sementes`.
- **INT-153 poça**: 4 posições nomeadas sob a mina; nenhum prefab disponível. O CSV registra geometria ausente. Manter pendente, sem substituir ou marcar instalado.

## Recomendação

Usar os caminhos no JSON como lista de objetos para revisão. Correspondência nominal não prova que a instância seja procedural, que o prefab novo seja visualmente equivalente ou que o objeto não tenha sido aprovado. Verificar origem, aparência, transform/pivô, dimensão, função e referências de interação antes de qualquer troca. Preservar objetos finais; adiar estrutura, INT-153 e itens sem alvo explícito.

