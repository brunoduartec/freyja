# 239 · Plano das etapas 2 a 5

*A pintura aprovada já existe em `output/Paredes239/Piloto/`. Falta levá-la às paredes do jogo sem mexer em colisor, cena ou lista de recorte.*

## Técnica

- **Menu `Freyja/Paredes`**, em `Editor/Paredes239/PintarParedes.cs`. Lê `<Casa>.png` e `<Casa>.json`, copia a imagem para `Art/Environment/Paredes239/` e grava as malhas, um material e o prefab. Pode rodar de novo com o mesmo resultado.
- **Uma peça por face e andar.** Hoje cada painel desenha a própria face externa: 32 na Nogueira. Um painel de cada face e andar passa a carregar o reboco inteiro daquele trecho, com a empena junto. Os outros deixam de desenhar a face de fora. São 8 desenhos em vez de 32, sem emenda e sem fresta entre painéis.
- **Nada novo na casa.** Os renderers, os colisores e a parte interna das paredes ficam como estão. O recorte (`BuildingReveal`) e a janela do Nilo (`OccluderWindow`) guardam renderers, por isso continuam valendo sem salvar a cena. Material `Standard`, como a 195.
- **Falhas em relevo.** O reboco fica 1 cm à frente do plano da parede, com um buraco no contorno do JSON e borda na espessura. No fundo do buraco aparece a pedra pintada. Tudo na mesma malha: some junto quando a parede baixa.
- **Textura** 1024 × 256, `Point`, sem compressão, com mipmaps: 1,3 MB por casa.

## Por etapa

- **3 e 4 (casas).** Acrescentar a casa à tabela do menu. Gomes e Seixas têm o térreo de pedra já na pintura. Pires tem um andar.
- **5 (prédios).** O menu separa a face de fora da de dentro, como o `Split()` da 195, e lê `origem`, `eixo`, `base` e `alto` do JSON. Torre e sacristia da Igreja entram como volumes próprios. As paredes de um prédio somem todas juntas, então um painel por face leva também o lado de dentro e os outros ficam sem material. Com só o reboco junto, os draw calls subiam.
- **Depois da 242 na `main`:** rodar `Freyja/Casas/Refazer interiores ocultos` a cada etapa e salvar a cena.

## Riscos

- **Luz à noite.** A Unity usa até quatro luzes por pixel em cada objeto. Os dois andares guardam a caixa da face inteira, para escolherem as mesmas luzes. Sem isso, a parede muda de cor na divisa dos andares. Conferir em cada casa com lampião e janela acesa.
- **Por dentro, em cenas em perspectiva,** um painel por face pode receber outra luz. Na Nogueira, a diferença ficou em até 1,2% dos pixels, sempre fraca. Na parede da esquerda da Batista e na do Raul, à noite, há um degrau de luz entre painéis. No jogo não aparece: com Nilo dentro, as paredes somem, também na câmera em perspectiva da entrega (conferido na casa do Raul).
- **Ao regravar uma malha,** `CopySerialized` não reenvia os vértices à placa de vídeo, e a parede aparece errada até o Editor reabrir. O menu força o reenvio.
- `Tools/PaletaCasas195/Aplicar.cs` desfaz a pintura. Se for preciso rodá-lo, rodar `Freyja/Paredes` depois.
