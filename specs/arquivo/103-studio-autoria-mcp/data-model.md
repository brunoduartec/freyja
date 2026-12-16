# Dados da R5

- **Amostra publicada.** ID estável, atividade de destino, geração, rig, clips, mãos, props e referências Unity. Reusa o manifesto R4 e as identidades GUID e file ID em strings.
- **Definição.** UUID emitido pelo serviço, amostra, versão do contrato, geração, IDs de rig, prop e clip, mão semântica com caminho verificado, posição, quaternion e escala positiva. O serviço autoriza somente combinações do manifesto.
- **Revisão.** Identificador opaco atribuído em cada gravação com ETag do conteúdo em disco. Fluxo de criação para revisão salva, atualização condicional e conflito quando a base mudou. IDs novos vivem em `data/documents/`; os dois slots legados seguem acessíveis.
- **Captura.** Identificador do artefato, parâmetros de pose e câmera, geração, ID e revisão da definição ou hash de rascunho, dimensões e hash do PNG. Um snapshot salvo é lido da revisão solicitada ou recusado como obsoleto. Rascunhos passam pela mesma validação sem gravação de definição.
- **Exportação.** Snapshot JSON da revisão escolhida no contrato consumido pelo Unity. A confirmação identifica também a atividade e o vínculo efetivamente aplicados.
