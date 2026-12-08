# Backlog — Vida noturna da vila e pernoite no barco

**Registrada:** 08/12/2026 · **Estado:** ideia de design proposta pelo usuário; sem numeração de spec, sem plano e sem implementação. Precisa de avaliação antes de virar entrega.

## Ideia do usuário

Alguns moradores só circulam à noite, como quem cuida da venda e mais algumas pessoas. Para falar com eles, o grupo precisa ficar até tarde na ilha. A maioria das pistas pode ser obtida de dia. Nesse caso, os três visitantes dormem no barco e o ciclo da maldição não avança. Algumas pistas, porém, só aparecem em horários que obrigam o grupo a estar em terra ao amanhecer. O galo canta, a possessão começa e o jogador precisa correr para achar a lagarta rosa e a pessoa possuída.

## Como se encaixa no GDD

- **Regra já existente:** a possessão depende de haver mais de 30 pessoas em terra ao amanhecer, e os visitantes podem voltar ao mar no próprio barco (GDD, "Ciclo diário da possessão"). Dormir a bordo deixa 30 pessoas em terra e impede a possessão.
- **Apoio no roteiro:** `Lore/plano_missoes.md` já usa o pernoite no barco como solução verificável no dia 3 e trata a permanência em terra como causa das possessões dos dias 2 e 3.
- **Efeito no ritmo:** o tempo vira escolha. Uma noite no barco permite juntar pistas com segurança. Ficar até tarde passa a ser uma aposta consciente. A investigação alterna momentos calmos com corridas tensas.

## Cuidados de design

1. **Sinalizar o risco.** Antes de o jogador aceitar um encontro noturno arriscado, ele precisa saber que estar em terra ao amanhecer dispara a maldição. Podem servir para isso um aviso de um amigo, uma fala de morador, o horário no caderno ou o céu clareando. A possessão não pode chegar de surpresa.
2. **Evitar beco sem saída.** Nenhuma pista essencial deve depender apenas de uma corrida difícil demais. Convém oferecer dicas parciais durante o dia, caminhos alternativos para a mesma conclusão ou uma primeira corrida mais curta e guiada.
3. **Dar peso à noite no barco.** Dormir a bordo não deve servir só para pular o tempo. A noite pode trazer uma conversa entre os três, a revisão das pistas no caderno, discordâncias sobre o que fazer no dia seguinte ou uma vista da vila iluminada a partir da enseada.

## Divergências e decisões em aberto

- **Limite de três dias.** O GDD diz que a partida dura no máximo três dias, e o usuário propõe que o ciclo não avance nas noites passadas no barco. É preciso decidir se o limite passa a contar amanheceres com possessão, ou se continua contando dias corridos com outro prazo.
- **Prazo de Ivo e do nascimento.** Noites seguras ilimitadas podem anular a urgência da partida de Ivo e do bebê. Falta definir um relógio narrativo que continue correndo, como a gravidez de Helena, o barco do continente ou a paciência da vila.
- **Gatilho exato.** Falta decidir se o risco está em ficar até o amanhecer ou se existe um horário-limite para voltar ao barco, e como o jogador lê esse limite.
- **Quem vive à noite.** Falta definir quais moradores têm rotina noturna (a venda é o exemplo citado), que pistas só eles guardam e como isso conversa com as luzes noturnas da vila (specs 035, 038 e 138) e com as agendas de NPC (086 em diante).
- **Consequência social.** Os moradores pedem que os visitantes saiam antes de anoitecer. Falta definir como reagem quando os veem na vila à noite.
- **Primeira corrida.** Falta decidir se a primeira possessão é provocada por uma escolha do jogador ou se acontece de forma roteirizada para ensinar a regra.

## Próximo passo

O usuário avalia esta proposta. Se aprovar, abre-se uma spec numerada (maior número existente + 1) com o recorte jogável e os critérios de aceite.
