# Relatório: spec 145 · Simplificar a aba Ação

**Branch**: `145-action-composer-simplify` (derivada da 143) · **Estado**: implementada, aguardando avaliação. Sem commit.

## O que mudou (só `Tools/FreyjaStudioProof/`)

- Menu **"+ Adicionar"** (Clip | Template | Ir até), um painel aberto por vez, Esc fecha, `aria-expanded`, foco volta ao botão.
- Grupos recolhidos **Props e eventos** (com **Ajuste fino** aninhado) e **Repetição**, com resumo de uma linha e abertura/foco do grupo quando o servidor recusa o salvamento (ex.: contagem 0 → abre Repetição e foca `#repeatCount`).
- **Rodapé fixo**: Salvar ação, Voltar ao preview, status e "Documento vN".
- Biblioteca de ações e "Abrir por ID" dentro de um único seletor no topo; "Pedir término", "Simular cancelamento" e "Janela do preview" na barra da timeline.
- **Versão automática e monotônica**: Ir até (v5→v6), segunda instância de prop (→v7) e "Velocidade e trecho" (v4→v5) sem confirmação. Removidos `gotoUpgrade*`, `propV7*`, `convertActionV5` e `window.confirm`.
- Novos: `action-panel-state.js` (+ testes), `ui-action-panel.mjs` (helper de checks). `server.mjs`: só a whitelist de estáticos. Checks de UI ajustados para abrir menu/grupos e afirmar ausência de confirmação.

## Evidência

| | Antes | Depois |
|---|---|---|
| `node --test` | 483/483 | **491/491** |
| Controles visíveis na aba (1300×650) | 43 | **6** |
| "Salvar ação" | y 3623 (fora da tela) | **y 562–598 (visível)** |
| Checks de UI (goto 20, multiprop 16, template 15, playback 17, prop-events 13, prop-preview 22, rebaseline 9, timeline 18, sequence 39, workspaces 32) | verdes | verdes |

Capturas: `/private/tmp/claude-501/s/605002581776/scratchpad/t10/` (1300×650 e 1000×650; fechados, Repetição aberta, Props aberto, erro ao salvar) e `.../measure/`. Rodapé não cobriu campo editável em nenhum dos 6 estados. Console: só 403/404 de autoria sem chave (já na linha de base) e o 422 esperado do teste.

## Desvios e limitações

1. **SC-001**: 6 controles acima da dobra (meta ≤ 5); o sexto é "Salvar ação", antes fora da tela.
2. Rótulo "Ações salvas · Abrir…" (não "Nova ação · Abrir…"): o app não tem ação "nova".
3. `convertDraftToV5` perdeu o `window.confirm` e a prévia de eventos (spec: zero confirmações).
4. A disclosure "Velocidade e trecho" aparece em toda ação com ciclo de vida, não só v4.
5. `groupsWithErrors(errors)` recebe a lista `{field}`, não o draft; foco por regex do campo do servidor, com fallback no primeiro controle do grupo.
6. **Falhas de ambiente pré-existentes**: `ui-action-lifecycle` (lê `Definitions` fixo do Unity: 1 FAIL); `ui-segment-timing` ("salvar v5 com speed/trim" recusado: capacidade de tempo não aprovada, medição Unity da spec 118 pendente); `ui-template-in-action` não limpa o template de teste no `STUDIO_TEMPLATES_ROOT` (409 na 2ª execução); `gate-118-equivalence` precisa dos JSON da Unity e não rodou (só `node --check`).
7. "Pedir término" só recalcula no tick da prévia: código idêntico ao HEAD, **pré-existente**, não reproduzido no navegador.
8. RangeError ao digitar contagem fora de 1–100: pré-existente.
9. Scripts históricos em `Tools/FreyjaStudioProof/validacao-manual/` ainda citam `#convertActionV5`/`propV7`; não alterados.
10. Sem Unity: nada de C#, cena ou Play Mode. Os JSON em `Studio/Prepared/` já estavam modificados antes desta entrega; não são desta spec.
