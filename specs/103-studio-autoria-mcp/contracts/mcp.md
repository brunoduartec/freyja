# Contrato proposto · MCP local

| Operação | Entrada | Resultado |
|---|---|---|
| `search_catalog` | Consulta curta e filtro opcional de amostra | Amostras disponíveis e IDs estáveis de rig, clips e props. |
| `inspect_sample` | Amostra | Geração, clips, mãos e compatibilidade. |
| `get_attachment` | ID | Definição salva e ETag. |
| `validate_attachment` | Amostra, geração, IDs de clip e prop, mão e TRS opcional | Validação comum em memória e diagnósticos por campo. |
| `create_attachment` | Mesmos campos de validação | ID novo, revisão e ETag. |
| `update_attachment` | ID, ETag, mão e/ou TRS | Revisão nova ou conflito com revisão e ETag atuais. |
| `export_attachment` | ID e revisão | Snapshot de importação daquela revisão. Recusa revisão obsoleta. |
| `capture_attachment` | ID e revisão salva ou amostra e rascunho com seleção e TRS. Em ambos, geração, clip de captura, segundos, preset e dimensões | Imagem PNG e metadados da captura. |

O serviço gera IDs, caminhos e nomes de artefato. Entradas não recebem URL, caminho de saída ou comando. O adaptador valida tipos e tamanho; o serviço valida autorização, referências e revisão. Código estável acompanha diagnósticos de entrada inválida, item ausente, acesso recusado, revisão ou geração obsoleta e renderização indisponível. Anotar operações com resultado e identidade, sem registrar credenciais ou PNG.

Na captura salva, conferir revisão e geração antes de renderizar e novamente antes de publicar. Em caso de mudança, descartar o resultado e informar o conflito. Aceitar apenas presets existentes e preservar os limites de 2 megapixels e 8 MiB do serviço. Limitar simultaneidade e tempo por captura.
