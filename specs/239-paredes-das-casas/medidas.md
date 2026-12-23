# 239 · Medidas e cuidados para a execução

Lido em 23/12 da `main` em `9f40ec48`, sem o Editor. As peças vêm dos `montagem.json` de cada casa e os giros, de `specs/224-portas-visiveis/aplicado.json`. **Confira no prefab antes de mudar.** A conta foi comparada com as fotos de 18/12, tiradas depois dos giros, e bate nas casas em que a faixa aparece.

## Casas

“Lateral” é a face que a câmera vê além da fachada, à esquerda ou à direita de quem olha a fachada. As pontas estão em metros: na fachada, a partir do canto esquerdo; na lateral, a partir da fachada.

| Casa | Giro | Lateral visível | Pontas visíveis | Total | Sinal da casa |
| --- | --- | --- | --- | --- | --- |
| Nogueira (piloto) | 0° | esquerda, 7,2 m | lateral, em cima: 3,65 e 6,25 | 6 | Terracota gasta em volta da porta, de tanto entrar com cesta de pão. Pé da fachada mais claro, de varrer. |
| Moura | 90° | direita, 5,4 m | fachada, em cima: 2,65 · lateral, em cima: 3,55; embaixo: 3,65 | 6 | Fachada caiada com capricho. Lateral esquecida, com chuva sob as janelas. |
| Faria (Teresa) | 0° | esquerda, 7,2 m | fachada, embaixo: 2,65 · lateral, em cima: 3,65 e 6,25 | 8 | Rosa desbotado pelo sol, ainda vivo sob o beiral. |
| Batista | 90° | direita, 7,2 m | lateral, em cima: 3,65; embaixo: 5,45 | 6 | Remendos bem-feitos em três tons, um ainda sem pintura. Ivo conserta a encosta inteira. |
| Neves | 0° | esquerda, 7,2 m | fachada, em cima: 2,65 · lateral, em cima: 3,55, 4,55 e 6,25 | 8 | Terra respingada mais alta. Marca de treliça ao lado da porta da horta. |
| Costa | 0° | esquerda, 5,4 m | fachada, em cima: 2,65 · lateral, em cima: 4,45 | 6 | A caiação mais nova da vila, com um rasgo tapado de massa por onde Marina passou fio. |
| Gomes | 0° | esquerda, 5,4 m | lateral, em cima: 2,75 | 5 | Maresia: reboco de cima descascando e sal na pedra de baixo. |
| Marçal (Artur) | 0° | esquerda, 7,2 m | lateral, em cima: 3,65 e 6,15 | 4 | Barra azul desbotada e lascada, com retoque de outro tom. |
| Marçal (Raul) | 0° | esquerda, 5,4 m | fachada, em cima: 2,65 · lateral, em cima: 4,45 | 6 | Cal saindo em placas grandes, com a cor antiga por baixo. Respingo de tinta de casco perto da porta. |
| Seixas | 90° | direita, 5,4 m | fachada, em cima: 2,65 · lateral, em cima: 3,55; embaixo: 3,65 | 6 | Chuva escorrida sob o beiral. Terra ciscada no pé da pedra. |
| Pires | 0° | esquerda, 3,6 m | lateral: 1,64 | 2 | Marcas de caixas encostadas ao lado da porta. |
| Venda | 0° | esquerda, 5,4 m | lateral: 3,65 | 2 | Cor viva embaixo do toldo e desbotada em volta. |

Os outros quatro prédios não têm pontas para recuar:

| Prédio | Lateral visível | Sinal |
| --- | --- | --- |
| Igreja (giro 90°) | direita, 12,6 m, com torre e sacristia | Frente caiada até onde a escada alcança. Acima, chuva escorrida dos vãos do sino. Musgo só na sombra. |
| Salão | direita, 7,2 m | Marca clara de cartazes antigos ao lado da porta, sem nada escrito. |
| Padaria (giro 0°) | esquerda, 5,4 m | Fuligem em cima da janela da lateral e farinha no pé da porta. Não há chaminé no jogo, só o forno por dentro. |
| Armazém | esquerda, 7,2 m | Quinas e portão raspados por carga. Sal que sobe do chão. |

- Os giros de Costa, Marçal (Artur) e Seixas não estão na 224. Foram lidos nas capturas da 217.
- Andar de baixo de 0 a 2,60 m, de cima de 2,60 a 5,20 m, e a empena acima. Pires tem um andar.
- As pontas ocultas seguem a mesma regra: `b2/divisoria` ou `b2/divisoria_vao` com uma extremidade a menos de 5 mm do plano externo.
- **Faria:** `prateleira_leve_090` da despensa passa 14 cm para fora da parede direita (y 4,60, altura 1,45 m) e `estoque_despensa` encosta na face. Os dois `lance_interno` chegam ao plano do fundo, como na Moura. Hoje essas faces estão de costas para a câmera.

