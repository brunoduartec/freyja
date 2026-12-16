# Validação — 192 (11/12/2026)

- **Peças:** 6 FBX novos em `Art/Environment/CasaNogueira192` (sofá, aparador das contas da venda, cesto de pão, criado-mudo com despertador e estante dos cadernos de pedidos modelados; utensílios de cozinha da biblioteca), `models=6 embeddedMaterials=0`. Prefab `Casa_Nogueira_192` com 178 peças; casca igual à da Casa Batista.
- **Lote:** casa modular ativa no lote "Nogueira" (ocupa 6,15 × 8,27 em lote de 6,6 × 8,8, `cabe: true`); giro 90: fachada para o norte, de frente para o largo. Para o oeste (a frente que o gerador escolhia) a casa ficava costas com costas com a padaria, sem passagem, e o patamar invadia o `largo_praia`. Centro do lote de x 4,0 para 3,6: 1,1 m entre a casa e a padaria.
- **Menu:** `Freyja/Casa Nogueira 192` troca entre a L1 e a casa nova.
- **A pé (Play Mode, CharacterController do jogador, `Tools/CasaNogueira192/andar192.cs`):** frente, sala, aparador, pia, fogão, cesto de pão, sofá, pé da escada, sobe (2,64), circulação, quarto de Rita (mesa, cadernos, porta do armário), quarto do casal (despertador, guarda-roupa, pés da cama), desce, sai e contorna a casa (incluindo o lado da padaria): PASSOU. Como nas casas anteriores, o armário de cima só se vê da porta (vão de 0,6 m livre) e o vão da escada barra.
- **Console:** sem erros do jogo; avisos de pacote (UnityGLTF) já existentes e `clock_regressed` causado pelas trocas de hora das fotos.
- **Fotos** (câmera do jogo, ScreenCapture em Play Mode): `evidencias/fachada.jpg`, `sala.jpg`, `contas-da-venda.jpg`, `cozinha.jpg`, `quarto-casal.jpg`, `quarto-rita.jpg`, `noite.jpg`, `planta-terreo.jpg`, `planta-superior.jpg`.
- **Inventário:** 155 itens, 132 em uso (novos: sofá, aparador das contas, cesto de pão, criado com despertador, estante dos cadernos de pedidos; agora em uso: utensílios de cozinha). CSV, pranchas e https://claude.ai/artifact/LHX3ahducGXUcToNNrGaM4
- **Desvios da planta:** fachada para o norte (lote girado); guarda-roupa é o armário alto do Salão alargado 25%; mesa de Rita com a cadeira na ponta (como na Casa Batista); utensílios de cozinha na mesa de 3.
- **Pendências:** avaliação do Bruno antes de merge/push.
- **Página privada:** https://claude.ai/artifact/S9wLWEeWgL5PWh8rk5mHtn
