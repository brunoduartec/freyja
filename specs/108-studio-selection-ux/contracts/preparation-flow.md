# Contrato: descoberta, preparação e saída por categoria

## Fontes e destinos

- Cada categoria configurada tem uma pasta de origem e uma pasta de saída dentro de `Assets`.
- Categorias selecionáveis: animações e props de gameplay. Templates de ambiente, materiais e texturas têm categorias separadas e não são fontes de props de mão.
- O serviço web mostra os caminhos devolvidos no catálogo; ele não recebe paths absolutos de saída do browser e o container não monta a árvore de `Assets`.
- Os previews GLB e o `source-catalog.json` consumido pelo viewer permanecem no cache de `Tools/FreyjaStudioProof/previews/`.
- Unity grava dois catálogos de saída separados, um de animações e um de props, na pasta configurada. Cada catálogo contém apenas itens da categoria e referências à geração de preview.

## Serviço local — browser para servidor

- Criar pedido autenticado com um UUID e até oito `{ id, type }`, onde `id` é GUID/localFileId Unity e `type` é `animation` ou `prop`.
- Não aceitar nome ou caminho como identidade de asset.
- Bloquear pedidos concorrentes sobre o bridge compartilhado e limitar sua validade.

## Bridge — servidor para Unity Editor

- Request JSON atômico em `Freyja/Library/FreyjaStudioBridge/`, com IDs explícitos; Unity resolve assets pelas pastas configuradas.
- Unity valida modo do Editor, formato, identidade e categoria; prepara somente os itens pedidos.
- Cada item tem resultado `ready` ou `failed`; resultado parcial mantém os itens válidos e a saída anterior íntegra.
- Publicar catálogos da categoria atomicamente; falha não remove a última saída válida.

## Atualização da página

- Mostrar status, nome, caminho de origem e destino de saída de cada categoria.
- Após preparação terminal, recarregar o catálogo de preview sem reload da página.
- Somente perfil, animação e prop prontos e compatíveis habilitam a prévia.
