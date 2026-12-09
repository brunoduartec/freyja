# Venda do largo modular com interior

**Branch** `177-venda`, feita a partir da `176-casa-gomes`

**Data** 09/12/2026

**Estado** Rascunho, aguardando aprovação.

## Objetivo

Montar a venda do largo da ilha v3 com peças modulares. O interior segue a
página 14 de `plantas-freyja.pdf`. A montagem reaproveita o que o Unity e a
biblioteca já têm, como na Casa Marçal (173) e na casa dos Gomes (176).

## Observado

- No GDD, a venda fica no largo, junto da sala comunitária, e é um dos cinco
  interiores da primeira versão.
  - **Bento Nogueira** atende e administra a venda.
  - **Rita Nogueira** ajuda no balcão e anota pedidos.
  - **Lídia Pires** reúne os pedidos das famílias.
- Na v3, a venda ainda é um bloco provisório. O lote "Venda", em (−10; 1),
  tem 6,0 × 7,0 m e fica no largo, ao lado da casa dos Faria (Teresa).
- Página 14, coordenadas da fonte: x é a largura e y a profundidade. A
  fachada fica em y = 0 e as medidas são em metros.
  - **Base** 7,2 × 5,4 m, um piso, sem escada.
  - **Cômodos**: loja em 0–7,2 × 0–3,6; estoque em 0–7,2 × 3,6–5,4.
  - **Portas**: na fachada, em x = 2,7; entre a loja e o estoque, em x = 6,3,
    y = 3,6 (0,9 m).
  - **Janelas**: na fachada, em x = 0,9, 4,5 e 6,3; na lateral esquerda
    (x = 0), em y = 2,7.
  - **Móveis**: prateleiras de parede, mesa de produtos, sacos de grão, balcão
    com o livro de fiado (objeto de missão), prateleiras atrás do balcão,
    barris, caixas do continente, estrados, querosene e uma banca externa na
    frente.
  - Posições e tamanhos exatos vão para `planta.md`.
- Portas e janelas caem no meio dos painéis de 1,8 m do kit B2, sem desvio.
- A biblioteca de interiores já tem balcão de venda, prateleira leve, sacos de
  grãos, expositor e caixas de couve, laranja e tomate. Tem também estrado de
  carga, balança de pratos, livros e o toldo listrado da venda.
- Da casa 176 servem a empena de 5,4 m e o encaixe de casa alternativa no
  lote, com troca por menu e luz das janelas. Por isso esta branch parte da
  176.

## Requisitos

- **RF-001** Usar o kit `B2Modular158` (paredes, janelas, piso, telhado,
  divisória com vão), as peças do cais (171), do armazém (172), da 173 e da
  176 do jeito que estão.
  - Exportar da biblioteca o balcão, as prateleiras, os sacos de grão, o
    expositor, as caixas da venda e o toldo.
  - Modelar só o que faltar. Candidatos: latas de querosene e livro de fiado,
    se o caderno do cais não servir.
  - Registrar tudo em `pecas.md`.
- **RF-002** Montar o prefab `Venda_177` e pô-lo no lote da Venda da v3.
  - Desativar o bloco provisório sem apagá-lo.
  - Permitir trocar entre a venda nova e o bloco pelo menu.
  - A escolha fica gravada no `layout.json`.
- **RF-003** Colisão em paredes, balcão, prateleiras, barris, caixas e
  estrados.
  - Porta da fachada e passagem para o estoque abertas.
  - Circulação livre entre a porta, o balcão e o estoque.
- **RF-004** Luz das janelas da fachada à noite, como nas casas da vila, e
  lampião ou luz junto à banca. Os postes do largo continuam.
- **RF-005** Seguir a planta quanto a portas, janelas e móveis. O livro de
  fiado fica sobre o balcão, sem interação nesta entrega.

## Cenários e aceite

1. **Largo**: vindo do largo, vê-se a venda com a banca na frente e as três
   janelas da fachada.
2. **Loja**: entrar, passar pela mesa de produtos e pelos sacos de grão e
   chegar à frente do balcão.
3. **Estoque**: dar a volta no balcão, passar pela porta do estoque, circular
   entre caixas, estrados e querosene e voltar.
4. **Planta**: a vista de cima coincide com a página 14, com tolerância de
   0,9 m.

## Critérios de sucesso

- **SC-001** Nenhum FBX ou material novo repete um que já existe.
- **SC-002** No Play Mode, os cenários 2 e 3 passam com o protagonista de
  1,80 m, andando a pé, sem travar, cair ou atravessar geometria.
- **SC-003** A câmera do jogo mostra a fachada de dia, a loja, o balcão, o
  estoque e a venda à noite com as janelas acesas.
- **SC-004** Compilação e Console sem erros novos.
- **SC-005** Com o bloco restaurado, a cena volta ao estado de partida.
- **SC-006** Na ilha atual nada muda.

## Fora desta entrega

- Interação com o livro de fiado, mercadorias e portas.
- Rotina de Bento e Rita atrás do balcão.
- Andar superior, que a planta não tem.

## Riscos

- **Lote.** A venda com a banca ocupa 7,2 × 6,4 m e o lote tem 6,0 m de um
  lado. É preciso ampliar o patamar no `layout.json`, como na 175, e deslocar
  o lote até 0,6 m para o leste, afastando-o da casa dos Faria. Se o largo ou
  o caminho não deixarem, apresento a opção antes.
- **Fachada.** A fachada precisa abrir para o largo. Se a orientação do lote
  inverter a lateral da janela, apresento a rotação antes de espelhar.
- **Dependência.** Esta branch parte da 176, que ainda aguarda avaliação. Se
  a 176 mudar, a 177 é atualizada antes do merge.
