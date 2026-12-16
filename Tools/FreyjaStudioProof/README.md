# Freyja Studio Proof

## Templates de ferramenta (tela principal)

Abra `http://127.0.0.1:18009/` (Docker) ou `http://127.0.0.1:8009/` (`npm start`). A tela tem só template, nome, animação, prop, mão, as alças **Mover/Girar/Tamanho**, **Restaurar** e **Salvar**.

- **Pastas fixas, sem seleção:** props em `Freyja/Assets/_Project/Art/Props/Tools/`, animações em `Freyja/Assets/_Project/Art/Animations/Tools/` (cópias `.anim`; os FBX de terceiros não mudam), modelo de prévia apenas Ivo. Coloque um prop ou clip humanoide nessas pastas e o Unity prepara a prévia sozinho; também existe o menu **Freyja › Studio › Preparar ferramentas para o Studio**.
- **Arquivo:** **Salvar** grava `Freyja/Assets/_Project/Studio/Templates/<Nome>.tooluse` (JSON `kind: freyja.tooluse`). O Unity importa como `ToolUseTemplate`, sem diálogo. Reabra pelo seletor **Template** ou por `/?template=<arquivo>.tooluse`.
- **Unidades:** posição em metros e tamanho com 1 = tamanho real, no referencial do osso da mão. Os ossos Mixamo têm escala ~100 em relação ao personagem; Studio e Unity convertem pela escala medida, então o mesmo arquivo serve para qualquer humanoide.
- **Tamanho máximo (spec 125):** o prop nunca fica maior que o personagem. A conta é a diagonal da caixa do prop × escala ≤ altura do Ivo (1,77 m); na vara, isso dá no máximo cerca de 1,92×. A alça Tamanho trava no limite, o painel Valores mostra o tamanho em cm e em % da altura, e o servidor recusa salvar acima disso. No Unity, `ToolUseTemplate.AttachProp` avisa no Console quando o template é aplicado a um personagem mais baixo e o prop passa da altura dele.
- **Pivô (spec 126):** o botão **Ajustar pivot** move o ponto de giro do prop sem mexer no mesh, como no Encaixe. O pivô é gravado em `localPivot` (metros do próprio prop; ausente = zero). O Unity aplica o mesmo, com um contêiner no osso e o modelo deslocado por −pivô, e a origem bate com a da prévia.
- **No jogo:** adicione `ToolUseTemplatePlayer` ao Animator humanoide e escolha o template; ele prende o prop na mão e toca o clip (Playables).
- **API:** `GET /api/tools`, `GET/POST /api/templates`, `GET/PUT /api/templates/<arquivo>` (`If-Match`). Não exige chave de autoria; o servidor já restringe Host, Origin e Fetch-Site ao loopback.

### Telas e configurações (spec 124)

- **Duas telas, na barra do topo:** **Template** (`/`) e **Ação** (`/avancado#acao`). A tela atual fica marcada, e a barra é a mesma nas duas.
- **⚙ Configurações** (topo, à direita) abre um painel lateral por cima da tela, que fecha no ✕, no Esc ou clicando fora. Ele mostra:
  - **Pastas:** as pastas fixas;
  - **Itens:** o estado de cada animação e prop, com **Preparar pendentes no Unity** quando há algo pendente;
  - **Conexão:** serviço, Unity e chave de autoria;
  - **Avançado:** link **Encaixe no Ivo da cena**.
- A antiga tela **Encaixe do prop** continua em `/avancado#encaixe`. Ela posiciona o prop só para o Ivo e aplica direto na cena principal. `/avancado#biblioteca` abre a Ação com o painel de configurações aberto.
- O servidor manda `Cache-Control: no-cache` nos arquivos da página: depois de atualizar o Studio, basta recarregar.
- **Testes de navegador**, com o Studio rodando:
  - `node ui-workspaces.check.mjs http://127.0.0.1:18009/`: barra, painel e rotas;
  - `node ui-shell.check.mjs http://127.0.0.1:18009/ [pastaDeCapturas]`: conteúdo do painel e capturas;
  - `node ui-sequence-playback.check.mjs http://127.0.0.1:18009/avancado`: sequência da Ação;
  - `ui-save-apply.check.mjs`: veja abaixo.

`ui-save-apply.check.mjs` aplica encaixes de verdade na `Ilha_Principal` pelo Unity, dentro de uma **sessão de teste**: o Unity guarda uma cópia da cena antes e a restaura no fim, e os documentos criados pelo teste são apagados. Ele exige o Editor aberto, fora do Play Mode, só com a cena principal carregada e sem alterações não salvas. Se o teste for interrompido no meio, use **Freyja › Studio › Restaurar cena do teste** (ou **Descartar cópia do teste** para manter a cena como está).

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

## Persistência e aplicação no jogo

Em execução de produção, os documentos versionáveis ficam em Freyja/Assets/_Project/Studio/Attachments/; fixtures locais usam data/. A mão escolhida e o TRS formam um único encaixe. Updates usam If-Match; uma criação usa If-None-Match: *. IDs Unity permanecem strings para preservar 64 bits. O servidor valida vetores e normaliza quaternion.

Salvar encaixe persiste a revisão e, após receber a confirmação dessa gravação, pede sua aplicação ao Unity pelo bridge em Freyja/Library/FreyjaStudioBridge/. O browser envia somente ID de documento, revisão, amostra e escolha de resolução; o Unity relê a definição persistida, confere manifesto, rig e binding único world_ivo, exige Edit Mode, cena principal limpa e aplica por Undo. A página mostra Aplicado só após o Editor salvar e confirmar a mesma revisão e destino.

