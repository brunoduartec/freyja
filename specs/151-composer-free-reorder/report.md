# Relatório: Reordenação livre de clips (spec 151)

**Estado**: implementada e verificada por testes automáticos (05/12/2026); **aguarda a validação humana (T007)**. Sem commit; branch `151-composer-free-reorder` não criada (árvore compartilhada com outras entregas).

## Entregue
- `moveSequenceSegment` / `phaseAfterMove` (`action-sequence-state.js`): a fase segue a posição com a menor mudança — topo da lista → Entrada, fim → Saída (clip em loop não usa essa regra), meio mantém a fase se os vizinhos permitem. Recusas com razão: clip em loop fora de Execução; único clip de Execução cruzando Entrada/Saída.
- `app.js`: Subir/Descer, setas e arrasto usam a mesma operação; aviso "a fase agora é X"; indicador "Soltar aqui: vira X" durante o arrasto; recusa junto ao item (`refused`, `role="alert"`). `styles.css`: estilo da recusa.

## Evidência (05/12/2026)
| Verificação | Resultado |
|---|---|
| `node --test` | 504 passam, 0 falham (6 testes novos da função) |
| `ui-action-reorder.check.mjs` (novo) contra o Docker reconstruído | 19/19 (reexecutado por mim) |
| `ui-action-timeline.check.mjs` | 19/19 (expectativa "recusa por fase" trocada por "vira Execução e avisa") |
| goto, sequence-playback, action-playback, prop-events, prop-preview, multiprop, rebaseline, template-in-action | todos passam (relatado pelo subagente, servidor local) |
| `ui-action-lifecycle` | 1 falha intermitente ("saída solta o prop") e 16/16 na rodada seguinte; sem base limpa para comparar |
| `ui-segment-timing` | falha também na cópia do HEAD (v5 com velocidade/trecho não aprovado nesta geração); não é efeito desta spec |

## Limitações
- O check usa clips sintéticos, não o "Sentar no banco". Arrastar na lista de segmentos fica fora (a lista segue com Subir/Descer).
- Quem põe clip em loop no começo/fim vê a recusa: use um clip sem loop (ex.: `Idle_No_Loop` do UAL2).
- Reordenar não muda o seletor de Fase manual; ele continua como atalho.

## Para o plano de testes manuais (T007)
1. `/avancado` → aba Ação → abrir "Sentar no banco" (ou uma cópia).
2. Adicionar um clip **sem loop** de idle; Subir até o topo (ou arrastar na timeline até antes do primeiro clip): fase vira **Entrada**; o status diz "A fase agora é Entrada".
3. Adicionar outro idle sem loop; Descer até o fim: fase vira **Saída**.
4. Arrastar na timeline: o status mostra "Soltar aqui: vira Entrada/Saída" antes de soltar.
5. Tentar o mesmo com um idle em loop: recusa com a razão e o item destacado.
6. Salvar; reabrir: ordem e fases preservadas; "Carregar reprodução" toca idle → sentar → idle.
