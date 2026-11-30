# Freyja Studio Proof

Viewer local descartável para comparar um rig e um prop com um manifesto gerado pelo Unity Editor. Depende do exportador e de um manifesto válido para exibir a amostra.

## Executar

Na pasta Tools/FreyjaStudioProof, executar npm install uma vez e depois npm start. Abrir http://127.0.0.1:8009. O servidor escuta apenas em loopback. Para escolher outra porta, definir a variável PORT.

### Amostras R4

O seletor de atividade separa os documentos de `collect_water` e `fish`. A água conserva `data/attachment.json` e `previews/manifest.json`. A pesca usa `data/attachment-fish.json` e a entrada `fish` de `previews/catalog.json`, que aponta para seu manifesto imutável. Para fixtures locais, cada entrada contém `id`, `manifestPath` e `documentPath`. O serviço aceita `?sample=fish` nas rotas de manifesto, documento, aplicação Unity e captura. Sem seletor, as rotas mantêm a amostra de água.

Cada geração da pesca publica os GUIDs e `localFileId` dos assets no manifesto. `compatibleGenerations` lista apenas gerações anteriores que mantêm a identidade do personagem, do clipe, da vara, do rig e dos caminhos das mãos. Ao abrir um documento compatível, o editor migra o rascunho para a geração nova; ao salvar, a nova geração é persistida. Gerações incompatíveis continuam sinalizadas como obsoletas. O exportador escreve os dados da geração antes de trocar o catálogo com rename atômico, preservando a última publicação válida se uma exportação falhar.

Colocar o manifesto e os arquivos GLB em previews/. Esse diretório e data/ são locais e ignorados pelo Git.

## Manifesto mínimo

Arquivo previews/manifest.json:

```json
{
  "schemaVersion": 1,
  "generationId": "exemplo-geracao",
  "exporter": { "name": "UnityGLTF", "version": "release fixada" },
  "character": {
    "id": "ivo",
    "name": "Ivo",
    "sourceAsset": { "guid": "00000000000000000000000000000000", "localFileId": "1" },
    "previewPath": "ivo.glb",
    "rigSignature": "hash ou impressão do rig"
  },
  "clips": [
    {
      "id": "water-collect",
      "name": "Coleta",
      "sourceAsset": { "guid": "00000000000000000000000000000000", "localFileId": "2" },
      "exportedName": "Water_Collect",
      "durationSeconds": 1,
      "loop": false,
      "rootMotion": false
    }
  ],
  "bones": [
    { "id": "right-hand", "name": "Mão direita", "semanticId": "RightHand", "nodePath": "Ivo/Hips/Spine/RightHand" },
    { "id": "left-hand", "name": "Mão esquerda", "semanticId": "LeftHand", "nodePath": "Ivo/Hips/Spine/LeftHand" }
  ],
  "props": [
    {
      "id": "bucket",
      "name": "Balde",
      "sourceAsset": { "guid": "00000000000000000000000000000000", "localFileId": "3" },
      "previewPath": "bucket.glb",
      "localScale": [0.01, 0.01, 0.01]
    }
  ]
}
```

Os caminhos de osso e clips precisam corresponder à hierarquia e animações reais do GLB. O viewer reporta osso ausente ou clip sem animação correspondente.

## Coordenadas da anexação

O documento persistido conserva a posição XYZ, quaternion XYZW e escala no referencial Unity, local ao osso. Para esta geração UnityGLTF 2.25.1, a comparação com o relatório Unity confirmou o mapeamento de base por reflexão em X: posição Unity↔GLB `(-x, y, z)` e quaternion `(x, -y, -z, w)`; a escala permanece igual. O mesmo mapeamento é aplicado ao prop ao parentear no rig e ao converter medidas GLB de volta para Unity. `saveDocument` continua gravando os valores Unity; o aplicador Unity usa os valores persistidos diretamente. Esse mapeamento está evidenciado para esta geração, sem generalizá-lo a outros exportadores.

Essa reflexão também é aplicada ao transform de anexação, não só ao comparador. Depois do ajuste, o balde aparece na mão em Fishing01 no início e perto do pico (~0,664 s). Em PickUp_Table, o scrub agora atualiza a pose animada; no pico (~0,247 s) o balde aparece junto à mão pela vista lateral, enquanto a vista frontal o oculta parcialmente pelo corpo. A comparação numérica descrita abaixo usa o candidato visual atual de escala 0,015; ele também foi aplicado à instância descartável do Unity. A adequação da pega ainda requer landmarks identificados e capturas pareadas.

