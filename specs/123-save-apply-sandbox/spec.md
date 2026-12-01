# Feature Specification: `ui-save-apply` sem deixar alterações na cena do jogo

**Feature Branch**: `123-save-apply-sandbox`

**Created**: 2026-12-01

**Status**: Draft — aguardando aprovação do usuário

**Input**: Pendência das entregas 121 e 122. Cada execução de `ui-save-apply.check.mjs` aplica encaixes de teste na `Ilha_Principal.unity` (diff de 8 linhas) e cria documentos em `Studio/Attachments/`. Hoje é preciso reverter à mão (`git checkout`, apagar arquivos, recarregar a cena no Editor).

## Contexto observado

- A cena principal e o destino `world_ivo` estão fixos em `StudioProofAttachmentState`, `StudioProofAttachmentImporter` e `StudioProofApplicationMonitor`, e a aplicação **salva** a cena. O teste precisa desse caminho real para valer.
- O Unity já recebe pedidos do Studio por arquivos em `Freyja/Library/FreyjaStudioBridge/`, lidos a cada atualização do Editor (`StudioProofApplicationMonitor`). O teste roda na mesma máquina e pode escrever ali.

## Abordagem proposta: sessão de teste com restauração pelo Unity

1. **Início:** o teste grava `test-session-request.json` (`begin`). O Unity recusa se a cena principal tiver alterações não salvas; senão, copia `Ilha_Principal.unity` para `Library/FreyjaStudioBridge/test-session/` e confirma.
2. **Durante:** o teste roda como hoje (salvar, aplicar, idempotência) e anota os IDs dos documentos que criou.
3. **Fim (sempre, inclusive em falha):** o teste apaga os próprios documentos (`.json` e `.meta`) e grava `end`. O Unity restaura a cópia da cena, atualiza os assets, recarrega a cena e confirma com o hash do arquivo restaurado.
4. **Se o teste morrer no meio:** a cópia continua guardada. O Unity avisa no Console ao detectar uma sessão aberta há mais de 15 minutos ou ao reabrir o Editor, e oferece o menu **Freyja › Studio › Restaurar cena do teste**. Ele não restaura sozinho, para não apagar edições suas feitas depois.

**Alternativa descartada:** uma cena de teste dedicada. Ela também seria salva a cada execução, deixando diffs no Git, e exigiria parametrizar a cena fixa em três arquivos.

## User Scenarios & Testing

### User Story 1 — Rodar o teste sem sujar o projeto (P1)

**Acceptance Scenarios**:

1. **Given** cena principal salva e `Attachments/` sem documentos de teste, **When** `ui-save-apply.check.mjs` termina (passando ou falhando), **Then** `git status` não mostra a cena nem documentos novos, e a cena aberta no Editor está sem alterações.
2. **Given** a cena com alterações não salvas, **When** o teste começa, **Then** ele para antes de salvar qualquer coisa, com mensagem clara.
3. **Given** uma sessão interrompida, **When** o autor usa o menu de restauração, **Then** a cena volta à cópia do início.

## Requirements

- **FR-001**: Pedido `begin`/`end` em arquivo no bridge, com `requestId`, resposta e hash da cena (padrão dos pedidos existentes).
- **FR-002**: O teste remove só os documentos que criou (pelos IDs registrados), nunca outros.
- **FR-003**: A restauração verifica que o arquivo restaurado tem o hash da cópia; em divergência, falha sem tentar de novo.
- **FR-004**: Menu de restauração manual e aviso no Console para sessão abandonada.
- **FR-005**: README e comentário do teste deixam de mandar reverter à mão.

## Success Criteria

- **SC-001**: Duas execuções seguidas de `ui-save-apply.check.mjs` com 17/17 e `git status` limpo depois de cada uma.
- **SC-002**: Execução interrompida (processo encerrado no meio) recuperada pelo menu, com a cena igual à do início.

## Assumptions

- Fora do escopo: mudar o destino de aplicação, aplicar em Play Mode ou usar outra cena.
- A cópia fica em `Library/`, fora do Git, como o restante do bridge.
