# Aceite da R5 · Autoria visual por agente

**Data** 29/11/2026
**Branch** `103-studio-autoria-mcp`

## Cliente MCP e revisão visual

- Codex CLI 0.169.0 conectou por stdio. A primeira chamada da sonda exigiu aprovação no modo não interativo. Com a ferramenta sintética declarada de leitura, o cliente abriu o PNG de 320 × 160 e descreveu o retângulo vermelho à esquerda e o verde à direita.
- O usuário autorizou a inspeção de Ivo, Water Bucket e `Armature|PickUp_Table` pelo Codex via MCP. Chromium usou o Chrome instalado no Mac e renderizou as prévias com WebGL em modo sem janela.
- A sessão de aceite `01a22849-3a33-7f13-9e2d-1a5302526c89` usou o adaptador real. As chamadas localizaram a amostra, criaram a definição, retornaram imagens, leram a ETag e gravaram a correção. Uma chamada intermediária de rascunho falhou e foi repetida com sucesso.
- O agente observou o balde afastado da mão, à direita e perto do chão. Comparou com a captura de referência da amostra e mudou X de 0,08 para 0. A captura corrigida mostrou o balde junto ao punho direito.

As duas capturas salvas usam o documento `6f6bf8e5-24b2-4d73-9a32-3c762a395bea`, geração `89b4e81a9cf74efca72652905ff2dbc0`, câmera `detail`, instante 0,4 s e 640 × 480.

| Estado | Revisão | Captura | SHA-256 |
|---|---|---|---|
| Inicial | `72b20ecd-b593-474a-86d1-26b1634dcc5c` | `aa649cb2-1240-46ea-acca-7f6c507ed02a` | `23ec564a483f0cff3630e3a95499382fc963eeb32c482029826b31fa80be974e` |
| Corrigida | `9f964eb0-3fd0-4341-b45b-6fc6f5082511` | `86d1077b-3b9c-4996-9313-964bb6526c14` | `2fa867beb74cf2a01290a8ee91f6fe06e1ad7eda39fa9c4e1b80329b107f2f31` |

As imagens e o JSON aplicado foram preservados localmente em `Tools/FreyjaStudioProof/previews/r5-acceptance/`.

## Revisão no Studio e aplicação no Unity

- No Chrome, a automação percorreu os controles do Studio, selecionou o mesmo documento do agente, alterou Y para −0,0017, salvou e baixou pelo botão **Exportar revisão para Unity**. Revisão exportada `379bce1c-51c8-4d6e-8bdb-e4aa98c42f87`.
- A cópia isolada do projeto em Unity 6000.3.25f1 preparou o diff, revalidou os alvos, aplicou e salvou pela mesma operação usada pelo menu. Ao reabrir `Ilha_Principal`, conferiu `world_ivo/collect_water`, mão direita, posição `(0, −0,0017, 0)`, Euler `(270°, 0°, 0°)`, escala `(0,01, 0,01, 0,01)` e a revisão exportada. A validação acionou as operações do importador em batch e conferiu o estado persistido. Os diálogos do menu não fizeram parte desse ensaio.
- O Editor principal recompilou com zero erros e a suíte do importador passou 18/18 em Edit Mode. O Console registrou uma exceção de transporte do Unity Pipeline durante o recarregamento de domínio. O Pipeline reconectou e concluiu os testes. O Editor principal manteve a cena limpa.

## Contrato e regressões

- A suíte Node passou 18/18. Verificou duas criações com IDs distintos, atualizações independentes, uma única gravação vencedora na mesma ETag, rejeição de exportação vencida, falhas de captura e restrições de credencial, origem e arquivos. Também cobriu os documentos e as capturas legadas de água e pesca.
- A revisão independente encontrou autorização insuficiente por cabeçalho de navegador, criação sem amostra, reabertura de geração compatível e perda potencial de rascunho na troca. Foram corrigidos o controle de credencial, a validação de amostra, a reabertura para salvar na geração atual e a interrupção da troca quando o rascunho não pôde ser salvo. Na versão revisada, o Chrome abriu água e pesca, entrou na autoria com a credencial e exportou a revisão validada. A suíte também recusou gravação sem credencial com a R5 habilitada.
- A T021 da R4 continua como trabalho independente.
