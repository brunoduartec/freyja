# Feature Specification: Templates de uso de ferramenta no Freyja Studio

**Feature Branch**: `120-tool-use-templates`

**Created**: 2026-12-01

**Status**: Aprovada pelo usuário em 2026-12-01 ("Aprovo")

**Input**: Avaliação de usabilidade do Freyja Studio (seleção de pastas, 15 seletores no Encaixe, prévia quebrada no atalho Biblioteca → Encaixe, encaixe preso ao Ivo). O pedido é criar templates de uso de ferramenta, e não uma animação por personagem: um arquivo que se salva no Studio e se abre no Unity, com pastas fixas para props e animações, só o Ivo como modelo de prévia e menos opções na tela.

## User Scenarios & Testing

### User Story 1: Criar e salvar um template (Priority: P1)

O autor abre o Studio, escolhe uma animação e um prop nas listas (vindas das pastas fixas), escolhe a mão, ajusta o prop com as alças e salva com um nome.

**Independent Test**: Abrir `http://127.0.0.1:18009/`, escolher `PickUp_Table` e `WaterBucket`, ajustar, nomear e salvar. O arquivo `.tooluse` aparece em `Assets/_Project/Studio/Templates/`.

**Acceptance Scenarios**:

1. **Given** as pastas `Art/Animations/Tools` e `Art/Props/Tools`, **When** o Studio abre, **Then** lista todas as animações e todos os props dessas pastas, sem pedir que o autor escolha pastas ou modelo.
2. **Given** um rascunho sem nome, **When** o autor tenta salvar, **Then** o botão fica desativado e o motivo é informado.
3. **Given** um template salvo, **When** o autor o reabre pelo seletor ou por `?template=`, **Then** animação, prop, mão e ajuste voltam iguais.

### User Story 2: Abrir e usar o template no Unity (Priority: P1)

O Unity importa o `.tooluse` sozinho como `ToolUseTemplate` (sem diálogo). `ToolUseTemplatePlayer` aplica o template em qualquer humanoide: prende o prop na mão e toca o clip.

**Independent Test**: Em Play Mode, aplicar o template salvo em uma personagem diferente do Ivo e conferir pela câmera real que o prop fica na mão, no tamanho real.

### User Story 3: Novos assets aparecem sozinhos (Priority: P2)

Ao colocar um prop ou animação nas pastas `Tools`, o Unity prepara a prévia (GLB com Ivo) automaticamente. Também é possível preparar pelo menu **Freyja › Studio › Preparar ferramentas para o Studio**.

## Edge Cases

- Prop ou animação de um template saiu das pastas `Tools`: o Studio avisa ao abrir, e o importador Unity registra um aviso.
- Dois autores gravando o mesmo arquivo: `If-Match` recusa a gravação com o ETag antigo (409).
- Nome já usado por outro arquivo: a criação é recusada (409).
- Ossos de rigs Mixamo têm escala ~100 em relação ao personagem. O template guarda o ajuste em metros no referencial da mão e converte pela escala medida do osso.

## Requirements

- **FR-001**: Pastas fixas: modelos = pasta do Ivo; animações = `Assets/_Project/Art/Animations/Tools`; props = `Assets/_Project/Art/Props/Tools`. Os FBX de terceiros não são alterados; os clips usados são cópias `.anim`.
- **FR-002**: Formato `.tooluse` (JSON, `kind: freyja.tooluse`, `schemaVersion: 1`) com referências Unity (GUID + localFileId) de animação e prop, mão (`RightHand`/`LeftHand`), posição em metros, quaternion e tamanho (1 = tamanho real) no referencial da mão.
- **FR-003**: `ScriptedImporter` gera `ToolUseTemplate`; `ToolUseTemplatePlayer` aplica o template a qualquer Animator humanoide sem alterar o asset.
- **FR-004**: Tela única em `/`: template, nome, animação, prop, mão, Mover/Girar/Tamanho, Restaurar e Salvar. Os valores numéricos ficam recolhidos. O Studio anterior continua em `/avancado`.
- **FR-005**: A API de templates (`/api/tools`, `/api/templates`) não exige chave de autoria, porque o servidor já restringe Host, Origin e Fetch-Site ao loopback.
- **FR-006**: Corrigir a prévia quebrada (osso não encontrado por nome deduplicado pelo GLTFLoader) e o polling de 1 req/s em documento inexistente.

## Success Criteria

- **SC-001**: Criar, salvar e reabrir um template sem escolher pastas ou modelo.
- **SC-002**: Template importado no Unity com os mesmos valores do Studio.
- **SC-003**: Template aplicado em humanoide diferente do Ivo, em Play Mode, com o prop na mão no tamanho real (verificado pela câmera).

## Assumptions

- Fora do escopo: vários props (119), sequência de clips, outros personagens de prévia e uso nas rotinas de NPC.
- Os rigs-alvo compartilham a orientação Mixamo da mão; rigs com eixos diferentes podem exigir ajuste.
