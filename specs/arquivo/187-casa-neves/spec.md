# Spec 187 — Casa Neves (A1) modular com interior na ilha v3

**Branch** `187-casa-neves` (a partir de `186-casa-moura`) · **Data** 10/12/2026 · **Estado** pedida pelo Bruno pelo chat do projeto (mesmo processo das casas Gomes, Faria e Moura), implementada e aguardando avaliação.

Fonte: planta `design/plantas/svg/casa-neves.svg` (biblioteca do projeto, 08/12/2026). Metros, x largura, y profundidade, fachada em y = 0. Mesmo fluxo das specs 176 a 186 (kit B2, biblioteca, `pecas.md`, troca por menu, luzes da noite).

## Contexto
- GDD v0.7.2: na A1 moram **Elisa** (68, faz conservas e abastece a venda), **Mauro** (43, mantém as hortas da encosta) e **Duda** (14). Joaquim (72) vive na ilhota; a planta guarda a "cadeira de Joaquim" na mesa da cozinha.
- Na v3 o lote "Neves" fica em (−21; 31), ao norte, junto de Batista e Costa e a oeste da horta (−10; 38), com a rota_fundos passando a leste. Hoje ali está a `A1_Tripo_Interior`.

## Planta
- **Base** 5,4 × 7,2, dois pisos, escada interna ao fundo (x 0,9–4,5, y 6,3–7,2) subindo para +x, lavabo fechado (x 4,5–5,4, y 5,4–7,2, porta 0,8 em x 4,95), como na Casa Faria.
- **Térreo** (salão único): sala (zona) e cozinha de conservas (zona). Entrada na fachada em x 2,7; porta para a horta na parede esquerda em y 4,95. Janelas: fachada 0,9 e 4,5; esquerda 2,7; direita 2,7.
  - Móveis: prateleiras de potes e rádio (parede esquerda, y 0,4–2,5), mesa de 4 com a cadeira de Joaquim, botas e enxadas, bancada, pia, fogão com tachos (parede direita), caixotes de legumes (fachada).
- **Superior:** quarto de Elisa (x 0–2,7, y 0–3,6), quarto de Duda (x 2,7–5,4, y 0–3,6), circulação (y 3,6–4,5 e x 4,5–5,4 até o fundo), quarto de Mauro (x 0–4,5, y 4,5–6,3), armário (x 0–0,9, y 6,3–7,2), vão da escada. Janelas: fachada 0,9 e 4,5; esquerda 1,8 e 5,4; direita 1,8.
  - Móveis: cama de casal, chinelos e **caixa de sementes** (Elisa); cama, livros e **lata escondida** (Duda); cama e almanaque (Mauro). Caixa de sementes e lata são objetos de missão ou pista.

## Requisitos
1. Prefab `Casa_Neves_187` montado por `Tools/CasaNeves187` com peças do kit B2, da biblioteca e de construções anteriores; só o que falta é exportado ou modelado; nenhum material novo.
2. Lote "Neves" com a casa modular ativa, troca pelo menu `Freyja/Casa Neves 187` com a A1 e três janelas acesas à noite.
3. Colisão em paredes, pisos, escada e móveis; vãos internos abertos; o piso de cima só pela escada, com o vão fechado por paredes.
4. Percurso a pé no Play Mode por todos os cômodos, sem bloqueio; inventário de interiores atualizado.

## Divergências da planta
- **Orientação no lote:** giro −90. A fachada fica para o norte (lado da horta) e a porta da horta, na parede esquerda, para o leste, de frente para a rota_fundos e a horta. Com giro 0 a porta da horta ficaria de costas para ela.
- **Porta da horta:** em y 4,5 (planta 4,95), no meio do painel de 1,8 m do kit. A folha abre com a dobradiça do lado da fachada; do lado do fundo fechava a passagem até a escada.
- **Botas e enxadas:** descem 0,4 m (y 5,1–5,9) para liberar o pé da escada.
- **Janelas do superior:** esquerda 1,8 → 2,7 e direita 1,8 → 2,7 (1,8 cai na junta dos painéis). A janela do quarto de Mauro fica em 5,4, como na planta, num painel deslocado entre dois meios-painéis (6,3 e 4,5 cairiam sobre as paredes do armário e da circulação).
- **Porta do quarto de Elisa:** em x 0,65 (planta 1,35); na planta a cama de casal fica diante do vão. **Porta de Mauro:** em x 2,5 (planta 2,25), para não encostar na cama.
- **Circulação de cima:** 0,9 m livres; a parede dos quartos da frente fica em y 3,5–3,6 e a de Mauro em y 4,5–4,6.
- **Móveis junto às paredes externas:** recuados 0,1 m (paredes do kit de 0,2 m). Cama de Duda encostada na fachada e na parede direita.
- **Lote:** de 6,0 × 7,0 para 7,4 × 8,8 m (casa de lado, beirais e dois degraus) e 1 m para oeste (x −22), para sobrar 1,9 m entre a casa e o muro do terraço da horta.
- **Escada:** 0,7 m de largura (planta 0,9); com 0,9 m o lance atravessava a parede do fundo e riscava a fachada de trás. Faria e Moura usam o mesmo lance: conferir.

## Fora do escopo
Interações com a caixa de sementes e a lata, diálogos e agendas dos Neves; casas Batista e Costa; ajustes de terreno fora do lote.
