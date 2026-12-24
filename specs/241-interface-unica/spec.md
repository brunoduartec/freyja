# 241 · Interface numa linguagem só

*23/12/2026 · Aprovada em 23/12. Etapas 1 a 3 integradas à main em 23/12 e etapa 4 em 24/12. Origem: [análise do jogo](../../output/Analise-Jogo/index.html), entrega 2. Alvo visual: [ilustrações da interface](../../docs/design/ilustracoes-interface/).*

O caderno mistura a letra do jogo com a letra padrão da Unity. As Configurações usam os controles cinza da Unity. O mapa mostra riscos no lugar da ilha. Com o controle ativo, conversar e examinar somem da tela. O jogador deve sentir que tudo saiu do caderno do Nilo e conseguir jogar inteiro com teclado e mouse ou só com o controle.

## Etapas (cada uma termina com avaliação)

**1 · Menus, letra e controle.**
- Crimson Text em todos os textos, inclusive abas, corpo e botões do caderno.
- Configurações com desenho próprio: volumes, legenda, tela cheia, resolução e qualidade.
- A pausa ganha “Sair para o título” e “Sair do jogo”. As duas avisam que o progresso se perde, porque ainda não existe salvar.
- Todas as telas aceitam direcional ou analógico, confirmar e voltar. Isso inclui título, pausa, opções, caderno, mapa, inventário, conversa, leitura, entrega e fim do dia.

**2 · HUD.**
- Teclas viram ícones e trocam para os botões do controle no último aparelho usado. O texto `[E]` deixa de existir.
- O relógio vira um arco de sol, do amanhecer ao pôr do sol, com as 18h marcadas. O dia e a hora continuam escritos.
- A etiqueta `[G] Gatos` sai da tela. Os gatos passam para o mapa do caderno, e o G abre o mapa já com eles.
- Os atalhos do caderno e do inventário aparecem nos primeiros minutos e somem depois do primeiro uso.

**3 · Mapa ilustrado.**
- Desenho a tinta da ilha vista em ângulo, na mesma direção da câmera do jogo. Ele é gerado a partir da cena, para que casas, escadas e trilhas fiquem nos lugares certos, e pode ser refeito quando a ilha mudar.
- Entram farol, mirante, igreja, padaria e entrada da mina, além dos oito lugares atuais. O nome só aparece depois que Nilo visita ou ouve falar do lugar, como hoje.
- A posição de Nilo, o destino da missão e os gatos continuam marcados.

**4 · Caderno.** Registros com ícone de papel, local e dia, título e fio azul como na [referência](../../docs/design/ilustracoes-interface/04-caderno.png). As regras não mudam: fato, depoimento e hipótese separados, e o caderno nunca confirma uma hipótese.

## Aceite

- Uma volta da M01, do título à C04, só com o controle e outra só com o teclado, sem ficar preso em nenhuma tela.
- Nenhum texto na letra padrão da Unity. Contraste mínimo de 4,5 em todo texto, medido nas capturas.
- Nada cortado em 1280×720, 1920×1080 e 2560×1080, com a legenda em 100% e em 140%.
- Cada lugar do mapa cai a menos de 3 m da posição real, medido em dez pontos.
- Testes de Editor e Play Mode sem falha nova.

## Fora desta spec

Salvar partida e “Continuar” no título, idiomas, trocar teclas, créditos e a build no Mac. A escolha dos botões vale para o teste e não fecha os controles finais, que seguem em aberto no GDD.

## Decidido em 23/12

O mapa é visto em ângulo, como a câmera do jogo e a referência. A vista de cima mostraria tudo, mas pareceria mais técnica. O que ficar atrás dos morros precisa de marca própria na etapa 3.
