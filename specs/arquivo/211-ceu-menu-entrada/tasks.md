# Tarefas — 211

- [X] T001 Reescrever `FreyjaCoastalSky.shader`.
- [X] T002 Paletas e cor intermediária em `CoastalDayNight`.
- [X] T003 Enquadramento, hora e deriva da câmera do menu.
- [X] T004 Título, opções, destaque único, setas e Enter.
- [X] T005 Capturas do menu em 16:9 e 16:10, e do céu às 6, 12, 18 e 22 h.
- [X] T006 Fluxo: mouse, setas, Enter, Configurações, Novo jogo, pausa e Console.
- [X] T007 Custo de quadro antes e depois.
- [X] T008 Avaliação do Bruno: aprovada em 2026-12-15.

## Evidências (2026-12-15, Editor)
- `evidencias/depois-menu-16x9.jpg` e `depois-menu-16x10.jpg`, contra `antes-menu.png`. Em telas estreitas a vista se desloca para o título não encostar nas árvores.
- `evidencias/ceu-6-12-18-22h.jpg`: 6h18, 12h, 17h36 e 22h; à esquerda o lado do sol ou da lua, à direita a vila. Câmera em perspectiva posicionada para o teste.
- Teclado em Play Mode: setas com volta, Enter em cada opção (menos Sair), Esc, Configurações a partir do título e da pausa, Novo jogo e retomada. A hora da partida ficou em 10,50 durante todo o percurso.
- Clique do mouse enviado à Game View abriu Configurações. `evidencias/pausa.jpg` mostra a pausa.
- Console: 0 erros; 2 avisos do Editor e do pacote de IA, alheios à entrega.
- Céu em tela cheia, 1920×1080, descontada a câmera vazia: 0,23–0,32 ms antes, 1,15–1,21 ms agora.

## Limitações
- Destaque ao passar o mouse sem clicar não foi conferido com mouse físico.
- "Sair" não foi acionado: só encerra o jogo em build, e nenhuma build foi feita.
- O céu não foi visto dentro de uma conversa real.
