# Pesquisa — Sequência simples de ações

## Observações do repositório

- `Tools/FreyjaStudioProof/server.mjs:682–714` calcula revisão canônica e valida a ActionDefinition v1 com exatamente um segmento; a validação de catálogo consulta apenas `segments[0]`. `server.mjs:745–795` oferece criar/validar, ler/exportar e atualizar com `If-Match`; a atualização também confere apenas o ID do segmento único. A implementação não deve expandir silenciosamente a semântica de v1.
- `Tools/FreyjaStudioProof/index.html:39–75` já tem viewport, player, timeline e controles de seleção de fonte. `app.js:189–231` carrega o catálogo existente (`GET /api/source-catalog`) e exibe clips disponíveis. `preview-scene.js:155–210` mantém um `AnimationMixer`, um clip ativo e seek dentro da duração desse clip. A página é HTML/CSS e JavaScript ES modules, com Three.js instalado; não usa React nem uma UI de timeline múltipla.
- `Freyja/Assets/_Project/Studio/Actions/StudioAction.cs:6–18` serializa uma referência e metadados de um clip. `StudioProofActionImporter.cs` exige exatamente um segmento e grava `segments[0]`. `NpcAnimatorBindings.cs:70–132` controla um único `AnimationClipPlayable` por operação, incluindo ownership, duração, root motion e cleanup. `NpcUnityActivityPorts.cs:319–340` inicia a ação dentro de uma operação de agenda já existente.
- A 106 usa IDs/revisões por conteúdo, ETag condicional, resolução Unity GUID/local file ID no Editor e referência direta serializada para Player. Esses contratos e o limite de uma instância escritora por raiz devem continuar consistentes.
- O catálogo isolado registrado no relatório da 106 contém somente um clip pronto não-loop (`Armature|PickUp_Table`). A raiz de catálogo ativa não tinha esse clip publicado. Portanto a disponibilidade de três clips compatíveis ainda é uma dependência não verificada e gate da 107; não há evidência suficiente para prometer que já existe uma amostra completa.

## Decisões de design

### Versão do contrato

**Decisão**: Introduzir ActionDefinition v2 para listas de um a três segmentos e continuar aceitando ActionDefinition v1, restrita a um segmento.

**Justificativa**: v1 e seus clientes receberam explicitamente a regra de cardinalidade 1. Alterar essa regra sem mudar a versão poderia fazer ferramentas antigas rejeitarem ou ignorarem segmentos adicionais. Uma versão explícita preserva documentos, revisões e importações existentes. A página passa a criar v2; leitura, exportação e importação mantêm compatibilidade v1.

**Alternativa considerada**: permitir até três itens mantendo `schemaVersion: 1`. Rejeitada porque altera um contrato já publicado e as revisões existentes poderiam adquirir nova semântica sem migração visível.

### Página e autoria

**Decisão**: Ampliar a página existente com uma lista ordenável por botões de teclado, ações de inserir/remover, duração acumulada, controles de playback/seek e indicação do segmento atual. As alterações passam pela API local já usada para autoria. Manter a lista utilizável com foco visível e rótulos acessíveis.

**Justificativa**: a página já compartilha catálogo, viewport e player. Usá-la atende ao pedido de editar no próprio Freyja Studio sem criar outro frontend, depender de drag-and-drop ou duplicar regras de validação.

**Alternativas consideradas**: um editor React novo ou uma timeline drag-and-drop. Ambas adicionariam dependências e um segundo modelo de autoria; drag-and-drop permanece adiável, não contado como aceito.

### Playback e seek no navegador

**Decisão**: Mapear o relógio absoluto da sequência para um único segmento ativo e tempo local. Usar os GLBs/itens autorizados pelo catálogo da mesma geração e o rig compatível. Em fronteira exata, selecionar o próximo segmento em `t=0`; em `t= duração total`, manter o último no final. No seek, reconstruir diretamente esse estado, inclusive quando voltar.

**Justificativa**: a `PreviewScene` atual só seleciona e busca um clip por vez. Um mapeamento puro de tempo evita depender do histórico de frames, torna a busca determinística e permite testar cortes no Node antes do WebGL.

**Alternativas consideradas**: somar `deltaTime` ao longo de vários mixers ou simular todos os clips desde o início em cada seek. A primeira acumula deriva; a segunda desperdiça trabalho e depende de fps. O adaptador visual pode trocar a ação do mixer na fronteira ou atualizar a ação ativa após resolver o GLB da sequência, conforme a prova com os três clips selecionados.

### Unity e compatibilidade de assets

**Decisão**: Manter uma única execução/ownership por NPC e um único ciclo de cleanup. A projeção v2 contém até três segmentos ordenados, cada qual com ID estável, duração e referência direta ao `AnimationClip`; v1 continua expondo seu clip legado como sequência de um item. Importação valida a lista inteira antes de salvar. O runtime controla o segmento atual dentro da mesma operação e não cria um item de scheduler por clip.

