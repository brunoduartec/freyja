# Feature Specification: Templates no Composer e reprodução da ação

**Feature Branch**: `129-template-in-composer`

**Created**: 2026-12-01

**Status**: Draft — planejada; implementação aguarda autorização explícita do usuário. Posição na fila: **logo depois da 118**, antes da 127, 128 e 119 (decisão do usuário em 01/12/2026, que a pediu primeiro como a última e depois a antecipou). Motivo: o template é o único lugar com posicionamento confiável do prop (alças, pivô 126, limite de tamanho 125, conversão de escala do osso); a Ação deve **reutilizá-lo**, e não ter um segundo editor de encaixe.

**Input**: Observações do usuário em 01/12/2026: (1) templates criados na aba **Template** (`.tooluse`, spec 120) não podem ser usados na aba **Ação**; (2) não há como "tocar" a ação para vê-la em sequência. Verificado: (1) nenhuma spec cobre — a 120 deixou "sequência de clips" fora de escopo; (2) a reprodução existe, mas depende do botão "Pré-visualizar sequência" no fim da coluna lateral, abrir uma ação não carrega a prévia e a timeline (117) só tem "Parar".

## User Scenarios & Testing

### User Story 1 — Usar um template como passo da ação (Priority: P1)

Na aba Ação, o autor clica em **Adicionar template**, escolhe um template salvo (ex.: "Pescar com vara") e uma de duas opções: **clip e prop** (o clip do template vira o segmento e o prop, a mão e o ajuste viram o prop da ação, com **Attach** no início e **Detach** no fim do segmento, editáveis depois) ou **só o prop** (usa o ajuste do template para o prop da ação sem inserir o clip, para usar a mesma vara em outros clips). A ação guarda uma **cópia** do ajuste, anotando de qual template e revisão veio, e avisa quando o template mudou. O encaixe na aba Ação fica **somente leitura**, com o botão **Editar no Template**, que abre a aba Template já com esse template.

**Why this priority**: O autor já ajusta prop e mão com cuidado na aba Template; refazer isso na Ação é retrabalho e fonte de diferença entre as duas telas.

**Independent Test**: Criar uma ação vazia, adicionar o template "Pegar balde" na Entrada e "Pescar com vara" na Execução de outra ação; salvar, reabrir e conferir clip, prop, mão, ajuste e eventos; alterar o template na aba Template e ver o aviso "template mudou · atualizar" na ação; atualizar e conferir.

**Acceptance Scenarios**:

1. **Given** um template salvo, **When** adicionado à ação, **Then** a ação ganha o segmento do clip e o prop com mão e ajuste convertidos para o formato da ação, e Attach/Detach nas bordas do segmento.
2. **Given** a ação já tem outro prop (enquanto a 119 não permitir vários), **When** o autor adiciona um template com prop diferente, **Then** o Studio explica o limite e oferece usar só o clip do template.
3. **Given** o autor escolhe "só o prop", **When** confirma, **Then** o prop da ação recebe mão e ajuste do template, sem segmento novo, e o autor define em que segmento vai o Attach/Detach.
4. **Given** um template com clip em loop (ex.: `Fishing01_Loop`), **When** adicionado, **Then** ele só é aceito na fase Execução, tocado uma vez por iteração; em Entrada/Saída é recusado com motivo.
5. **Given** o template mudou depois de usado, **When** a ação é aberta, **Then** aparece o aviso com a revisão nova; "Atualizar" reaplica clip, prop e ajuste sem mexer nos outros segmentos; "Manter" registra a escolha.
6. **Given** o mesmo template, **When** a ação é executada no Unity, **Then** o prop fica na mão na mesma posição que na aba Template (mesma conversão usada pelo `ToolUseTemplatePlayer`).

### User Story 2 — Tocar a ação de verdade (Priority: P1)

Abrir uma ação já carrega a prévia. A timeline tem **Reproduzir / Pausar / Parar** e **Repetir**; clicar ou arrastar na régua posiciona o cursor; o cursor percorre todas as faixas sincronizado com a prévia; durante a reprodução, a ação passa pelas fases e iterações e, opcionalmente, simula o término.

