# Casa dos Gomes (L3) modular com interior

**Branch** `176-casa-gomes`

**Data** 09/12/2026

**Estado** Rascunho, aguardando aprovação. Ponto a confirmar: em qual ilha a casa entra.

## Objetivo

Montar a casa de Vítor e André Gomes com peças modulares. O interior segue a
página 11 de `plantas-freyja.pdf`, e a montagem reaproveita o que o Unity já
tem, como na Casa Marçal (173).

## Observado

- No GDD, a L3 é a casa de **Vítor Gomes** (65 anos, pescador da costa) e do
  filho **André** (32 anos, pesca com o pai e conserva o pescado no galpão).
- Hoje a casa é a `L3_Tripo_Interior` (146/147), com varanda e escada externas.
  As duas ilhas usam essa casa. Na v3, a escada veio da ilha atual (175), e a
  passagem da varanda foi corrigida nas duas ilhas (175, rodada 4).
- Página 11, coordenadas da fonte (`dados.py`): x é a largura e y a
  profundidade. A fachada fica em y = 0, as medidas são em metros e o painel
  tem 1,80 m.
  - **Base** 5,4 × 5,4 m, com dois pisos.
  - **Térreo (depósito de pesca)**: sala única de 5,4 × 5,4 m e banheiro
    fechado em x 3,6–5,4, y 3,6–5,4.
    - Portas: porta baixa na fachada em x = 2,7 (vão de 0,98 m); porta do
      banheiro em x = 4,5, y = 3,6 (0,8 m).
    - Janelas: na parede x = 0, em y = 2,7; na fachada, em x = 4,5.
    - Escada externa à direita, em x 5,4–6,3 e y 0–3,6, subindo no sentido −y.
    - Móveis: remos, redes, boias, cesto de apetrechos e suporte de varas na
      parede.
  - **Piso superior**: sala-cozinha em 0–5,4 × 0–2,7; quarto de Vítor em
    0–2,7 × 2,7–5,4; quarto de André em 2,7–5,4 × 2,7–5,4; varanda externa em
    x 0–6,3, y −1,2–0, onde a escada chega (x 5,4–6,3).
    - Portas: na fachada, em x = 2,7; dos quartos, em x = 2,0 e x = 3,4, na
      linha y = 2,7 (0,8 m).
    - Janelas: na fachada, em x = 0,9 e x = 4,5; nas laterais x = 0 e x = 5,4,
      em y = 4,05; na parede x = 0, em y = 1,35.
    - Móveis: pia, fogão, mesa para dois, tábua de marés, prego vazio do chapéu
      (objeto de missão), duas camas, baú e estojo de facas. Na varanda, um
      banco e uma rede secando.
  - Posições e tamanhos exatos de cada móvel vão para `planta.md`.
- O catálogo da spec 152 entra só como complemento de clima e objetos: ganchos,
  suporte de remo e o cuidado de deixar a lavagem e a conservação do peixe para
  o galpão.
- O conjunto ocupa 6,3 × 6,6 m, com escada e varanda. Na v3, o lote dos Gomes
  tem 7,6 × 9,0 m e fica em (−12; −40,4).

## Requisitos

- **RF-001** Usar o kit `B2Modular158` (paredes, cunhal, embasamento, piso,
  janelas, batente, telhado, cumeeira, chaminé e móveis) e as peças do cais
  (171) e do armazém (172) do jeito que estão.
  - Registrar em `pecas.md` o que é reutilizado, composto, exportado ou
    modelado.
  - Modelar só o que faltar. Candidatos: porta baixa, escada externa com
    patamar, guarda-corpo da varanda, remos, boias, redes, suporte de varas e
    prego.
- **RF-002** Montar o prefab `Casa_Gomes_176` com os dois pisos.
  - Pôr no lote dos Gomes da ilha escolhida.
  - Desativar a `L3_Tripo_Interior` daquela ilha sem apagá-la.
  - Permitir trocar entre a casa nova e a antiga pelo menu.
- **RF-003** Colisão em paredes, pisos, escada, guarda da varanda e móveis.
  - Portas abertas por padrão.
  - O piso superior só se alcança pela escada externa, como na planta. Não há
    escada interna.
- **RF-004** Manter a luz noturna, o acesso e o ponto de frente da L3,
  ajustando as posições às novas portas.
  - Na v3, manter as luzes nas janelas e os postes da rodada 3 da 175.
- **RF-005** Seguir a planta quanto a portas, janelas e móveis, com o prego
  vazio no lugar indicado (5,28; 0,3), sem interação nesta entrega.

## Cenários e aceite

1. **Fachada**: vindo do caminho do cais, vê-se a casa de dois pisos, com a
   escada à direita e a varanda em cima.
2. **Térreo**: entrar pela porta baixa, circular entre remos, redes e boias,
   olhar o banheiro e sair.
3. **Subir**: pela escada externa, chegar à varanda, entrar na sala-cozinha,
   visitar os dois quartos, voltar e descer.
4. **Planta**: as vistas de cima de cada piso coincidem com a página 11, com
   tolerância de 0,9 m.

## Critérios de sucesso

- **SC-001** Nenhum FBX ou material novo repete um que já existe.
- **SC-002** No Play Mode, os cenários 2 e 3 passam com o protagonista de
  1,80 m, andando a pé, sem travar, cair ou atravessar geometria. A varanda deve
  ter passagem folgada, sem repetir o aperto da L3 atual.
- **SC-003** A câmera do jogo mostra o personagem no depósito, na escada, na
  varanda e nos quartos.
- **SC-004** Compilação e Console sem erros novos.
- **SC-005** Restaurada a casa anterior, a cena volta ao estado de partida.
- **SC-006** Na outra ilha nada muda.

## Ponto a confirmar

- **Ilha.** Recomendo a v3, no lote dos Gomes, porque ela é a ilha nova e o lote
  tem folga. A outra opção é a ilha atual, ou as duas. Decisão do Bruno.

## Fora desta entrega

- Interação com objetos, pistas e portas, inclusive o prego do chapéu.
- Rotinas de Vítor e André dentro da casa.
- Interior do banheiro, além das paredes e da porta.

## Riscos

- **Fachada.** A planta põe a fachada em y = 0, com a escada à direita. A casa
  precisa virar a fachada para o caminho do cais sem inverter a escada. Se o
  lote não comportar isso, apresento a rotação antes de espelhar.
- **Escada.** São cerca de 2,6 m de altura em 3,6 m de lance. Ela é íngreme e
  precisa de rampa de colisão sob os degraus, como na 173.
- **Câmera.** Os quartos têm 2,7 × 2,7 m. Se a câmera não couber com os ajustes
  da cena, apresento o problema e as opções antes de mudar o comportamento dela.
- **Altura do kit.** O pé-direito do B2 define a altura dos dois pisos. Se não
  fechar com a escada, uso a mesma solução da Marçal.