**Justificativa**: 106 já define ownership e cleanup por ação. Reaproveitar essa fronteira evita que troca de clip libere reserva ou termine uma rotina entre segmentos. A lista é pequena e limitada a três fontes.

**Alternativas consideradas**: criar uma ação/scheduler independente por segmento ou gerar asset/Animator Controller por sequência. Ambas introduziriam transições de agenda e assets derivados sem necessidade para cortes secos.

**Migração**: preservar a leitura de assets Unity serializados pelo modelo v1. A importação v1 produz ou mantém uma única referência equivalente; a importação v2 grava a lista nova. Adotar fallback explícito para assets legados até que uma revisão v2 seja importada, sem quebrar o acesso ao clip anterior.

### Persistência e validação

- Toda gravação e exportação valida os três segmentos, geração, identidade do clip, duração e compatibilidade com o mesmo rig.
- IDs de segmento são únicos dentro da ação e acompanham o segmento ao reordená-lo. Repetir uma fonte pode ser uma escolha válida apenas com segmento/ID próprio; não reusar a identidade de outro segmento.
- A ordem do array, os IDs e todas as referências entram no conteúdo assinado da revisão. Reordenação exige revisão nova; conflito preserva o rascunho.
- Continua uma instância escritora por raiz, com as condições documentadas em `specs/106-action-foundation/contracts/action-api.md`; esta feature não promete locking contra escritores externos não cooperantes.

## Verificação do gate de entrada — 2026-11-30

- A verificação inicial encontrou o Editor inacessível e o catálogo sem pasta de animações. Após o Editor voltar a responder, selecionei a pasta `Assets/ThirdParty/Quaternius/Universal Animation Library` em `Freyja/ProjectSettings/FreyjaStudioFolders.json` e preparei três clips usando o `StudioProofExporter.PublishSources` existente. O pipeline já usado para preparar itens individuais foi preservado; não alterei FBX, prefab, cena ou pipeline de exportação.
- Geração publicada: `940f2594c01d4e5984a5ea4070ad6a1d`. Os três itens no catálogo estão `ready`, têm duração confirmada pelo Unity, `loop=false` e rig signature comum `33bbd75698a97580ee67350c67ace831b961aa982280979ee2e41993d41e3b48`:
  - `Armature|PickUp_Table`: GUID `5e220a3c389264677988ae10c5482184`, local file ID `2857599376137209812`, 0.8333334 s.
  - `Armature|Interact`: GUID `5e220a3c389264677988ae10c5482184`, local file ID `-2328835098782832033`, 2.0 s.
  - `Armature|Punch_Jab`: GUID `5e220a3c389264677988ae10c5482184`, local file ID `-7321412271681594418`, 0.8666667 s.
- `UAL1_Standard.fbx` é importado como Humanoid (`animationType: 3`); o README e `License.txt` declaram CC0 1.0. Os três subclips compartilham o mesmo FBX/rig e todos foram resolvidos por `AssetDatabase` como `AnimationClip` com os mesmos GUIDs e local file IDs do catálogo.
- O Unity MCP `validate_attachment` retornou `status=200, valid=true` para cada clip na geração atual, com o prop de prova preparado. A rota de manifesto de fonte monta personagem, clip, osso e prop da mesma entrada. `PreviewScene.loadAssets` mantém uma única propriedade `character`, remove e descarta o modelo anterior quando a origem muda e cria um mixer para o modelo corrente; `selectClip` escolhe a animação desse modelo. Assim, as fontes podem ser referenciadas sucessivamente pela prévia atual sem personagem simultâneo duplicado nem nova exportação.
- **Resultado:** T001, T002 e T003 concluídas. O Editor respondeu em 6000.3.25f1; `Ilha_Principal` estava aberta, ativa e limpa. A preparação usou cenas Preview temporárias que são fechadas pelo exportador.

## Riscos a fechar antes da implementação

1. Publicar e comprovar três clips prontos, não-loop e compatíveis com o mesmo rig. O catálogo de prova 106 não satisfaz sozinho esse gate.
2. Confirmar que os GLBs publicados para esses clips podem ser revistos sobre a mesma representação de personagem sem reexportar a árvore Unity nem duplicar rig/skeleton por segmento. Se não puder, parar e revisar o desenho antes de implementar.
3. Garantir que assets v1 já importados continuam executáveis, mesmo quando não têm a nova lista serializada.
4. Testar fronteiras de tempo e cancelamento sob frames com `deltaTime` maior que a duração restante de um segmento, para não pular nem duplicar o próximo clip.

## Fora da decisão

Trim, speed variável, crossfade, loop, eventos, props, fases, drag-and-drop, nova framework de UI, novo processo/API, timeline de keyframes, múltiplos NPCs simultâneos e política generalizada de saída segura permanecem fora desta vertical.
