# Spec 186 — Casa Moura (L4) da Cecília, modular, na ilha v3

**Branch** `186-casa-moura` (a partir de `185-casa-faria`) · **Data** 10/12/2026 · **Estado** pedida pelo Bruno ("Dê uma casa pra ela, e ajuste a casa dos farias", 10/12/2026), implementada e aguardando avaliação.

Fonte: `plantas-freyja.pdf`, página 12, com os dados repassados na conversa do projeto. Metros, x largura, y profundidade, fachada em y = 0. Mesmo fluxo das specs 176 a 185 (kit B2, biblioteca, `pecas.md`, troca por menu, luzes da noite).

## Contexto
- Cânone v0.7.2 (`docs/canon/decisoes-v0.7.2.md`): Cecília Moura (59) volta a morar sozinha na L4, que na v3 é o lote "Moura (Cecília)". Ela coordena as reuniões do vilarejo, os avisos do largo e as escalas dos mutirões.
- O lote estava só com o bloco provisório do gerador. A ideia da casa abandonada nesse lote (09/12) foi superada.

## Planta (página 12)
- Base 5,4 × 5,4, dois pisos, escada interna ao fundo (x 0,9–4,5, y 4,5–5,4), subindo para +x.
- **Térreo:** escritório de avisos (zona, x 0–4,5, y 0–2,4), cozinha (zona, y 2,4–4,5), lavabo fechado (x 4,5–5,4, y 3,6–5,4, porta 0,8 em x 4,95). Entrada em x 2,7 (0,98). Móveis: escrivaninha, quadro de escalas na parede esquerda, avisos, estante de atas, mesa, pia, fogão.
- **Superior:** quarto (x 0–2,7, y 0–4,5), arquivo pessoal (x 2,7–5,4, y 0–3,6), armário (x 0–0,9, y 4,5–5,4), circulação (x 2,7–5,4, y 3,6–4,5). Móveis: cama, poltrona, guarda-roupa, caixas de atas, caixas.
- Janelas 0,9: fachada 0,9 e 4,5; esquerda 2,7; direita 1,8 (nos dois pisos).

## Requisitos
1. Prefab `Casa_Moura_186` montado por `Tools/CasaMoura186` com peças do kit B2, da biblioteca e de construções anteriores; só o que falta é exportado ou modelado.
2. O escritório conta a função da Cecília: quadro de escalas dos mutirões, mural e mesa de avisos, estante e caixas de atas.
3. Lote "Moura (Cecília)" com a casa modular ativa, menu de troca com o bloco provisório e três janelas acesas à noite.
4. Percurso a pé no Play Mode por todos os cômodos; inventário de interiores atualizado.

## Divergências da planta
- **Janela da direita em y 1,8:** cai na junta dos painéis de 1,8 m; foi para y 2,7, no meio do painel (nos dois pisos).
- **Pia:** subiu 0,6 m (y 1,8–2,8). Na posição da planta (y 2,4–3,4) sobravam 0,2 m até a parede do lavabo e não se chegava à porta dele.
- **Circulação de cima:** tem 0,9 m na planta; com as paredes de 0,1 m sobrariam 0,7, pouco para passar. A parede do arquivo ficou em y 3,5–3,6 (do lado do arquivo) e a do vão em y 4,4–4,5, deixando 0,8 m. Diante da circulação, o vão da escada tem só um guarda-corpo de 1 m.
- **Porta do quarto:** centrada em y 4,0 (planta 4,05), para caber entre as duas paredes.
- **Guarda-roupa:** na planta fica solto no meio do quarto (x 1,2–1,7); encostei na parede do arquivo (x 2,1–2,6, y 2,3–3,6).
- **Móveis junto às paredes externas:** recuados 0,1 m porque as paredes do kit têm 0,2 m.
- **Armário de 0,9 × 0,9 (porta 0,7):** só se vê da porta, como na Casa Faria.
- **Lote:** alargado de 6,0 para 6,6 m (beirais e empenas ocupam 6,47 m).

## Fora do escopo
Interações, diálogos e agenda da Cecília; ajustes de terreno fora do lote; a casa abandonada (sem lote definido).
