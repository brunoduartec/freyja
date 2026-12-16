# Especificação — Cobertura vegetal da ilha

- **Branch** `163-cobertura-vegetal`
- **Data** 2026-12-07
- **Estado** Aprovada em 2026-12-07

## Cenário e aceite

Ao percorrer a ilha, o jogador vê grama baixa em todas as áreas de solo verde e grupos irregulares de arbustos baixos distribuídos pelo mapa. A vegetação segue o relevo e a estética low poly pixelada do Freyja.

1. Na vista geral, cada região de solo verde aparece coberta por grama, sem grandes manchas de verde liso.
2. Pela câmera de jogo, a grama e os arbustos acompanham as encostas e as bordas dos caminhos sem ocultar pistas, degraus ou entradas.
3. Em Play Mode, o jogador percorre os acessos do cais, da vila e da crista sem bloqueios causados pela vegetação.

## Requisitos

- **RF-01** — Cobrir todo o solo verde plantável da cena Ilha Principal com grama baixa, incluindo encostas, platôs e faixas estreitas junto às rotas. Variar a densidade sem deixar regiões descobertas.
- **RF-02** — Distribuir arbustos baixos em grupos irregulares pelas regiões verdes. Usar como referência o porte de 45 a 80 cm aprovado para a crista na spec 157.
- **RF-03** — Assentar a vegetação no relevo e manter livres caminhos, soleiras, degraus e pontos de interação. Respeitar os limites de areia, rocha exposta, pavimento, edificações e água.

## Critérios de sucesso

- Uma captura geral permite conferir a cobertura de todas as regiões verdes.
- Capturas da câmera do jogador na subida do cais, na vila e na crista mostram a grama, o porte dos arbustos e a leitura dos acessos.
- O percurso entre esses pontos funciona em Play Mode sem bloqueios por grama ou arbustos.

## Premissas

Solo verde é o terreno já destinado à vegetação. A grama forma a cobertura contínua e os arbustos aparecem em grupos espaçados. Clareiras verdes podem receber grama baixa com espaço livre para circulação.
