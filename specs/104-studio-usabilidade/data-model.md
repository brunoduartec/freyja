# Dados e estados

- **Configuração de fontes:** referência persistente às pastas de animações e props, identidade Unity e último caminho conhecido. Pastas removidas geram diagnóstico e podem ser reselecionadas.
- **Catálogo:** geração, entradas com GUID/localFileId em texto, nome, caminho, tipo, compatibilidade, status de preparação, motivo e hash. Prévia publicada usa somente ativos concluídos e catálogo atualizado atomicamente.
- **Definição:** UUID, versão, revisão opaca, personagem, atividade/destino, identidade da animação e do prop, mão e caminho validado no rig, posição, quaternion normalizado e escala positiva, mais referência inicial. Um JSON e `.meta` por definição.
- **Rascunho:** cópia editável com identidade, revisão base, seleção, instante e transformação. Sujo após qualquer alteração persistente, inclusive clip e prop. Restauração indica origem e pede reconciliação se a revisão mudou.
- **Aplicação:** destino resolvido, revisão, estado aplicado, assinatura da configuração e confirmação do Editor. Se houver diferença local, destino indisponível ou revisão divergente, indicar estado e exigir resolução explícita. Uma atividade não altera o vínculo da outra.
