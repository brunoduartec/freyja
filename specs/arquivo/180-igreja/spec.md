# Spec 180 — Igreja modular com interior na ilha v3

Fonte: `plantas-freyja.pdf`, página 16 ("Igreja · Todos; o sino"). Medidas em metros, x largura, y profundidade, fachada em y = 0. Segue o fluxo das specs 176 a 179.

## O que entra
- **Nave** 7,2 × 12,6, um piso, telhado de duas águas alto com empena na fachada. Janelas: parede x = 0 em y 2,7 / 6,3 / 9,9; parede x = 7,2 em y 2,7 / 6,3.
- **Presbitério** (zona, sem parede) x 0,9–6,3, y 9,9–12,6, um degrau de 0,15: altar 2,0 × 0,9 em (2,6; 10,8), dois castiçais em (2,1; 11,05) e (4,8; 11,05).
- **Torre do sino** x 1,8–5,4, y −3,6–0, na frente: entrada de 1,6 m em (3,6; −3,6) e passagem de 1,6 m para a nave em (3,6; 0). Dentro: corda do sino (objeto de missão) em (3,5; −1,9) e escada de mão encostada em (4,6; −3,4). **Proposta:** sem andar superior caminhável; a torre sobe até uns 9 m com o sino visível numa abertura no alto, e a corda desce até o térreo.
- **Sacristia** anexa x 7,2–10,8, y 9,0–11,7, porta de 0,9 m da nave em (7,2; 10,35), janela em x 10,8 / y 10,35. Dentro: armário 1,8 × 0,5 em (7,35; 11,1), mesa 1,0 × 0,7 em (8,0; 9,2) e o **livro de batismos e óbitos** (objeto de missão) em (9,8; 10,2).
- **12 bancos** 2,4 × 0,45: seis em x 0,45 e seis em x 4,35, em y = 1,5 + 1,2·i (i = 0..5), com corredor central de 1,5 m.
- Peças da biblioteca e das specs 176 a 178 sempre que servirem; modelo só o que faltar (sino, corda, altar, castiçal, banco de igreja, empena alta, torre). Nenhum material novo.

## Na ilha v3
- O lote "Igreja" do gerador tem 10 × 15 m (x −2, z 21). A igreja com torre e sacristia ocupa 10,8 × 16,2, então **não cabe**: proponho aumentar o lote para cerca de 11,6 × 17 e conferir se não encosta em caminhos ou lotes vizinhos. Se encostar, a sacristia pode ir para o lado esquerdo (espelhada) ou a torre recua para dentro da nave; decido no plano e te mostro.
- A fachada com a torre dá para o largo. Troca pelo menu Freyja › Igreja 180, que restaura o bloco provisório.
- Luzes à noite: velas no presbitério e marcadores "Janela acesa" nas janelas da nave.

## Aceite
- Play Mode a pé: entrar pela torre, chegar à corda, percorrer o corredor dos bancos até o altar, entrar na sacristia e chegar ao livro, sair. Sem subir nos bancos nem atravessar paredes.
- Vista de cima confere com a página 16; Console sem erros novos; poucas fotos finais com a câmera do jogo (chegada pelo largo, nave, sacristia, noite).
- Medidores lidos antes e depois; página privada com resumo e pendências. Sem push e sem merge na main antes da sua avaliação.

## Fora do escopo
- Subir na torre e tocar o sino de verdade (interação ou som); a corda fica como objeto marcado.
- A boca do túnel antiga ao lado da ruína: espera sua resposta.
