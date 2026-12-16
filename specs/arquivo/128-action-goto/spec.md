# Feature Specification: Passo de deslocamento (goto) na ação

**Feature Branch**: `128-action-goto`

**Created**: 2026-12-01

**Status**: Draft — replanejada em 01/12; aguarda aprovação da spec antes de planejar tarefas e implementar

**Input**: Pedido do usuário em 01/12/2026: "senti falta de um tipo de ação chamada goto, em que o personagem anda até um lugar". Decisões do usuário: destino por **papel simbólico** (alvo da atividade, aproximação/pose do slot, entrega, casa) **ou** por **local nomeado**; no Unity o goto **vira passos `move_to` da receita** ao publicar. Depende de 114 (fases), 115 (publicador) e 117 (timeline em faixas), todas na `main`. Replanejada em 01/12 depois de 117, 118, 127 e 129 e da validação de 01/12 no Unity.

## User Scenarios & Testing

### User Story 4 — Pontos "em frente" a toda construção e à praia (Priority: P1)

O autor escolhe como destino do "Ir até" a **frente** de qualquer construção — as 12 casas (B1–B4, A1–A4, L1–L4), a Venda, a Oficina, o Salão comunitário, a Igreja e o Armazém do cais — ou pontos da **praia** e o **poço** (`StoneWell_CollectWater`), e o personagem anda até lá. Cada destino é um ponto do `NpcLocationRegistry`, com id estável (`front_<construção>`, `beach_<trecho>`), posicionado diante da porta, na NavMesh e voltado para a construção.

**Why this priority**: Sem pontos, "Ir até um local" só alcança os poucos já registrados (`square_largo`, `beach_east_path`, `pier_fishing_point`, casas dos 3 NPCs).

**Independent Test**: No seletor de locais aparecem os pontos de todas as construções e da praia; para cada um, um teste Edit Mode confirma que o ponto está na NavMesh, filho da rede de waypoints e com caminho desde `square_largo`; em Play Mode o Ivo anda até a frente da Igreja, da Venda e de uma casa.

**Acceptance Scenarios**:

1. **Given** a `Ilha_Principal`, **When** o autor abre o seletor de locais, **Then** vê um ponto "frente" para cada uma das 17 construções pontos de praia e o ponto do poço, agrupados por região.
2. **Given** um ponto de construção, **When** o NPC chega, **Then** fica diante da porta, voltado para a construção, sem atravessar paredes.
3. **Given** a cena aberta sem algum ponto esperado, **When** o validador roda, **Then** aponta a construção sem ponto, sem inventar posição.


### User Story 1 — Compor ação com deslocamento (Priority: P1)

O autor adiciona à ação um passo **Ir até** entre clips e escolhe o destino: um papel (alvo da atividade, aproximação do slot, pose do slot, entrega) ou um local nomeado do mundo. Exemplo: pegar o balde → **ir até a entrega** → soltar o balde. A timeline mostra o deslocamento como bloco próprio, com duração estimada.

**Why this priority**: Rotinas reais quase sempre envolvem andar com algo na mão (coletar água, levar peixe ao mercado). Hoje o deslocamento só existe escrito à mão na receita.

**Independent Test**: Criar "Buscar água": entrada `PickUp_Table` (attach do balde), **Ir até · entrega**, saída `FishingThrow01` ou outro clip de soltar (detach); salvar, reabrir e conferir destino, ordem e eventos; trocar o destino para o local nomeado `village_square` e salvar de novo.

**Acceptance Scenarios**:

1. **Given** uma ação, **When** o autor insere "Ir até" com um papel ou um local, **Then** ela é salva e reaberta com o mesmo destino e posição na sequência.
2. **Given** um prop anexado antes do deslocamento, **When** a ação é revisada, **Then** a faixa do prop atravessa o bloco de deslocamento (o prop vai na mão).
3. **Given** "Ir até" dentro de um Loop "até o término", ou dois deslocamentos seguidos, ou local inexistente, **When** salva, **Then** é recusado com motivo e a última revisão fica intacta.
4. **Given** ações v1–v4 existentes, **When** lidas, **Then** não mudam de significado.

### User Story 2 — Publicar como receita com move_to (Priority: P1)

Ao publicar (115), a ação é dividida em trechos: cada "Ir até" vira `move_to` (com os passos de busca/reserva de slot quando o destino for aproximação/pose, e de waypoints quando for entrega), e cada trecho de animação vira `play_animation studio:<id>#<trecho>`. O NPC anda com a navegação existente e segue a ação.

**Why this priority**: É o que leva o deslocamento ao jogo sem um segundo sistema de navegação.

**Independent Test**: Publicar "Buscar água" e conferir a receita gerada (passos e ordem); validar no loader e no Schedule Editor; publicar de novo → no-op.

**Acceptance Scenarios**:

1. **Given** uma ação com N deslocamentos, **When** publicada, **Then** a receita tem os `move_to` (e passos de slot/waypoint necessários) nas posições certas, e trechos `studio:<id>#k` que juntos cobrem toda a ação, sem lacunas.
2. **Given** destino local nomeado, **When** publicada, **Then** o `move_to` leva esse local; local que não existe na cena é diagnosticado pelo validador do Schedule Editor.
3. **Given** a mesma revisão, **When** republicada, **Then** no-op; revisão nova mostra o diff.

