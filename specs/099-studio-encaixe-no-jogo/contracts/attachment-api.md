# Contrato local do documento de encaixe

O contrato R1 continua na mesma origem e raiz local.

- `GET /api/manifest` lista as mãos exportadas e os caminhos do rig.
- `GET /api/document` devolve definição e `ETag` atuais.
- `PUT /api/document` valida personagem, geração, prop, mão, transformação e IDs. Atualização existente exige `If-Match`; criação exige `If-None-Match: *`. Conflito responde `409` sem substituir o documento.
- O corpo persiste `bone.semanticId` e `bone.nodePath` juntos. A mão selecionada e o TRS são tratados como um único encaixe.
- Resposta de sucesso só ocorre depois da persistência atômica. Erros identificam o campo ou referência inválida.

O cliente programático autorizado usa as mesmas operações do viewer. A API não aceita caminhos de saída fornecidos pelo cliente.