Se a configuração local divergir, a definição continua salva e a página oferece Manter configuração do Unity ou Substituir pela revisão salva. Ao substituir, o Editor compara novamente o hash apresentado antes da mutação. Falhas, timeout, Play Mode e cena indisponível deixam a revisão salva e mostram diagnóstico; tente salvar novamente após corrigir a causa. Repetir uma revisão já aplicada retorna already-applied sem mutação.

Em execução com STUDIO_WORKSPACE, o serviço usa a raiz isolada data/documents para fixtures e testes.

No visualizador, os botões **Mover**, **Girar** e **Tamanho** alternam o TransformControls em espaço local. Eles ficam na barra acima da prévia, fora do painel de configuração que rola. A barra continua acessível em janela estreita. Arrastar sincroniza os campos numéricos e mantém o TRS Unity por meio da conversão de base usada pelo GLB. Durante o arraste, a animação pausa e os controles de órbita e scrub ficam suspensos; ao soltar, o estado anterior é restaurado. Escala permanece positiva e a opção de manter proporções fica na mesma barra.

### Áreas do Studio (histórico)

> Desde a spec 124, a navegação visível é Template · Ação com o painel ⚙ (ver "Telas e configurações" no topo). As abas abaixo continuam no código de `/avancado`; a Biblioteca não aparece mais (virou o painel) e o Encaixe só abre por `#encaixe`. Os seletores de pasta descritos mais abaixo não têm efeito desde a 120, pois as pastas são fixas.

Até a spec 123, o Studio tinha três abas abaixo do cabeçalho:

- **Biblioteca:** pastas, arquivos encontrados e preparação no Unity. Também traz os atalhos **Encaixar prop nesta combinação** e **Compor ação com este modelo**.
- **Encaixe do prop:** barra Mover/Girar/Tamanho/Pivot, escolha do encaixe e da amostra, ajuste do objeto, salvar/aplicar e captura. As alças de manipulação aparecem só aqui.
- **Ação:** sequência de clips, pré-visualização e salvar ação.

A prévia 3D e a linha do tempo são compartilhadas entre as abas. A aba ativa fica no endereço (`#biblioteca`, `#encaixe`, `#acao`) e é lembrada ao recarregar. Um ponto amarelo na aba indica alteração não salva; trocar de aba não descarta rascunhos. Sair da Ação durante a pré-visualização de uma sequência devolve a prévia ao encaixe.

Os testes de navegador usam `STUDIO_CHROME_PATH` ou o Chrome do sistema.

### Pastas de origem, saídas preparadas e pivot

As pastas de arte do projeto separam personagens em Freyja/Assets/_Project/Art/Characters/, animações próprias em Art/Animations/, props seguráveis em Art/Props/Gameplay/ e templates de ambiente em Art/Environment/Templates/{Walls,Floors,Ceilings}/. O grupo antigo de moradores e o prefab-fonte de Ivo foram movidos com seus .meta; as referências serializadas continuam usando os mesmos GUIDs. Pastas de fornecedor permanecem fora da taxonomia do projeto.

Na Biblioteca, escolha as origens de modelos, animações e props e, separadamente, os destinos de saída (models.json e animations.json vão para a saída de animações; props.json para a de props). O Unity Editor abre o seletor nativo e aceita destinos dentro de Assets/; a raiz Assets é recusada para modelos, props e saídas. Cada linha mostra caminho, contagem e estado próprios; durante a espera, **Cancelar espera** descarta a seleção e uma escolha feita depois no painel do Unity é ignorada. Cancelar ou falhar mantém a pasta anterior. A configuração fica em Freyja/ProjectSettings/FreyjaStudioFolders.json, distinguindo origem e saída. Origens nunca escolhidas recebem os padrões do projeto: modelos em `Assets/_Project/Art/Characters/Residents` (moradores humanoides; quando há prefab feito a partir de um FBX, só o prefab aparece), animações em `Assets/ThirdParty/Quaternius/Universal Animation Library` (clips humanoides; as de pesca ficam em `Assets/Kevin Iglesias/Human Animations/Animations`) e props em `Assets/_Project/Art/Props/Gameplay`. Os defaults são Assets/_Project/Studio/Prepared/Animations/ e Assets/_Project/Studio/Prepared/Props/. Os GLBs e source-catalog.json do viewer seguem no cache Tools/FreyjaStudioProof/previews/; documentos de encaixe continuam em Studio/Attachments/. O container não monta a árvore Unity.

A Biblioteca separa a escolha em modelo (perfil), animação e prop. A origem de modelos lista apenas prefabs/modelos com Animator humanoide e malha com skin; um modelo preparado vira perfil mesmo sem animação. Animações são preparadas com o modelo escolhido em **Perfil disponível** (o pedido envia `characterId`) e a lista de animações mostra só as prontas para esse modelo; as prontas para outro modelo aparecem em **Arquivos encontrados** e prepará-las substitui a versão anterior, após confirmação. Sem pasta de modelos, o perfil da amostra ativa continua disponível. Pastas não exportam todos os assets: recursos encontrados aparecem com categoria, caminho e estado. Marque somente clips e props desejados e use **Preparar selecionados no Unity**; mantenha o Editor em Edit Mode. O pedido é limitado a oito identidades Unity por vez, preparado pelo Editor sem o container ler Assets. Status pendente e resultados parciais aparecem na página, que atualiza o catálogo sem reload. Cada categoria publica seu catálogo JSON atomicamente no destino configurado; previews continuam em cache. Apenas itens prontos e clips do perfil compatível podem ser usados na prévia. Em timeout ou falha, atualize a Biblioteca, confira o diagnóstico e tente novamente os itens que falharam.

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