**Why this priority**: Sem isso o autor não vê a ação em sequência sem achar um botão escondido; é o teste visual básico de todas as specs anteriores.

**Independent Test**: Abrir "Pescar: lançar a vara" pela biblioteca e, sem clicar em mais nada, apertar Reproduzir na timeline: a prévia toca Entrada, iterações e Saída na ordem; clicar no meio da régua leva prévia e cursor ao mesmo instante; Repetir recomeça ao fim.

**Acceptance Scenarios**:

1. **Given** uma ação aberta, **When** a tela termina de carregar, **Then** a prévia da sequência já está pronta e o Reproduzir habilitado (sem "Pré-visualizar sequência").
2. **Given** reprodução, **When** o cursor avança, **Then** as faixas, o indicador de fase/iteração e a prévia mostram o mesmo instante.
3. **Given** a régua, **When** o autor clica ou arrasta, **Then** prévia e cursor vão ao instante; o teclado (←/→, Home/End, espaço) faz o mesmo.
4. **Given** uma ação "até o término", **When** Reproduzir está ativo com "Simular término em X s", **Then** a prévia toca a saída conforme a regra da 114.
5. **Given** edição durante a reprodução, **When** o rascunho muda, **Then** a prévia recarrega sem perder a posição.

## Edge Cases

- Template apagado ou com prop/clip fora das pastas `Tools` depois de usado.
- Template de outro rig de prévia (hoje só Ivo).
- Template com escala não uniforme ou pivô (126) — conversão deve preservar.
- Ação v1/v2 sem prop recebendo template com prop (vira v3+ explicitamente).
- Reprodução de ação sem segmentos; troca de ação durante a reprodução.

## Requirements

### Functional Requirements

- **FR-001**: Rota/ferramenta para listar templates `.tooluse` (já existe `/api/templates`) usada pela aba Ação; ação adicionada guarda `source: { templateId, revision }` no segmento.
- **FR-002**: Conversão única template → ação (mão, posição em metros no referencial da mão, rotação, tamanho, pivô) compartilhada entre Studio e Unity; a mesma regra do `ToolUseTemplatePlayer`.
- **FR-003**: Clips em loop aceitos só na Execução, tocados uma vez por iteração; demais fases recusam.
- **FR-004**: Aviso de template desatualizado com Atualizar/Manter; nada muda sozinho.
- **FR-004a**: Opção "só o prop" (sem clip) ao adicionar template.
- **FR-004b**: Na aba Ação, o encaixe do prop é somente leitura quando veio de template; "Editar no Template" abre `/?template=<arquivo>`. Encaixes sem template (ações antigas) continuam editáveis até serem vinculados a um template.
- **FR-005**: Abrir ação carrega a prévia; botão "Pré-visualizar sequência" removido.
- **FR-006**: Controles de reprodução na timeline (Reproduzir/Pausar/Parar/Repetir, simular término), régua clicável/arrastável e atalhos de teclado; cursor único compartilhado com a prévia.
- **FR-007**: MCP (116) aceita adicionar template a uma ação pelo mesmo caminho (parâmetro em `create_action`/`update_action` ou ferramenta `add_template_to_action`), sem regra duplicada.

### Key Entities

- **Template de ferramenta**: `.tooluse` (clip, prop, mão, ajuste) da 120.
- **Origem do segmento**: referência ao template e revisão usados.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Ação montada com 2 templates salva e reabre com clip/prop/mão/ajuste idênticos ao template (teste automatizado).
- **SC-002**: Prop na mão no Unity a ≤ 5 mm e ≤ 1° da posição obtida pelo `ToolUseTemplatePlayer` com o mesmo template.
- **SC-003**: Abrir ação e tocar exige 2 cliques (abrir, Reproduzir); régua e prévia ficam no mesmo instante em 100% dos pontos do check.

## Assumptions

- Vem logo depois da 118. Enquanto a 119 não existir, a ação tem um prop só; a 119 depois usa templates como origem de cada instância de prop.
- Templates continuam com Ivo como modelo de prévia.
