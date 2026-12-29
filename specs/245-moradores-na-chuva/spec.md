# 245 · Moradores fogem da chuva

*26/12/2026 · Aprovada em 26/12, com as três sugestões abaixo. Pedido do Bruno em 26/12: quando chover, as pessoas correm protegendo o rosto com as mãos e voltam para casa ou para o trabalho, conforme o horário, sem nunca ficar tomando chuva. Vento, raios e trovões já entraram no painel F6, ainda sem teste no Unity.*

Hoje a chuva não muda nada na vida da ilha: quem pesca, colhe ou conversa no largo continua no lugar. Com esta spec, a chuva esvazia as ruas. O jogador vê a correria e encontra os moradores em lugares cobertos.

## Etapas (cada uma termina com avaliação)

**1 · Todos têm abrigo.**
- Um levantamento na cena diz quais pontos de trabalho e de casa têm telhado. As agendas sugerem trabalho ao ar livre nos barcos, no peixe, na horta, nas mudas, na colheita, na cisterna, no degrau, no poste, no mural e no jogo de bola. Os pontos de casa chamados `front_` parecem ficar na porta, do lado de fora.
- No horário de trabalho, quem trabalha em lugar coberto vai para lá ou continua lá. Quem trabalha ao ar livre vai para casa. Fora do horário, todos vão para casa.
- Cada morador ganha um ponto coberto próprio, sem dois no mesmo lugar.
- Quando a chuva para, cada um volta andando à agenda da hora.

**2 · Correr e proteger o rosto.**
- Ao ar livre na chuva, o morador corre com as mãos erguidas à frente do rosto. Ao entrar debaixo de um telhado, baixa as mãos e anda.
- Quem está sentado ou com algo na mão encerra a tarefa antes de correr. Quem carrega algo protege o rosto só com a mão livre.
- Quem conversa com Nilo termina a conversa e então corre. Quem está correndo não para para conversar.

**3 · Chuva no jogo.**
- Vento e trovão distante avisam 10 s antes das primeiras gotas. Os moradores já começam a correr no aviso.
- A chuva passa a valer na ilha toda, com o chão escurecido também fora do cais. O F6 continua ligando e desligando à mão.

**Chuva do começo (pedido do Bruno, 26/12).** O jogo já começa com chuva: a da chegada ([246](../246-chegada-sob-chuva/spec.md)) vira chuva forte assim que o jogador assume o controle, depois do resgate do Breno. É curta e só acontece na primeira vez.
- Lara e Breno correm para o Armazém do cais e chamam Nilo. Quem está ao ar livre perto do cais corre para lá também.
- O objetivo na tela pede para correr ao armazém e, lá dentro, para conversar com quem está abrigado.
- A chuva passa depois de duas conversas, ou 75 s após ele entrar. Se ele não entra, dura 60 s. Ler o aviso também a encerra.
- No fim, Breno volta à pergunta sobre o barco e a M01 segue como antes.

## Aceite

- Chuva ligada às 8h, às 12h, às 16h e às 22h: em até 60 s os 30 moradores estão sob um telhado, e ninguém fica parado na chuva por mais de 3 s.
- Ninguém fica preso em porta, escada ou ponte, nem surge ou some à vista do jogador.
- Chuva que para e volta no meio da corrida, virada de turno e virada do dia não travam ninguém.
- As mãos não atravessam o rosto em uma amostra de 7 moradores, com crianças e adultos, na câmera do jogo.
- M01 e M02 continuam possíveis de concluir com chuva a qualquer momento.
- Testes sem falha nova. Com a chuva ligada no largo, o quadro custa no máximo 2 ms a mais.

## Fora desta spec

Guarda-chuva, capa, roupa molhada, poças, animais, falas sobre a chuva e chuva que muda pistas ou missões.

## Decidido em 26/12

1. **Quando chove?** Uma vez por dia, em hora sorteada, por 2 horas do jogo (cerca de 3 minutos de dia). Nunca na M01 nem durante cenas, **com uma exceção pedida pelo Bruno no mesmo dia: a chuva do começo**, descrita abaixo.
2. **Lara e Breno**, que andam com Nilo? Continuam com ele, protegendo o rosto. Se Nilo para, esperam no telhado mais próximo, a até 12 m. Sem telhado perto, ficam com ele, e essa é a única exceção ao “nunca tomar chuva”. Se ele entra numa casa apertada, entram também (print do Bruno, 26/12).
3. **Casa sem interior utilizável**, se o levantamento achar alguma? O morador vai para o lugar coberto mais próximo.
