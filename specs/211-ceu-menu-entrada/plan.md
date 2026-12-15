# Plano — 211 Céu vivo e menu de entrada

## Céu (RF-001 a RF-004)
- Reescrever `FreyjaCoastalSky.shader`, mantendo nome, GUID e material. Degradê de três cores, lado quente e lado frio, névoa baixa, nuvens por união de círculos com três tons, fiapos por ruído, sol, lua e estrelas. Tudo calculado no shader, sem texturas.
- Cada camada de nuvens dá voltas inteiras, para não haver emenda nem salto na deriva.
- `CoastalDayNight`: cor intermediária nova e cores de céu revisadas nas quatro paletas. Cor do sol, ambiente, rotação e intensidade da luz ficam como estão.

## Menu (RF-005 a RF-008)
- `IslandInterfacePanels`: hora de prévia perto das 7h, câmera reenquadrada com deriva senoidal lenta, abertura com esmaecimento e opções com seleção única (mouse, setas e Enter).
- `IslandUiArt.SideShade` recebe intensidade; o título usa faixa mais estreita e leve. A pausa mantém a sombra atual.

## Riscos
- O filtro de tom do preset Rue Valley altera as cores: calibrar pela captura final, não pelo material.
- Custo do shader em tela cheia: descartar camadas fora da faixa de altura e medir antes e depois.
- Estrelas cintilarem com o filtro de pixels: tamanho mínimo próximo de um pixel.
