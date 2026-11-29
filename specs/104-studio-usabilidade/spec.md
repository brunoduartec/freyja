# Spec 104 · Usabilidade do Freyja Studio

**Branch** `104-studio-usabilidade`
**Estado** Aprovada para planejamento pelo pedido do usuário
**Pedido** Melhorar o ajuste de posição, escala e rotação, apontar as pastas de animações e props e salvar no lugar certo do jogo.

A [análise de usabilidade](analise-usabilidade.md) cobre a jornada completa, com evidências do estado atual, hipóteses e proposta de avaliação com o usuário.

## Uso esperado

### 1. Ajustar o prop visualmente

O autor escolhe Ivo, uma animação, um prop e a mão direita ou esquerda. No próprio personagem, ele arrasta um controle visual para mover, girar e aumentar ou diminuir o objeto, observando o resultado na animação. Ele pode pausar e escolher um instante, voltar uma alteração e refazê-la.

A proposta é apresentar botões **Mover**, **Girar** e **Tamanho**, com o modo ativo destacado, e controles visíveis de eixos que não escondam a mão. Para tamanho, oferecer ajuste uniforme simples e ajuste por eixo quando necessário. Campos numéricos ficam disponíveis para precisão, com unidades e valores atuais. O enquadramento da mão e do personagem deve ser fácil de alternar.

**Aceite.** Em uma animação com movimento, o autor troca entre as duas mãos, faz um ajuste em cada modo pelo controle visual, desfaz e refaz uma ação, salva, reabre e encontra os mesmos valores e a mesma mão.

### 2. Encontrar animações e props pelas pastas

O autor informa onde estão as animações e os props no projeto Unity. O Studio lembra as duas pastas e apresenta uma lista pesquisável dos recursos encontrados, incluindo itens nas subpastas e clips contidos em modelos importados. Ao selecionar um item, o autor vê seu nome e sua origem, e consegue visualizar a combinação com o personagem.

O Studio informa itens incompatíveis ou que não puderam ser preparados e permite atualizar a lista após adicionar, mover ou remover arquivos. Uma pasta inexistente, vazia ou inacessível recebe mensagem clara. A troca de pasta não perde um ajuste em andamento.

**Aceite.** Com duas pastas de exemplo contendo recursos em subpastas, o autor encontra e seleciona pelo menos duas animações e dois props, atualiza a lista após adicionar um recurso e reabre o editor com as pastas escolhidas preservadas.

### 3. Salvar e usar no jogo

O autor escolhe para qual personagem e atividade o encaixe será usado. Ao salvar, a definição vai para um local fixo e identificado dentro do projeto, próprio para dados do jogo, sem pedir nome ou pasta a cada vez. O Studio mostra se o ajuste está salvo e se a mesma revisão já foi aplicada ao destino escolhido.

Após salvar, o autor usa uma ação identificável para aplicar o ajuste ao personagem e à atividade no Unity. A ação apresenta o destino e o que mudará, informa sucesso ou falha e preserva o ajuste salvo se a aplicação falhar. Ao reabrir, o autor consegue localizar o encaixe pelo personagem, atividade e prop.

**Aceite.** Ajustar um prop, salvar, reabrir, aplicar ao destino escolhido e verificar no Unity que a mão e a transformação correspondem à revisão salva. Repetir com outro destino e confirmar que o primeiro permanece correto.

## Requisitos

