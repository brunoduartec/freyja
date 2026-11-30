# Research: biblioteca, aplicação direta e saídas por categoria

## R1 — Como organizar assets sem quebrar referências?

- **Decisão**: Classificar assets próprios de `_Project/Art` por função de produção: personagens, animações, props de gameplay, ambiente modular e recursos compartilhados. Separar templates de ambiente em subcategorias de paredes, pisos e tetos. Manter assets de terceiros em suas pastas de fornecedor.
- **Evidência**: Já existem `Art/Characters`, `Art/Environment` e `Art/Props`, mas também pastas por entrega como `Art/Moradores060`, `Art/Barcos048` e `Art/Grass032`. O prefab de Ivo fica em `Assets/_Project/Prefabs/Moradores060/IvoBatista.prefab`; clips do fornecedor Kevin Iglesias permanecem sob `Assets/Kevin Iglesias/...`.
- **Decisão de migração**: Usar o Unity `AssetDatabase` para mover assets e seus arquivos `.meta`, preservar GUIDs e auditar referências serializadas e caminhos textuais. Não copiar assets nem inferir categoria por nome. Conteúdo de terceiros não será movido; o Studio poderá apontar para a subpasta específica do fornecedor.
- **Alternativas rejeitadas**: Duplicar assets em pastas curadas, pois cria GUIDs e referências divergentes; classificar por nome, pois nomes de arquivo não estabelecem se um mesh é prop ou parte de cenário.

## R2 — Como impedir que conteúdo de ambiente apareça como prop de mão?

- **Decisão**: A pasta/categoria de origem define a função do asset. Templates de ambiente recebem subpastas próprias e não são usados como fonte de props de gameplay. Materiais, texturas e arquivos de suporte ficam em área compartilhada ou acompanham um único asset dono quando forem exclusivos.
- **Evidência**: `StudioProofSourceCatalog.Discover` atualmente classifica qualquer `GameObject` encontrado na pasta de props como prop. Um modelo estático isolado não informa sua intenção pelo tipo Unity; a separação estrutural precisa ser explícita.
- **Alternativas rejeitadas**: Heurísticas por nome ou formato, pois materiais e módulos ambientais podem usar os mesmos formatos que props de gameplay.

## R3 — O que significa atualizar Unity ao salvar?

- **Decisão**: Salvar primeiro uma revisão válida do documento; em seguida, a própria ação do Studio chama uma operação autenticada de aplicação para exatamente esse documento/revisão/amostra. O Editor responde com estado e revisão. A prévia nunca conta como aplicação.
- **Evidência**: O servidor já grava definições no projeto em `Assets/_Project/Studio/Attachments/<uuid>.json`. `StudioProofAttachmentImporter` já valida manifesto, identidade do personagem/prop, mão e rig, detecta divergência local, usa Undo, verifica os valores e salva a cena principal. Hoje a operação é manual e depende de selecionar o binding e confirmar diálogos.
- **Decisão de segurança**: Reutilizar as validações do importer. O Editor só aplica em Edit Mode, na cena principal salva, e no binding de `world_ivo` que corresponda ao personagem/rig do documento. Divergência local é estado `conflict` separado: o usuário escolhe manter os valores do Unity ou substituí-los pela revisão salva; cancelamento conserva ambos.
- **Falhas e idempotência**: Documento salvo permanece válido mesmo que a aplicação falhe. Correlacionar request ID, documento e revisão; respostas atrasadas de revisão anterior não podem substituir o status atual. Repetir uma revisão já aplicada retorna o estado aplicado sem gravar uma segunda mudança.
- **Alternativas rejeitadas**: Alterar a cena durante Play Mode, aplicar a qualquer seleção ativa ou salvar uma cena com mudanças não relacionadas. Esses caminhos podem modificar o destino errado ou persistir alterações alheias ao Studio.

## R4 — Onde ficam os JSONs gerados e as prévias?

- **Decisão**: Separar três coisas: pasta de origem; arquivo JSON de catálogo por categoria; e definição versionável do encaixe. Configurar destinos de saída distintos para catálogos de animações e props, por padrão sob `Assets/_Project/Studio/Prepared/Animations/` e `Assets/_Project/Studio/Prepared/Props/`. O nome/caminho exato do JSON por categoria será estável e visível na interface.
- **Prévia**: Manter os GLBs imutáveis e `source-catalog.json` interno do viewer sob `Tools/FreyjaStudioProof/previews/`; esse cache é a geração que o navegador consome. Os catálogos JSON por categoria são artefatos separados para o projeto e não devem exigir que o container leia ou monte `Assets`.
- **Definição de encaixe**: Preservar `Assets/_Project/Studio/Attachments/<uuid>.json` como documento salvo que o Editor aplica.
- **Evidência**: `StudioProofExporter.PublishSources` já escreve GLBs versionados por geração e um `source-catalog.json` no cache local. O serviço expõe a pasta `previews` ao viewer, enquanto o volume Docker da árvore Unity é intencionalmente limitado à pasta de anexos e ao bridge.
- **Alternativas rejeitadas**: Misturar os catálogos de saída com a pasta de origem; tratar o cache de GLB como configuração de gameplay; permitir caminhos absolutos vindos do navegador. As origens continuam sendo assets Unity e os caminhos de saída são configurados dentro do projeto.

## R5 — Como preservar o destino em conflitos, desconexões e timeout?

- **Decisão**: Modelo de estados distintos `saved`, `pending`, `applied`, `conflict`, `failed` e `expired`, sempre associado à revisão e destino. Consultar o estado terminal no bridge; retry usa a mesma revisão e não reaplica valores se já estiverem presentes.
- **Evidência**: Há heartbeat do Editor e operações bridge de seleção/preparação. O bridge é uma pasta compartilhada e o container não tem mount de `Assets`; a resposta do Editor pode ser consultada pelo servidor sem expor a árvore Unity.
- **Limite operacional**: O servidor local atual deve ser instância única para aquele bridge. Em Edit Mode a cena principal precisa estar aberta e limpa; em outro estado, a definição fica salva e a interface oferece retry após corrigir o motivo.