## Onde mexer

| Item | Onde |
| --- | --- |
| Pontas, no jogo | Os prefabs `Casa_*`, `B2_Modular_158` e `Venda_177`, em `Prefabs/` |
| Pontas, na origem | `Tools/<Casa>/layout.py`, função `wall()`, que gera o `montagem.json`. Gomes e Venda também criam divisórias fora dessa função. A Pires só tem `Art/Environment/B2Modular158/montagem.json` |
| Texturas atuais | `Tools/PaletaCasas195/texturas.py`: 64 × 64, uma cor com ruído de ±3 |
| Face externa separada da interna | `Tools/PaletaCasas195/Aplicar.cs`, `Split()`: último submesh das malhas `*_ext_pz` |

**Proposta de técnica, a detalhar no plano:** um script em Python lê o `montagem.json` de cada casa e pinta uma imagem de 1024 × 256 com as quatro faces lado a lado, a 32 px por metro, a mesma densidade do mirante. Como conhece a posição de janelas, portas e quinas, ele põe a chuva e as falhas no lugar certo, sempre com o mesmo resultado. No Editor, menus `Freyja/Paredes`, que podem rodar de novo, criam por casa as malhas externas com o UV medido na casa inteira e um material. São 16 imagens, cerca de 24 MB na memória ao todo.

- A maior casa pede 25,2 m × 7,0 m de parede, ou 806 × 224 px. Sobra lugar para 8 px de margem entre faces, que evita cor vizinha nas bordas ao longe.
- O UV atual está em metros dentro de cada painel. Painéis estreitos usam escala de 0,25 a 0,75 e apertam a textura. O UV novo precisa ignorar essa escala.
- Nos prédios, cada face tem a própria altura e o lugar dela na imagem vem do JSON (`faces`, com `origem`, `eixo`, `base` e `alto`). A Igreja usa 1024 × 512; os outros quatro, 1024 × 256.
- Os prédios não estão na lista do `Aplicar.cs`: a face de fora ainda precisa ser separada da de dentro, como nas casas.
- Textura em `Point`, sem compressão, como as da 195.

## Cuidados

- A linha escura na lateral da Nogueira, a 0,90 m da quina e entre 3,6 e 5,2 m de altura, é uma fresta na junta de dois painéis do andar de cima. Já existia antes da etapa 1. A parede externa em peça única deve fechá-la; conferir no Editor.
- Prévias das onze casas e dos cinco prédios, feitas fora do Editor, na [galeria](../../output/Paredes239/Piloto/index.html): `Tools/Paredes239/pintar.py` gera a pintura e o contorno das falhas (`<Casa>.png` e `.json`), `simular.py` aplica sobre capturas do jogo (Igreja, Salão e Armazém usam as de 18/12, com muros e escadas antigos em volta) e `previa.py` monta no Blender (parede externa de 62 a 883 triângulos por construção). Só a da Nogueira está aprovada.
- Escolhas das prévias a confirmar: treliça da Neves perto da quina da frente, porque ao lado da porta da horta o telhado da Costa a esconde; barra azul do Artur sobe 74 cm na parede, e hoje só pinta o embasamento; respingo do Raul em azul-petróleo, para não parecer sangue; Batista sem reboco caído; na Venda, o toldo e a banca cobrem quase toda a parte viva.
1. **Material `Standard`.** `OccluderWindow` só recorta materiais `Standard` ou com `_PlantBend`. Com outro shader, a parede inteira some quando Nilo passa atrás dela. O shader do mirante não serve aqui.
2. **Mesmos renderers e colisores.** `BuildingReveal` guarda a lista de renderers de cada face. Trocar só malha e material das peças que já existem.
3. **Falhas em relevo entram na lista.** Cada peça nova vai para `Structure`, na `Section` da mesma face e do mesmo andar. Sem isso, fica flutuando quando a parede baixa.
4. **Não rodar os `Assemble.cs`.** Eles remontam o prefab do zero e perdem a paleta da 195 e os ajustes seguintes. Corrigir os `layout.py` só para o defeito não voltar.
5. **`Aplicar.cs` desfaz a pintura.** Ele recalcula malhas, materiais e chaminés a partir dos FBX. Se for preciso rodá-lo, rodar `Freyja/Paredes` depois, e deixar isso escrito no topo dele.
6. **As texturas antigas ficam.** A Amélia usa `reboco_caiado`, o Joaquim usa `reboco_creme_esverdeado`, e `reboco_creme_uniforme` reveste interiores e prédios públicos.
7. **Seixas e a calha.** Na M06, a calha faz a família parecer culpada. Nenhuma marca de cano, calha ou água correndo nessa parede além da chuva sob o beiral.
8. **Ajustes na cena.** Conferir se alguma casa tem malha ou material trocado na instância. Esse ajuste esconderia a mudança do prefab.