Execute os comandos desta seção no diretório `Tools/FreyjaStudioProof`. O Compose cria imagens para `linux/arm64`: Node 22.16.0, dependências Node de `package-lock.json` e Chromium Debian 156.0.8078.114. O Studio publica a porta `127.0.0.1:18009`. O serviço `mcp` publica o transporte Streamable HTTP em `127.0.0.1:18010` (`/mcp`, com `/health` para diagnóstico) e fala com `studio:8009` na rede interna. Nenhuma das portas é exposta fora do loopback. Uma captura sem WebGL disponível retorna erro explícito.

Crie um arquivo local de credencial com acesso restrito; ele é ignorado pelo Git:

```sh
(umask 077; printf 'STUDIO_AGENT_TOKEN=%s\nSTUDIO_HOST_PORT=18009\n' "$(openssl rand -hex 32)" > .env.studio)
docker compose --env-file .env.studio up -d --build
```

Abra `http://127.0.0.1:18009/`. Se a porta 18009 estiver ocupada, troque `STUDIO_HOST_PORT` no `.env.studio`; a porta do MCP muda com `STUDIO_MCP_HOST_PORT` (padrão 18010). A porta entre contêineres permanece 8009 e a do MCP 8010.

O serviço `mcp` sobe junto com o Studio e permanece no ar (`restart: unless-stopped`). Para conferir: `curl -s http://127.0.0.1:18010/health` deve responder `{"status":"ok"}`; sem credencial, `/mcp` responde 401.

Configure o cliente pela URL, com o token lido do ambiente. O README não traz a chave: exporte-a para a sessão a partir do arquivo local.

```sh
export FREYJA_STUDIO_TOKEN="$(sed -n 's/^STUDIO_AGENT_TOKEN=//p' .env.studio)"
```

Codex (`config.toml`):

```toml
[mcp_servers.freyja_studio]
url = "http://127.0.0.1:18010/mcp"
bearer_token_env_var = "FREYJA_STUDIO_TOKEN"
tool_timeout_sec = 45
```

Claude Code (o cabeçalho guarda a referência `${FREYJA_STUDIO_TOKEN}`, não a chave):

```sh
claude mcp add --transport http freyja-studio http://127.0.0.1:18010/mcp --header 'Authorization: Bearer ${FREYJA_STUDIO_TOKEN}'
```

O modo stdio continua disponível como alternativa, sem o serviço permanente: o cliente inicia o contêiner sob demanda com `MCP_TRANSPORT=stdio`, e o `studio` precisa estar de pé.

```toml
[mcp_servers.freyja_studio]
command = "docker"
args = ["compose", "--env-file", "/caminho/absoluto/Tools/FreyjaStudioProof/.env.studio", "-f", "/caminho/absoluto/Tools/FreyjaStudioProof/compose.yaml", "run", "-q", "--rm", "-T", "-e", "MCP_TRANSPORT=stdio", "mcp"]
tool_timeout_sec = 45
```

Para encerrar, execute `docker compose --env-file .env.studio down`. As definições e capturas persistem nos diretórios do projeto; o estado temporário em tmpfs não.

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

No Studio, use **Conectar** ao lado do indicador **Autoria** no cabeçalho (o diálogo também abre sozinho quando uma ação exige a chave) e cole o `STUDIO_AGENT_TOKEN` do `.env.studio`; o próprio diálogo oferece um comando para copiar a chave. Com **Lembrar neste navegador**, a chave fica no armazenamento local desta origem até você usar **Desconectar**; sem a opção, vale só para a aba. Depois de conectar, a ação que pediu a chave continua sozinha. `GET /api/authoring-status` informa se a chave enviada é aceita, sem revelá-la. Em seguida, selecione a atividade e o ID em **Encaixe**. A lista atualiza ao focar o seletor. Revise a pega, salve sua alteração e escolha **Exportar revisão para Unity**. No Unity, selecione o binding de Ivo e use **Freyja → Studio Proof → Apply exported attachment to selected Ivo**. Abra o JSON exportado, confira o diff e confirme o destino e a revisão.

- **Serviço indisponível ou acesso recusado.** Confira a porta, `STUDIO_URL` e a credencial nos dois processos.
- **Conflito de revisão ou geração.** Releia o documento e confirme os dados publicados antes de tentar gravar ou exportar outra vez.
- **WebGL ou captura indisponível.** Confira Chrome, geração exportada e compatibilidade do clipe. Use 640 × 480 na primeira tentativa. Inspecione o PNG retornado pelo cliente antes de avaliar a pega.
- **Ferramenta pede aprovação.** Autorize a chamada no cliente para a sessão de autoria. Em uma validação não interativa, configure a política do servidor confiável para a sessão isolada.

## Action Foundation · API v1

A API local de ações usa a mesma credencial do Studio. `POST /api/actions` cria uma definição de um clip, `GET /api/actions/{id}` lê, `PUT /api/actions/{id}` exige `If-Match` com o ETag da leitura, `POST /api/actions/validate` valida sem gravar e `GET /api/actions/{id}/export?revision=<revisão>` exporta somente a revisão atual. Exemplos, limites, erros e identidade estão em [`specs/arquivo/106-action-foundation/contracts/action-api.md`](../../specs/arquivo/106-action-foundation/contracts/action-api.md).

