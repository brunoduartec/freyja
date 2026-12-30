# Backlog — Vida noturna da vila e pernoite no barco

**Registrada:** 08/12/2026 · **Estado:** ideia de design aprovada pelo usuário em 08/12/2026 e registrada no GDD; sem numeração de spec, sem plano e sem implementação.

> **30/12/2026:** registro histórico, integrado à main sem mudar o GDD. O cânone v0.7 é posterior e prevalece: a possessão começa ao amanhecer, a partida dura três dias e pode acabar em fracasso.

## Ideia do usuário

Alguns moradores só circulam à noite, como quem cuida da venda e mais algumas pessoas. Para falar com eles, o grupo precisa ficar até tarde na ilha. A maioria das pistas pode ser obtida de dia. Nesse caso, os três visitantes dormem no barco e o ciclo da maldição não avança. Algumas pistas, porém, só aparecem em horários que obrigam o grupo a estar em terra ao amanhecer. O galo canta, a possessão começa e o jogador precisa correr para achar a lagarta rosa e a pessoa possuída.

## Como se encaixa no GDD

- **Regra já existente:** a possessão dependia de haver mais de 30 pessoas em terra ao amanhecer (agora, na hora da maldição), e os visitantes podem voltar ao mar no próprio barco (GDD, "Ciclo diário da possessão"). Dormir a bordo deixa 30 pessoas em terra e impede a possessão.
- **Apoio no roteiro:** `Lore/plano_missoes.md` já usa o pernoite no barco como solução verificável no dia 3 e trata a permanência em terra como causa das possessões dos dias 2 e 3.
- **Efeito no ritmo:** o tempo vira escolha. Uma noite no barco permite juntar pistas com segurança. Ficar até tarde passa a ser uma aposta consciente. A investigação alterna momentos calmos com corridas tensas.

## Cuidados de design

1. **Sinalizar o risco.** Antes de o jogador aceitar um encontro noturno arriscado, ele precisa saber que estar em terra na hora da maldição dispara a maldição. Podem servir para isso um aviso de um amigo, uma fala de morador, o horário no caderno ou o céu clareando. A possessão não pode chegar de surpresa.
2. **Evitar beco sem saída.** Nenhuma pista essencial deve depender apenas de uma corrida difícil demais. Convém oferecer dicas parciais durante o dia, caminhos alternativos para a mesma conclusão ou uma primeira corrida mais curta e guiada.
3. **Dar peso à noite no barco.** Dormir a bordo não deve servir só para pular o tempo. A noite pode trazer uma conversa entre os três, a revisão das pistas no caderno, discordâncias sobre o que fazer no dia seguinte ou uma vista da vila iluminada a partir da enseada.

## Divergências e decisões em aberto

- **Possessões simultâneas.** Falta decidir se outra hora da maldição com mais de 30 pessoas em terra pode iniciar uma nova possessão enquanto outra ainda está dentro do prazo.
- **Fim da partida sem game over.** Falta decidir como a partida termina se a festa não acontecer, por exemplo depois de várias mortes.

## Decisões do usuário

- **Urgência pela gravidez de Helena (08/12/2026).** A criança nasce em três dias. A partir do nascimento, há mais de 30 pessoas em terra mesmo com os três visitantes no barco, então ocorre uma possessão de qualquer forma. As noites seguras no barco ajudam a ganhar tempo, mas não evitam essa possessão.
- **Prazo de cada possessão, sem game over (08/12/2026).** Não existe limite de três dias para a partida. Cada possessão abre um prazo de três dias para achar a lagarta rosa e descobrir quem está possuído. Se o prazo acabar sem cura, alguém morre. Isso substitui no GDD o "até o pôr do sol" e o game over no fim do terceiro dia.
- **Ivo fica na ilha (08/12/2026).** Por causa da chegada dos três visitantes, Ivo decide ajudar na busca por pistas em vez de abandonar a esposa e a filha. Por isso continua em terra quando o bebê nasce, e a contagem passa de 30. *Divergência:* o GDD diz que Ivo vai embarcar antes do nascimento. Corrigido no GDD após a aprovação. `Lore/plano_missoes.md` já prevê um embarque adiado no dia 3, mas por outro motivo.
- **Reação da vila (08/12/2026).** Os moradores sabem da maldição e não culpam ninguém por uma morte. Quando há mais de 30 pessoas em terra, ficam nervosos e podem começar a perseguir os três visitantes para que saiam. Depois de uma morte, a vila passa por um momento de luto e, com o tempo, volta à rotina.
- **Hora da maldição, aviso e sino (08/12/2026).** A possessão dispara se houver mais de 30 pessoas em terra num horário fixo da noite, e não mais ao amanhecer. Depois que alguém conta ao protagonista qual é esse horário, o relógio na tela mostra "falta 1 hora para a possessão". Isso dá tempo de fazer mais alguma coisa e correr para o barco, e gera a tensão de não chegar a tempo. Quando a possessão dispara, o sino da igreja toca. O GDD foi atualizado; o canto do galo continua como a associação que os moradores fazem com as mortes.
- **Meia-noite e Artur (08/12/2026).** A hora da maldição é meia-noite. Quem conta é Artur Marçal, do cais. Ele ficou amargurado e meio esquisito por causa da maldição, conta as pessoas em terra no caderninho e sabe como ela funciona, mas não explica. Avisa: "Se estiverem aqui à meia-noite, a culpa vai ser de vocês." A partir desse aviso, o relógio passa a mostrar a contagem.

## Outras decisões em aberto

- **Quem vive à noite.** Falta definir quais moradores têm rotina noturna (a venda é o exemplo citado), que pistas só eles guardam e como isso conversa com as luzes noturnas da vila (specs 035, 038 e 138) e com as agendas de NPC (086 em diante).
- **Primeira corrida.** Falta decidir se a primeira possessão é provocada por uma escolha do jogador ou se acontece de forma roteirizada para ensinar a regra.

## Próximo passo

Quando o usuário quiser implementar, abre-se uma spec numerada (maior número existente + 1) com o recorte jogável e os critérios de aceite.
