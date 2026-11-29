# Modelo de dados — collect_water

| Entidade | Fonte | Relação e regra |
|---|---|---|
| Atividade | `NpcScheduling/Data/activities.json`, ID `collect_water` | Compatibilidade com fonte do tipo e capability existentes. |
| Receita | `NpcScheduling/Data/execution/recipes.json` | Uma fonte reservada, coleta curta, saída segura, liberação, entrega e cleanup; usa somente operações aceitas. |
| Fonte/slot | Smart Object na `Ilha_Principal` | ID estável e slot para `collect_water`; approach navegável e pose voltada à borda sem interpenetração. |
| Balde | Prefab em `Assets/_Project/Art/Props/` | Mesma instância parentada à mão entre coleta e destino; ownership de execução independente da reserva da fonte; não usa física/inventário. |
| Destinos | IDs simbólicos do registry/runtime | Alvo da atividade identifica fonte; campo opcional `deliveryTargetId` identifica região/waypoints para entrega. |
| Ocorrência | `ActivityIntent` e execução existentes | Executa uma coleta/entrega por compromisso. Reutiliza deduplicação existente; sem novo scheduler ou ciclo de abastecimento. |
| Agenda demonstradora | `NpcScheduling/Data/npcs/world_integration/world_ivo.json` ou outro NPC ativo | Atividade anterior conhecida → collect_water → atividade seguinte conhecida, janela suficiente para trajeto. |
| Observabilidade | snapshot/eventos atuais do Debug Monitor | Mostra etapa/destino e reserva livre antes do transporte; extensão só se esses dados não estiverem disponíveis. |

## Estados observáveis

`scheduled → find/reserve → move/align → occupy → equip → collect → exit → release → deliver → unequip → complete`.

Falhas/interrupções encerram navegação/animação quando necessário, removem o balde e liberam somente o handle da execução. O sucesso normal é validado separadamente dos testes de cancelamento.
