# Modelo de dados: primeira atividade profissional

Os dados usam os contratos e arquivos já consumidos pelo runtime. Não é introduzido novo formato persistente.

| Entidade | Fonte/identificador | Relações e regras |
|---|---|---|
| Atividade | `NpcScheduling/Data/activities.json`, ID `fish` | `targetKind` deve corresponder à definição existente (`location`), sem duplicar ID. |
| Receita | `NpcScheduling/Data/execution/recipes.json`, `activityId=fish` | Operações declarativas aceitas pelo `ActivityRecipeLoader`; encontra candidato por capability e target; reserva antes de mover; ocupa depois de alinhar; termina pelo limite da agenda. |
| Smart Object / slot | Objeto registrado na cena do cais, ID estável; capability de pesca somente se suportada pelo schema/runtime atual | Slot fornece approach navegável e ponto de pose/orientação. Reserva e liberação seguem o handle/ownership existentes. |
| Binding de animação | `NpcAnimatorBindings` / profile do NPC | Semantic ID aponta para clip real compatível; clip de espera deve ser loop e não deslocar raiz. Referências de terceiros não são editadas. |
| Attachment de prop | Um Transform do NPC (osso/hand point) mais prefab simples de vara e offsets locais | Prop surge ao equipar; cleanup no término, cancelamento, falha, timeout, disable/destroy. Sem inventário/pooling/socket framework. |
| Agenda de NPC | JSON canônico em `NpcScheduling/Data/npcs/world_integration/` | Compromisso não sobreposto dentro da janela; destino simbólico corresponde ao Smart Object; antes/depois usa atividade executável conhecida. |
| Observação de execução | Snapshot e histórico existentes do Debug Monitor | Estado observado deve distinguir intenção, etapa, destino, reservation owner e falha real. |

## Regras de transição

`scheduled → find/reserve → move/align → occupy → equip → animation loop + wait → stop/unequip → safe exit → release → next intent`.

Falhas antes da reserva não deixam recurso; após reserva, a execução conserva o handle até cleanup seguro e libera apenas seu próprio ownership. Desativação/destruição do NPC também precisa retirar o prop. Dados de catálogo/recipe incorretos devem ser diagnosticados pelo loader já existente.