A ação referencia clip e rig de uma geração de fontes preparada no Studio; abrir ou salvar um nome não resolve referência quebrada. Publique a animação compatível no catálogo antes de criar ou exportar. O documento de ação é salvo em `Freyja/Assets/_Project/Studio/Actions/Definitions/`, ou em `STUDIO_ACTIONS_ROOT` se configurado; em modo de teste com `STUDIO_WORKSPACE`, a raiz padrão é `data/actions` dentro dele. Docker monta uma pasta dedicada para ações; inicie uma única instância escritora por raiz. `If-Match` evita perda entre clientes do serviço; edição simultânea por outro processo não é coordenada.

Um retorno 412 significa que outra revisão venceu: releia a ação, compare e reaplique a alteração desejada. Erro de geração ou clip exige preparar o catálogo novamente e confirmar identidade/compatibilidade antes de criar nova definição; a API não remapeia silenciosamente. Props e eventos fora do contrato são rejeitados. Documentos `schemaVersion: 2` aceitam de 1 a 3 segmentos (v1 continua com exatamente um).

No Unity, **Freyja → Studio Proof → Import action** solicita o JSON exportado e o destino `.asset` sob `Assets/_Project/`; confira o diff e confirme. Uma revisão já aplicada é idempotente; mudanças locais são sinalizadas antes da substituição. A referência ao clip original é resolvida no Editor e serializada no asset para uso no jogo. Para uma receita de teste, a operação `play_animation` usa `studio:<id-da-ação>`; o asset correspondente deve estar na lista `Studio Actions` do `NpcUnityActivityPorts` do NPC. O scheduler mantém a autoridade de início e cancelamento, e ações legadas continuam usando seus IDs habituais. Esta integração requer validação no ambiente Unity da entrega 106; veja o relatório antes de considerá-la pronta para produção.

## Sequência de ações · API v2

`schemaVersion: 2` permite uma sequência de 1 a 3 segmentos, na ordem do documento, com IDs únicos, mesmo rig e mesma geração do catálogo. A ordem entra na revisão SHA-256 e no ETag; as rotas `/api/actions` são as mesmas da v1, e `PUT` continua exigindo `If-Match` (412 em conflito, sem sobrescrever). Na página, adicione, remova e mova segmentos; reproduza, pause e busque pela duração acumulada. Na fronteira exata ativa-se o segmento seguinte em zero, e o fim seleciona o último clip.

No Unity, **Import action** importa todos os clips por referência direta e é idempotente por revisão. Em runtime, `NpcAnimatorBindings` troca os segmentos dentro de uma única operação por NPC. Cancelamento, falha de troca ou desativação liberam o grafo e restauram o root motion.

## Prop e eventos da ação · API v3 (spec 109)

`schemaVersion: 3` acrescenta à sequência v2 os campos obrigatórios `prop` (`null` ou um único objeto) e `events` (lista vazia sem prop). Um prop tem ID UUID estável, `asset` (GUID e localFileId do prefab publicado como item `prop` `ready`), `anchor` (`RightHand` ou `LeftHand` com o caminho do osso presente nos `bones` de todos os clips) e `fit` (posição, quaternion, escala positiva e pivot). Com prop, `events` tem exatamente um `attach` e um `detach`, cada um com ID único, `propInstanceId` igual ao do prop, `segmentId` existente e `localTimeSeconds` dentro da duração do segmento. O tempo global é a soma das durações anteriores mais o tempo local; `attach` deve ocorrer antes de `detach`, e dois eventos não podem ocupar o mesmo tempo global.

- Documentos v1 e v2 continuam estritos: campos `prop` e `events` são recusados neles.
- Upgrade explícito: v1 → v2 (como antes) e v2 → v3 ao adicionar um prop. Rebaixamento ou pulo de versão é recusado.
- Um prop por ação. Trocar a identidade do prop numa revisão existente é recusado.
- Reordenar segmentos recalcula o tempo global; uma ordem que inverta attach e detach é recusada.

O preview deriva o estado do prop do tempo global (`action-event-state.js`): desanexado antes do attach, anexado de `attach` até `detach` (inclusive no attach e exclusivo no detach), desanexado depois. A busca não depende de histórico e nenhum efeito de jogo é executado. No Unity, o importador grava referências diretas ao prefab e ao osso Humanoid; o binding entrega cada evento uma vez, na ordem do tempo global, e a porta de atividade cria e destrói o prop por execução.

Limitação: a interface edita escala uniforme; um documento com escala não uniforme é normalizado ao primeiro salvamento pela página.

## Ciclo de vida da ação · API v4 (spec 114)

`schemaVersion: 4` acrescenta à sequência v3 duas coisas. Cada segmento tem `phase` (`enter`, `execute` ou `exit`, em ordem contígua, com ao menos um `execute` e até três segmentos por fase, até seis no total). E o campo `repeat` define a repetição: `once` (sem contagem nem término), `count` (inteiro de 1 a 100, sem término) ou `until_stop` (sem contagem; `stop.maxWaitSeconds` em (0, 30] e `stop.onDeadline` = `cut_to_exit`). Com prop, os eventos podem repetir-se por iteração, desde que o prop fique no mesmo estado no início e no fim de cada iteração e desanexado ao fim da saída. Ler, validar ou exportar v1–v3 não muda o significado: são equivalentes a uma execução `once` sem fases. Upgrade explícito para v4 a partir de v1, v2 ou v3; rebaixamento é recusado.