O aplicador salva dez renders locais em `previews/captures/`, um por clip/instante do relatório, com o personagem e o balde em uma câmera isolada da cena do jogo. As capturas usam material neutro temporário porque o prefab de origem não tem material atribuído. Para deixar os dois clips visíveis no Editor, execute `unity command script run --file "$PWD/Tools/FreyjaStudioProof/ShowVisualPreview.cs" --entry Freyja.StudioProof.Editor.ShowVisualPreview.Run --caller plugin --skill freyja-unity-edit --project-path "$PWD/Freyja"`. Isso abre uma cena aditiva sem salvar; `ShowVisualPreview.Close` descarta somente essa cena temporária e volta à cena salva aberta.

## Persistência

O serviço local lê e grava um documento em data/attachment.json. `bone.semanticId` aceita `RightHand` ou `LeftHand`, mas `semanticId` e `nodePath` precisam existir juntos no manifesto da geração atual. A mão escolhida e o TRS formam um único encaixe; o viewer reparenta o mesmo prop para atualizar a prévia. Updates usam If-Match e gravações concorrentes são serializadas para que apenas uma revisão possa vencer. Uma criação usa If-None-Match: *. IDs Unity permanecem strings para preservar 64 bits. O servidor valida vetores e normaliza quaternion. Posição, rotação e escala são editáveis para ajustes locais; escala deve permanecer positiva. Ele grava somente o documento local. O aplicador Unity aplica o documento somente à instância descartável em PreviewScene.

No visualizador, os botões **Mover**, **Girar** e **Tamanho** alternam o TransformControls em espaço local. Eles ficam na barra acima da prévia, fora do painel de configuração que rola. A barra continua acessível em janela estreita. Arrastar sincroniza os campos numéricos e mantém o TRS Unity por meio da conversão de base usada pelo GLB. Durante o arraste, a animação pausa e os controles de órbita e scrub ficam suspensos; ao soltar, o estado anterior é restaurado. Escala permanece positiva e a opção de manter proporções fica na mesma barra.

### Pastas e pivot

Na Biblioteca do projeto, use **Selecionar pasta…** separadamente para animações e props. O Unity Editor precisa estar aberto neste projeto e fora de Play Mode; ele abre o seletor nativo e aceita somente pastas sob `Assets/`. A escolha atual fica visível, é salva pela identidade da pasta e atualiza o catálogo do Studio. Cancelar conserva a pasta anterior. Se aparecer o pedido de autorização, use a credencial local configurada no serviço. A comunicação temporária passa por `Freyja/Library/FreyjaStudioBridge/`; o container não monta a árvore do Unity.

Selecionar uma pasta não exporta todos os assets. A biblioteca informa quais itens estão preparados; para preparar itens novos de modo seletivo, abra **Freyja > Studio Proof > Export sample**, marque somente os recursos desejados e use **Preparar recursos selecionados**. Atualize a biblioteca no Studio depois.

Na barra de modos da prévia, **Ajustar pivot** permite mover o ponto de giro/escala do prop. O mesh permanece no mesmo lugar durante o reposicionamento do pivot; posições, rotações e escalas seguintes usam o ponto novo. O valor é guardado no documento do encaixe, e documentos antigos sem pivot são tratados como zero. O asset fonte não é modificado. `localPosition` continua representando a posição efetiva que o Unity aplica.

Os testes de conversão de TRS e contrato HTTP rodam com `npm test`. Os testes HTTP criam uma raiz temporária com manifesto e GLBs de fixture e removem esses arquivos ao terminar; `data/attachment.json` e as prévias do projeto não são alterados.

### Candidato de calibração visual

A revisão visual salvou um candidato local na revisão `99b7ab8b-691d-4eaa-a860-1b643331bbcc`, sem tocar em prefab, cena ou fonte: posição `(0, -0.0007, 0)`, Euler `(-90, 0, 0)` e escala uniforme `(0.015, 0.015, 0.015)` — 1,5× do baseline `(0.01, 0.01, 0.01)`. Depois de salvar e reabrir, a UI mostrou os mesmos valores. No browser, o balde ficou visível em Fishing01 no início e perto do pico (`0.668 s`), e em PickUp_Table no pico (`0.248 s`) em vista lateral. A vista frontal de PickUp o oculta parcialmente pelo corpo. O candidato foi aplicado e medido numa `PreviewScene` descartável do Unity; não foram alterados cena persistente nem assets-fonte.

## Comparação Unity ↔ Three

