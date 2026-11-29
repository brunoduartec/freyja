# Pesquisa de desenho · Freyja Studio R4

## Nova vara e clip de referência

**Decisão.** Usar o GLB local indicado na spec. Experimentar sua importação com o UnityGLTF já instalado e criar um prefab de pega com raiz própria. Conferir pose do mesh, unidade, pivô, culling e materiais em Built-in. Se o importador não preservar o resultado, preparar uma fonte Blender com exportação para o Unity seguindo `freyja-blender-export`.

**Evidência e motivo.** O cabeçalho e os metadados do GLB mostram glTF 2, uma malha, um material e três imagens JPEG incorporadas para cor, normal e metal/rugosidade. `Freyja/Packages/manifest.json` já declara UnityGLTF 2.25.1. A pasta fonte é ignorada pelo Git. Versionar a cópia importada, o `.meta` e o prefab, ou os derivados necessários se houver conversão. A vara anterior tem pivô na pega. O GLB novo tem origem perto da base da caixa do objeto, então o prefab deve estabelecer o ponto de pega.

**Alternativas.** Conversão para FBX fica como recurso se a importação direta falhar. Reusar o modelo anterior impediria o aceite com o GLB fornecido.

**Condição do clip.** O `SharedResidentProfile.asset` e a receita `fish` identificam `fish_loop` no jogo. A [pesquisa da R1](../098-studio-prova-encaixe/research.md#amostras-e-identidade) registra que a prova de autorização para prévia local ficou pendente. Confirmar uma evidência do uso permitido antes de publicar o clip no Studio. Se faltar confirmação, pode-se avançar no prop e nos contratos com dados de teste autorizados. O aceite da pesca com sua prévia fica aguardando a confirmação ou a aprovação de uma alternativa.

## Geração e identidade

**Decisão.** Acrescentar um índice local de duas amostras e reutilizar o manifesto e o validador de integridade existentes por amostra. Escrever os resultados em diretórios imutáveis por geração e trocar o índice após concluir os exports selecionados. Preservar a entrada e a geração da amostra não selecionada. Identificar assets por GUID e local file ID, e usar nomes e caminhos para exibição.

**Evidência e motivo.** `StudioProofExporter.cs` sobrescreve `ivo.glb`, `bucket.glb` e o manifesto atual. `server.mjs` e o monitor conferem somente o primeiro prop e exigem geração igual à do documento. Uma geração por amostra reaproveita a validação e evita que atualizar a vara invalide o balde. Reabrir uma definição com geração anterior preserva seu conteúdo. Aplicar ou recapturar exige revalidar as referências na geração nova e salvar uma revisão escolhida pelo autor.

**Alternativas.** Um catálogo único com todos os GLBs e um novo formato de integridade exigiria mudar todos os leitores e tratar invalidação parcial no mesmo contrato. Duplicar a ferramenta, um processo por peça, repetiria a interface e o fluxo de captura.

## Documentos e destino

**Decisão.** Usar um mapeamento fixo das duas amostras para seus documentos e destinos. Preservar o caminho, formato e configuração do balde. Criar configuração própria para `fish`, com indicação de ativação incluída no Undo. O fallback genérico só vale enquanto a configuração dedicada nunca foi aplicada ou foi desfeita. Um prefab ausente em configuração dedicada ativa gera erro. Manter rollback, Undo e confirmação por revisão/hash da atividade.

**Evidência e motivo.** A R2 já isolou os campos `collectWaterBucket*` em `NpcUnityActivityPorts`. A pesca usa `activityProp*`, que funciona como fallback para outras atividades sem campo próprio. O importador e o monitor da R3 verificam somente a água. Atividades podem compartilhar o mesmo componente e GlobalObjectId, por isso a chave inclui a atividade e o id do documento.

**Diff inicial.** Ler o estado efetivo da pesca antes de aplicar pela primeira vez. A cena usa mão direita, posição zero, Euler `(90, 0, 0)` e escala `0,01` com a vara anterior. A referência visual adaptada ao novo prefab é o baseline de autoria. O diff e a detecção de alterações locais comparam com o snapshot real do destino, inclusive após a confirmação. O aplicador atual impõe dois clips e um prop. Validar os clips compatíveis de cada amostra e exigir o clip do documento sem manter a cardinalidade fixa.

**Alternativas.** Gravar a nova vara nos campos genéricos afetaria outros destinos. Migrar todas as atividades para um catálogo de bindings aumentaria a superfície serializada e a regressão.

## Prévia e medições

**Decisão.** Manter um renderer e uma instância de cada controle. Reutilizar personagem e mixer apenas quando a chave dos recursos for a mesma. Encerrar ações e liberar geometrias, materiais, texturas e assinaturas pertencentes aos objetos substituídos. Descartar respostas assíncronas atrasadas de uma seleção anterior. Usar contagens ativas e tendência de memória em vez de exigir uma leitura de heap idêntica a cada troca.

**Evidência e motivo.** `PreviewScene.loadAssets` desanexa os controles e remove objetos antigos, mas possui uma única chave combinada e recria o mixer ao trocar o prop. O descarte do renderer existente pertence ao fim da página. A R4 pode medir o ciclo real sem refazer a viewport.

**Alternativas.** Recriar a página para cada troca perde o contexto de autoria. Um cache de todos os modelos torna o custo dependente da biblioteca e é desnecessário para duas amostras.
