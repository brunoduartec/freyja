# Contrato de autoria e aplicação

1. **Escolher fontes.** Unity retorna lista paginável ou filtrável de animações e props das pastas autorizadas, cada item com identidade, nome, caminho, compatibilidade e diagnóstico. Clips em arquivos importados são itens independentes. Atualizar revalida identidade e preserva rascunho.
2. **Preparar prévia.** Solicitação identifica personagem e recursos por identidade. Publicação informa geração completa, estado por item e progresso. Falha mantém a última geração válida e informa se o recurso selecionado está disponível.
3. **Editar e salvar.** O cliente envia uma definição válida, destino e revisão anterior. Criação exige inexistência; atualização exige revisão atual. O serviço valida combinações, escreve o JSON na raiz dedicada e retorna identidade, revisão e confirmação de persistência. Conflito devolve revisão atual e preserva rascunho.
4. **Aplicar.** Pedido identifica definição, revisão e destino. Unity resolve assets e vínculo, compara valores, apresenta a prévia, revalida antes de confirmar e aplica com Undo. Retorna aplicado, conflito ou erro com motivo. A confirmação vincula revisão, destino e estado efetivamente gravado.
5. **Recuperar.** Ao reiniciar, o usuário escolhe restaurar ou descartar rascunho com sua revisão base; se houve mudança externa, comparar antes de salvar. Arquivos antigos R5 são lidos e importados por escolha explícita sem apagar a origem.

A interface distingue quando Unity, serviço ou geração está indisponível. Respostas de erro não afirmam sucesso nem apagam a definição salva. A API MCP continua usando a mesma validação e gravação condicional.