Com o relatório Unity em `previews/attachment-report.json` e a geração correspondente carregada, use **Comparar amostras**. A página reavalia os dois clips nos dez tempos exatos do relatório, calcula transformações relativas à raiz do personagem e converte a reflexão do eixo X para o referencial Unity. Ela restaura clip, instante e estado de reprodução e grava somente em `data/browser-comparison.json`, pela rota local fixa `/api/browser-comparison`. O servidor exige loopback, geração correspondente e os dez pares clip/instante esperados.

O relatório guarda os deltas de posição, rotação e escala da mão e do prop, pontos AABB, o mapeamento de coordenadas e os TRS usados. Tolerâncias de referência: 5 mm, 1 grau e 1% de escala relativa. A primeira tentativa comparativa tinha erro de base em X e Z; a reflexão em X, aplicada ao transform do prop e às medidas, eliminou a diferença sistemática. A comparação de `data/browser-comparison.json` usa o candidato atual: posição `(0, -0.0007, 0)`, Euler `(-90, 0, 0)` e escala `(0.015, 0.015, 0.015)`. Ela contém os mesmos dez pares clip/instante e a mesma geração do relatório Unity regenerado via CLI. A comparação browser foi salva às `2026-11-29T00:02:42Z`; o relatório Unity foi regenerado às `2026-11-29T00:13:23Z`, sem reexecutar a UI após essa regeneração. Os dez tempos, a geração e os valores de referência coincidem; os TRS coincidem dentro da precisão de serialização, com diferença máxima de rotação `1,22 × 10⁻⁸`. Máximos: mão 1,816 mm/0,2973°, prop 1,671 mm/0,2973°, escala relativa 0,0001602% e AABB 2,495 mm. Os maiores deltas residuais são em amostras de `Armature|PickUp_Table`; a causa exata da interpolação residual ainda não foi isolada. Isso confirma comparação numérica dos transforms amostrados, não equivalência visual integral nem adequação da pega.

## Limites da evidência atual

- A comparação numérica browser↔Unity do candidato 0,015 ficou dentro das tolerâncias nesta geração; o arquivo de comparação precisa ser regenerado depois dos renders Unity para manter o mesmo carimbo de relatório. Os dez tempos, a geração e os valores de referência coincidem, e os TRS coincidem dentro da precisão de serialização. Isso demonstra correspondência numérica das transformações amostradas, não equivalência visual completa nem capturas de browser pareadas para todos os dez instantes.
- Os dois pontos do balde são centros da AABB, não landmarks identificados na alça. A comparação não aprova CS-02.
- Há dez renders Unity isolados em `previews/captures/`, além da captura da Scene View; falta salvar capturas do browser com o mesmo enquadramento para cada um dos dez instantes.
- Na inspeção visual depois da conversão X, o balde aparece em Fishing01 no início e no pico (~0,664 s). Em `PickUp_Table` no pico (~0,247 s), aparece junto à mão em vista lateral e fica parcialmente oculto em vista frontal. O candidato visual 0,015 foi aplicado ao clone Unity na `PreviewScene` e está coberto pela comparação numérica de dez amostras; faltam capturas pareadas.
- Os picos foram verificados visualmente no navegador local. Não foi enviado conteúdo de pesca a um serviço externo de análise.

## Relatório de aplicação Unity

O relatório separa localPositionDeltaFromBaseline (distância entre valores locais, sem unidade efetiva, pois ignora escalas ancestrais) de appliedCharacterSpacePositionDeltaFromBaselineMeters em cada amostra. O segundo mede a distância entre hand.TransformPoint(localPosition) e hand.TransformPoint(baseline.localPosition), removendo a transformação raiz para obter o espaço do personagem. Assim, a escala do osso e dos pais entra no delta efetivo. appliedLocalPositionDeltaFromBaseline mantém o delta local no detalhe por amostra.

O relatório Unity atual foi gerado via `unity command script run` com a revisão local `99b7ab8b-691d-4eaa-a860-1b643331bbcc`: baseline local `(0.01, 0.01, 0.01)`, aplicado `(0.015, 0.015, 0.015)`, escala efetiva no mundo ~`(1.5, 1.5, 1.5)` e dimensões efetivas ~`(0.2229, 0.2125, 0.2976) m`. As dimensões incluem a hierarquia do rig; o mesh bounds isolado não representa o tamanho na mão.

O relatório Unity amostra somente a instância descartável na PreviewScene. A comparação Three usa os mesmos tempos e AABB; a ausência de landmarks da alça, a vista frontal parcialmente ocluída em PickUp_Table e a falta de capturas pareadas mantêm CS-02 sem aprovação.

