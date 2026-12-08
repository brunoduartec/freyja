# Validação — 173

**Data** 08/12/2026 · Unity 6000.3.25f1, cena `Ilha_Principal`

## Executado

- 189 peças, 44 modelos, 14 novos, nenhum material novo.
- Play Mode, controlador do jogador movido por script: 25 trechos — entrada,
  sala-cozinha, subida, os dois quartos, descida e saída — sem falha.
  Paredes, divisórias e lavabo bloquearam a passagem.
- Câmera do jogo (`CaisCameraRig`, sem ajustes): personagem visível na
  escada, nos quartos e na sala.
- Navegação: caminho completo até sala e quartos e de `front_B1` à frente do
  armazém.
- Alternância ida e volta restaura casa, porta, pontos, janela e navegação.
- Console: 0 erros e 0 avisos; compilação sem falha.

## Divergências

- Um andar a mais que na imagem (decisão de 08/12/2026).
- Janelas laterais do piso superior alinhadas às do térreo (até 0,45 m da
  planta). Divisória da circulação 0,2 m a oeste para o personagem passar.
- Fachada mais lisa que a imagem: sem manchas de reboco.
- Chaminé na água da frente, junto à cumeeira.
- Substitutos listados em `pecas.md`.

## Não verificado

- Percurso com teclado e mouse e câmera girada livremente.
- Janela acesa e interior à noite.
- Moradores seguindo rotinas até `front_B1`.
- Alternar os pilotos do cais ou do armazém depois deste troca a navegação
  por uma sem esta casa.