O preview deriva fase, iteração, segmento, tempo local e prop de `action-lifecycle-state.js` (`resolveLifecycle`). Um pedido de término (**Pedir término**, em `until_stop`) conclui a iteração corrente se ela couber no prazo; senão corta para a saída. **Simular cancelamento** oculta o prop e volta à pose inicial. No Unity, o binding usa o mesmo modelo (`StudioActionLifecycle`), e uma receita chama a ação com `play_animation` `studio:<id>` e `until: "schedule_end"`: o fim do bloco da agenda vira pedido de término, e o executor espera a saída concluir.

## Publicação como atividade · spec 115

Uma ação importada (v4) pode ser publicada como atividade de agenda pelo menu **Freyja > Studio Proof > Publicar ação como atividade** no Unity. A janela lista as ações da biblioteca `Assets/_Project/Studio/Actions/StudioActionLibrary.asset`, pede o ID da atividade (`studio_` + `a-z0-9_`, 3 a 40 caracteres), o modelo e, no `at_slot`, a capability do slot. Mostra o planejamento antes de gravar: `create`, `update` (com o diff da revisão), `noop` (mesma revisão, nada muda) ou bloqueio. Só **Confirmar e gravar** escreve.

Modelos de receita (ver `specs/115-action-in-routine/data-model.md`):

- `in_place`: `move_to target` → `play_animation studio:<id>`.
- `at_slot`: `find_target` → `reserve_slot` → `move_to approach` → `align_to pose` → `occupy_slot` → `play_animation studio:<id>` → `release_slot`.
- Ação `until_stop` recebe `until: "schedule_end"` só no `play_animation`.

A receita gerada guarda `source` (`actionId`, `revision`, `template`, `hash`). O hash cobre a receita sem `source`. Se o hash gravado não bate com a receita atual, a edição manual é detectada e a publicação é bloqueada (`recipe_manually_edited`). A execução ignora `source`.

Diagnósticos (`Plan.Reason`): `activity_id_invalid`, `action_invalid`, `template_invalid`, `capability_required`, `activity_id_in_use` (ID de outra ação ou atividade manual), `activity_kind_mismatch`, `recipe_manually_edited`, `loader_refused: <mensagem>` (o loader do jogo recusou; nada é gravado).

Escrita: os dois JSON (`NpcScheduling/Data/activities.json` e `execution/recipes.json`) são gravados por arquivo temporário. Se a segunda troca falhar, o publicador restaura os dois originais antes de relançar o erro.

Rollback: os dois JSON são textos versionados. Para desfazer uma publicação, reverter os dois arquivos pelo Git (`git checkout -- <arquivos>`) ou remover a entrada da atividade e da receita, identificadas por `studio_<id>`. Remover a ação da biblioteca só é aceito se nenhuma receita publicada a usa (`studio_action_in_use`).

Formato: o publicador insere ou substitui só a entrada publicada, no estilo do arquivo (um passo por linha, entradas de quatro espaços). Publicar muda só as linhas da atividade e da receita, mais a vírgula do fecho anterior; o resto do arquivo fica igual.

## MCP de ações e aceite · spec 116

**Pipeline** (cada passo tem sua ferramenta; o Studio valida tudo): pacote de animação → catálogo de fontes (`search_action_sources`) → preparar recursos no Unity → compor a ação (`create_action` / `update_action`, com ETag) → validar (`validate_action`) → capturar para revisar (`capture_action`) → importar no Unity pela ponte (`request_action_import`, depois `get_action_import`) → publicar como atividade (menu da 115) → atribuir na agenda (Schedule Editor, manual) → Play Mode.

**Ferramentas de ação** (serviço `mcp`, mesma credencial do Studio): `search_action_sources`, `list_actions`, `get_action`, `validate_action`, `create_action`, `update_action`, `duplicate_action`, `export_action`, `capture_action`, `request_action_import`, `get_action_import`. As nove de encaixe continuam como antes. O MCP não valida nada por conta própria: os erros vêm do Studio com `code` e `field`.

**Captura de ação.** `capture_action` recebe `revision` (a atual) e um ponto `{phase, iteration, localTime}`, em que `localTime` é relativo ao início da fase (ou da iteração em `execute`) e `iteration` começa em 0. Também aceita `timeSeconds` absoluto, mas não os dois juntos. Ações com repetição `until_stop` exigem `iterationLimit` (1 a 10). Vistas: `context` e `detail`; `detail` exige prop anexado. A resposta traz o PNG e `resolved` (fase, iteração, segmento), e o arquivo fica em `previews/captures/action-*.png` com um `.json` de metadados.

**Importação pela ponte.** `request_action_import` grava `action-import-request.json` em `Freyja/Library/FreyjaStudioBridge` com o JSON validado da revisão. Um pedido por vez (também contra o encaixe). O Editor do Unity processa em Edit Mode, sem diálogos, com `StudioProofActionImporter.Prepare/Apply`, e responde `action-import-response.json`. Estados: `applied` (importada e registrada na biblioteca), `already-applied` (mesma revisão já no destino), `refused` (com o motivo: Play Mode, pedido inválido, revisão diferente, destino fora de `Assets/_Project/`, pedido expirado), `failed` (erro durante a gravação, com rollback) e `expired` (o Unity não respondeu em 3 minutos). Nada é alterado nas recusas.

