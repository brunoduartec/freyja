# Entrega: primeira atividade profissional de NPC

## Resultado

`world_ivo` executou `fish` na cena principal a partir da rotina salva pelo Schedule Editor. A receita reservou o slot `pier_fishing/fish`, navegou ao cais e alinhou, equipou uma vara low poly na mão direita, tocou a sequência de entrada e manteve o clip de pesca real em loop. No fim da janela, tocou a saída, removeu a vara, liberou o slot e iniciou o `sit` seguinte. Isso demonstra a extensão da infraestrutura existente com uma operação genérica de animação contínua e attach/detach de prop, sem framework de equipamentos ou IK.

O Play Mode terminou sem salvar override de relógio: cena `Ilha_Principal` limpa, horário persistido 10:30, ciclo 96 s e avanço automático desligado.

## Evidência

- Loop de pesca em Play Mode: [captura do Ivo com a vara](evidence/ivo-fishing-loop-final.png).
- Debug Monitor durante a pesca: [estado do monitor](evidence/ivo-fishing-debug-monitor.png).
- Próxima atividade: [Ivo sentado sem ferramenta](evidence/ivo-next-sit-final.png) e [Debug Monitor após a transição](evidence/ivo-next-sit-debug-monitor.png).
- Cancelamento, disable e destroy durante pesca: snapshots reais do Debug Monitor em `evidence/p07-fish-*.json`; captura após disable em `evidence/p07-fish-disabled-debug-monitor.png`.
- Reuso e regressões em Helena: `evidence/p09-helena-fish-loop.json`, `evidence/p09-helena-debug-monitor.png`, `evidence/p09-helena-wander-playmode.json`, `evidence/p09-helena-idle-playmode.json` e `evidence/p09-helena-idle-debug-monitor.png`.
- Resultados detalhados automatizados e limitações: [test-summary.md](evidence/test-summary.md).
- Evidência de baseline e importação oficial: [baseline.md](evidence/baseline.md) e [research.md](research.md).

## Matriz P01–P09

Status significa comportamento efetivamente observado; “não executado” não é aprovação.

| Caso | Resultado | Evidência/observação |
|---|---|---|
| P01 — Clip real e perfil de animação | Aprovado | FBX de pesca feminina importado da Asset Store; Animator tocou `HumanF@Fishing01 - Loop` em Play Mode. |
| P02 — Destino compatível e reserva | Aprovado | `fish -> pier` resolvido; `pier_fishing/fish` reservado/ocupado e caminho concluído. |
| P03 — Prop e loop visíveis | Aprovado | Vara sob `RightHand`, escala de instância corrigida para 1 no mundo; captura do loop. |
| P04 — Schedule Editor salva e carrega | Aprovado | `NpcScheduleEditorWindow.Save()` persistiu a rotina canônica de `world_ivo`; carregada no Play Mode. A janela foi aberta, mas a UI visual não foi capturada. |
| P05 — Debug Monitor acompanha execução | Aprovado | Capturas do monitor enquanto `fish` executava e após iniciar `sit`. |
| P06 — Fim, cleanup e atividade seguinte | Aprovado | `Fishing01 - Stop`, vara ausente, slot `Available`, Ivo sentado em `npc_world_bench_east`. |
| P07 — Cancelamento e disable/destroy | Aprovado — Play Mode real | Cancelado via Debug Monitor durante o loop; disable e Destroy também executados durante `fish`/`wait`. Em todos, prop removido e slot `Available`; Destroy gerou evento `ActivityCancelled`/`reservation_invalid` durante teardown. |
| P08 — Disputa e caminho inacessível | Aprovado — fixtures PlayMode | Testes Unity PlayMode existentes passaram para disputa de reserva, approach inalcançável, cancelamento isolado e release de owner disable/destroy. Não provoquei path inacessível na cena principal. |
| P09 — Reuso em segundo NPC e regressões | Aprovado — Play Mode real + testes automatizados | Helena executou o mesmo fish/loop/prop com configuração genérica temporária; no ciclo original também executou wander/Walk às 10:30 e idle/Idle às 19:00. Ivo já demonstrou sit posterior. Os arquivos de agenda foram restaurados byte a byte. |

## Testes

- Unity EditMode `ActivityLocationDestinationsUseCompatibleSmartObjectRegions`: PASS.
- `dotnet run --project Tools/NpcScheduleSimulator -- --test`: PASS, 174 assertions.
- Unity PlayMode fixtures: PASS — `CancellingOneRequestReleasesOnlyItsOwnReservation`, `TwoClaimsOccupyDistinctSlotsAndThirdClaimIsRejected`, `UnreachableApproachReleasesItsReservation`, `OwnerDisableAndDestroyReleaseOnlyOwnedClaim`, `NpcGameObjectDisableClearsAdapterStateForReactivation`.
- Unity compile state: sem falha de compilação. O Console final registra uma exceção da minha inspeção `script_eval` ao ler `NavMeshAgent.isStopped` enquanto desativado, e um aviso transitório Unity AI Account API; nenhuma falha veio de compilação ou dos testes. O Console não foi limpo.
- Play Mode manual: ciclo fish → cleanup → sit, cancel, disable/destroy durante execução e reuso/regressões em Helena observados. Os testes de disputa/path foram fixtures; não são relatados como simulação do cais.

## Como cadastrar outra atividade semelhante

1. Escolha um ID de atividade já presente em `activities.json` ou adicione um novo seguindo seu schema; confirme o tipo de alvo.
2. Importe um clip apropriado e configure semantic IDs de entrada, loop e saída no perfil de animação compartilhado adequado.
3. Crie um prop low poly com pivot na pegada e prefab em `Assets/_Project/`; configure no NPC a mão e offsets/escala da instância.
4. Configure um Smart Object com capability/slot, `regionId`, ponto de abordagem navegável e pose de interação.
5. Adicione uma única receita declarativa em `recipes.json`: descobrir destino, reservar, mover, alinhar, ocupar, equipar, tocar entrada, manter loop, esperar, tocar saída, desequipar, sair e liberar.
6. Use Schedule Editor para salvar a janela e o destino simbólico compatível na rotina de um NPC ativo; valide e salve pelo próprio Editor.
7. Em Play Mode, observe navegação/slot/animação/propriedade no Debug Monitor; deixe a janela terminar e confirme cleanup e atividade seguinte.

O smoke test de Helena usou a mesma receita e o mesmo prefab/mão/offset/escala genéricos, mas aplicou esses campos apenas durante Play Mode. Para manter Helena configurada em produção, atribua os refs no seu componente `NpcUnityActivityPorts` e salve a cena. O teste não alterou essa configuração permanentemente.
