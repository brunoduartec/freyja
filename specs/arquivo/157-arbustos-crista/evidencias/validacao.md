# Validação da crista

Seis CoastalShrub reutilizam o modelo e o material da vegetação da ilha. São dois grupos de três, com alturas de 46 a 78 cm e bases encaixadas 4,5 cm abaixo da amostra de terreno. O grupo da subida aparece na encosta e o grupo das copas enquadra a clareira. A linha do mar e o caminho permanecem visíveis.

A cena foi reaberta no Unity 6000.3.25f1. Em Play Mode, as seis instâncias renderizaram com material válido e sem colisores adicionais. O controlador real percorreu 3,82 m na seção final amostrada da subida, com 76 de 85 passos apoiados. As capturas usam a câmera do jogo em 480×270, temporariamente posicionada. O Console registrou zero erros após o teste.

[Implantação](implantacao.tsv) · [Vista próxima](arbustos-perto.png) · [Vista geral](arbustos-longe.png) · [Subida](subida.png) · [Percurso](subida.txt)

## Revisão com Bush_Common

O teste temporário comparou os mesmos seis pontos e alturas. O Bush_Common apresentou silhueta de folhagem mais legível, com largura de 0,69 a 1,35 m. O modelo original do MegaKit foi integrado com o material verde-oliva já usado nas árvores do pacote. Os exemplares subida 01 e 02 foram recuados 0,63 m e 0,41 m para dentro da encosta. As alturas permaneceram entre 46 e 78 cm e as bases foram assentadas no novo terreno.

Após salvar e reabrir a cena no Unity, a checagem em Play Mode confirmou as seis instâncias, o material e o encaixe no piso. O controlador percorreu os mesmos 3,82 m do trecho amostrado da subida, com 76 de 85 passos apoiados. A câmera de jogo foi reposicionada temporariamente para conferir a beirada e a vista geral em 480×270. O Console registrou zero erros.

[Comparação na beirada](comparacao/megakit-subida.png) · [Implantação final](bush-common-implantacao.tsv) · [Beirada final](bush-common-final-beirada.png) · [Vista geral final](bush-common-final-longe.png) · [Percurso](bush-common-subida.txt)
