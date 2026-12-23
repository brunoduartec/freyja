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
- `inventario-interiores.csv`: 185 itens, dos quais 147 têm uso cadastrado e 38 estão sem uso (16 do túnel 183, trocado pela gruta 235). São 53 da biblioteca, 98 modelados nas specs, 8 do kit B2, 17 do Tripo ou Quaternius e 9 do farol, modelados no Sculta. A cadeira, a caixa aberta, o caixote fechado, a mesa e o grupo de livros foram substituídos na Ilha v3 pela [spec 196](../196-recriar-interiores-tripo/spec.md).
- `pranchas/`: uma prancha de miniaturas por categoria, numerada na ordem do CSV dentro da categoria.
- Página privada: https://claude.ai/artifact/LHX3ahducGXUcToNNrGaM4

## Regra fixa
- Ao terminar cada construção, acrescentar os objetos dela ao inventário (CSV, pranchas e página) antes de reportar. Pedido do Bruno em 10/12/2026.
