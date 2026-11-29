# Freyja Studio R3 · Editar e revisar o encaixe em movimento

**Branch** `100-studio-revisao-visual`\
**Data** 29/11/2026\
**Estado** Implementada e validada; integração local em `main` pendente\
**Base** [Roadmap R3](../../docs/freyja-studio/FREYJA_STUDIO_ROADMAP.md#etapas-revisadas) e [entrega R2](../099-studio-encaixe-no-jogo/report.md)

O autor consegue encontrar a amostra de Ivo, acertar a pega do balde em um ponto da animação e revisar o mesmo ajuste antes de aplicá-lo no Unity. A tela reúne a seleção da amostra, a prévia e os controles de encaixe da R2.

## Cenários de uso e teste

### P1 · Ajustar a pega no ponto certo

**Valor.** O autor vê a relação entre mão e balde durante o movimento e refina o encaixe em uma pose específica.

1. Com a amostra aberta, o autor encontra Ivo, o balde e os dois clips exportados pela busca. A hierarquia identifica a mão ativa e quais mãos aceitam o balde.
2. O autor reproduz o clip, liga ou desliga a repetição, pausa e navega até um instante preciso. Enquadra a mão, testa a outra mão e ajusta posição, rotação e escala no gizmo ou nos campos numéricos. O gizmo e os campos exibem o mesmo ajuste.
3. Durante a reprodução, um arraste pausa na pose exibida e retoma o estado anterior ao soltar. Um arraste inteiro conta como uma edição no histórico. Desfazer e refazer recuperam o estado anterior e o posterior. Restaurar o encaixe inicial da amostra é uma edição reversível.
4. O autor repete o fluxo pelo teclado usando os campos numéricos, com foco visível e mensagens textuais. Redimensionar a janela preserva o rascunho.

### P1 · Salvar e reconciliar mudanças

**Valor.** O autor consegue distinguir o que está editando, o que foi salvo e o que chegou ao jogo.

1. Com o documento limpo, uma gravação de outro cliente aparece na tela quando detectada. Com um rascunho, a tela preserva os campos locais, mostra a revisão externa e compara mão, posição, rotação e escala com o rascunho.
2. O autor escolhe carregar a revisão externa ou manter o rascunho e revisar o que quer salvar sobre a versão atual. Se surgir outra revisão antes dessa gravação, o conflito aparece novamente.
3. Em caso de desconexão, a tela conserva o rascunho e verifica a revisão ao reconectar antes de permitir uma nova gravação. Após salvar e reabrir, a mão e a transformação conferem com a revisão salva.
4. O autor usa o importador da R2 e confere na tela a revisão aplicada ao vínculo de coleta de Ivo. O status de aplicação exige confirmação do Unity para aquele destino e revisão. Uma nova gravação ou uma aplicação desfeita deixa de mostrar a revisão atual como aplicada assim que o estado é confirmado de novo.

### P2 · Compartilhar uma revisão visual reproduzível

**Valor.** Um revisor abre a imagem e identifica qual encaixe e qual pose está vendo.

1. O autor ou cliente local pede uma captura de uma revisão salva ou de um rascunho válido. Define o clip, o instante, a vista de detalhe da mão ou de contexto do personagem e a resolução. A captura usa a mesma prévia de autoria.
2. A imagem vem acompanhada da identificação do encaixe, da revisão ou do rascunho, da geração exportada, do clip, do instante, da câmera e das dimensões. Repetir a captura com a mesma entrada e a mesma geração reproduz a pose e o enquadramento no mesmo ambiente.
3. Se a revisão mudar antes de poder ser reproduzida ou a prévia falhar, o pedido retorna um diagnóstico. O autor pode tentar novamente com a entrada válida mantendo o rascunho aberto.

### Casos de borda

- Ao buscar o fim de um clip com repetição, a prévia pausada mantém a pose pedida. A repetição volta ao início durante a reprodução.
- Uma mão indisponível aparece identificada. Uma transformação inválida recebe um erro junto ao campo e a última pose válida continua visível.
- Se o modelo da prévia falhar ou a geração exportada deixar de corresponder ao encaixe, a tela indica a causa, conserva o rascunho e oferece nova tentativa após a correção das referências.

## Requisitos

### Requisitos funcionais

- **RF-01.** Mostrar e permitir buscar a seleção exportada da amostra. Identificar personagem, prop, clip escolhido, mão ativa e mãos compatíveis.
- **RF-02.** Oferecer reprodução, pausa, repetição, navegação por tempo e enquadramento da mão. Exibir o instante em segundos com precisão suficiente para repetir a pose.
- **RF-03.** Manter o gizmo local e os campos numéricos sincronizados. Informar os eixos, a unidade de posição, a rotação em graus e a escala como fator. Permitir desfazer, refazer e restaurar o encaixe inicial com reversão.
- **RF-04.** Permitir o fluxo de autoria por teclado com foco visível e estados e erros textuais. Preservar o ajuste local ao mudar de clip, redimensionar a janela ou recuperar a prévia.
- **RF-05.** Aplicar as mesmas regras de validação e gravação ao autor e ao cliente local. Detectar atualização externa, mostrar comparação por campo em caso de conflito e gravar apenas sobre a revisão confirmada. Diferenciar documento editado, salvo e aplicado com evidência do destino.
- **RF-06.** Gerar imagens locais da prévia em detalhe e em contexto para entradas identificáveis. Registrar parâmetros suficientes para repetir a pose e a câmera. Informar falhas de captura sem associar à revisão uma imagem de estado diferente.

### Entidades

- **Rascunho de encaixe.** Mão e transformação em edição, ligadas à revisão de origem e ao histórico da sessão.
- **Revisão de encaixe.** Definição salva, com confirmação de aplicação quando disponível para o vínculo de coleta de Ivo.
- **Captura de revisão.** Imagem da prévia e parâmetros que identificam a pose, o encaixe e o enquadramento.

## Critérios de sucesso

- **CS-01.** Uma pessoa, sem instrução durante o teste, encontra Ivo, balde e clip, pausa num instante escolhido, alterna a mão, edita os três tipos de transformação, desfaz e refaz um gesto, salva e reabre com os mesmos valores. O ajuste também é possível pelo teclado em uma janela de 1024 × 768.
- **CS-02.** Em uma aba ativa com o serviço disponível, uma nova revisão é indicada em até 2 segundos no ambiente local de aceite. Uma gravação externa concorrente e uma reconexão são exercitadas com rascunho aberto. O rascunho continua disponível e nenhuma revisão é sobrescrita sem confirmação.
- **CS-03.** Um ajuste salvo pelo Studio é importado pelo fluxo da R2. A tela distingue a revisão confirmada no Unity de uma nova revisão salva e indica a perda da confirmação para a revisão atual após desfazer a aplicação.
- **CS-04.** Um revisor consegue abrir duas imagens do mesmo encaixe, uma de cada enquadramento, com clip, instante, revisão e resolução verificáveis. Ao repetir uma captura com entradas idênticas no mesmo ambiente, a pose e o enquadramento conferem. Um pedido com revisão divergente e uma falha de carregamento retornam diagnósticos verificáveis.

## Premissas

- O recorte proposto usa uma estação local, um encaixe, Ivo, o balde, as duas mãos e os dois clips exportados na R2. As capturas usam amostras autorizadas para revisão local.
- O histórico de desfazer e refazer dura a sessão. Reabrir restaura o encaixe salvo. A revisão de referência para captura pode vir do documento salvo ou de uma cópia identificada do rascunho.
- O catálogo ampliado e a segunda atividade pertencem à R4. O fluxo do agente pelo MCP pertence à R5.
