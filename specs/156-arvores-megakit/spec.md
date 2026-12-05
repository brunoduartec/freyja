# Spec 156 — Árvores do Stylized Nature MegaKit

**Data** 2026-12-05
**Estado** Aprovada em 2026-12-05

## Cenários e aceite

### P1 — Comparar as novas árvores na crista noroeste

Como jogador, quero ver árvores com copas distintas que combinem com a ilha costeira e com o visual pixelado do Freyja. Comparar dois modelos candidatos do MegaKit com as árvores atuais, nos mesmos pontos, com a câmera do jogador de perto e de longe. Escolher as variantes pela leitura das copas, pela integração com a paleta e pela vista do mar.

### P2 — Percorrer a ilha após a troca

Como jogador, quero continuar usando os mesmos caminhos e pontos de interação. Em Play Mode, percorrer os trechos afetados e verificar a passagem junto aos troncos, a visibilidade dos marcos e o comportamento das copas em movimento.

### Casos de borda

- Em terreno inclinado, a base deve tocar o solo e a copa deve manter folga sobre o caminho.
- Se uma variante piscar durante a caminhada ou encobrir um marco, ajustar o enquadramento pela escala ou rotação, ou escolher outra variante do pacote.
- Se a edição gratuita não fornecer modelos adequados, registrar os candidatos e a edição necessária para decisão de compra.

## Requisitos

- **FR-01** Inventariar as árvores ativas em `Ilha_Principal`. Usar como ponto de partida os registros de `Nature_Pine`, `Tree_Pine` e `Tree_Cypress` da spec 088. Confirmar ocorrências e dependências na cena atual.
- **FR-02** Usar árvores do [Stylized Nature MegaKit](https://quaternius.com/packs/stylizednaturemegakit.html), publicado sob CC0. Começar pelos modelos disponíveis na edição gratuita. O projeto usa Built-in e a edição Source oferece uma integração Unity em URP. A avaliação deve usar modelos e materiais compatíveis com o projeto atual.
- **FR-03** Trocar as árvores cênicas selecionadas após a comparação piloto. Usar a posição e a quantidade atuais como referência. Ajustar escala, rotação e encaixe quando a copa ou o tronco pedir. Preservar a função das colisões e interações existentes.
- **FR-04** Adequar folhagem e casca à paleta costeira e preservar a leitura pixelada na câmera do jogador. A entrega cobre árvores cênicas da ilha principal. Vegetação baixa, terreno e árvores com função narrativa ou interativa própria ficam fora do escopo.

## Critérios de sucesso

- **CS-01** Registrar pelo menos duas variantes do MegaKit e o motivo da seleção, com comparativos antes/depois de perto e de longe na crista noroeste.
- **CS-02** Registrar o destino de cada árvore inventariada. Cada árvore selecionada para troca tem uma substituta com tronco apoiado no terreno.
- **CS-03** Entregar um percurso em Play Mode pelos trechos alterados, com caminhos transitáveis, marcos e pistas visíveis e copas legíveis em movimento.

## Premissas

A troca começa com uma amostra na crista noroeste. A seleção final de variantes depende do conteúdo disponível e da comparação visual. Referências de projeto em `GDD.md`, `specs/088-vegetacao-densa/validacao.md` e `specs/136-visual-retro/spec.md`.
