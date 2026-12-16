# Plano de implementação · Freyja Studio R3

**Branch** `100-studio-revisao-visual` · **Data** 29/11/2026 · [Spec aprovada](spec.md)

## Resumo

Evoluir a bancada local da R2 para refinar o encaixe de Ivo durante a animação, comparar revisões e gerar capturas reproduzíveis. Reaproveitar o manifesto, o documento de encaixe, o visualizador e o importador da R2. A cena é a autoridade para confirmar a aplicação. A prévia é a autoridade para reproduzir o instante e o enquadramento exibidos nas capturas.

## Contexto técnico

| Área | Base e decisão |
| --- | --- |
| Navegador | JavaScript ESM e Three.js 0.181.2. Reusar o manifesto, o carregador GLB, o mixer, o gizmo e a conversão de eixos atuais. |
| Serviço | Node.js e HTTP em loopback. Preservar o contrato de gravação condicional da R2 e acrescentar leitura condicional e validação de entradas de captura. |
| Unity | 6000.3.25f1, importador de Editor em C# e destino explícito em `Ilha_Principal`. Publicar uma confirmação observada no Editor a partir dos campos existentes. |
| Persistência | Documento R2 JSON. Histórico e rascunho na sessão da aba. Estado observado do Unity em arquivo local ignorado pelo Git. As capturas saem como PNG e metadados JSON. |
| Desempenho | Detectar nova revisão em até 2 s com a aba ativa e o serviço disponível. Evitar reler e calcular hash dos GLBs a cada consulta. |
| Validação | Regressão do serviço com a suíte Node existente, roteiro no navegador a 1024 × 768 e Edit Mode para aplicação, alteração manual e Undo/Redo. |

## Constitution Check

| Gate da constituição | Estado | Aplicação na R3 |
| --- | --- | --- |
| Cada entrega tem resultado verificável e distingue decisões de propostas | PASS | Três jornadas independentes, cada uma ligada a requisitos e aceites. |
| Unity Editor é a autoridade para edição e validação do jogo | PASS | Observar o binding no Editor conectado, compilar, validar Console e testar Undo/Redo em Edit Mode. A R3 não altera execução de runtime. |
| Validar a legibilidade na direção visual e câmera do jogo | PASS | A câmera de contexto mostra Ivo inteiro. O recorte detalhado da mão complementa essa vista. |
| Cada tarefa aponta para artefato ou evidência | PASS | Tarefas especificam arquivos; o aceite é registrado em `report.md`. |
| Entrega validada é integrada à `main` | PASS | Roteiro final inclui relatório, commit e merge verificado na `main`. |

Não há violação da constituição nem atualização de dependências planejada.

As decisões após o desenho atendem aos mesmos pontos. A confirmação, o histórico e as capturas têm autoridades separadas conforme [modelo de dados](data-model.md).

## Estrutura de arquivos

| Área | Arquivos |
| --- | --- |
| Bancada e prévia | `Tools/FreyjaStudioProof/index.html`, `styles.css`, `app.js`, `attachment-transform.js` e novo `preview-scene.js` |
| Estado de autoria | Novo `Tools/FreyjaStudioProof/authoring-state.js`, `authoring-state.test.mjs` e integração em `app.js` |
| Serviço e captura | `Tools/FreyjaStudioProof/server.mjs`, `server.test.mjs` e código de captura do `preview-scene.js` |
| Confirmação Unity | Reusar `StudioProofAttachmentImporter.cs`; acrescentar `StudioProofApplicationMonitor.cs` e `StudioProofApplicationStatus.cs` na pasta Editor, ambos com `.meta` |
| Artefatos de planejamento | [Pesquisa](research.md), [modelo](data-model.md), [contrato](contracts/studio-review.md), [roteiro de aceite](quickstart.md) e [tarefas](tasks.md) |

## Project Structure

