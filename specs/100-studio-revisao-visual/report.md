# Relatório de validação · Freyja Studio R3

**Data:** 29/11/2026

**Branch:** `100-studio-revisao-visual`

**Estado:** implementação, validação e integração local concluídas.

**Integração:** commit de entrega `84310b9` é ancestral do merge commit `671963f` em `main`.

## Resultado

A R3 reúne a prévia animada e o gizmo existentes com busca e hierarquia do rig, histórico de autoria, reconciliação de revisões por ETag, confirmação observada pelo Unity e captura PNG identificável. O Unity continua sendo a autoridade para a confirmação de aplicação. Não houve alteração na cena ou em prefabs.

## Verificações

### Navegador e serviço

- Aceite manual da US1 no navegador a 1024 × 768: busca dos itens exportados, troca de mão e clip, pausa e navegação temporal, campos/gizmo, histórico e redimensionamento preservam a edição.
- Em duas sessões na cópia isolada do projeto, a revisão limpa foi adotada automaticamente. Com rascunho aberto, o conflito mostrou diferenças por campo; manter o rascunho rebaseou a edição sobre a ETag externa e permitiu salvar sem sobrescrever a revisão concorrente.
- Ao parar o serviço, a página indicou desconexão, desativou gravação/captura e conservou `posição X = 0,01`. Após reiniciar o serviço, reconectou, revalidou o documento e preservou o rascunho.
- Um GLB de prop corrompido na cópia temporária gerou diagnóstico de integridade, manteve o serviço marcado como conectado, bloqueou gravação/captura e preservou `X = 0,01`. Restaurar o GLB limpou o bloqueio por polling, preservou o rascunho e permitiu repetir a captura.
- Capturas salvas nos modos `detail` e `context`, além de uma captura de rascunho, retornaram PNG e sidecar JSON com clip, instante, geração, revisão ou hash do rascunho, câmera, dimensões e SHA-256.
- Duas capturas idênticas no mesmo ambiente produziram os mesmos bytes em cada preset: `detail` `18979db2fbafcf06bcc45391ed6966da326553850bac3ac55e4dd9a75b4f9d9d`; `context` `cf0d9f8d213b5a8af8179ddfed3e1c06a89d18137d63af1f2c8783944f1849b7`.
- A inspeção visual encontrou e corrigiu o pixel ratio do render target em Retina e o lado/enquadramento da vista detalhada, que inicialmente escondiam o attachment atrás do corpo. A repetição visual foi refeita após a correção.
- A suíte Node passou **14/14**. Cobriu autoria e histórico, leitura condicional, estado Unity, conflitos, captura válida, PNG malformado, dimensão, payload, revisão e geração obsoletas. `node --check` passou para `app.js`, `server.mjs`, `authoring-state.js` e `preview-scene.js`; `git diff --check` passou.

### Unity

- Unity CLI detectou o Editor principal pronto em `Freyja/`, versão `6000.3.25f1`.
- `unity recompile` terminou `up_to_date`, sem falha e com **0 erros / 0 avisos de compilação**.
- `StudioProofAttachmentImporterTests`: **10/10 Edit Mode** passaram, cobrindo hash, idempotência, Undo/Redo, rollback, binding ausente/duplicado, cena fechada, rig, transformação e invalidação no Play Mode.
- O monitor observou a aplicação como `applied` em `Ilha_Principal`, destino `world_ivo/collect_water`, documento `ivo-water-bucket-proof`, revisão `eacd329f-dc40-4871-94ee-f4c4d5e569b8`, geração `89b4e81a9cf74efca72652905ff2dbc0`; hash atual igual ao registrado e cena sem alterações não salvas. A API respondeu com essa confirmação enquanto o heartbeat estava válido.
- O Console do Editor reportou `compilationFailed: false`, **57 erros e 1 aviso** no estado acumulado. As entradas legíveis no fim do buffer são falhas de transporte do Unity Pipeline ao servir `/api/commands` durante consultas da CLI (`Connection reset by peer` / resposta depois dos headers); não são erros de compilação do importador. O histórico de avisos inclui timeouts da Account API e um aviso antigo de GUID duplicado da asmdef de testes, corrigido antes da compilação final. O Console não foi limpo.

## Limites e preservação

- Capturas locais aceitam até 2 megapixels e 8 MiB. Os arquivos de captura e o heartbeat são ignorados pelo Git; a interface não faz limpeza automática de capturas anteriores.
- A confirmação Unity expira depois de 5 segundos sem heartbeat e fica indisponível em Play Mode, cena fechada ou destino inválido.
- A validação de navegador, concorrência, desconexão e repetição usou cópias temporárias dos dados e assets; os servidores foram encerrados e as cópias removidas. O documento local de encaixe não foi alterado.
- A integração com cliente MCP e o catálogo ampliado continuam fora da R3, conforme a spec.
