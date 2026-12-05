# Feature Specification: Kit modular próprio de casas

**Feature Branch**: `109-kit-modular-casas`
**Created**: 2026-12-05
**Status**: Draft — aguarda aprovação do usuário
**Input**: User description: "Eu achei o medieval muito específico. Para ter a identidade visual do meu jogo, vc acha que consigo com pacotes genéricos assim ou devia criar meus próprios módulos?" Decisão em seguida: preparar a spec de um kit próprio mínimo, com cerca de 15 a 20 peças no grid de 1 m e uma casa de teste montada com elas. Pacotes de terceiros ficam restritos a props retexturizados.

## User Scenarios & Testing

### User Story 1 — Montar uma casa com peças próprias (Priority: P1)

O autor abre a biblioteca do kit, encaixa paredes, cantos, piso, embasamento e telhado no grid e chega a uma casa compacta de 5 × 6 m, fechada, com porta e janelas, sem cortar ou escalar peças à mão.

**Why this priority**: Prova que um kit pequeno e próprio basta para produzir casas com a identidade de Freyja e substitui a dependência de kits genéricos.

**Independent Test**: Montar a casa de teste do zero usando só o snap do grid e as rotações de 90°; conferir que não há frestas, sobreposições visíveis nem peças com escala diferente de 1.

**Acceptance Scenarios**:

1. **Given** a biblioteca do kit no projeto, **When** o autor posiciona uma parede de 2 m e a gira 90° a partir do pivô, **Then** a peça continua alinhada às linhas do grid de 1 m.
2. **Given** uma planta de 5 × 6 m, **When** o autor fecha o perímetro com paredes de 2 m, uma parede de 1 m e quatro cantos, **Then** o volume fecha sem frestas e sem peças escaladas.
3. **Given** o perímetro fechado, **When** o autor aplica o telhado de duas águas, cumeeira, beirais e empenas do kit, **Then** a cobertura fecha a casa e o beiral se projeta além das paredes.
4. **Given** a casa montada, **When** o autor troca uma parede lisa por uma parede com janela ou porta, **Then** a troca acontece no mesmo lugar sem reposicionar as vizinhas.

### User Story 2 — Reconhecer a identidade visual na câmera do jogo (Priority: P1)

O autor coloca a casa de teste num lote da ilha e a vê na câmera de exploração; a casa lê como parte da vila (reboco creme, telha terracota, venezianas verdes, pixels visíveis) e não como asset importado.

**Why this priority**: É o motivo de criar módulos próprios em vez de usar pacotes genéricos.

**Independent Test**: Capturar a casa de teste ao lado do modelo Tripo do mesmo lote na câmera real e em vista geral; avaliar paleta, leitura de silhueta e cintilação em movimento.

**Acceptance Scenarios**:

1. **Given** a casa de teste num lote, **When** o personagem de 1,80 m caminha até a porta, **Then** porta, janelas e beiral têm proporção coerente com ele e ele atravessa a porta sem colidir.
2. **Given** a câmera de exploração em movimento, **When** a casa entra e sai do quadro, **Then** as texturas mantêm pixels legíveis; cintilação observada é registrada com evidência.
3. **Given** duas variações da casa, **When** o autor troca apenas a cor do reboco ou da veneziana, **Then** as casas se distinguem sem modelar peças novas.

### User Story 3 — Assentar a casa na encosta (Priority: P2)

O autor coloca a casa num trecho inclinado e usa peças de embasamento para nivelá-la, sem deformar o terreno.

**Why this priority**: Parte das 12 casas fica em encosta (spec 015); o kit precisa resolver isso desde a primeira versão.

**Independent Test**: Posicionar a casa de teste num ponto com desnível de pelo menos 0,5 m e fechar a base com embasamento; verificar que não há casa flutuando nem terreno alterado.

**Acceptance Scenarios**:

1. **Given** um lote com desnível, **When** o autor empilha embasamentos de 0,5 m, **Then** a base fica fechada até o terreno e a porta permanece acessível por degrau ou soleira.

### Edge Cases

- Plantas de largura ímpar (5 e 7 m) exigem a parede de 1 m; verificar que ela não cria emenda visível na textura.
- Larguras diferentes mudam o tamanho da empena; registrar quais larguras o kit cobre nesta entrega (mínimo 5 e 6 m).
- Cantos internos (planta em L) ficam fora desta entrega, mas o pivô dos cantos não deve impedir que entrem depois.
- Peças vistas de dentro: as paredes têm face interna, mas mobiliário e interiores completos ficam fora desta entrega.
- Repetição visível do atlas em paredes longas; registrar se for perceptível na câmera real.
- Sem mipmaps pode haver cintilação à distância (limitação já registrada no kit 022).

## Requirements

### Functional Requirements

