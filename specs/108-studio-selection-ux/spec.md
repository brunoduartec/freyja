# Feature Specification: Biblioteca organizada e atualização direta no Unity

**Feature Branch**: `108-studio-selection-ux`
**Created**: 2026-11-30
**Status**: Approved for implementation
**Input**: Facilitar a seleção de personagens, animações e props no Freyja Studio; ao salvar, aplicar o encaixe no Unity; organizar os assets por categoria para acomodar personagens, props de gameplay e futuros templates de parede, chão e teto.

## User Scenarios & Testing

### User Story 1 — Encontrar recursos pela categoria (Priority: P1)

Quem prepara um encaixe entende onde estão personagens, animações e props de gameplay, distingue esses recursos de cenário e templates e encontra as opções corretas sem percorrer pastas de produção com categorias misturadas.

**Why this priority**: Categorias ambíguas deixam os seletores vazios ou levam a escolher o asset errado; a criação futura de templates de ambiente aumentaria esse problema.

**Independent Test**: Percorrer as pastas organizadas, localizar um personagem com seu perfil de animação e localizar um prop de gameplay; confirmar que templates de parede, chão e teto aparecem em categoria própria e não como objetos de mão.

**Acceptance Scenarios**:

1. **Given** os assets próprios atuais do projeto, **When** a pessoa abre as pastas de arte, **Then** personagens, animações, props de gameplay, ambiente, materiais e outros recursos têm categorias e subpastas com nomes claros.
2. **Given** os templates de parede, chão e teto, **When** a pessoa percorre ou busca props para encaixe em personagem, **Then** esses templates permanecem separados dos props de gameplay que podem ser segurados.
3. **Given** assets organizados em subpastas, **When** a pessoa configura as origens no Studio, **Then** cada seletor mostra somente a categoria escolhida, com nome e origem suficientes para diferenciar itens.
4. **Given** a reorganização dos assets, **When** cenas, prefabs e definições existentes são abertas, **Then** referências existentes continuam resolvidas e os GUIDs dos assets movidos permanecem os mesmos.

### User Story 2 — Salvar e atualizar o encaixe no jogo (Priority: P1)

Quem termina um ajuste salva no Studio e consegue confirmar que a mesma revisão foi aplicada à configuração suportada do personagem no Unity, sem exportar um JSON e procurar um comando de importação separado.

**Why this priority**: Persistir um arquivo sem aplicá-lo à configuração usada pelo jogo deixa um passo manual propenso a esquecimento e dá a impressão de que a mudança já está no jogo.

**Independent Test**: Salvar um encaixe válido no Studio, observar o resultado de aplicação confirmado no Unity, reabrir a definição e verificar a mesma revisão nos valores da configuração de gameplay; tentar salvar durante Play Mode e conferir diagnóstico sem falso sucesso.

**Acceptance Scenarios**:

1. **Given** uma revisão válida e um destino de gameplay compatível, **When** a pessoa clica em Salvar, **Then** o Studio salva a definição e solicita sua aplicação no destino do Unity associado à amostra.
2. **Given** o Unity concluiu a aplicação, **When** a pessoa consulta o Studio, **Then** vê a revisão aplicada e o personagem/atividade de destino.
3. **Given** o Unity está fechado, em Play Mode, sem destino compatível ou sem resposta, **When** a pessoa salva, **Then** o documento continua preservado, o Studio não afirma que foi aplicado e mostra o motivo e a ação possível para tentar novamente.
4. **Given** que a configuração de gameplay divergiu localmente da última revisão aplicada, **When** uma nova revisão é salva, **Then** a pessoa pode revisar a divergência antes de substituí-la.
5. **Given** uma falha ou repetição do mesmo pedido, **When** o Studio tenta novamente, **Then** a revisão anterior continua íntegra e a mesma revisão não cria aplicação duplicada.

### User Story 3 — Organizar assets e destinos de saída por categoria (Priority: P2)

Quem adiciona novos assets consegue colocá-los em uma categoria previsível e entende onde o Studio grava as saídas preparadas; templates modulares de ambiente podem crescer sem poluir a seleção de personagem, animação ou prop de gameplay.

**Why this priority**: A organização atual mistura pastas nomeadas por entrega com categorias amplas, dificultando a descoberta conforme o projeto cresce.

**Independent Test**: Adicionar assets de exemplo às categorias de personagem, prop de gameplay e template de ambiente; preparar uma animação e um prop com destinos configurados; confirmar que cada recurso e saída aparece no local e categoria correspondentes e que o fluxo de encaixe permanece restrito a recursos compatíveis.

**Acceptance Scenarios**:

1. **Given** um novo asset de gameplay, **When** ele é colocado na subpasta dessa categoria, **Then** fica disponível como prop de gameplay no Studio após a preparação normal.
2. **Given** um template de ambiente, **When** ele é colocado em paredes, chão ou teto, **Then** fica reconhecível como template e não é exportado como prop de mão por engano.
3. **Given** assets que precisam mudar de pasta, **When** a reorganização é aplicada, **Then** metadados, identidade e referências usadas pelo projeto são preservados ou atualizados de forma verificável.
4. **Given** destinos separados para animações e props preparados, **When** a pessoa prepara recursos, **Then** o Studio grava e mostra cada saída no destino da categoria correspondente, separado da origem e do JSON do encaixe.

## Edge Cases

