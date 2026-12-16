# Evidências · 160

## T8 · Verificador (2026-12-05)

```
$ python3 -I Tools/Design/verify_clue_graph.py docs/design/grafo-pistas-dia1.json
{
  "status": "ok",
  "errors": [],
  "warnings": [],
  "conclusions": 6,
  "evidence": 22
}
```

Grafo defeituoso (`Tools/Design/testdata/grafo-defeituoso.json`) falha com: missing_requirement, cycle, single_route, victim_dependent, uses_victim_source, single_access_mode, unused_evidence.

Primeira rodada no grafo real falhou em C2 e C5 (rotas dependentes por pré-requisito do caderno); corrigido com Joaquim exigindo a foto comunitária.

## T9 · Revisão independente (validator, 2026-12-05)

Passam: SC-002, SC-003, SC-005 (diff sem `Freyja/`). SC-001 e SC-004 com ressalvas, tratadas:

| Lacuna | Gravidade | Tratamento |
| --- | --- | --- |
| C5/E17 tratavam o gatilho numérico como fato | Alta | Reescritos como crença da vila (P1 = B) |
| GDD (tabela do ciclo, linha 57) sem ressalva local | Alta | Ressalvas na tabela e no parágrafo da contagem |
| Contagem do dia 1 × "passaram a noite" | Alta | Definição de "em terra" corrigida |
| Relógio e festa depois do pôr do sol | Média | Proposta da bíblia (até a meia-noite, só para a festa), a confirmar no playtest |
| Sorteio sem semente | Média | Semente gravada por partida, reinício gera outra |
| Nenhuma pista dizia que a lagarta cura | Média | Conclusão C7 com E24 e E25 (novas) |
| Rotas parcialmente sobrepostas (C1, C5) | Baixa | Documentado; há outro par disjunto |
| "Ausente" indefinido; lagarta em posse ao pôr do sol | Baixa | Definido; marcado como proposta |
