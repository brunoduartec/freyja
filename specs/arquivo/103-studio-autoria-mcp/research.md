# Decisões técnicas da R5

| Decisão | Evidência e alternativa |
|---|---|
| MCP local por stdio | O `codex mcp add --help` instalado oferece lançamento por comando. A conexão e a imagem no cliente de referência serão provadas em T001. HTTP para MCP adicionaria outra interface de rede sem necessidade demonstrada. |
| Documentos registrados por UUID | O serviço atual resolve um arquivo fixo por amostra. Novos UUIDs, limitados às amostras publicadas e guardados em raiz dedicada, permitem múltiplas definições sem reaproveitar o slot legado. A fila atual já garante escrita condicional e será mantida inicialmente. |
| Mesmo núcleo de renderização | A R3 já gera PNG e metadados com `PreviewScene.capture`. Extrair só a preparação comum da pose e rodar uma página local dedicada em Chromium isolado. A execução com navegador visível é alternativa se a execução sem janela falhar com WebGL. |
| Imagem retornada ao cliente | Começar com conteúdo MCP de tipo imagem, mais metadados. Um artefato local é alternativa apenas se o cliente conseguir abrir a imagem pelo fluxo escolhido e isso ficar evidenciado. |
| Exportação por revisão | O importador atual resolve caminhos por amostra. A solução proposta acrescenta entrada explícita para um JSON exportado, mantendo validação, diff e aplicação existentes. Copiar por cima do documento legado criaria ambiguidade e risco de perda. |
| Permissões no serviço | O serviço atual usa loopback, mas serve arquivos por rota estática ampla. Limitar recursos servidos e validar host/origem, credencial de agente e caminhos reais. A camada MCP transporta operações tipadas; o serviço continua sendo o único responsável por escrita e validação. |