A execução do item de menu pelo MCP salva o relatório, mas o diálogo final EditorUtility.DisplayDialog gera um Assert no Editor não controlado por pessoa. A compilação continua aprovada; considere esse Assert ao validar Console pela CLI.

O serviço limita o JSON a 64 KB e arquivos de preview à pasta previews/. Não expor a porta em interfaces externas.

## Docker ARM64 · Studio e MCP

Execute os comandos desta seção no diretório `Tools/FreyjaStudioProof`. O Compose cria imagens para `linux/arm64`: Node 22.16.0, dependências Node de `package-lock.json` e Chromium Debian 156.0.8078.114. O Studio publica a porta somente em `127.0.0.1`; o adaptador MCP usa `studio:8009` em uma rede Docker interna e não publica portas. O Chromium headless usa SwiftShader para WebGL; uma captura sem WebGL disponível retorna erro explícito.

Crie um arquivo local de credencial com acesso restrito; ele é ignorado pelo Git:

```sh
(umask 077; printf 'STUDIO_AGENT_TOKEN=%s\nSTUDIO_HOST_PORT=18009\n' "$(openssl rand -hex 32)" > .env.studio)
docker compose --env-file .env.studio up -d --build studio
```

Abra `http://127.0.0.1:18009/`. Se a porta 18009 também estiver ocupada, troque `STUDIO_HOST_PORT` no `.env.studio` por outra porta loopback e recrie o serviço. A porta entre contêineres permanece 8009.

O serviço monta `previews/` em leitura, `previews/captures/` e `Freyja/Assets/_Project/Studio/Attachments/` em escrita, e `data/` em leitura para o heartbeat do Unity. Se o arquivo ainda não existir, o serviço inicia e informa que o Unity está sem confirmação. Relatórios temporários ficam em `/studio-data` (tmpfs) e desaparecem quando o contêiner é removido. A árvore Unity não é montada.

Configure o cliente MCP com o Compose; `-q` evita mensagens de status no stdout do protocolo stdio:

O servidor já está registrado para este projeto em `.codex/config.toml`. O Codex inicia `mcp` sob demanda por stdio, lendo a credencial do `.env.studio`; por isso, entre as chamadas, só o serviço Studio fica em execução. Para outro cliente, use:

```toml
[mcp_servers.freyja_studio]
command = "docker"
args = ["compose", "--env-file", "/caminho/absoluto/Tools/FreyjaStudioProof/.env.studio", "-f", "/caminho/absoluto/Tools/FreyjaStudioProof/compose.yaml", "run", "-q", "--rm", "-T", "mcp"]
tool_timeout_sec = 45
```

O cliente MCP e o serviço leem a mesma credencial do `.env.studio`. Para encerrar, execute `docker compose --env-file .env.studio down`. As definições e capturas persistem nos diretórios do projeto; o estado temporário em tmpfs não.

## R5 · Autoria pelo Codex via MCP

Execute `npm ci` nesta pasta. O serviço usa Chrome instalado para as capturas. Para outro executável Chromium, defina `STUDIO_CHROME_PATH`. Se o Chrome sem janela não disponibilizar WebGL, repita com `STUDIO_CAPTURE_VISIBLE=1`.

Use uma credencial aleatória e compartilhe-a apenas entre o serviço e a sessão local do cliente. Exemplo para uma sessão de terminal que inicia ambos:

```sh
export STUDIO_AGENT_TOKEN="$(openssl rand -hex 32)"
export PORT=8033
export STUDIO_URL="http://127.0.0.1:$PORT"
npm start &
codex
```

Para preservar os documentos do projeto durante uma prova, defina `STUDIO_WORKSPACE` no serviço apontando para um diretório existente com uma cópia das gerações em `previews/`. O serviço cria seus dados nessa raiz. Use um serviço por raiz.

Configure o servidor local no cliente. O exemplo usa o ambiente herdado pelo Codex CLI. Em outro cliente, configure as mesmas duas variáveis no ambiente do adaptador pelo mecanismo de segredos desse cliente.

```toml
[mcp_servers.freyja_studio]
command = "node"
args = ["/caminho/absoluto/Tools/FreyjaStudioProof/mcp-server.mjs"]
env_vars = ["STUDIO_AGENT_TOKEN", "STUDIO_URL"]
tool_timeout_sec = 45
```

Exemplo de pedido para uma amostra autorizada:

