# 248 · Plano de implementação da fuga do hotel

A abertura mantém uma sessão modal do título até o cais, na Ilha_Principal. Um cenário isolado do continente só existe durante o prólogo. Usa a câmera da abertura, os três figurantes, o bote e as entradas existentes. Não altera pacotes nem o relógio da ilha.

- Cenário 3D autoral em Source/Blender/Hotel248, exportado para Assets/_Project/Resources/Hotel248. O quarto e o corredor ficam 4 m acima da recepção. O percurso segue +Z, desce 24 degraus e reencontra os arcos no térreo. A altura de cada personagem acompanha sua posição na escada. A fumaça rodeia o xale e deixa o rosto livre.
- O hotel fica sobre o píer, em estacas, com fachada nas faces +Z e +X, mercado, traineiras e margem oposta. Quando a polícia sai, um plano de 2,35 s visto da água mostra o hotel antes do tiro. hotel.py carrega fachada.py e porto.py.
- OpeningSequence recebe o prólogo antes de StartStorm. O prólogo dirige as poses, a travessia com limites físicos, Maura e o disparo. Ao sair, devolve a câmera e remove o palco antes da sequência 246. Separar pulo da ação contextual.
- A vila continua sem hotel. O relato dos amigos antecede a aparição. O trio desconhece a identidade e o propósito da mulher. Não revelar o motivo da perseguição.
- Conferir o jogo real nas duas entradas, o relógio, o corte e as câmeras. Preservar o resto de M01.
