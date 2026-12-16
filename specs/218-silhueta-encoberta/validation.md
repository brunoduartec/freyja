# Validação 218 (16/12/2026)

Play Mode, `Ilha_Principal`, câmera real, 1.496 pontos ao ar livre em quatro rotações.

- **Casos da spec**: silhueta em 179 de 182 e janela em nenhum. Os três restantes são troncos de árvore, fora do escopo.
- **Regra das casas**: nenhuma silhueta em pontos sem relevo ou muro na frente, nem com o corpo à vista.
- **Caminhadas**: 40 travessias, sem saltos, piscadas ou janela e silhueta juntas além da transição. Caminhada por teclado em `capturas/caminhada.mp4`.
- **Rotação**: oficina e vertente nos quatro ângulos, no máximo uma mudança por giro.
- **Conversa** com Nuno encoberto, às 10h e às 22h: as duas silhuetas aparecem e somem em 0,2 s. `capturas/conversa-dia-noite.jpg`.
- **Interiores e mina**: nenhuma silhueta em 36 poses dentro de casas e seis no túnel.
- **Regressão da 216**: 3.349 casos, 131 com menos de 75% do corpo à vista (128 antes). Sem relevo ou muro na frente, 51 (53 antes).
- **Custo**: até 0,1 ms por quadro na mediana, janela de 879×442.
- **Editor**: compilação limpa. 11 de 328 testes falham, o mesmo total da `main` antes da 216; a lista exibida é a mesma.

Corrigido na validação: silhueta e janela ficavam juntas ao passar de casa para barranco, e objetos soltos do galpão impediam a janela de abrir.

Limites:

- Copas de árvores e coqueiros não têm colisor e ainda escondem o personagem: 99 a 156 pontos por ângulo, com menos de 40% do corpo à vista.
- Com o barranco só até a cintura, a silhueta não aparece. Cabeça e peito ficam à vista, e as linhas da 208 ainda vazam pelo terreno.
- Não testados: build, controle físico e telas maiores.