> Inspecione a amostra de coleta, crie um encaixe do balde em Ivo na mão direita e capture o detalhe da pega no meio do clipe. Abra a imagem que voltou pelo MCP, descreva a posição da alça em relação à mão e corrija o desvio que observar. Salve com a ETag mais recente e capture de novo com os mesmos parâmetros. Informe o ID e a revisão.

No Studio, clique em **Conectar autoria local** e informe a credencial do serviço. Em seguida, selecione a atividade e o ID em **Encaixe**. A lista atualiza ao focar o seletor. Revise a pega, salve sua alteração e escolha **Exportar revisão para Unity**. No Unity, selecione o binding de Ivo e use **Freyja → Studio Proof → Apply exported attachment to selected Ivo**. Abra o JSON exportado, confira o diff e confirme o destino e a revisão.

- **Serviço indisponível ou acesso recusado.** Confira a porta, `STUDIO_URL` e a credencial nos dois processos.
- **Conflito de revisão ou geração.** Releia o documento e confirme os dados publicados antes de tentar gravar ou exportar outra vez.
- **WebGL ou captura indisponível.** Confira Chrome, geração exportada e compatibilidade do clipe. Use 640 × 480 na primeira tentativa. Inspecione o PNG retornado pelo cliente antes de avaliar a pega.
- **Ferramenta pede aprovação.** Autorize a chamada no cliente para a sessão de autoria. Em uma validação não interativa, configure a política do servidor confiável para a sessão isolada.

## Action Foundation · API v1

A API local de ações usa a mesma credencial do Studio. `POST /api/actions` cria uma definição de um clip, `GET /api/actions/{id}` lê, `PUT /api/actions/{id}` exige `If-Match` com o ETag da leitura, `POST /api/actions/validate` valida sem gravar e `GET /api/actions/{id}/export?revision=<revisão>` exporta somente a revisão atual. Exemplos, limites, erros e identidade estão em [`specs/106-action-foundation/contracts/action-api.md`](../../specs/106-action-foundation/contracts/action-api.md).

A ação referencia clip e rig de uma geração de fontes preparada no Studio; abrir ou salvar um nome não resolve referência quebrada. Publique a animação compatível no catálogo antes de criar ou exportar. O documento de ação é salvo em `Freyja/Assets/_Project/Studio/Actions/Definitions/`, ou em `STUDIO_ACTIONS_ROOT` se configurado; em modo de teste com `STUDIO_WORKSPACE`, a raiz padrão é `data/actions` dentro dele. Docker monta uma pasta dedicada para ações; inicie uma única instância escritora por raiz. `If-Match` evita perda entre clientes do serviço; edição simultânea por outro processo não é coordenada.

Um retorno 412 significa que outra revisão venceu: releia a ação, compare e reaplique a alteração desejada. Erro de geração ou clip exige preparar o catálogo novamente e confirmar identidade/compatibilidade antes de criar nova definição; a API não remapeia silenciosamente. Props e eventos fora do contrato são rejeitados. Documentos `schemaVersion: 2` aceitam de 1 a 3 segmentos (v1 continua com exatamente um).

No Unity, **Freyja → Studio Proof → Import action** solicita o JSON exportado e o destino `.asset` sob `Assets/_Project/`; confira o diff e confirme. Uma revisão já aplicada é idempotente; mudanças locais são sinalizadas antes da substituição. A referência ao clip original é resolvida no Editor e serializada no asset para uso no jogo. Para uma receita de teste, a operação `play_animation` usa `studio:<id-da-ação>`; o asset correspondente deve estar na lista `Studio Actions` do `NpcUnityActivityPorts` do NPC. O scheduler mantém a autoridade de início e cancelamento, e ações legadas continuam usando seus IDs habituais. Esta integração requer validação no ambiente Unity da entrega 106; veja o relatório antes de considerá-la pronta para produção.

## Sequência de ações · API v2

`schemaVersion: 2` permite uma sequência de 1 a 3 segmentos, na ordem do documento, com IDs únicos, mesmo rig e mesma geração do catálogo. A ordem entra na revisão SHA-256 e no ETag; as rotas `/api/actions` são as mesmas da v1, e `PUT` continua exigindo `If-Match` (412 em conflito, sem sobrescrever). Na página, adicione, remova e mova segmentos; reproduza, pause e busque pela duração acumulada. Na fronteira exata ativa-se o segmento seguinte em zero, e o fim seleciona o último clip.

No Unity, **Import action** importa todos os clips por referência direta e é idempotente por revisão. Em runtime, `NpcAnimatorBindings` troca os segmentos dentro de uma única operação por NPC. Cancelamento, falha de troca ou desativação liberam o grafo e restauram o root motion.
