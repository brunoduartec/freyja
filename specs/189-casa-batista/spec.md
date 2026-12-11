# Spec 189 — Casa Batista modular na ilha v3

**Branch:** `189-casa-batista` (a partir de `188-praia-palmeiras`) · **Data:** 10/12/2026 · **Status:** entregue, aguardando avaliação

## Pedido
Bruno (10/12), depois da Casa Neves e da praia: "siga para a proxima construção". Pelo coordenador: Batista e Costa, perto da horta, começando por uma delas. Comecei pela Batista.

## Planta (design/plantas/casa-batista)
- Base 5,4 × 7,2, dois pisos, grade de 0,9 m. Ivo, Helena, Luana e o bebê.
- Térreo: sala de costura (máquina de pedal, manequim, cesto de tecidos, ferramentas de Ivo, **roupas para conserto**) e cozinha (fogão, pia, mesa de 4) num salão; lavabo fechado, sem interior; escada ao longo do fundo.
- Superior: quarto do casal (cama de casal, **berço**, **mesinha de Helena**, guarda-roupa), quarto de Luana (cama, estante, mesa), circulação à direita, armário. Em negrito, objetos de missão ou pista.

## Requisitos
1. Prefab `Casa_Batista_189` montado por `Tools/CasaBatista189` com peças do kit, da biblioteca e de construções anteriores; só o que falta é exportado ou modelado; nenhum material novo.
2. Lote "Batista" com a casa modular ativa, troca pelo menu `Freyja/Casa Batista 189` com a A3, três janelas acesas à noite.
3. Colisão em paredes, pisos, escada e móveis; vão da escada fechado; percurso a pé sem bloqueio; inventário atualizado.

## Divergências da planta
- **Lote:** de 6 × 7 para 8,8 × 7,4 (x) e 1 m para oeste (x −31); giro 0: fachada para o leste, de frente para o caminho (a frente que o gerador escolhe).
- **Janelas laterais de cima** em 1,8 (esquerda e direita) e 4,95 (esquerda), como na planta, em painéis deslocados entre meios-painéis.
- **Circulação de cima:** parede em x 4,3–4,4 e 0,8 m livres; porta do casal em x 4,8 (na planta, 4,95 encostava na parede externa).
- **Guarda-roupa** (armário alto do Salão) em y 2,37–3,33 (planta 1,9–3,4): não cobre a janela de 1,8.
- **Quarto de Luana:** estante baixa encurtada (y 3,74–4,87) e cama com a cabeceira em x 1,15, para a passagem de 0,6 m até o armário; cadeira na ponta da mesa.
- **Lavabo:** fechado; folha da porta encostada na parede, sem vão.

## Fora do escopo
Interações com o berço, a mesinha e as roupas; diálogos e agendas dos Batista; o morro do lado de fora do lote, na frente da fachada; a Casa Costa.
