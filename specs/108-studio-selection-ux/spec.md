# Feature Specification: Seleção clara de personagens, animações e props

**Feature Branch**: `108-studio-selection-ux`
**Created**: 2026-11-30
**Status**: Draft
**Input**: User description: Melhorar a usabilidade para escolher personagens, animações e objetos no Freyja Studio; atualmente os menus de animação e objeto ficam vazios e não é claro se a causa é a página ou a organização dos assets.

## User Scenarios & Testing

### User Story 1 — Escolher um conjunto compatível para a prévia (Priority: P1)

Quem está ajustando um encaixe consegue entender qual personagem está ativo, encontrar animações e props disponíveis, identificar o que precisa ser preparado e carregar a combinação na prévia sem adivinhar pastas ou abrir menus ocultos no Unity.

**Why this priority**: Sem escolher a combinação correta, não é possível iniciar ou revisar o encaixe.

**Independent Test**: Com as pastas de origem desconfiguradas, vazias e corretamente configuradas em execuções separadas, percorrer a página e escolher um personagem, uma animação e um prop compatíveis; confirmar que a prévia mostra a combinação escolhida ou explica exatamente o próximo passo.

**Acceptance Scenarios**:

1. **Given** que uma pasta de animações não foi selecionada ou não contém clips, **When** a pessoa abre a biblioteca, **Then** vê esse estado junto à ação para escolher ou corrigir a pasta, em vez de um seletor vazio sem explicação.
2. **Given** que a pasta contém animações ou props ainda não preparados para prévia, **When** a pessoa consulta os recursos, **Then** consegue distingui-los dos já preparados e iniciar a preparação do recurso desejado sem procurar uma janela ou comando não indicado pela página.
3. **Given** que o catálogo contém personagens, clips e props com nomes iguais, **When** a pessoa percorre as escolhas, **Then** cada opção informa o tipo e o caminho de origem e opções de outras categorias não aparecem misturadas.
4. **Given** um conjunto disponível, **When** a pessoa seleciona personagem, animação e prop, **Then** a página indica compatibilidade e habilita a prévia; combinações incompatíveis mostram um motivo e como resolver.
5. **Given** a pasta de props aponta para uma raiz ampla que contém assets de várias categorias, **When** a pessoa atualiza a biblioteca, **Then** recebe orientação para escolher uma pasta de props específica e personagens/cenário não são apresentados como props utilizáveis.

### Edge Cases

- O caminho salvo da pasta não existe mais ou seu GUID deixou de resolver.
- Uma pasta contém somente arquivos sem clips, personagens sem rig compatível, pastas aninhadas ou muitos nomes repetidos.
- Um recurso foi encontrado mas a preparação falha, é cancelada ou ainda está em andamento.
- O Unity Editor está fechado, em Play Mode ou sem responder durante a preparação.
- Não há outros personagens publicados além do perfil selecionado na amostra ativa.
- Um prop escolhido é válido, mas não oferece escala, dimensão ou transform inicial utilizável.

## Requirements

### Functional Requirements

- **FR-001**: A página MUST apresentar a escolha em etapas identificáveis: personagem/perfil, animação compatível e prop.
- **FR-002**: Cada etapa MUST mostrar o item atual, a quantidade encontrada e estados claros de pasta não selecionada, pasta vazia, recurso não preparado, pronto e erro.
- **FR-003**: Recursos encontrados e ainda não preparados MUST permanecer visíveis com uma ação ou instrução direta para preparar somente os recursos selecionados; a pessoa não deve precisar descobrir um fluxo não exposto pela página.
- **FR-004**: A biblioteca MUST separar opções por tipo e mostrar nome e caminho de origem suficiente para diferenciar itens homônimos.
- **FR-005**: A página MUST indicar quais perfis de personagem estão disponíveis e limitar as animações às compatíveis com o perfil escolhido; incompatibilidades devem trazer diagnóstico acionável.
- **FR-006**: Uma raiz genérica que misture personagens, cenário e props MUST ser sinalizada, e assets de outras categorias MUST ser excluídos da escolha de props.
- **FR-007**: Após carregar um conjunto compatível, a página MUST mostrar a animação e o prop escolhidos na prévia e manter acessíveis as opções existentes de mão e transformações.
- **FR-008**: As mudanças de navegação e preparação MUST preservar o rascunho de encaixe ou pedir uma decisão clara antes de descartá-lo.
- **FR-009**: O fluxo MUST manter o funcionamento dos perfis e amostras já publicados no Studio.

### Key Entities

- **Perfil de personagem**: personagem e rig disponíveis para a prévia, com os clips compatíveis.
- **Recurso de animação**: clip encontrado na origem, seu caminho, compatibilidade e estado de preparação.
- **Recurso de prop**: prefab ou modelo de objeto encontrado, caminho, dimensões, transformação inicial e estado de preparação.
- **Pasta de origem**: localização escolhida para cada categoria e diagnóstico de validade/conteúdo.
- **Estado de preparação**: encontrado, aguardando, pronto ou falhou, ligado a um recurso individual.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Em teste com pastas válidas e pelo menos dois candidatos por tipo, 5 de 5 participantes conseguem carregar uma combinação compatível sem consultar o README.
- **SC-002**: Em pastas vazias, inválidas ou com recursos ainda não preparados, a interface sempre explica a causa e apresenta o próximo passo.
- **SC-003**: Em todas as opções mostradas no seletor de props, o asset é classificado como prop; nenhum personagem ou asset de cenário aparece como candidato.
- **SC-004**: Um item preparado aparece na escolha correspondente e pode ser carregado na prévia sem reiniciar o Studio.
- **SC-005**: O usuário consegue identificar o personagem/rig ativo e o motivo quando um clip não é compatível.

## Assumptions

- A entrega não move nem renomeia os assets existentes; melhora a descoberta e a preparação seletiva no fluxo do Studio.
- São oferecidos os perfis compatíveis que já podem ser preparados pelo pipeline do projeto; introduzir suporte a rigs arbitrários é fora de escopo desta entrega, salvo decisão diferente do usuário.
- A raiz `Assets` não é um local padrão aceitável para uma categoria de props porque inclui recursos de outros tipos.
- A seleção de pastas existente no Unity continua sendo a fonte de caminhos; o Studio mostra seu estado e orienta a correção.
