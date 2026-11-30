# Relatório de implementação — 105-pasta-fontes-studio

## Baseline

- Branch: `105-pasta-fontes-studio`.
- Unity: `6000.3.25f1`, projeto `Freyja/`, cena ativa `Assets/_Project/Scenes/Ilha_Principal.unity`; a cena foi confirmada limpa antes da mudança.
- Seleção de pastas existente: `StudioProofExporter` usa o seletor nativo de pastas no Editor e `StudioProofSourceCatalog` persiste GUID/caminho. A interface web só filtra o catálogo publicado.
- Transformação existente: prévia e documento persistem posição, rotação e escala; não havia pivot separado.
- Checklist de requisitos da spec: 16/16 itens revisados.
- Console antes do primeiro recompile desta entrega: `compilationFailed=false`; havia `NullReferenceException` preexistente em `Freyja.Environment.CoastalGrass.LateUpdate()` (`Assets/_Project/Scripts/Environment/CoastalGrass.cs:81`). Cursor de trabalho para novas mensagens: `162575` na sessão Unity `575dc2256b984ea79af232c3a484c0ce`.
- Uma consulta inicial de console foi enviada com a sintaxe errada e registrou `No command named 'console get --level error'` na sequência 162575; esse erro de ferramenta não pertence à entrega. Não limpei o Console.

## Execução

Implementação concluída; aceite manual ponta a ponta permanece parcial.

### Implementado

- A interface permite solicitar separadamente pastas de animações e props; o serviço local autentica as requisições e só monta o diretório de bridge gravável no Docker.
- O monitor do Unity consome a solicitação na thread principal, exige Edit Mode, abre o seletor nativo, valida diretórios sob `Assets/` e persiste GUID/caminho pelo catálogo existente.
- A prévia tem modo de pivot com gizmo. O mesh mantém seu deslocamento visual, `localPivot` é opcional para documentos legados e o estado participa do histórico/rascunho da interface.
- A aplicação do encaixe mantém a posição efetiva do root para compatibilidade com o formato de transformações Unity existente; o asset de origem não é editado.

### Verificações executadas

- `npm test` em `Tools/FreyjaStudioProof/`: 22/22 testes aprovados.
- `node --check app.js`: aprovado.
- `docker compose config -q`: aprovado. Compose reconstruído; front local respondeu HTTP 200.
- Unity CLI 1.1.0 conectado ao Unity 6000.3.25f1. Recompile terminou com `compilationFailed=false`.
- EditMode assembly `Freyja.StudioProof.EditModeTests`: 23/23 testes aprovados.
- Console depois das verificações: ground truth sem erros novos (`consoleErrors=0`, `compilationFailed=false`); o buffer retém erros anteriores, incluindo CoastalGrass e uma falha de sintaxe de comando da ferramenta registrada no começo da sessão.
- `git diff --check`: aprovado. Nenhum `.meta` ou asset de conteúdo foi criado/alterado.
- No fluxo integrado, o seletor do Unity confirmou `Assets/_Project/Art/Props/StudioProof` e `Assets/_Project/Art/Moradores060/IvoBatista`, com GUIDs persistidos. Esses caminhos foram fixtures de teste e removidos da configuração local ao encerrar.
- No browser, o modo de pivot moveu o ponto para `x=0.1538`; Undo restaurou `(0,0,0)` e desabilitou o botão. A prévia do Studio permaneceu navegável.

### Aceite ainda pendente

- Não foram exercitados manualmente subpastas, duplicatas, pasta vazia, cancelamento, expiração, reinício/reabertura, nem preservação de rascunho ao trocar uma pasta.
- Não foi confirmado o ciclo pivot salvo/reaberto e aplicado ao Unity em Play Mode. O teste integrado de autoria usaria a credencial real do serviço; ela não foi inserida. Um servidor isolado de teste não recebeu os recursos e heartbeat do Unity principal, então não serve como evidência de aplicação.
- A tarefa T012 permanece aberta até comparar a posição/rotação/escala aplicada e verificar Undo no Unity. T008 e T013 permanecem abertas até os cenários manuais acima. Portanto, não integrei a branch à `main`.

### Higienização

- Removidos os dados locais temporários da seleção feita durante o teste; nenhuma pasta de origem foi modificada.
- Alterações não relacionadas preexistentes no roadmap, revisão arquitetural, anexos e spec 106 foram preservadas.
