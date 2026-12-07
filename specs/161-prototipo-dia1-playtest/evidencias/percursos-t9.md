# Evidência T9 — percursos no navegador (Dia 1)

Servidor: `python3 -m http.server 8009 --directory Tools/MysteryWeb`. Navegador embutido, sem erros no Console. Testes: `node --test Tools/MysteryWeb/tests/*.test.mjs` → 97/97.

| Percurso | Semente | Resultado observado |
|---|---|---|
| Sem entrega (24 ações gastas perguntando) | 7 | Pôr do sol: «Ao pôr do sol, Raul Marçal foi encontrado morto.»; botões Recomeçar e Exportar |
| Entrega errada (Rosa, sem peças) e depois certa (Artur, sem peças) | 4029670558 | Status «Sem sustentação: será um chute»; erro custou 3 ações (22→19), «A lagarta escapa e volta a se esconder.»; segunda entrega curou Artur (chute que acerta) |
| Entrega sustentada (peças e11 + e12, origens distintas) | 11 | Status «Sustentada pelas peças marcadas»; Artur curado com 16 ações restantes; log `result: "sustentada"` |

Log exportado (semente 11): `outcome: cured`, `wrongDeliveries: 0`, 22 eventos, sem dados pessoais. Observado: o assunto `i-e03` foi perguntado duas vezes e gastou 2 ações (limite conhecido).

Não coberto: capturas de imagem (a ferramenta do navegador não grava arquivos), Confrontar e proposta de hipótese pela UI, layout em 390 px.
