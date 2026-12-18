# 224 — Todas as portas visíveis na câmera fixa

**Status:** aprovada em 18/12/2026; plano pronto
**Base:** spec 223 (câmera fixa, auditoria). Estudo e capturas: artifact "Portas à vista" e `output/estudo-camera/portas/`.
**Decisões do usuário (18/12):**
- Girar ou mudar a construção de lugar, nunca trocar a porta de face, porque isso muda demais o interior. Pode usar o espaço livre da ilha.
- Toda porta tem um caminho de terra ou de tijolo/piso que chega até ela.

## Objetivo
Toda construção com interior mostra a porta na câmera isométrica fixa, numa face voltada para a câmera (≤ 60°) e com a linha de visão livre. Até a porta chega um caminho contínuo de terra ou de tijolo/piso, ligado à rede de ruas. Isso vale também para as 10 construções que não se movem.

## Mudanças (simuladas no Play Mode em 18/12)
| Construção | Mudança | Ajustes no entorno |
|---|---|---|
| Venda | girar 90°, 1 m a leste | — (com a entrada pelo marcador, a visão ficou 3/3 sem baixar o patamar) |
| Faria | mudar para o lote livre em (374, 5), girar 180°, porta ao sul | aplainar ±1 m e fazer caminho de 1,5 m. O patamar antigo vira quintal ou horta e fica mais baixo |
| Moura | girar 180°, porta a oeste | caminho até a rua do largo (≈ 8 m) |
| Padaria | girar 90°, 1 m ao norte | — |
| Nogueira | girar 180°, 1 m a oeste e 2 m ao norte | — (entrada estava ao norte) |
| Gomes | girar 90°, porta ao sul | — |
| B2 | girar −90°, 1 m a leste | caminho até a rua (≈ 10 m) |
| Igreja | girar 180° no lugar; a entrada da torre passa a dar para oeste | patamar de 3 × 3 m em frente à rampa |
| Oficina da Nina | girar −90°, 1 m a leste | caminho pelo terraço (o muro em frente é borda com 2,3 m de queda e fica) |
| Batista | girar 180°, 1 m ao sul (entrada estava a leste) | — |
| Neves | girar 180°, 1 m a oeste e 2 m ao norte, porta ao sul (entrada estava ao norte) | — |
| Marçal/Raul | girar 180°, 2 m a oeste (entrada estava ao norte) | — |

Revisão de 18/12: a auditoria passou a usar o marcador `Entrada`, que revelou a entrada real de Batista, Neves, Nogueira e Marçal/Raul. As outras 9 ficam como estão. A Ruína não tem porta.

## Junto com cada mudança
- **Moradores:** mover junto com a construção os pontos de rotina, encontro e interação (`SmartObject.slots`, `NpcLocationRegistry`) que ficam dentro ou na frente dela. Refazer o NavMesh e conferir as rotas das casas afetadas.
- **Interior:** girar a construção inteira, com interior, luzes, revelação (216–218) e marcadores de entrada. Nada no interior muda de lugar em relação às paredes.
- **Caminho até a porta:** pintar terra, ou tijolo/piso nas ruas e no largo, desde a soleira até a rua mais próxima, com 1,5 m de largura e sem atravessar outra construção. O tipo segue o entorno: tijolo/piso no largo e nas ruas calçadas, terra no resto.
- **Auditoria:** reconhecer a entrada principal pelos marcadores `Entrada` e `Rampa da entrada` antes de qualquer outra porta. Hoje ela conta como entrada a porta lateral da Igreja.

## Ordem (uma etapa por vez, cada uma avaliada pelo usuário)
1. **Largo:** Venda, Faria, Moura, Padaria, Nogueira.
2. **Encosta e igreja:** Igreja, Oficina, Batista, Neves.
3. **Cais e oeste:** Gomes, B2, Marçal/Raul.

## Aceite
- A auditoria conta 20 de 20 portas com face ≤ 60° e linha de visão livre (3 de 3 amostras).
- A auditoria conta 20 de 20 portas ligadas à rede de ruas por caminho de terra ou de tijolo/piso, sem trecho de grama.
- O chão escondido não passa dos 7,8% da linha de base. Os pontos encobertos ficam em no máximo 27.
- No Play Mode, entrar em cada construção alterada e conversar com um morador de cada uma, sem erros novos no Console.
- Capturas antes e depois de cada etapa na câmera real.

## Cuidados
- Não rodar `BuildTerrain174.Build`: ele apaga NPCs e rotinas colocados à mão. Aplainar o terreno só nas áreas listadas acima.
- Não apagar `Island023Tripo`, os materiais `Island023` nem `Relevo037`.
- A simulação ignorou objetos sem colisor, como plantas e postes. Conferir cada lote na câmera.
