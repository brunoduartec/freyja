# Relatório de implementação — biblioteca, organização e aplicação no jogo

## Entrega anterior — seleção da biblioteca

- A Biblioteca agora apresenta o fluxo personagem/perfil, animação e prop, com pastas e caminhos visíveis, contagem, estados vazios e candidatos agrupados por categoria.
- O perfil identifica a origem Unity e o rig preparado. A lista mostra somente clips prontos compatíveis com o perfil; a prévia exige perfil, clip e prop prontos.
- Itens novos ou com falha podem ser marcados na página e preparados seletivamente pelo Unity. O servidor aceita até oito identidades GUID/localFileId por pedido autenticado e usa somente o bridge; o container não ganha acesso a `Assets`.
- O Unity valida Edit Mode, categoria, pasta configurada e identidade. Falhas individuais mantêm previews anteriores válidos; props não podem ser descobertos a partir da raiz genérica `Assets`, e personagens humanoides identificáveis não aparecem como props.
- O bridge serializa a criação de requisições entre abas/clientes do mesmo processo e remove respostas antigas antes de publicar uma requisição nova. Assets removidos ou fora da categoria falham individualmente, sem invalidar os outros itens do lote.
- A página mostra resultado parcial/falha, atualiza o catálogo sem reload, explica a credencial local e retoma a solicitação pendente depois da conexão. A troca da combinação continua pedindo resolução de rascunho sujo.
- Atualizei instruções, limites e orientações de recuperação em `Tools/FreyjaStudioProof/README.md`.

## Evidências da entrega anterior

- `npm test` em `Tools/FreyjaStudioProof/`: **24/24 passaram**, incluindo autenticação, payload `items`, rejeição da raiz `Assets` e conflito entre pedidos de preparação simultâneos.
- `node --check` em `app.js` e `server.mjs`: passou.
- Checagem de correspondência dos seletores DOM em `app.js` com `index.html`: **82 IDs**, nenhum ausente.
- `git diff --check`: passou.
- Revisão independente confirmou o contrato `items`, a resolução parcial por asset, a serialização de pedidos no processo Node e o teste concorrente (um `202`, um `409`). Não encontrou novo defeito nessas correções.
- A branch foi atualizada por fast-forward para `origin/main` (commit `2b7c029`) antes de continuar a implementação. Os arquivos de especificação já estavam versionados nesse commit; artefatos restantes de design foram preservados.
- Na entrega anterior de seleção, `Freyja/ProjectSettings/FreyjaStudioFolders.json` e a cena principal não foram editados.

## Aceite ainda pendente

- Unity CLI listou o Editor 6000.3.25f1 (PID 40103) como `unreachable`; a tentativa pelo conector Unity expirou em 60 s. Não foi possível recompilar os scripts nem inspecionar o Console após as mudanças C#.
- A trava do bridge coordena pedidos entre abas/clientes atendidos por um único processo Node, conforme o serviço local atual; múltiplas instâncias Node apontando para a mesma pasta de bridge não são coordenadas.
- O fluxo real do Quickstart com diálogo de pasta, preparação no Editor, uso dos recursos na prévia e preservação de rascunho ainda depende de um Editor Unity conectado em Edit Mode.
- A sessão de teste não tinha cinco participantes não familiarizados disponíveis. Não afirmo que o critério 5/5 de teste sem ajuda foi satisfeito.

## Próximo passo de validação

Com o Editor acessível, recompilar e inspecionar o Console. Depois executar o fluxo principal e os casos de pasta ampla, cancelamento, incompatibilidade, erro/timeout e regressão das amostras de água e pesca. Registrar separadamente resultados e dúvidas dos cinco participantes antes de fechar T019 e T020.


## Atualização — salvar/aplicar e taxonomia de assets

- Preservei as alterações locais que já existiam na branch antes desta implementação e usei-as como baseline.
- O Studio agora persiste uma revisão antes de solicitar sua aplicação. O bridge aceita somente ID de documento, revisão, amostra, escolha de resolução e hash do conflito; Unity relê a definição salva, exige a cena principal limpa em Edit Mode, resolve o binding único de world_ivo, aplica por Undo e confirma depois de salvar.
- O conflito apresenta ações para manter Unity ou substituir com a revisão salva. Na substituição, o Editor compara novamente o hash atual. Repetição da mesma revisão retorna already-applied; timeout ou falha preserva o documento.
- A taxonomia migrou 30 grupos próprios para Characters, Animations, Props/Gameplay, Environment e Shared/Materials. O prefab-fonte de Ivo também está junto do asset de personagem. Fornecedores não foram movidos. Paths literais ativos em scripts, ferramentas e fontes Blender foram atualizados.
- Conferi 360 GUIDs de arquivos e pastas migrados: 0 divergentes. O inventário origem/destino está em asset-migration-inventory.tsv. FreyjaStudioFolders.json agora usa Props/Gameplay e destinos separados em Studio/Prepared/Animations e Studio/Prepared/Props; a origem de animações existente foi preservada.
- O exporter grava animations.json e props.json por categoria, atomicamente, mantendo GLBs e source-catalog.json no cache privado de preview.
- A biblioteca exclui recursos em pastas de ambiente, personagem, animação e materiais do catálogo de props, além de exibir caminhos de origem e destino.

### Verificações executadas

- npm test em Tools/FreyjaStudioProof/: 25/25 passaram.
- node --check em server.mjs e app.js: passou.
- git diff --check: passou.
- Unity MCP e CLI identificaram o Editor 6000.3.25f1 como unreachable; unity recompile expirou após 30 s. Não afirmo compilação, inspeção de Console ou teste de aplicação no Editor.
- O aceite com cinco participantes sem experiência continua pendente; não registrei resultados fictícios.