```text
Tools/FreyjaStudioProof/
  app.js, index.html, styles.css             # Interface e sessão da bancada
  preview-scene.js                           # Player, cena Three.js e captura WebGL
  authoring-state.js                         # Estado local, validação e histórico
  server.mjs                                 # ETag, status Unity e persistência de capturas
  data/unity-application-status.json          # Snapshot local gerado e ignorado
  previews/captures/                         # PNGs e sidecars JSON gerados e ignorados
Freyja/Assets/_Project/Editor/FreyjaStudioProof/
  StudioProofApplicationMonitor.cs            # Observação de cena no Editor
  StudioProofApplicationStatus.cs              # Contrato do snapshot
  StudioProofAttachmentImporter.cs             # Regras de aplicação e hash reaproveitadas
```

**Structure Decision** A UI/serviço local e o projeto Unity continuam nos diretórios existentes. O único estado persistido novo é um heartbeat temporário e capturas geradas no cache local já ignorado.

## Ordem de implementação

1. Centralizar o rascunho, separar a amostragem da animação da tela atual e fechar a bancada. Usar os GLBs já carregados ao trocar de clip.
2. Integrar o polling condicional e a proteção contra respostas atrasadas. Entregar comparação de mudanças, reconexão e confirmação real da aplicação no Unity.
3. Expor a captura local por meio do mesmo módulo de prévia. Fixar revisão ou rascunho, geração, instante, câmera e resolução antes de renderizar. Entregar a imagem somente após conferir a origem.
4. Executar o roteiro completo e registrar os resultados obtidos. Medir a detecção externa, a ida e volta de aplicação com Undo e a repetição das duas vistas.

## Regras da confirmação Unity

Um monitor exclusivo do Editor acompanha em Edit Mode a cena principal já carregada e o único `NpcActivityController` de `world_ivo` cujo binding da atividade `collect_water` aponta para o componente verificado. Destino ausente ou múltiplo, cena fechada e Play Mode publicam estado indisponível. A identidade do objeto é `GlobalObjectId`, sem depender de fileID codificado.

O monitor lê o estado serializado em memória, inclusive alterações ainda não salvas. Reutiliza o cálculo da revisão e do hash da R2. Quando o valor observado muda após Undo, Redo ou edição manual, publica o resultado novo. Uma confirmação só é válida se o destino, o id/revisão/geração do documento lido e o hash do estado atual coincidirem com a aplicação registrada. O Unity publica heartbeat a cada segundo em `Tools/FreyjaStudioProof/data/unity-application-status.json` por gravação temporária e rename. O servidor compara validade e revisão do documento e responde com `Cache-Control: no-store`. O selo some após cinco segundos sem heartbeat, falha, saída do Editor ou divergência.

Essa telemetria não recalcula os hashes dos GLBs a cada heartbeat. Carregamento do documento e verificação da geração continuam submetidos à integridade da R2. O documento e o manifesto são relidos quando sua assinatura muda.

## Regras da captura

O botão da bancada captura pelo renderer e pela cena já carregada. Uma vista de detalhe enquadra a mão selecionada e a de contexto enquadra o personagem. A tarefa pausa temporariamente no instante solicitado, aplica a câmera e as dimensões fixas em um `WebGLRenderTarget`, lê o PNG e restaura instante, playback, câmera e tamanho da bancada.

Para captura de rascunho, o navegador envia um snapshot completo e validado. Para revisão salva, o servidor relê o documento e confirma revisão e geração antes de gravar. Os PNGs e sidecars JSON ficam sob `Tools/FreyjaStudioProof/previews/captures/`, ignorados pelo Git junto da pasta de preview. A captura aceita dimensões entre 320 × 320 e 1920 × 1080, com até 2 megapixels, e payload PNG até 8 MiB. O serviço valida bytes e referências, e nunca aceita caminho de saída do cliente. Cada resultado registra parâmetros efetivos e uma chave de conteúdo derivada do snapshot.

## Riscos e limites

- Com o Editor fechado, a confirmação desaparece ao vencer o heartbeat. O documento pode continuar salvo e editável.
- Com a cena alvo alterada mas ainda não salva, a observação descreve o conteúdo em memória. A UI identifica esse estado para distingui-lo do disco.
- Uma queda do Editor perde a confirmação, que expira em até cinco segundos. O usuário pode reaplicar e observar novamente.
- As capturas são locais ao mesmo host e não constituem um serviço MCP. O caminho de entrega ao agente real continua no aceite R5.