### User Story 3 — Executar no Unity levando o prop (Priority: P1)

Em Play Mode, o NPC executa o primeiro trecho, anda até o destino com o prop na mão, executa o trecho seguinte e termina limpo. Cancelar durante o deslocamento solta o prop e libera reservas.

**Why this priority**: Prova que o prop pertence à execução inteira, e não a cada trecho.

**Independent Test**: Fixture com NPC, ponto de entrega e o balde; rodar a atividade publicada; observar o balde na mão durante o deslocamento e solto no fim; repetir cancelando no meio do caminho e com troca de rotina.

**Acceptance Scenarios**:

1. **Given** a atividade publicada, **When** executa, **Then** os trechos rodam em ordem, o NPC usa a locomoção existente entre eles e o prop permanece anexado entre attach e detach, mesmo atravessando o `move_to`.
2. **Given** cancelamento, falha de caminho ou desativação durante o deslocamento, **When** ocorre, **Then** prop e reservas são liberados imediatamente.
3. **Given** atividades legadas (`collect_water`, `fish`), **When** executadas, **Then** não mudam.

### User Story 5 — Moradores andando pelo mapa (Priority: P1, última entrega da spec)

Ao final desta spec, todos os personagens humanoides do mapa **exceto Ivo, Helena e Luana** (e exceto o Protagonista, que é o jogador) têm uma rotina de **ficar andando pelo mapa**: caminham entre pontos e regiões (praça, frentes de construção, praia, cais, poço) e param um tempo em cada um. Hoje são 13, estáticos na cena sob `Island023`: Duda Neves, Elisa Neves, Sara Faria, Nuno Pires, Teresa, Tomas Faria, Amiga Coral, Bento, Amélia Faria, Amigo Verde, Mauro Neves, Joaquim Neves e Artur.

**Why this priority**: A ilha só parece viva se os moradores se movem; o goto, os pontos de frente e o publicador entregam a base para isso.

**Independent Test**: Em Play Mode, deixar o relógio correr: os 13 personagens se movem pela NavMesh entre pontos diferentes, sem atravessar construções, sem ficar parados no lugar e sem colidir de forma travada; Ivo, Helena e Luana mantêm as agendas atuais.

**Acceptance Scenarios**:

1. **Given** a `Ilha_Principal` em Play Mode, **When** o relógio avança, **Then** cada um dos 13 personagens alterna entre andar até um ponto (praça, frente de construção, praia, cais, poço) e esperar alguns segundos, repetidamente durante o dia.
2. **Given** agendas distintas por personagem, **When** observadas, **Then** os trajetos não são idênticos (pontos e esperas variam por personagem) e respeitam a região de moradia/trabalho quando houver.
3. **Given** um personagem com papel de cena (Bento na venda, Nuno e os amigos no cais, diálogos), **When** o diálogo ou a animação própria dele é acionado, **Then** a rotina pausa e retoma sem deixá-lo preso nem em posição errada (ou, se o sistema de diálogo não permitir, o personagem é registrado como exceção justificada em `report.md`).
4. **Given** Ivo, Helena e Luana, **When** o jogo roda, **Then** suas agendas e comportamentos não mudam.

## Edge Cases

- Construção sem porta identificável no prefab: o ponto cai na frente da bounding box e o validador marca "revisar posição".
- Casa isolada (L4) ou escada/encosta onde a NavMesh não chega até a porta: ponto no ponto navegável mais próximo, com aviso.
- Cena aberta sem a `Ilha_Principal` (ferramenta e lista de locais indisponíveis): o seletor avisa e usa a última lista exportada.

- Destino inalcançável (sem caminho na NavMesh) → falha com motivo do `move_to` e limpeza.
- Deslocamento como primeiro ou último passo da ação.
- "Ir até · pose" sem "aproximação" antes (exige reserva de slot).
- Local nomeado renomeado/removido da cena depois da publicação.
- Prop anexado sem detach até o fim da ação (regra da 109: termina desanexado).
- Captura da ação pelo MCP (116) num instante dentro do deslocamento.

## Requirements

### Functional Requirements

