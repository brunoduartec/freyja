# Contrato local · Catálogo e segundo encaixe

## Catálogo e seleção

- `GET /api/catalog` devolve as entradas `collect_water` e `fish`, com rótulos, compatibilidade, disponibilidade e diagnósticos. O índice ativo nasce em `Tools/FreyjaStudioProof/previews/catalog.json`. As novas gerações têm caminhos de preview imutáveis sob `previews/generations/`.
- `GET /api/manifest?sample=fish` devolve o manifesto da amostra, com a validação de integridade da R3 aplicada apenas aos GLBs correspondentes. A amostra de água usa `sample=collect_water`. A ausência do seletor mantém o sentido de balde para clientes da R3. Sem índice novo, a instalação existente ainda pode abrir a prova anterior.
- O serviço resolve chaves explícitas conforme a tabela. Uma chave desconhecida gera erro. Os clientes nunca escolhem um caminho de arquivo para gravar ou aplicar.

| Amostra | Documento | Destino |
|---|---|---|
| `collect_water` | `data/attachment.json` · `ivo-water-bucket-proof` | `world_ivo/collect_water` |
| `fish` | `data/attachment-fish.json` · `ivo-fishing-rod` | `world_ivo/fish` |

## Revisão, atualização e captura

- `GET` e `PUT /api/document?sample=<id>` preservam ETags e as condições de gravação da R3. O id do corpo deve corresponder à seleção. Uma leitura com referências obsoletas inclui a revisão existente e o diagnóstico. Clientes anteriores sem seletor mantêm a semântica de resposta da R3. Gravação e captura exigem a geração atual e referências válidas.
- O editor reabre o conteúdo antes de revalidar uma geração nova. Quando a geração troca com identidades compatíveis, o autor confirma a atualização antes de salvar. Quando uma identidade muda realmente, pede remapeamento. Os valores antigos ficam recuperáveis em ambos os casos.
- `POST /api/captures?sample=<id>` usa os parâmetros e limites da R3 e relê somente o documento selecionado para origem salva. Uma seleção trocada invalida resultados assíncronos pendentes da UI. Capturas existentes continuam legíveis por id autorizado.
- Exportar escreve e valida os arquivos novos antes de substituir o índice ativo. Falha de I/O ou integridade conserva a publicação anterior e aparece no relatório de exportação. Quando a seleção tem um asset faltante ou incompatível confirmado, o índice pode sinalizar a amostra indisponível com diagnóstico. Uma amostra válida retém sua geração se ficou fora daquela exportação.

## Aplicação no Unity

- O autor escolhe amostra e destino, vê o diff e confirma. O Editor valida `Ilha_Principal`, NPC único, identidade do prefab, rig, mão, prop, revisão e atividade do mapeamento. Reconfere o destino após o diff para rejeitar alteração concorrente.
- O mesmo registro de Undo cobre a ativação, os campos do prop e os metadados de revisão e hash. Reaplicar a mesma revisão e estado é sem efeito. Um rollback restaura apenas a atividade alvo. Quando o override de pesca está ativo, uma referência de prefab inválida gera diagnóstico.
- `GET /api/unity-application?sample=<id>` verifica o heartbeat e o hash da atividade selecionada. O monitor guarda uma observação por atividade. Cena, NPC, atividade, GlobalObjectId e identidade do documento precisam coincidir. Mantém o prazo de 5 segundos e os motivos de indisponibilidade da R3.
