# Montar e avaliar a casa piloto

No projeto Unity abra `Assets/_Project/Prefabs/CasaModular145/Casa_Piloto.prefab`.
A casa tem 6 × 7 m de planta e 3,5 m até o forro. O piso acabado está em Y = 0
e a fachada fica em +Z local. Posicione a base no nível do piso externo.

| Peça | Encaixe |
| --- | --- |
| Parede lisa | 3 m no eixo X local, 3,5 m de altura e 0,20 m para dentro. Duas peças de 3 m fecham os fundos. Nas laterais, duas peças escaladas em 1,1 fecham os 6,6 m entre as outras paredes. |
| Parede com porta | 1,44 m de largura, com vão central de 1,10 × 2,10 m. |
| Parede com janela | 2,28 m de largura, com vão central de 1,00 × 1,17 m e peitoril a 1,415 m. |
| Porta | Origem na dobradiça. Na casa piloto a folha está girada 95° para fora. |
| Janela frontal | Montada na origem da parede correspondente. O preenchimento escuro preserva o visual do modelo original. |
| Janela lateral | Adereço sobre o painel liso, como no original. |
| Piso e telhado | Centralizados na planta. O piso usa Y = 0 e o telhado, Y = 3,5 m. |

Para conferir a montagem, abra o prefab e examine os fundos e as laterais,
onde o painel liso se repete. Para testar em jogo, arraste uma instância
temporária para um local plano e acessível da `Ilha_Principal`. Em Play Mode,
atravesse a porta pelos dois lados, circule e tente passar por uma parede.
Use a câmera do jogo para comparar a fachada e conferir piso, paredes e forro
por dentro.

A fonte editável está em `Source/Blender/CasaModular145/CasaModular145.blend`.
Os FBX ficam em `Assets/_Project/Art/Environment/CasaModular145`.