- **FR-001**: Segmento de deslocamento (`kind: "goto"`) com destino `role` (`target`, `approach`, `pose`, `delivery_target`) **ou** `location` (id de **ponto** do `NpcLocationRegistry`, ex.: `pier_fishing_point`, `square_largo`); exatamente um dos dois. "Casa" é coberta por `delivery_target` quando a atividade entrega em casa (`deliveryTargetId: home`).
- **FR-002**: Regras: não pode haver dois deslocamentos seguidos; com repetição `until_stop` ou `count`, o deslocamento só pode ficar na Entrada (nunca na Execução nem na Saída); trechos não finais tocam uma vez e só o último repete; `pose` exige `approach` antes na mesma ação; demais regras de fase da 114 valem.
- **FR-003**: Preview/timeline: bloco "Ir até · <destino>" com duração **estimada** (padrão 3 s, editável só para prévia, não usada no jogo), locomoção representada por pose parada ou clip de caminhada se houver no catálogo, prop acompanhando; captura do MCP aceita instantes dentro do bloco.
- **FR-004**: Lista de locais nomeados exportada pelo Unity (pontos do `NpcLocationRegistry` da `Ilha_Principal`, com id e região) para o seletor do Composer e a validação da API. Regiões (`village_square`, `beach`) **não** são destinos válidos de `move_to`: a validação recusa com a explicação (aprendizado de 01/12: `destination_unavailable`).
- **FR-005**: Publicador (115) divide a ação em trechos e gera os passos de receita conforme o destino; `play_animation` aceita `studio:<id>#<k>`; `move_to` com `point: <id do ponto>` já é aceito pelo loader e pelo runtime (`TryResolvePoint`), então o local nomeado **não exige campo novo** na receita.
- **FR-006**: Runtime: `studio:<id>#k` toca só o trecho k; o prop e a reserva pertencem à execução inteira da atividade e só saem no detach, no fim ou na limpeza.
- **FR-007**: API, UI e MCP usam o mesmo documento e validação; v1–v4 inalterados.

- **FR-008**: Pontos de frente: uma ferramenta de Editor cria/atualiza, para cada construção em "Construções — 12 casas e 5 serviços", um ponto `front_<id>` (porta detectada pelo prefab ou ajustada à mão; fallback: frente da bounding box), amostrado na NavMesh, filho da rede de waypoints (exigência do registro) e registrado com região própria (`home_<id>`/`service_<id>`); pontos de praia `beach_west`, `beach_center` e `beach_east` (o `beach_east_path` atual permanece) e `well_water`, ao lado do poço (`StoneWell_CollectWater`, na posição da aproximação do slot, em torno de (-3,5; 7,0; -3,0)), para levar o personagem até o poço buscar água; o trecho "buscar água" continua podendo usar o papel `approach`/`pose` do slot quando precisar do posicionamento exato do balde. Idempotente e preservando ajustes manuais.
- **FR-009**: Validador (Edit Mode, também chamado pelo Schedule Editor): toda construção tem ponto `front_*`, todo ponto está na NavMesh, é filho da rede de waypoints e tem caminho a partir de `square_largo`.

- **FR-010**: Os 13 personagens humanoides restantes ganham integração de NPC (controlador de atividade, portas Unity, locomoção, `NavMeshAgent`, id `world_<nome>`) e um arquivo de agenda em `NpcScheduling/Data/npcs/world_integration/` com a atividade de caminhar entre pontos registrados (usando as receitas existentes de `wander` por região e/ou ações Studio com goto para pontos, conforme o que for mais estável), com esperas e variação por personagem; Ivo, Helena e Luana e o Protagonista não mudam.
- **FR-011**: Pausa/retomada com diálogo e com as animações próprias (Bento animado, cena do cais): a rotina cede e retoma; exceções ficam documentadas.
- **FR-012**: Desempenho: 16 NPCs ativos sem queda perceptível de quadros (medir com o profiler do Editor e registrar).

### Key Entities

- **Deslocamento**: segmento sem clip, com destino (papel ou local) e duração estimada de prévia.
- **Trecho**: sequência contígua de segmentos de animação entre deslocamentos; unidade de `play_animation` na receita.
- **Local nomeado**: ponto do `NpcLocationRegistry` com id estável.

## Success Criteria

### Measurable Outcomes

- **SC-001**: "Buscar água" composta, salva, reaberta e publicada; receita gerada aceita pelo loader e pelo Schedule Editor.
- **SC-002**: Em Play Mode, o prop fica anexado durante 100% do deslocamento e é liberado no fim e em cancelamento no meio do caminho.
- **SC-003**: Definições inválidas (goto em loop, gotos seguidos, `pose` sem `approach`, local inexistente) recusadas sem alterar a revisão salva.
- **SC-005**: As 17 construções, o poço e 3 trechos de praia têm ponto válido (NavMesh, rede, caminho); em Play Mode o NPC chega à frente da Igreja, da Venda, de uma casa e do poço.
- **SC-006**: Em Play Mode por pelo menos 3 min de relógio acelerado, os 13 personagens se movem (deslocamento > 5 m cada), nenhum fica preso ou atravessa construções, e as agendas de Ivo, Helena e Luana ficam iguais.
- **SC-004**: Legados e ações v1–v4 continuam passando.

## Assumptions

- A navegação, a reserva de slot e os waypoints continuam sendo os do jogo; o goto não cria navegação nova.
- A versão de schema é a **v6** (118 usou a v5); a 119 (vários props) passa para a v7. A tabela do roadmap é atualizada na entrega.
- Fixtures: "Ir ao cais e pescar" (goto `pier_fishing_point` → Lançar a vara → Pescar com vara, criado na 127) e "Buscar água" (balde + entrega).
- Como testar no jogo: a agenda precisa apontar para um ponto registrado e o JSON de agenda precisa ser reimportado antes do Play Mode (`quickstart.md` da 127).
- Sem clip de caminhada no catálogo, a prévia mostra o personagem parado com o rótulo do destino.
