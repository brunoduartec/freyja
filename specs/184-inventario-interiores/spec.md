# 184 — Inventário dos itens de interior

Pedido do Bruno: um documento com todos os itens de interior (móveis, objetos e peças estruturais internas), para avaliar e recriar alguns no Tripo.

## Fontes
- `montagem.json` de cada construção modular (B2 158, cais 171, armazém 172, Marçal 173, Gomes 176, Venda 177, Salão 178, Ruína 179, Igreja 180 pela branch `180-igreja`, Padaria 181, Túnel 183 pela branch `183-tunel-ilhota`). Os `pecas.md` das specs 172–183 resumem os mesmos dados. As specs 143–171 não têm `pecas.md`.
- Interiores Tripo (147): consulta compacta no Unity aos `*_Tripo_Interior.prefab`. Só têm a casca interna (piso, forro, parede e janela internas).
- Biblioteca do Blender (`Source/Blender/Interiores152/BibliotecaInterioresFreyja.blend`): coleções `Interior | …`.

## Regras
- Uma linha por item. Peças tiradas da mesma coleção da biblioteca e exportadas para várias pastas contam como um item, com todos os arquivos listados.
- Fora: casca externa (fachada, telhado, janelas, portas, embasamento, venezianas, empenas) e o píer.
- Medidas: L × P × A da peça inteira, sem a escala da montagem; Unity (bounds) ou Blender (itens fora do projeto Unity).

## Entrega
- `inventario-interiores.csv`: 121 itens. 57 vêm da biblioteca, 44 foram modelados nas specs, 16 são do kit B2 e 4 do Tripo. 31 ainda não são usados em nenhuma construção.
- `pranchas/`: uma prancha de miniaturas por categoria, numerada na ordem do CSV dentro da categoria.
- Página privada: https://claude.ai/artifact/LHX3ahducGXUcToNNrGaM4