- **FR-001**: O kit MUST usar um grid de planta de 1 m e altura de andar de 3 m. Parede padrão de 2 m × 3 m × 0,2 m e parede de ajuste de 1 m.
- **FR-002**: O kit MUST conter entre 15 e 20 peças, cobrindo no mínimo: paredes (lisa 2 m, lisa 1 m, com janela 2 m, com porta 2 m), canto externo, piso (2 × 2 m e 1 × 1 m), embasamento (2 m e 1 m, altura 0,5 m), telhado (água 2 m, cumeeira 2 m, beiral 2 m, empenas para 5 e 6 m de largura), folha de porta, caixilho de janela e veneziana separados, e soleira ou degrau. O inventário final fica no plano.
- **FR-003**: Vãos com medidas fixas: porta de 1,0 × 2,1 m; janela de 0,8 × 1,0 m com peitoril a 1,0 m. Veneziana e folha de porta são peças separadas da parede.
- **FR-004**: Pivôs padronizados: paredes na base de uma ponta, sobre a linha do grid, com face externa para +Z; pisos e embasamentos no canto inferior; telhado e beiral na linha do beiral, no topo da parede; peças soltas (porta, veneziana) no ponto de articulação ou centro da base.
- **FR-005**: Texturas em PNG de 32 × 32 ou 64 × 64 pixels, filtro Point, sem mipmaps, reunidas num atlas próprio com reboco creme, reboco gasto, telha terracota, madeira, pedra e verde de veneziana. Não aumentar resolução para disfarçar baixa definição.
- **FR-006**: Materiais compatíveis com o pipeline Built-in, compartilhados entre peças. Variações de cor da casa MUST ser possíveis sem duplicar malhas.
- **FR-007**: Nomes no padrão `SM_Casa_<Categoria>_<Medida>_<Variante>` (ex.: `SM_Casa_Parede_2m_Janela`), prefabs montados como `PF_Casa_<Lote>`.
- **FR-008**: Colisão simples por peça (caixas); vão da porta livre para o personagem. Escala de importação 1 em todas as peças, registrada na tabela de escala da spec 102 quando aplicável.
- **FR-009**: Entregar uma casa de teste compacta de 5 × 6 m montada só com peças do kit, como prefab com pivô na base da porta principal, voltado para a rua.
- **FR-010**: Colocar a casa de teste num lote existente para avaliação ao lado do modelo atual daquele lote, sem substituir definitivamente nenhuma casa nem alterar moradores, ruas ou terreno.
- **FR-011**: Fontes editáveis em `Source/Blender/KitCasas109/`; FBX, texturas e prefabs em `Freyja/Assets/_Project/Art/KitCasas109/`. Sem geração 3D externa e sem novas dependências.
- **FR-012**: Pacotes de terceiros MUST NOT ser usados nas peças estruturais desta entrega.

### Key Entities

- **Peça do kit**: malha, categoria, medidas, pivô, material e colisão.
- **Atlas do kit**: PNG de baixa resolução com as regiões de cor e textura compartilhadas pelas peças.
- **Casa de teste**: prefab montado com peças do kit, planta 5 × 6 m, lote de avaliação e variações de cor.
- **Evidência**: capturas na câmera real e vista geral, percurso até a porta e registro de cintilação.

## Success Criteria

### Measurable Outcomes

- **SC-001**: O kit tem de 15 a 20 peças, todas com escala 1, pivô conforme FR-004 e textura de no máximo 64 pixels por eixo; o inventário lista medidas e triângulos de cada uma.
- **SC-002**: A casa de teste de 5 × 6 m é montada só com snap de 1 m e rotações de 90°, sem frestas visíveis nas capturas próximas.
- **SC-003**: O personagem chega à porta e a atravessa em Play Mode sem ficar preso.
- **SC-004**: Uma captura na câmera de exploração mostra a casa de teste e o modelo atual do lote lado a lado, permitindo ao usuário avaliar a identidade visual.
- **SC-005**: Duas variações de cor da casa de teste usam as mesmas malhas.
- **SC-006**: O assentamento em encosta com pelo menos 0,5 m de desnível é demonstrado com embasamento, sem alterar o terreno.

## Assumptions

- Decisão do usuário (05/12/2026): módulos estruturais próprios para preservar a identidade visual; pacotes de terceiros (KayKit, Kenney, Quaternius) só para props, retexturizados, em entrega separada.
- Direção visual da spec 022 e do GDD: low poly com pixels visíveis evocando PS1, fachadas creme, telha terracota, venezianas verdes. Sem tremulação geométrica ou distorção de textura.
- As medidas de 5 × 6, 7 × 8 e 6 × 8 m vêm da spec 015 e continuam sendo referências; esta entrega cobre a compacta e prepara as demais pelo mesmo grid.
- Modelos Tripo atuais permanecem; a substituição das casas pelo kit depende da avaliação desta entrega.
- Interiores, móveis, planta em L, segundo andar e a igreja ficam fora desta entrega.
- Cenas, personagem, controles e World Builder existentes são preservados. A cena principal segue `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`.
- Pela regra do AGENTS.md, plano, tarefas e implementação só começam após aprovação explícita desta spec.
