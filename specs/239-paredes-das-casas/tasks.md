# 239 · Tarefas

## Etapa 1 · Faixas claras
- [x] T01 Pontas recuadas em 12 construções, validadas e na `main`. [Antes e depois](../../output/Paredes239/Etapa1/index.html).

## Etapa 2 · Piloto na Nogueira
- [x] T02 Capturas e draw calls de antes, com a câmera do jogo.
- [x] T03 Menu `Freyja/Paredes/Pintar casas`: 33 painéis, 8 rebocos, 1.308 triângulos e uma textura de 1024 × 256. Rodar de novo não muda nenhum arquivo, e a cena não foi salva.
- [x] T04 Play Mode às 11h, 15h30, 18h e 21h: sem repetição, emenda ou linha entre andares. Fresta da lateral fechada.
- [x] T05 Dentro nos dois andares e atrás da casa, às 11h e às 21h: tudo abre como antes, e as 204 peças voltam ao estado inicial.
- [x] T06 Draw calls do largo: 9.341 → 9.145 às 11h, 10.674 → 10.495 às 18h e 8.083 → 7.906 às 21h. Console sem erro novo. Editor 396/396 (um teste pediu um arquivo local fora do Git e passou com ele). Play Mode 82/83, com o pulado de sempre.
- [x] T07 Aprovada em 23/12. [Antes e depois](../../output/Paredes239/Etapa2/index.html).

## Etapa 3 · Moura, Faria (Teresa), Batista, Neves e Costa
- [x] T08 Aplicada nas cinco: 148 painéis, 40 rebocos, de 238 a 1.166 triângulos e uma textura por casa. Rodar de novo não muda nada. Moura (tijolo à mostra, chuva sob as janelas) e Costa (lisa, rasgo tapado de massa) se distinguem de dia e à noite.
- [x] T09 Play Mode às 11h, 18h e 21h sem repetição, emenda ou linha entre andares. Some o bloco de luz que cada painel fazia à noite na Neves e na Faria. Recorte nos dois andares e atrás das casas, às 11h e às 21h, com 0 peças diferentes na volta. Atrás da Neves é barranco: a janela foi conferida só pelo lado. Draw calls às 11h: Neves e vizinhas 10.299 → 9.770, Costa 9.236 → 8.749, largo 9.161 → 9.004. Console sem erro novo. Editor 396/396 e Play Mode 82/82.
- [x] Integrada à `main` em 23/12, a pedido do usuário. [Antes e depois](../../output/Paredes239/Etapa3/index.html).

## Etapa 4 · Gomes, Marçal (Artur), Marçal (Raul), Pires e Seixas
- [x] T10 Aplicada nas cinco: 123 painéis, 36 rebocos, de 580 a 1.142 triângulos e uma textura por casa. Rodar de novo não muda nada, e as seis casas anteriores ficaram idênticas. Na Seixas não há marca de cano nem de calha, só chuva sob o beiral. A Pires tem um andar e nunca passou pela paleta: o menu separa a face de fora da empena sozinho.
- [x] T11 Play Mode às 11h, 17h, 18h e 21h sem repetição, emenda ou linha entre andares. Às 18h o sol do jogo já se pôs; por isso o entardecer foi conferido às 17h, também nas cinco casas da etapa 3 e no largo. Recorte nos dois andares e atrás das casas, às 11h e às 21h, com 0 peças diferentes na volta. Draw calls às 11h: Gomes 8.030 → 7.775, Artur 9.748 → 9.438, Raul 8.897 → 8.683, Pires 10.097 → 9.834, Seixas 8.192 → 8.042, largo 9.001 → 8.984. Console sem erro novo. Editor 417/417 e Play Mode 82/83, com o pulado de sempre. Aprovada em 23/12. [Antes e depois](../../output/Paredes239/Etapa4/index.html).

## Etapa 5 · Igreja, Salão, Venda, Padaria e Armazém
- [x] T12 O menu separa sozinho a face externa e lê os volumes do JSON: nave, torre e sacristia da Igreja, cada um com a sua altura. Falhas que sobem da parede para a empena ficam numa grade só, cortada na linha do telhado.
- [x] T13 Aplicada nos cinco: 153 painéis, 28 rebocos, de 574 a 1.730 triângulos e uma textura por prédio. Rodar de novo não muda nada, e as onze casas ficaram idênticas. Play Mode às 11h, 17h, 18h e 21h sem repetição, emenda ou linha. Recorte dentro, atrás e ao lado, às 11h e às 21h, com 0 peças diferentes na volta. Draw calls às 11h: Igreja 15.753 → 15.382 (vista com a torre), Salão 8.873 → 8.746, Venda 8.707 → 8.673, Padaria 5.853 → 5.798, Armazém 9.722 → 9.638, largo 8.973 → 8.947; nenhuma das 68 medidas subiu. Console sem erro novo. Editor 417/417 e Play Mode 83/83. Aprovada em 24/12. [Antes e depois](../../output/Paredes239/Etapa5/index.html).
- [x] Etapas 4 e 5 integradas à `main` em 24/12, a pedido do usuário. Spec concluída.