- **FR-001** O editor permite mover, girar e escalar o prop visualmente, selecionar a mão e conferir o resultado em animação. Os três modos são identificados em português e o estado ativo é visível.
- **FR-002** O autor pode usar tamanho uniforme ou por eixo, digitar valores precisos, desfazer e refazer alterações e restaurar o ajuste inicial. O editor informa valores inválidos sem descartar o último ajuste válido.
- **FR-003** As pastas de animações e props são selecionáveis, persistentes e atualizáveis. A busca inclui subpastas e clips de arquivos importados. O editor informa progresso, recursos indisponíveis e falhas de leitura.
- **FR-004** O autor escolhe um personagem, uma animação, um prop, uma mão e um destino de atividade compatíveis. A interface indica o motivo quando uma combinação não pode ser usada.
- **FR-005** Ao salvar, o Studio associa o encaixe ao personagem, prop, mão e destino selecionados e grava a definição em localização estável do projeto. Salvar e aplicar exibem estados separados e identificam a revisão e o destino.
- **FR-006** A aplicação ao jogo usa o destino escolhido, permite conferir a alteração antes de aplicá-la e informa conflitos ou alterações externas. Uma falha preserva a revisão salva. Destinos diferentes mantêm seus ajustes independentes.
- **FR-007** Os encaixes existentes de água e pesca continuam localizáveis e utilizáveis. O editor preserva a identidade dos recursos quando são movidos com seus metadados e informa quando uma referência precisa ser corrigida.
- **FR-008** Dados de autoria usados pelo jogo ficam em local versionável do projeto Unity e são recuperáveis após reabrir o projeto. Recursos temporários de visualização podem ser regenerados.

- **FR-009** O fluxo principal apresenta a sequência de escolha de recursos, ajuste, salvamento e aplicação. Detalhes avançados permanecem acessíveis sem dificultar as ações principais.
- **FR-010** Listas identificam encaixes por personagem, atividade, prop e mão, e diferenciam recursos com nomes iguais pela origem. O autor consegue voltar a um trabalho salvo sem precisar conhecer seu identificador técnico.
- **FR-011** A interface apresenta uma decisão clara ao trocar de contexto com edição pendente: salvar, descartar ou continuar editando. Mensagens de falha identificam o problema e uma ação disponível para recuperação.
- **FR-012** O editor mostra a distinção entre o tamanho preparado do prop e o ajuste local do encaixe, e permite rever o movimento em mais de um instante sem perder a edição.
- **FR-013** Controles principais têm rótulos claros, foco visível e alternativa textual para identificação dos eixos. Em telas menores, o autor consegue acessar prévia, seleção e ações de salvar.

- **FR-014** A mudança de animação ou prop que fará parte da definição é imediatamente identificada como alteração pendente. Ao recarregar ou sair com edição pendente, o autor recebe aviso e dispõe de recuperação identificável quando tecnicamente possível.
- **FR-015** Na comparação de revisões, posição, tamanho e rotação usam a mesma apresentação compreensível dos controles de edição, com rotações equivalentes tratadas como equivalentes.

## Casos de atenção

- Animação sem rig compatível, prop sem geometria utilizável e pastas removidas mostram uma explicação e mantêm o rascunho.
- Alteração externa ou duas edições da mesma definição exibem conflito e permitem recuperar o trabalho sem sobrescrita silenciosa.
- Se o destino não existir ou estiver indisponível, o ajuste permanece salvo e a interface indica como resolver.
- Selecionar outra pasta, animação, prop ou destino com alterações pendentes permite salvar, descartar ou continuar editando.

## Critérios de sucesso

- Em um teste com Ivo, duas animações e dois props, o autor localiza os recursos a partir das pastas indicadas, ajusta os três modos visualmente e reabre o mesmo encaixe.
- O teste cobre as duas mãos, escala uniforme e por eixo, desfazer/refazer e pelo menos um recurso acrescentado após a primeira leitura das pastas.
- Em duas atividades diferentes, cada revisão é aplicada ao destino escolhido e os valores conferidos no Unity correspondem à revisão salva. Uma falha de aplicação deixa a definição recuperável.
- Na avaliação de usabilidade, o usuário tenta os sete cenários da análise sem orientação passo a passo. Registrar conclusão, tempo, erros, pedidos de ajuda e dificuldades. Corrigir problemas identificados e repetir os cenários afetados antes do aceite.

## Premissas para avaliação

- As pastas apontam para recursos já importados no projeto Unity, incluindo seus subassets. A disponibilidade de cada recurso depende de compatibilidade e de preparação para prévia.
- O local exato e o formato de dados versionáveis serão escolhidos no planejamento, respeitando as convenções do projeto e os encaixes existentes.
- O destino é escolhido explicitamente por personagem e atividade. A proposta mantém uma etapa de aplicação confirmada no Unity, com o salvamento da definição direto no projeto.
- A T021 da R4 segue independente. Suas medições e correção em andamento estão na branch `101-studio-catalogo-pesca`.
