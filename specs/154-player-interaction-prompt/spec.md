# Especificação · 154 Botão de interação contextual do jogador

**Branch** `154-player-interaction-prompt`  
**Data** 2026-12-05  
**Estado** Aprovada em 2026-12-05 com as decisões abaixo  
**Entrada** Hoje só NPCs executam ações em `SmartObject` (agenda + `NpcWorldRuntimeDriver`). O jogador não inicia interação. Validado em 2026-12-05: o Ivo senta no banco leste com a frente correta.

## Cenários e testes

### US1 — Sentar num banco por iniciativa do jogador (P1)

Como jogador, quero ver um botão quando estou perto de um banco e acioná-lo para sentar.

1. Na `Ilha_Principal`, caminhar até o banco livre. Ao entrar no alcance, aparece um prompt com o nome da ação ("Sentar") e a tecla/botão que a aciona. Ao sair do alcance, o prompt some.
2. Acionar o prompt. O controle de movimento é suspenso, o personagem caminha ao ponto `approach` do slot, alinha-se e assume a pose `use` (sentado, frente correta).
3. Sentado, o prompt passa a oferecer "Levantar". Ao acioná-lo, o personagem sai da pose, o slot é liberado e o controle volta.

### US2 — Escolher entre objetos próximos e respeitar ocupação (P1)

1. Com dois objetos com ação no alcance (ex.: bancos leste e oeste), o prompt mostra um único alvo: o mais adequado (mais próximo e à frente da câmera/personagem). Mover-se troca o alvo sem tremulação.
2. Com o slot reservado por um NPC (ex.: Ivo sentado no leste), o banco ocupado não oferece a ação ao jogador. O banco livre continua oferecendo.
3. Se o slot for ocupado por um NPC entre o aparecimento do prompt e o acionamento, a ação não inicia, o prompt some e o jogador mantém o controle.

### US3 — Outras ações publicadas (P2, adiada para a próxima entrega)

Como jogador, quero a mesma mecânica em outros objetos com ação (poço/buscar água, horta) sem trabalho específico por objeto.

1. Um objeto com perfil do Interaction Point Editor e ação publicada compatível mostra o prompt com o nome da ação (spec 152) e a executa pelo mesmo fluxo. Se não houver ação jogável para aquele perfil, nenhum prompt aparece e isso fica registrado.

## Requisitos

- **FR-001** — Descobrir, a partir da posição do jogador, os `SmartObject` e slots habilitados, livres, com atividade jogável, dentro de um alcance configurável. Reutilizar `SmartObjectRegistry`; não varrer a cena por frame.
- **FR-002** — Mostrar no máximo um prompt por vez, com nome da ação e indicação da entrada. A seleção do alvo é estável: não alterna entre dois candidatos equidistantes a cada frame.
- **FR-003** — Acionar o prompt reserva o slot do jogador pela mesma API de reserva usada pelos NPCs, antes de mover o personagem. Reserva negada cancela a ação sem estado parcial.
- **FR-004** — Executar a ação: suspender o controle (`ControlEnabled`), levar o personagem ao `approach`, alinhá-lo à pose `use`, tocar a animação de entrada/loop da ação publicada e, no fim, devolver o controle e liberar a reserva.
- **FR-005** — Oferecer "Levantar" durante a ação contínua (sentar). Cancelar por interrupção externa (teleporte, diálogo, objeto desativado) libera reserva e controle.
- **FR-006** — Entrada por teclado e por gamepad, via Input System já usado no projeto. O rótulo do prompt reflete o dispositivo ativo.
- **FR-007** — A seleção de ações jogáveis usa os dados existentes (`ActivityIds` do slot, ações publicadas do Freyja Studio, perfis do Interaction Point Editor). Nenhuma ID de objeto fixa no código do prompt.
- **FR-008** — NPCs seguem inalterados: agenda, reserva e liberação se comportam como antes (regressão zero).

### Entidades