**Códigos de erro do MCP.** `stale_etag` (412, ETag obsoleta em `update_action`), `stale_revision_or_generation` (409, revisão ou geração mudou), `invalid_reference` (422, com `field`), `invalid_input` (400), `not_found` (404), `capture_busy` (429, captura em andamento), `render_unavailable` (503, WebGL ou Chromium indisponível), `payload_limit` (413), `studio_unavailable` (o Studio não respondeu).

**Prompts curtos para um agente**

- "Liste os clips de animação de Ivo com `search_action_sources` e monte uma ação com entrada, execução e saída. Valide antes de salvar e informe o ID e a revisão."
- "Capture a ação salva em três instantes (entrada, iteração 2 no meio, saída) nas vistas contexto e detalhe. Abra as imagens e diga se a vara está na mão."
- "Peça a importação da revisão atual pela ponte e consulte o resultado até ter um estado final."

**Diagnóstico.** `curl -s http://127.0.0.1:18010/health` (serviço MCP) e `curl -s http://127.0.0.1:18009/` (Studio). Se a importação fica `pending`, confira se o Unity está aberto em Edit Mode e se a cena não está em Play Mode; o pedido expira sozinho em 3 minutos. Se a captura responde `render_unavailable`, confira o Chromium e repita com `STUDIO_CAPTURE_VISIBLE=1` (ver R5). Os logs do serviço `mcp` mostram uma linha JSON por operação, com o código de status.

**Smokes** (com `docker compose --env-file .env.studio up -d`): `node mcp-attachments.smoke.mjs` (encaixe, por HTTP; `--transport=stdio` para o modo sob demanda), `node mcp-actions.smoke.mjs` (ciclo de ação; cria duas ações de teste e as apaga com `delete_action` ao final), `node mcp-capture.smoke.mjs` (captura e correção), `node mcp-bridge.smoke.mjs` (importação pela ponte, com o Unity aberto).

**Limitações da entrega.** A prévia da sequência aceita até seis segmentos, como o contrato v4. A importação só acontece com o Unity aberto em Edit Mode. A exclusão recusa ação publicada ou importada (ver spec 117). O MCP também tem acesso de saída pela rede do Docker, porque o serviço entra em `studio-host` para publicar a porta.

## Biblioteca de ações e timeline · spec 117

**Biblioteca** (área Ação em `/avancado`). A lista vem de `GET /api/actions?query=&cursor=&limit=`, com busca por nome e paginação por cursor opaco (nome e id da última ação da página). Cada item traz `rig`, `repeatMode` (`once`, `count` ou `until_stop`), `updatedAt` (data da revisão) e `stale`, que marca referência obsoleta quando a geração do catálogo mudou ou um clip/prop não tem prévia pronta. "Abrir por ID" continua disponível em **Avançado**. Trocar de ação com rascunho pendente pede continuar, descartar ou salvar.

**Duplicar** (`POST /api/actions/{id}/duplicate`) gera IDs novos para a ação, os segmentos, o prop e os eventos, e os eventos seguem os segmentos copiados. O nome ganha "(cópia)" ou "(cópia 2)", "(cópia 3)"... se já existir. Cópia que não passa na validação ou no catálogo atual não é gravada.

**Excluir** (`DELETE /api/actions/{id}`) exige `If-Match` com a revisão atual (428 sem o cabeçalho, 412 se a revisão mudou). Recusa com 409 quando a ação está publicada como atividade (receita com `source.actionId` em `NpcScheduling/Data/execution/recipes.json`) ou importada como asset em `Studio/Actions/` (campo `actionId` no YAML). Se as receitas ou os assets não puderem ser lidos, a exclusão é recusada com 503 (falha fechada). A ferramenta MCP `delete_action` tem a mesma regra. O `compose.yaml` monta somente leitura `NpcScheduling/Data/execution` e `Studio/Actions` do projeto Unity, e as variáveis `STUDIO_RECIPES_PATH` e `STUDIO_IMPORTED_ACTIONS_ROOT` apontam para elas.

**Timeline** (área Ação, abaixo do Composer). Faixas Fase, Animação, Prop e Eventos, com posição proporcional ao tempo (`action-timeline.js`, função pura). A primeira iteração é editável e as seguintes são só leitura e esmaecidas. O playhead e a linha de pedido de término atravessam as faixas. Clips são reordenados por arrastar (Pointer Events) ou por ← e → com o clip focado; a mesma operação recusa o que quebra a ordem das fases. Marcadores são arrastados dentro do próprio clip ou têm o tempo local digitado no inspetor, com precisão de 1 ms. **Parar** volta ao início, pausa e mantém o rascunho.

**Verificação.** `npm test` cobre rotas, duplicação, exclusão, MCP, reordenação e o layout da timeline. `ui-action-timeline.check.mjs` roda no navegador contra o Docker e apaga as ações que cria.

## Velocidade, trecho e transição · API v5 (spec 118)

Schema v5 acrescenta por segmento `speed` (0,25–4), `clipIn`/`clipOut` (segundos do clip, `0 ≤ in < out ≤ duração do clip`, pelo menos um quadro) e `transitionIn` (`{ "kind": "cut" }` ou `{ "kind": "crossfade", "durationSeconds": d }`). A duração do segmento é a efetiva, `(clipOut − clipIn) / speed`. Eventos da v5 guardam `clipTimeSeconds` (tempo do clip) e têm de cair dentro do trecho; fora dele o documento é recusado com diagnóstico, nunca descartado. A conversão de uma ação v4 para v5 é explícita, pelo botão "Velocidade e trecho (converter para v5)", com prévia dos eventos.

