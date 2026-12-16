# Feature Specification: Fluxo guiado do editor de pontos de interação

**Feature Branch**: `141-interaction-guided-flow`

**Created**: 2026-12-03

**Status**: Draft — aguarda aprovação. Nenhum plano, tarefa ou código foi iniciado.

**Input**: [estudo de redução de passos](../../133-interaction-point-editor-visual/estudo-reducao-passos.md), primeiro pacote (P1, P2, P10, Ctrl+S). Parte da branch da 133 porque a tela `/interacao` só existe lá; **o merge depende da 133 ser aceita**.

## User Scenarios & Testing

### User Story 1 — Começar a editar um objeto em um clique (Priority: P1)

Hoje o autor escolhe o objeto, digita um Id, opcionalmente um nome e clica "Criar rascunho"; se já existe perfil, precisa notar e usar outro botão. Com esta entrega, escolher o objeto e clicar **"Editar este objeto"** abre o perfil existente ou cria o rascunho, com Id e nome já sugeridos.

**Independent Test**: com o catálogo do banco, sem digitar nada, um clique cria o rascunho `banco-…` com os slots do Unity; salvar e repetir o clique abre o perfil salvo.

**Acceptance Scenarios**:
1. **Given** objeto sem perfil, **When** o autor clica "Editar este objeto", **Then** nasce um rascunho com Id e nome derivados do objeto e os slots semeados do Unity.
2. **Given** objeto com exatamente um perfil salvo, **When** clica, **Then** o perfil abre (com a confirmação de descarte já existente se houver alterações).
3. **Given** objeto com mais de um perfil, **When** clica, **Then** nada é aberto sozinho: a tela pede para escolher na lista "Perfil salvo".
4. **Given** Id sugerido já em uso, **When** o rascunho nasce, **Then** o Id recebe sufixo (`-2`, `-3`…) e continua válido.
5. **Given** o autor quer outro Id ou nome, **When** edita os campos antes de clicar, **Then** o valor digitado vence a sugestão.

### User Story 2 — Saber o próximo passo (Priority: P2)

Uma linha na tela diz o próximo passo conforme o estado ("Escolha um objeto", "Escolha a ação do slot", "Carregue a reprodução para ver o personagem", "Salve o perfil"), sem alterar nada sozinha.

**Independent Test**: percorrer o fluxo e conferir que o texto muda a cada estado e some quando não há pendência.

**Acceptance Scenarios**:
1. **Given** rascunho com slot sem ação, **Then** a dica manda escolher a ação.
2. **Given** slot com ação e uso, sem reprodução carregada, **Then** a dica manda carregar a reprodução.
3. **Given** alterações não salvas, **Then** a dica manda salvar; **Given** nada pendente, **Then** não há dica.

### User Story 3 — Salvar pelo teclado (Priority: P2)

`Ctrl+S` (`Cmd+S` no macOS) salva o perfil, inclusive com o foco num campo, sem abrir o diálogo de salvar da página.

**Independent Test**: editar um campo numérico e usar o atalho; o perfil sobe com a revisão esperada e o 412 mantém o rascunho como hoje.

## Edge Cases

- Catálogo sem objetos ou sem autoria conectada: o botão fica desabilitado e a tela explica como hoje.
- Nome do objeto com acentos, espaços ou símbolos: o Id sugerido sempre cumpre a regra atual (2–64, minúsculas, números, `_`, `-`).
- Ctrl+S com perfil inválido ou durante um arrasto: mesmo comportamento do botão "Salvar perfil".

## Requirements

### Functional Requirements

- **FR-001**: Função pura e testada que sugere Id e nome a partir do objeto do catálogo e da lista de perfis existentes, sempre válida e única.
- **FR-002**: Botão "Editar este objeto" substitui o par "Criar rascunho"/escolha manual; abre ou cria conforme as regras da US1, sem mudar o contrato da API nem o formato do perfil.
- **FR-003**: Os campos Id e nome continuam editáveis e opcionais; o valor digitado prevalece.
- **FR-004**: Dica de próximo passo derivada só do estado do editor (função pura e testada); não grava nem altera o perfil.
- **FR-005**: Atalho de salvar reutiliza o caminho de salvamento existente (validação, `If-Match`, 412).
- **FR-006**: Sem alteração em Unity, API, schema do perfil, reprodução ou paridade de captura.

## Success Criteria

- **SC-001**: Criar o rascunho do banco leva **2 ações** (escolher o objeto, clicar) e **0 digitações**, contra 4 ações e 1–2 digitações hoje.
- **SC-002**: Testes Node cobrem sugestão (acentos, colisão, regra de Id), decisão abrir/criar/escolher e a dica por estado; suíte do Studio sem regressão (≥ 473) e `ui-interaction-editor.check.mjs` atualizado.
- **SC-003**: A linha de base do fluxo antigo (passos contados) fica registrada no relatório para comparar com o T010 da 133.

## Assumptions

- Ações sugeridas, reprodução automática, memória por objeto e slot espelhado (P3–P5, P9) ficam para outra spec, depois de medir a linha de base.
- "Perfil do objeto" é identificado pelo `prefabGuid` + `fileId` do objeto, como já usa a tela.
- A branch é derivada da 133; se a 133 mudar antes do aceite, esta é rebaseada.
