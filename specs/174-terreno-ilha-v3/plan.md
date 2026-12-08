# Plano: terreno da ilha a partir da planta v3 (174)

## Abordagem

Gerador de Editor em C#, no padrão do 020, com a planta como dado:

1. **Dados**: `layout.json` (lotes, largo, horta, ilhota, caminhos, matas, pontos) e `alturas-atuais-5m.json` (grade de 5 m lida da `Ilha_Principal`).
2. **Relevo**: bilinear sobre a grade atual + montanha gaussiana ao norte (pico em x −10, z 52, +15 m) + queda ao mar (20 m ao norte, 12 m nos outros lados) + ilhota elíptica ao norte (centro z 96, ~25 m de mar).
3. **Patamares**: cada lote, o largo (7 m) e a horta ganham altura fixa (altura atual arredondada a 0,25 m), com folga de 1 m e transição de 2,5 m.
4. **Caminhos**: aplicados por último, em rampa linear entre vértices, sem invadir o interior dos lotes. Trecho ≥ 20° vira escadaria (degraus visuais + rampa de colisão, como as escadas jogáveis da 058). Trecho > 35° é marcado "REFAZER TRAÇADO" no relatório.
5. **Volumes**: blocos provisórios por lote (casa com 2 pisos = 5,4 m), torre do sino, píer e pedras do kit 020, árvores primitivas nas matas, marcadores da lagarta, dos segredos, da mina e do binóculo.
6. **Relatório**: `evidencias/relatorio-gerador.json` com desvio de cada patamar e inclinação de cada trecho.

Terreno 150 × 188 m (x −75…75, z −72…116), heightmap 513, alturas −4…42 m, raiz "Ilha v3 — teste" em x = 400 na `Ilha_Principal`. Regerar apaga e recria só essa raiz.

## Riscos

- Os traçados foram ajustados numa simulação em Python; a montanha deixa a ruína ~12 m acima da igreja, então a subida ao norte depende de escadarias e pode pedir mais curvas.
- Lotes vizinhos com alturas diferentes podem criar degraus; o relatório e o passeio mostram onde.
- O script não foi compilado na nuvem (sem Unity): a primeira rodada no Mac corrige erros de compilação.
