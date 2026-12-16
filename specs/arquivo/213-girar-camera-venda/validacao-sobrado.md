# Teste de dois andares na Casa Moura · 16/12/2026

O ensaio usou Ilha_Principal em Play Mode no Unity 6000.3.25f1 e a câmera de gameplay. O posicionamento inicial foi feito na rua. O trajeto pela porta e pela escada usou deslocamentos do CharacterController, sujeito aos colisores.

- [x] Entrar pela porta e conferir o térreo. A câmera passou para ombro e suspendeu o giro manual. [Térreo atual](captures-moura/02-terreo.png)
- [x] Subir pela rampa interna até a circulação a 2,64 m acima da origem da casa. A vista elevada retornou no andar superior e o telhado ocultou o personagem. [Escada](captures-moura/03-escada.png) · [Andar superior atual](captures-moura/04-superior.png)
- [x] Comparar cortes por andar mantendo inclinação 35,26°, tamanho ortográfico 4 e direção 315°. A preparação foi feita em memória, em dois estados fixos. Em cima, preservar a laje permite ler o piso e ver o personagem e a mobília. Embaixo, é preciso ocultar a laje e as peças superiores para ler a escada e a cozinha. A parede mantida ainda encobre o personagem no ponto mais próximo do pé da escada. [Corte superior](captures-moura/05-superior-corte.png) · [Corte térreo](captures-moura/06-terreo-corte.png)
- [x] Descer a escada e sair pela porta com o corte temporário ativo. A colocação de muretas visuais manteve a passagem sem adicionar colisores. O Console registrou zero erros e dois avisos ao ser consultado.
- [x] Encerrar Play Mode e conferir que a casa voltou à configuração da cena. [Exterior original](captures-moura/01-exterior.png)

A troca de piso foi montada à mão para a comparação. Uma adaptação jogável precisa trocar a laje, as paredes e os móveis em conjunto e manter a escada legível durante a transição. Um volume único como o da venda não distingue esses estados.

## Revisão de visibilidade integral

O primeiro corte deixava uma parede alta na frente do personagem. Para a segunda comparação, o enquadramento foi centrado no piso ativo. A câmera ficou a 315°, com inclinação 35,26° e tamanho ortográfico 4 nos pares antes e depois. O corte removeu visualmente as paredes altas e as divisórias do piso ativo, com muretas externas de 20 cm e recorte da laje conforme o andar. A escada, os objetos e os colisores foram preservados.

| Piso | Mesma câmera antes e depois | Outra vista para inspecionar as faces dos móveis |
|---|---|---|
| Superior | [Antes](captures-moura/07-superior-antes.png) · [Aberto](captures-moura/08-superior-aberto.png) | [265°](captures-moura/09-superior-outro-angulo.png) |
| Térreo | [Antes](captures-moura/10-terreo-antes.png) · [Aberto](captures-moura/11-terreo-aberto.png) | [265°](captures-moura/12-terreo-outro-angulo.png) |

No térreo, os quatro cantos ficaram no quadro a 315°, com personagem, escada, cozinha e escritório visíveis. No piso superior, o personagem, a cama, a poltrona, o armário e as caixas ficam expostos. Objetos atrás de móveis sólidos e as faces dos murais dependem do ângulo de inspeção. Alguns itens de parede ficam sem suporte visual, incluindo o cabideiro. A parte superior da escada termina no recorte da laje. Esses pontos precisam de tratamento de arte para a versão jogável.

A configuração foi feita em Play Mode, com capturas no mesmo enquadramento. O Console terminou com zero erros e um aviso. A seleção automática de piso e a adaptação permanente da Casa Moura seguem fora deste ensaio.
