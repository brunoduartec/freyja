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