**Capacidades.** `Freyja/Assets/_Project/Studio/Actions/timing-capabilities.json` diz o que a API aceita por geração e rig. Hoje `speed` e `trim` estão **habilitados** (evidência no próprio arquivo). `crossfade` segue **desligado** e recusado sempre, pela API (`code: "unsupported_timing_capability"`, "Crossfade adiado") e pelo importador Unity, porque o runtime de mistura é backlog (`specs/backlog/action-composer/backlog-crossfade.md`).

**Gate de equivalência (critério relativo, 01/12/2026).** `gate-118-equivalence.check.mjs` mede a mão direita em 5 instantes por caso, no preview (`/avancado?probe=118`) e no Unity (`StudioActionEquivalenceSampler`, Play Mode, `include-explicit`), em três configurações: base (velocidade 1, sem trecho), speed (Interact a 2×) e trim (saída com início em 0,2 s). Cada instante de speed e trim é comparado com o instante base de mesmo ponto do clip. O erro-base do `FishingThrow01` a 0,367 s (8,4 mm / 1,4°) é da prévia (rig e GLB) e aparece igual no caso base; por isso o critério mede o **acréscimo**: ≤ 2 mm e ≤ 0,5° em todo instante, fronteira ≤ 1 quadro (1/30 s), e erro absoluto ≤ 5 mm e ≤ 1° só onde o erro-base também cabe na tolerância. Resultado: speed e trim passam, com acréscimo de 0 mm e até 0,001°, e fronteira de 0,033 ms. Limitação conhecida: o preview de `FishingThrow01` desvia 8,4 mm / 1,4° do Unity, independente de velocidade e trecho.

**Limitações.** Crossfade adiado para o backlog. Root motion não se aplica, porque fica desligado durante a ação. A exportação e a importação foram verificadas pela ponte do Unity (`applied`), mas a fixture importada é apagada manualmente no Unity, porque a rota DELETE recusa ação importada.

**Checks.** `ui-segment-timing.check.mjs` (conversão, velocidade, trecho, prévia, salvar v5, reabrir, exportar e importar pela ponte do Unity) roda em `/avancado`. Ele pede o Unity aberto em Edit Mode para a importação.

## Templates na aba Ação e reprodução (spec 129)

- Na aba Ação, **Template de ferramenta** adiciona um template salvo como clip e prop, ou só o prop. O encaixe vindo de template fica somente leitura, com **Editar no Template** (`/?template=<arquivo>`).
- A ação guarda uma cópia do ajuste com `source { kind: "tooluse", templateId, revision }` (v5, no segmento e no prop). Quando o template muda, o aviso oferece **Atualizar** ou **Manter**; nada muda sozinho.
- Clip em loop só é aceito na fase Execução (v5). Vários props (spec 119, schema v7): cada instância tem uma mão; um template de outra mão entra como nova instância (até três, em `props`) e prop diferente na mesma mão é recusado com a oferta de usar só o clip. Transfer entre mãos só é aceito com a capacidade `transfer` aprovada em `timing-capabilities.json` (hoje desabilitada).
- A prévia carrega ao abrir a ação e recarrega ao mudar; a timeline tem Reproduzir/Pausar, Parar, Repetir, régua clicável e arrastável, e teclado (espaço, Home, End; ←/→ quando a timeline tem o foco e nenhum clip está focado).
- Checks: `ui-template-in-action.check.mjs` (cria e apaga um template de teste) e `ui-action-playback.check.mjs`. Ambos limpam as ações e as definições que criam.
- Escala da mão: o catálogo do Unity exporta `handScale` e `leftHandScale` por modelo (medidos com a mesma conta de `ToolUseTemplate.HandScale`). O navegador usa esse valor e mantém a medição da prévia como reserva.
- API e MCP: `POST /api/actions/{id}/templates` (com `If-Match`) e a ferramenta `add_template_to_action` aplicam a mesma regra da aba Ação (`template-action.js` e `template-fit.js`).
- Equivalência Play Mode (`ToolUseEquivalencePlayModeTests`): o prop do template e o prop da ação ficam no mesmo lugar da mão (≤ 5 mm e ≤ 1°), para os dois templates do autor.

## Rotina do dia (`/rotina`, spec 127)

Tela somente leitura com uma linha por NPC e a régua de 24 h. O Unity resolve a agenda (`ScheduleResolver`) e devolve o "retrato do dia" pela ponte (`schedule-day-request.json` / `schedule-day-response.json`); o Studio guarda o último retrato por contexto em `previews/schedule/` (fora do Git) e o mostra com data mesmo com o Unity fechado. Blocos `studio_*` mostram a miniatura das fases e abrem a ação no Composer; problemas (`recipe_missing`, sobreposição, destino, ação ausente) ficam em vermelho com o motivo. Em Play Mode a linha de hora e o estado de cada NPC vêm de `Library/FreyjaStudioBridge/schedule-live.json` (`GET /api/routine/live`); fora dele aparece "Jogo parado".

- Rotas: `GET /api/routine/day?context=<json>` e `GET /api/routine/live`. Para o container refletir código novo: `docker compose --env-file .env.studio up -d --build studio`.
- Limites: sem nome do NPC nem rótulo da atividade (os dados não têm); o seletor de clima só tem `clear` e `rain`; NPCs `demo_*` aparecem com `recipe_missing` porque usam atividades sem receita.
- Check: `node ui-routine-day.check.mjs http://127.0.0.1:18009/` (35 verificações).

