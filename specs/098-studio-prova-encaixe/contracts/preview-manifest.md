# Contrato do manifesto

O exportador escreve o manifesto junto com uma geração completa de GLBs. Campos obrigatórios: schemaVersion, generationId, exporter.name/version, origem do personagem (GUID/localFileId), rigSignature, clips, bones e caminho/hash dos previews.

GUID e localFileId são strings decimais. Cada clip associa o subasset de origem ao nome ou índice do GLB desta geração, duração, loop e root motion. Cada bone associa a semântica e caminho Unity ao nó GLB confirmado.

Hash incorreto, geração incompatível, osso não resolvido ou referência ausente impede criar um documento válido. A ferramenta não aceita caminhos absolutos providos pelo navegador.