- O Unity está fechado, em Play Mode, bloqueado por diálogo ou perde conexão durante a aplicação.
- O documento salva corretamente, mas o destino de gameplay está ausente, desativado ou não suporta a combinação escolhida.
- A configuração no Unity foi alterada fora do Studio depois da última revisão aplicada.
- Um asset foi movido, mas um caminho textual, configuração local, manifesto, ferramenta ou integração externa ainda usa o caminho anterior.
- Uma pasta contém materiais, texturas, modelos, prefabs ou assets de terceiros que não devem ser classificados como itens selecionáveis de mão.
- Dois arquivos têm nomes iguais em categorias ou pastas diferentes.
- Um pedido de aplicação termina depois do timeout ou é repetido com a mesma revisão.

## Requirements

### Functional Requirements

- **FR-001**: A biblioteca MUST distinguir personagem/perfil, animação compatível e prop de gameplay como etapas e categorias diferentes.
- **FR-002**: Cada etapa MUST mostrar caminhos de origem e estados de pasta não selecionada, vazia, recurso não preparado, pronto e erro.
- **FR-003**: Recursos encontrados e não preparados MUST permanecer visíveis e oferecer preparação seletiva sem exigir descoberta de comandos ocultos.
- **FR-004**: A reorganização MUST distribuir os assets próprios de arte em categorias e subpastas claras, incluindo personagem, animação, prop de gameplay e ambiente.
- **FR-005**: Templates de parede, chão e teto MUST ter categoria própria e MUST NOT aparecer como props de gameplay selecionáveis para encaixe em mãos.
- **FR-006**: Assets movidos MUST manter sua identidade estável e as referências existentes em cenas, prefabs, scripts, configurações e manifests devem continuar resolvíveis ou ser atualizadas com evidência.
- **FR-007**: As origens configuradas no Studio MUST corresponder às novas categorias e não devem misturar assets de outras categorias.
- **FR-008**: O comando Salvar MUST persistir a revisão válida do encaixe no destino versionável do projeto.
- **FR-009**: Depois de persistir uma revisão, o fluxo MUST solicitar sua aplicação no destino de gameplay correspondente e apresentar estado de aplicação confirmado, pendente ou falho.
- **FR-010**: O Studio MUST NOT indicar aplicação concluída sem confirmação do Unity para a mesma revisão e destino.
- **FR-011**: Falha de conexão, Play Mode, destino indisponível, timeout ou incompatibilidade MUST preservar o documento salvo e fornecer diagnóstico e recuperação.
- **FR-012**: Divergência local no destino MUST ser apresentada antes de uma substituição que sobrescreva valores alterados fora do Studio.
- **FR-013**: Repetir a aplicação da mesma revisão MUST ser idempotente e não duplicar nem alterar outros destinos.
- **FR-014**: As amostras e encaixes existentes de água e pesca MUST continuar editáveis e aplicáveis.
- **FR-015**: O Studio MUST permitir configurar e exibir destinos separados para as saídas preparadas de animações e props, distintos das pastas de origem e dos documentos de encaixe.
- **FR-016**: A preparação MUST gravar somente os recursos selecionados nos destinos de suas categorias, sem misturar templates de ambiente com saídas de props de gameplay.

### Key Entities

- **Recurso de personagem**: modelo e perfil de rig compatíveis com animações.
- **Recurso de animação**: clip, categoria, caminho de origem, perfil/rig compatível e estado de preparação.
- **Prop de gameplay**: objeto preparado para ser associado a uma mão durante uma atividade.
- **Template de ambiente**: módulo de parede, chão, teto ou elemento estrutural que não é um prop de mão.
- **Revisão de encaixe**: valores de mão e transform do prop, referências de origem, revisão e atividade a que se aplica.
- **Destino de gameplay**: configuração existente do personagem/atividade que recebe a revisão salva.
- **Estado de aplicação**: confirmação de que a mesma revisão foi aplicada, ou motivo de pendência/falha.
- **Destino de saída**: pasta configurada para metadados e prévias preparadas de uma categoria, separada da pasta de origem e da definição de encaixe.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Em teste com pelo menos dois candidatos por categoria principal, 5 de 5 participantes conseguem localizar um personagem, uma animação compatível e um prop de gameplay sem consultar o README.
- **SC-002**: Templates de parede, chão e teto não aparecem como props de gameplay em 100% das opções apresentadas pelo Studio.
- **SC-003**: Todos os assets migrados mantêm identidade Unity estável e as referências verificadas em cenas, prefabs e configurações continuam válidas.
- **SC-004**: Uma revisão salva e aplicada mostra a mesma revisão no Studio e no destino de gameplay do Unity, sem etapa manual de exportação/importação.
- **SC-005**: Em todas as falhas simuladas de Editor, conexão, Play Mode ou destino, o documento salvo continua reabrível e a interface não afirma que foi aplicado.
- **SC-006**: Repetir a gravação/aplicação da mesma revisão não produz diferenças adicionais no destino.
- **SC-007**: A página identifica sem ambiguidade a pasta de origem, a pasta de saída preparada e o destino da definição salva para animações e props.

## Assumptions

- A reorganização cobre assets próprios do projeto em `Freyja/Assets/_Project/Art/` e prefabs de origem artística usados pela biblioteca; pastas de terceiros permanecem fora da migração, salvo dependência identificada e aprovada.
- Materiais, texturas, prefabs e outros arquivos usados por um asset acompanham sua categoria quando isso não quebra uma dependência compartilhada.
- O fluxo automático aplica somente a destinos de gameplay já suportados pelo projeto e não cria suporte genérico a qualquer rig, atividade ou prefab.
- Se o Unity não puder confirmar a aplicação, salvar a revisão continua sendo permitido, mas o estado permanece explicitamente não aplicado.
- Saídas preparadas, documentos de encaixe e referências de gameplay são destinos distintos; o plano define locais padrão e a migração conserva as saídas existentes até validar os novos caminhos.