## Passo "Ir até" (spec 128, schema v6)

No Composer, "Ir até" insere um deslocamento entre clips: destino por papel (alvo, aproximação, pose, entrega) ou por local (pontos do `NpcLocationRegistry`, listados por `GET /api/locations` a partir de `previews/locations.json`, exportado pelo Unity). Só existe em v6 (a primeira inserção pede confirmação inline); com repetição, só na Entrada. Ao publicar, cada deslocamento vira `move_to` e cada trecho de animação `play_animation studio:<id>#k`. Check: `node ui-action-goto.check.mjs http://127.0.0.1:18009/avancado`.

## MCP de perfis de interação (spec 134)

Onze ferramentas sobre `/api/interaction-profiles` e `/api/interaction-catalog` (mesma credencial, nenhuma regra própria; erros vêm do Studio com `code`, `field` e `errors` por campo). Revisão do perfil é **inteira**; o ETag é `"<revisão>"`.

| Ferramenta | Faz |
|---|---|
| `search_interaction_objects` | Objetos interativos do Unity (prefab, slots, visual) e os perfis de cada um; sem objetos, o `diagnostic` manda exportar pelo Unity |
| `get_interaction_catalog` | Ações publicadas (id, `revision` texto, `capability`) e capability por atividade: o contrato de `slot.action` e `slot.activityIds` |
| `list_interaction_profiles`, `get_interaction_profile` | Leitura (paginada) e ETag |
| `validate_interaction_profile` | Valida como a criação gravaria, sem gravar |
| `create_interaction_profile`, `update_interaction_profile` | Gravam (update exige a ETag; conflito 412 devolve a revisão e o documento atuais) |
| `export_interaction_profile` | JSON de uma revisão para o importador |
| `capture_interaction_profile` | PNG do objeto, marcadores (seta azul = frente do uso) e a ação no ponto de uso do slot, com `profileRevision`, `catalogGenerationId`, `slotId`, `timeSeconds`; vistas `context` e `slot` |
| `request_interaction_apply`, `get_interaction_apply` | Pedem e consultam a aplicação pela ponte (dry-run primeiro; o agente **nunca importa**; um por vez; recusado em Play Mode) |

Não existe exclusão de perfil nem importação direta pelo MCP.

**Exemplo mínimo (agente):** `search_interaction_objects` → `get_interaction_catalog` → `validate_interaction_profile` → `create_interaction_profile` → `capture_interaction_profile` (revisão 1, slot, 0 s) → olhar a imagem → `update_interaction_profile` com a ETag → `request_interaction_apply` com `dryRun: true` → humano revisa no Studio (`/interacao`) → aplicar.

**A captura usa a mesma preparação do editor** (`action-scene-prep.js`, `interaction-playback.js`, `interaction-markers.js`). Erros: slot inexistente (404, `slotId`), slot sem ação ou sem ponto de uso (422), ação alterada depois do perfil (409), revisão antiga (412 com `currentRevision`), instante fora da ação (422, `timeSeconds`). `useFront` e `facesInsideObject` indicam o alerta de autoria de orientação; a orientação Studio × Unity só é comprovada pela SC-001b da spec 133.

**Troubleshooting.** Sem `interactionObjects` no catálogo: reexportar pelo Unity. `meshShown: false`: o objeto não declara `visual.glb`; só limites e marcadores. 429: outra captura em andamento. 503: Chrome/WebGL indisponível no serviço.

**Rollback.** Perfis ficam em `<dataRoot>/Studio/InteractionProfiles` e só mudam por PUT com ETag; a aplicação no Unity volta por `RevertLastApply` ou `git checkout` do prefab (spec 132). O smoke `mcp-profiles.smoke.mjs` usa dados temporários e não toca no projeto.

## Onde ficam os perfis de interação (spec 153)

No Docker os perfis de interação são gravados em `/studio-data`, montado de `Tools/FreyjaStudioProof/studio-data/` (ignorado pelo Git; mude com `STUDIO_DATA_HOST`). Antes da spec 153 essa pasta era um `tmpfs` (memória): **os perfis sumiam a cada reinício ou recriação do container** (`up --build` inclusive). Agora eles sobrevivem; faça backup copiando a pasta. `GET /api/interaction-profiles` devolve `storage.persistent` (`true` = mount do host, `false` = tmpfs/camada do container, `null` = fora do Docker) e a tela `/interacao` avisa na linha de conexão quando é `false`.

### Publicar ação como atividade (spec 155)

Na tela **Ação**, o botão **Publicar** salva o rascunho (se houver), importa a revisão no Unity e a publica como atividade em `activities.json`/`recipes.json`, tudo pela ponte (`action-publish-request/response.json`). Ações já publicadas reaproveitam ID, modelo e capability; na primeira vez o painel pede os três campos e mostra o diff antes de gravar. Exige o Editor aberto em Edit Mode. API: `POST /api/actions/:id/publish` e `GET /api/actions/:id/publish/:publishId`. Salvar continua sem efeito no Unity.

Na aba **Pontos**, **Publicar** salva o perfil e o aplica no prefab de destino (último registrado para o perfil, ou o caminho informado) pelo dry-run + apply da ponte; `POST /api/interaction-profiles/:id/publish`.
