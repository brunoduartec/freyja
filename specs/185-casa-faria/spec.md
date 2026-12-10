# Spec 185 — Casa Faria (B3) modular com interior na ilha v3

**Branch** `185-casa-faria` · **Data** 09/12/2026 · **Estado** autorizada pelo Bruno ("Implemente", 09/12/2026, 23h31), implementada e aguardando avaliação.

Fonte: `plantas-freyja.pdf`, página 4 (casa das Faria, B3). Metros, x largura, y profundidade, fachada em y = 0. Mesmo fluxo das specs 176 a 181 (kit B2, biblioteca, `pecas.md`, troca por menu, luzes da noite).

## Observado

- GDD v0.7: na B3 moram **Teresa Faria** (67, empresta livros), a filha **Clara** (36, cozinha refeições por encomenda) e, até 10/12/2026, **Cecília Moura** (59). Pela decisão 1 de `docs/canon/decisoes-v0.7.2.md` (10/12/2026), a Cecília volta para a casa própria no lote Moura; a B3 fica só com Teresa e Clara.
- Na v3 o lote "Faria (Teresa)" tem 6,8 × 7,0 m, em (−17; −1), com patamar fixo na cota 9,75 da rua, ao lado da Venda no largo. Hoje ali está a `B3_Tripo_Interior`.

## Planta (página 4)

- **Base** 5,4 × 7,2, dois pisos.
- **Térreo:** cozinha de encomendas (zona) 0–2,7 × 0–5,4; quarto de Teresa 2,7–5,4 × 0–3,6; despensa fechada 4,5–5,4 × 3,6–5,4; lavabo fechado 4,5–5,4 × 5,4–7,2; escada interna em x 0,9–4,5, y 6,3–7,2, subindo para +x.
  - Portas: entrada (0,9; 0) 0,98; lavabo (4,95; 5,4) 0,8; quarto (2,7; 1,35) 0,8; despensa (4,5; 4,5) 0,7.
  - Janelas 0,9: fachada x 2,7 e 4,5; esquerda y 2,7 e 4,5; direita y 1,8.
  - Móveis: mesa das marmitas (0,9; 1,4; 1,2 × 1,0); fogão grande (0; 3,6; 0,8 × 1,3); panelas (2,25; 2,0; 0,4 × 1,4); bancada de preparo (1,8; 5,65; 2,4 × 0,6); cama (4,4; 1,55; 0,9 × 1,9); poltrona (2,9; 2,6; 0,7 × 0,7); estante de livros (2,85; 0,1; 1,4 × 0,4); xale (3,8; 3,1; 0,5 × 0,4).
- **Superior:** quarto de Clara 0–5,4 × 0–3,6; sótão de livros 0–4,5 × 3,6–6,3; armário 0–0,9 × 6,3–7,2; circulação 4,5–5,4 × 3,6–7,2; vão da escada 0,9–4,5 × 6,3–7,2.
  - Portas: (4,95; 3,6) 0,8; (4,5; 4,95) 0,8; (0,45; 6,3) 0,7.
  - Janelas 0,9: fachada x 0,9 e 4,5; esquerda y 1,8 e 4,95; direita y 1,8.
  - Móveis: cama (0,1; 1,4; 0,9 × 1,9); guarda-roupa (2,0; 3,05; 1,5 × 0,5); escrivaninha (4,1; 0,1; 1,1 × 0,5); caixas de livros (0,2; 3,8; 1,2 × 0,9); estante baixa (1,4; 5,9; 2,0 × 0,35).

## Requisitos

- **RF-001** Kit `B2Modular158`, biblioteca e peças das specs 171 a 181 como estão; registrar em `pecas.md` o que é reutilizado, composto, exportado ou modelado. Modelar só o que faltar. Nenhum material novo.
- **RF-002** Prefab `Casa_Faria_185`, dois pisos, no lote "Faria (Teresa)" da v3; a B3 fica no lote desativada, com troca pelo menu `Freyja/Casa Faria 185`.
- **RF-003** Colisão em paredes, pisos, escada e móveis; portas abertas (vãos livres). O piso superior só se alcança pela escada interna, com o vão protegido por paredes.
- **RF-004** Janelas acesas à noite e luz interna nos cômodos, como nas casas anteriores.

## Divergências (registradas, sem mudar o GDD)

- **Cecília.** A planta não tem lugar para ela porque ela não mora na B3 (decisão de 10/12/2026). O catre proposto no sótão saiu; no lugar dele, o **sótão de livros** ganhou um canto de leitura de Teresa (mesa, cadeira, livros e lanterna) encostado na parede do quarto de Clara.
- **Janela da fachada em x 2,7.** Cai exatamente sobre a parede do quarto de Teresa (x 2,7); fica de fora para a parede não cortar a janela. O quarto mantém a janela da fachada em 4,5 e a lateral.
- **Armário do piso superior.** O vão de 0,7 m e o interior de cerca de 0,7 m não comportam o jogador (0,6 m de diâmetro): o armário se vê da porta, como um armário embutido.
- **Porta da despensa.** Passa de 0,7 para 0,8 m, para o jogador entrar com o estoque seco encostado na parede.
- **Lote.** O lote passa de 7,0 para 9,0 m de fundo, sem mudar o centro, para o degrau da porta ficar dentro do patamar. À esquerda da porta o terreno cai 1,9 m para o largo e o muro de arrimo do gerador continua lá; a chegada é pela grama, a oeste da fachada.
- **Janelas em y 1,8 e 4,95.** O kit centra janelas nos painéis de 1,8 m (0,9 / 2,7 / 4,5); ficam em 0,9 (térreo direita e superior esquerda), 2,7 (superior direita) e 4,5 (superior esquerda), dentro da tolerância de 0,9 m.

## Aceite

- Play Mode a pé: entrar pela porta, contornar a mesa das marmitas, visitar o quarto de Teresa, a despensa e o lavabo, subir a escada, visitar o quarto de Clara e o sótão, olhar o armário pela porta, descer e sair. Sem travar, cair ou atravessar geometria.
- Troca pelo menu restaura a B3. Ilha atual sem mudança. Compilação e Console sem erros novos.
- Poucas fotos com a câmera do jogo (fachada, térreo, piso superior, noite), página privada, medidores. Sem push e sem merge na main antes da avaliação.

## Fora do escopo

- Interação com objetos (livros, marmitas), rotinas das moradoras, interior do lavabo além das paredes e da porta.
