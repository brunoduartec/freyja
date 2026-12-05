# Relatório: Interaction Point Editor 09B (spec 133)

**Estado**: implementada e verificada por testes automatizados (03/12/2026); **aguarda a validação visual e manual** (plano abaixo, T010 pendente) e o aceite antes de qualquer merge na `main`.

## O que foi entregue

- **Conversão única de eixos**: `interaction-frame.js` (browser-safe) usa o espelho em X do `attachment-transform.js`; `interaction-profile.js` o reexporta. Substitui o espelho em Z da 132.
- **Preparação de cena compartilhada**: `action-scene-prep.js` é usado pelo playback do Composer (`app.js`), pela página de captura (`capture-preview.js`, v4–v7) e pelo payload do servidor (`timings`, `propPlansOf`). Corrige a captura que omitia trecho/velocidade e aplicava o ciclo só na v4.
- **Estado puro do editor**: `interaction-editor-state.js` (slots, seleção, rascunho, undo/redo, duplicar com ID novo, renomear, excluir bloqueado, label de slot, 412 com documento, capacidade derivada).
- **Tela "Pontos de interação"** (`/interacao`: `interaction.html/js/css`, `interaction-editor-view.js`): objeto, personagem, ação, lista de slots, gizmo, campos numéricos, teclado (setas 1 cm, PageUp/PageDown, R, Ctrl+Z), salvar com revisão otimista e rascunho preservado em 412. Rota nova `GET /api/interaction-catalog`.
- **Reprodução** (`interaction-playback.js`): play, pausa, scrub; troca de personagem só alerta (sem retarget) e não altera o perfil.
- **Orientação**: seta do `use`, frente do NPC e alerta quando o `use` aponta para dentro do objeto (`facingReport`; `interaction-orientation.test.mjs`).
- **Malha do objeto**: o Unity exporta `visual` em `interactionObjects` (`StudioProofSourceCatalog.DescribeVisual`); o Studio converte (`interaction-visual.js`), serve o GLB declarado e o desenha no grupo de referência. Sem o campo, só bounds e aviso.
- **Concorrência no Unity**: `InteractionSlotsConcurrencyTests` (Play Mode). Sem alteração no sistema de reserva.

## Evidência (03/12/2026)

| Verificação | Resultado |
|---|---|
| `node --test` (Tools/FreyjaStudioProof) | 471 passam, 0 falham |
| `ui-interaction-editor.check.mjs` | 42/42 |
| Unity Edit Mode `StudioProof` | 208/208 |
| Unity Edit Mode `InteractionProfiles` | 21/21 |
| Unity Play Mode `InteractionSlotsConcurrencyTests` | 8 passam, 2 ignorados (desativação em Loop/Exit) |
| Unity Play Mode filtro `Interaction` | 25 total, 21 passam, 0 falham, 4 ignorados |

## Decisões

- Eixos: espelho em X. Os dois espelhos diferem por 180° em Y (o caso do NPC invertido); só a prova SC-001b encerra a questão.
- Perfil = intenção; Unity = projeção; `action.revision` é o token texto (herdado da 132).
- Casos de aceite: banco (leste/oeste) e poço (`collect_water`). Cais fora (só cena, sem prefab).
- Tela em página separada, não aba do shell (FR-001 pede aba; divergência registrada, link "Pontos" no menu).
- `glb` vazio (string nula do `JsonUtility`) conta como visual ausente.

## Limitações

- O banco exporta visual de **FBX**, sem GLB servível: a malha só aparece após conversão; hoje só bounds.
- `previews/source-catalog.json` local sem `interactionObjects`: reexportar pelo Unity.
- Defeito aberto (fora do escopo): desativar o objeto com NPC ocupando o slot em Loop/Exit deixa `activeTicket` preso; 2 testes `[Ignore]`; correção proposta como tarefa à parte.
- Paridade de pixels e captura v6/v7 não executadas (`ui-capture-parity.check.mjs` sai com 2 sem ações v6/v7 salvas); paridade só de estado, por testes Node.
- Fallback `idle` com dois atores com portas não exercitado (a Ilha tem um NPC com portas; o teste usa banco sintético).
- Bloqueio de exclusão = slot presente na última aplicação real: critério a confirmar.
- Reprodução com clipes reais, gizmo e reabertura não exercitados no navegador. "Comprovado no Unity" sem fonte no servidor.
- Overrides de instância não editáveis; sobreposição de poses é só aviso.

## Para o plano de testes manuais

Registrar data, `generationId` do catálogo, revisão do perfil e capturas pela câmera do jogo; Console sem erros novos.

1. **SC-001b (NPC sentado Studio × Unity)**: garantir `interactionObjects` no catálogo; perfil do banco com `sit_left`/`sit_right`; no Studio, seta do `use` e frente do NPC para fora do encosto; na `Ilha_Principal` (Play Mode), forçar o NPC sentado em `npc_world_bench_east` e `npc_world_bench_west` com câmera fixa; critério: frente para fora do encosto nos dois, em Studio e Unity. Girar o `use` do `sit_left` em 180°, aplicar (`dryRun: false`) e repetir: a frente deve inverter. Restaurar (`RevertLastApply` ou `git checkout` do prefab).
2. **T010 casos reais**: alvo fixo (banco: aproximação do `sit_left` +0,10 m em X local e `use` +15° em Y; poço: `collect_water` +0,05 m em Y). Inspector (Prefab Mode) vs editor web, parando em 5 mm/1°; contar passos (campo, arrasto, tecla, troca de painel, desfazer); 3 repetições alternadas, mediana de tempo e passos; reverter o prefab.
3. **Gizmo/teclado/undo**: arrastar uso e aproximação; setas, PageUp/PageDown, R; Ctrl+Z ×3 e refazer com valores exatos.
4. **Salvar e reabrir**: IDs, poses e revisão preservados; duas abas, salvar nas duas: 412 com rascunho mantido.
5. **Reprodução com clipes**: play/pausa/scrub/seek sem mover pontos nem duplicar props (v5, v6 se houver, v7 com dois props).
6. **Troca de personagem**: alerta visível e perfil salvo inalterado.
7. **Malha GLB do banco** (após converter o FBX e reexportar): frente da malha coincide com a do NPC; `/api/preview/...` 200 para o declarado, 404 para o não declarado.
8. **Estados**: rascunho → salvo → aplicado pelo `apply-request`; tentar excluir slot aplicado (bloqueado); registrar a fonte de "comprovado".
9. **Paridade de captura**: salvar ações v5, v6 (`goto`) e v7 (dois props); `STUDIO_PARITY_ACTIONS="<v5>,<v6>,<v7>" node ui-capture-parity.check.mjs <url>`; comparar frames nos mesmos instantes (exit 2 = bloqueio, não falha).
10. **T009 na Ilha**: dois NPCs na agenda do mesmo banco (slots distintos), terceiro no fallback; interromper em Enter e Exit; capturas pela câmera do jogo.
11. **Player build** com a fixture: sentada nos dois bancos, Console do Player.
12. **Controles finais**: `node --test` (≥ 471), Edit/Play Mode de interação, Console, `git status` sem alteração indevida em `Freyja/Assets/`.

## Para a spec 134

Só começa depois do aceite da 133 (orientação SC-001b e paridade de captura), pois a 134 expõe o mesmo perfil ao MCP.
