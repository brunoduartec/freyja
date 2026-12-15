# Giro manual durante a exploração

Pedido adicional aprovado na 213. O jogador quer poder girar a câmera também por iniciativa própria.

- [Rue Valley](https://ruevalley.com/). Na [observação dos trailers da 207](../207-interior-reveal/research.md), os interiores aparecem recortados, com o fundo preservado. A montagem não demonstra quem controla o ângulo. Não foi localizado comando de giro confirmado.
- [Phoenix Point, manual](https://canada1.discourse-cdn.com/flex036/uploads/snapshotgames/original/1X/9a486cd028db217139213506eb0512b1a210db8f.pdf). Q e E giram 90°.
- [Baldur’s Gate 3, guia de controles](https://dotesports.com/baldurs-gate/news/baldurs-gate-3-camera-controls-guide-all-camera-controls-in-bg3-explained). Q e E, arraste com o botão central ou movimento horizontal do analógico direito.

Proposta para teste no Freyja. Z e X giram 90° em torno do personagem na rua e dentro da venda. E permanece reservado para interação. Preservar zoom e inclinação, atualizar as faces rebaixadas e manter o rumo de quem já estava caminhando durante o giro. A entrada só corrige a direção se a vista estiver bloqueada. Ao sair, desfazer apenas o ajuste automático se não houver escolha manual posterior. Avaliar os quatro ângulos com atenção a telhados vizinhos e pistas visíveis de fora. A implementação e as verificações estão em [validation.md](validation.md).
