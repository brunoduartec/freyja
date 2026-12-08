# Contrato de `guidance` (T1)

Seção opcional em `Tools/MysteryWeb/data/dia1-texto.json`, copiada por `scripts/build-dia1.mjs` para `case.guidance` em `data/case-dia1.json`. Sem `guidance`, o caso se comporta como na 161 (a 009 não tem a seção).

```json
"guidance": {
  "objectives": [{"id": "obj-partida", "text": "Por que Artur quer que vocês partam?", "hint": "Veja de perto o que Artur anda conferindo.", "conclusion": "C2"}],
  "immediate": ["E03"],
  "openAtStart": ["artur", "rosa", "rita"],
  "leads": [{"id": "ld-rosa-rede", "afterEvidence": null, "target": {"type": "character", "id": "rosa"}, "text": "Rosa conhece a rede de Celina."}]
}
```

## Regras

- `objectives` em ordem sugerida; `conclusion` é id de conclusão do grafo (C1..C7). **Objetivo atual** = o primeiro cuja conclusão ainda não foi registrada como sustentada (hipótese aceita pelo motor); nenhum → `null`.
- `immediate`: pistas (ids do caso, minúsculas no JSON gerado, ex.: `e03`) conhecidas ao começar, sem gastar ação, com `knownAt` 0.
- `openAtStart`: moradores com assunto aberto no início. **Abre** também quem for alvo de um encaminhamento já exibido. "Mostrar todos" abre os demais.
- `leads[].afterEvidence`: pista que ativa (`null` = desde o início). **Ativo** quando a pista é conhecida e o alvo ainda tem algo novo (pessoa: assunto não perguntado; lugar: ponto não examinado). **Seguido** quando o jogador interage com o alvo; **ignorado** só é contado no log ao fim.
- **Dica ociosa:** se as ações gastas desde a última pista nova são ≥ 3, mostra a `hint` do objetivo atual.
- Referências inválidas (conclusão, pista, pessoa ou lugar inexistentes) são erro de validação do caso.
- Orientação nunca bloqueia: toda interação continua disponível por "Mostrar todos".
