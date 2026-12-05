# Feature Specification: Simplificar a aba Ação do Studio

**Feature Branch**: `145-action-composer-simplify`

**Created**: 2026-12-04

**Status**: Draft — aguarda aprovação. Nenhum plano, tarefa ou código foi iniciado.

**Input**: avaliação da aba **Ação** (`Tools/FreyjaStudioProof/index.html`, `#panelAction`) feita em 04/12/2026: o painel da direita (340 px) empilha ~10 blocos e 35+ campos de uma vez. Parte da branch da 143 porque a `main` local não pôde ser usada (arquivos não versionados de outra entrega colidem); **o merge depende da 143 ser integrada**.

## Problema

Uma **Ação** é uma sequência de até 6 segmentos de clip, com deslocamentos ("Ir até"), até 3 props e eventos de attach/detach. O **Template** é só uma fonte opcional (clip + prop já encaixados) copiada para dentro da ação. Hoje a tela não deixa isso claro: nome, biblioteca, clip, "Ir até", template, resumo, ciclo de vida, props, encaixe local (8 campos) e eventos aparecem juntos, com 2–3 linhas de ajuda cada, e "Salvar ação" fica no fim de uma rolagem longa. Avisos de versão (v5/v6/v7) expõem um detalhe técnico ao autor.

## User Scenarios & Testing

### User Story 1 — Montar a sequência com um único "Adicionar" (Priority: P1)

O autor vê o nome da ação, a lista de segmentos com a duração total e **um botão "+ Adicionar"** com três opções: *Clip*, *Template* e *Ir até*. Cada opção abre só o seu pequeno formulário, no lugar, e fecha ao confirmar. Os três formulários fixos atuais deixam de ocupar o painel.

**Independent Test**: criar uma ação "clip + Ir até + clip" usando só o menu Adicionar; o resultado é idêntico (mesmo documento salvo) ao do fluxo antigo.

**Acceptance Scenarios**:
1. **Given** ação vazia, **When** o autor escolhe *Clip* no menu, **Then** aparecem só o seletor de clip e "Adicionar"; ao confirmar, o segmento entra e o formulário fecha.
2. **Given** ao menos um segmento, **When** escolhe *Ir até*, **Then** aparecem destino, posição ("Inserir depois de") e duração estimada; as regras atuais (sem dois deslocamentos seguidos, sem Execução com repetição) continuam, com a razão mostrada na própria opção desabilitada.
3. **Given** templates salvos, **When** escolhe *Template*, **Then** vê template, o que adicionar e a fase; sem templates, a opção explica em uma linha e leva à aba Template.
4. **Given** qualquer opção aberta, **When** o autor pressiona Esc ou troca de opção, **Then** o formulário fecha sem alterar a ação.

### User Story 2 — Props e Repetição recolhidos até serem necessários (Priority: P1)

Abaixo da sequência há dois grupos **recolhidos**: **Props e eventos** e **Repetição**. Props e eventos mostra a lista de props; cada prop expande para âncora e momentos de attach/detach, e o **encaixe local** (posição, rotação X/Y/Z/W, escala) fica em "Ajuste fino", recolhido. Props vindos de template mostram só o link "Editar no Template". Repetição mostra o modo e, só quando aplicável, iterações e prazo; "Janela do preview", "Pedir término" e "Simular cancelamento" vão para a barra de teste junto do preview. Cada cabeçalho mostra um resumo de uma linha ("2 props · 1 evento", "Repetir 3×").

**Independent Test**: abrir uma ação v7 salva com props e repetição; o painel carrega com os grupos recolhidos e os resumos corretos; expandir e editar produz o mesmo documento do fluxo antigo.

**Acceptance Scenarios**:
1. **Given** ação sem props, **Then** o grupo mostra "Nenhum prop" e um único passo para adicionar (template ou prop preparado).
2. **Given** ação com erro de validação num grupo recolhido, **Then** o cabeçalho sinaliza o erro e o grupo se abre ao clicar em "Salvar".
3. **Given** modo de repetição "Uma vez", **Then** iterações e prazo não aparecem.

### User Story 3 — Salvar e abrir sempre ao alcance (Priority: P2)

Um **rodapé fixo** do painel mantém "Salvar ação", o status e o indicador "não salvo". As **ações salvas** saem do corpo do formulário e viram um seletor no topo ("Nova ação · Abrir…") com busca; "Abrir por ID" fica dentro dele como atalho avançado.

**Independent Test**: com o painel rolado até o fim, "Salvar ação" continua visível e salva; abrir uma ação pelo seletor e por ID produz o mesmo estado.