- **Candidato de interação** — slot, `SmartObject`, ação, distância e disponibilidade.
- **Sessão de interação do jogador** — estado (aproximando, em uso, saindo), reserva, ação em execução.
- **Prompt** — alvo atual, texto da ação, ícone/tecla.

## Critérios de sucesso

- **SC-001** — No banco livre, o prompt aparece em até 0,2 s após entrar no alcance e some em até 0,2 s após sair; zero prompts sobre bancos ocupados ou fora do alcance.
- **SC-002** — O ciclo sentar → levantar roda 10 vezes seguidas no banco leste e no oeste sem reserva órfã (`ReservationCount` volta ao valor inicial) e sem o jogador ficar preso.
- **SC-003** — Sentado, a frente do personagem coincide com a do banco (mesmo critério validado para o Ivo) e o personagem não atravessa o assento além da tolerância da pose.
- **SC-004** — Com NPC e jogador disputando o mesmo slot, exatamente um o obtém; o outro cai no fallback sem exceção no Console.
- **SC-005** — Teclado e gamepad acionam e cancelam a ação; o rótulo muda ao trocar de dispositivo.
- **SC-006** — Após a entrega, o dia do Ivo na agenda segue passando nos blocos que usam o banco, e compilação e testes existentes de `SmartObjects085` e `NpcScheduling` continuam verdes.

## Dependências

- `SmartObject`, `InteractionSlot` (`approach`, `Pose`, `ActivityIds`, `SupportsActivity`), `SmartObjectRegistry` e `SmartObjectReservationOwner`/`ReservationHandle`.
- `CaisPlayerController` (`ControlEnabled`, `Body`, `ResetTo`) e `CaisSessionController` (Input System).
- Ações publicadas e perfis do Interaction Point Editor (specs 132–134, 141, 151–153) e o nome da ação da 152.
- Catálogo/execução de ações do `NpcWorldRuntimeDriver` / `NpcUnityActivityPorts` para a pose e os clipes. A reutilização direta ou extração depende do plano.
- Animação do personagem do jogador para sentar: depende de rig/Animator compatíveis. A verificação fica no plano.

## Fora de escopo

Inventário, itens e efeitos de jogo (água coletada, colheita); diálogo iniciado pelo jogador; novas animações, props ou assets; novos tipos de ação no Studio; interação com NPCs; UI final/arte do HUD; mira, mouse e toque; salvar o estado sentado; migrar os editores.

## Riscos

- **Conflito de slot com NPC.** O NPC pode reservar o slot enquanto o jogador se aproxima; mitigado por FR-003 e US2.3.
- **Vários objetos próximos.** Alvo instável ou ambíguo; mitigado por FR-002 (histerese, desempate determinístico).
- **UX do botão.** Prompt cobrindo cena ou texto longo; usar posição fixa e testar com a câmera real.
- **Teclado e gamepad.** Conflito com salto/corrida/diálogo (`IslandDialogue` já usa teclado); mapear uma ação nova no Input System.
- **Controlador do jogador.** `CharacterController` e Animator do protótipo podem não suportar pose fixa; é o risco técnico principal.
- **Reuso do código de NPC.** Acoplar o jogador ao driver de NPC pode regredir a agenda; mitigado por FR-008 e SC-006.

## Decisões (aprovadas em 2026-12-05)

1. Entrada padrão: E no teclado e botão sul no gamepad; "Levantar" usa a mesma entrada.
2. O personagem caminha até o `approach` antes de assumir a pose.
3. Recorte: esta entrega cobre só o banco (US1 e US2). US3 (poço, horta) fica para a seguinte; M12 não se aplica.

## Premissas

- O alcance padrão é de cerca de 2 m, configurável; o valor final sai do plano e da avaliação.
- Mostrar um prompt de texto simples basta nesta entrega; arte final fica para outra.
- Papéis na entrega aprovada: `game-designer` para o aceite jogável, `implementer` (Haiku) para as mudanças, `validator` para a verificação independente, e revisão por Sonnet.