### User Story 4 — Versão do documento sem pergunta (Priority: P2)

O autor não vê mais as confirmações "Atualizar para v6/v7" nem o botão "converter para v5". A versão sobe automaticamente quando o recurso usado a exige (deslocamento → v6, segunda instância de prop → v7, velocidade/trecho → v5) e **nunca desce**; ações que não usam o recurso permanecem na versão atual. A versão aparece apenas como texto discreto no rodapé.

**Independent Test**: inserir "Ir até" numa ação v5 sem confirmação; o documento salvo é v6 e as ações v5 intocadas continuam v5.

## Edge Cases

- Ação já salva em v5/v6/v7: abre e salva sem mudar de versão se nada novo for usado.
- Dois "Adicionar" abertos ao mesmo tempo: só um formulário aberto por vez.
- Grupo recolhido com alterações não salvas: o indicador "não salvo" da aba continua valendo.
- Tela estreita (< 1100 px): o rodapé fixo não cobre o último campo editável (padding inferior).
- Teclado e leitor de tela: menu Adicionar e grupos recolhíveis usam `button` com `aria-expanded`/`aria-controls`; Esc fecha o menu.

## Requirements

### Functional Requirements

- **FR-001**: Os formulários de clip, template e "Ir até" são abertos sob demanda por um único menu "+ Adicionar"; um aberto por vez.
- **FR-002**: Props e eventos e Repetição são grupos recolhidos por padrão, com resumo de uma linha no cabeçalho e sinalização de erro.
- **FR-003**: O encaixe local (8 campos) fica em "Ajuste fino" recolhido; props de template continuam somente leitura com o link para a aba Template.
- **FR-004**: "Janela do preview", "Pedir término" e "Simular cancelamento" passam para a barra de teste do preview, sem mudar o comportamento.
- **FR-005**: Rodapé fixo com "Salvar ação", status e indicador de não salvo; "Voltar ao preview atual" permanece junto dele quando aplicável.
- **FR-006**: Seletor "Nova ação · Abrir…" com busca por nome, paginação ("Carregar mais") e "Abrir por ID" como atalho avançado.
- **FR-007**: Elevação de versão automática e monotônica (nunca desce); remove os avisos `gotoUpgradeNotice`, `propV7Confirm` e o botão `convertActionV5`. A lógica de elevação continua em função pura testada.
- **FR-008**: Cada bloco de ajuda é reduzido a no máximo uma linha visível; o restante vai para `title`/tooltip. Resumo (duração total, segmento atual, estado do prop) numa linha no cabeçalho da sequência.
- **FR-009**: **Mantidos** os IDs dos elementos usados pelos `ui-*.check.mjs`, pela API e pelo MCP; mudanças são de visibilidade e agrupamento. Sem alteração em API, MCP, schema do documento, Unity, timeline ou preview.
- **FR-010**: Acessibilidade: ordem de foco lógica, `aria-expanded` nos grupos e no menu, foco devolvido ao botão ao fechar.

### Key Entities

- **Ação**: sequência de segmentos (clip ou deslocamento) com fases, props e eventos; documento versionado v1–v7, inalterado.
- **Grupo recolhível**: contêiner de UI (Props e eventos, Repetição, Ajuste fino) com resumo e estado aberto/fechado, sem persistência no documento.

## Success Criteria

- **SC-001**: Ao abrir a aba com uma ação nova, o painel mostra no máximo **5 controles interativos** acima da dobra (nome, abrir ação, "+ Adicionar", e os cabeçalhos dos dois grupos), contra ~35 campos hoje.
- **SC-002**: Criar "clip + clip + salvar" leva o mesmo número de cliques ou menos que hoje; "Salvar ação" está visível sem rolagem em 1300×650.
- **SC-003**: Zero confirmações de versão no fluxo; o documento salvo equivale ao do fluxo antigo (mesmos bytes para as mesmas entradas), verificado nos testes de ação existentes.
- **SC-004**: Suítes Node do Studio sem regressão; `ui-action-*.check.mjs` e `ui-template-in-action.check.mjs` passam, ajustados apenas em visibilidade/expansão. Verificação por captura em 1300×650 inspecionada.

## Assumptions

- O autor aceitou a elevação automática de versão (resposta de 04/12/2026 à pergunta da avaliação); se a decisão mudar, a US4 sai desta spec sem afetar as demais.
- A timeline já existe (spec 129); mover a lista de segmentos para ela (painel só com propriedades do item selecionado) fica para **backlog**, depois de medir esta entrega.
- Sem mudança de aparência do preview nem das outras abas (Biblioteca, Encaixe, Template, Rotina).
