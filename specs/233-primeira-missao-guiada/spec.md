# 233 · M01 “Trinta e três”: a volta pela ilha

*22/12/2026 · Aprovada em 22/12 e implementada, aguardando Play Mode ([tarefas](tasks.md)). Continua o [plano de cinematics](../../PLANO-CINEMATICS.md) e a M01 do [plano de missões](../../Lore/plano_missoes.md).*

A primeira missão leva Nilo do cais ao largo, aos degraus, à horta e de volta, seguindo uma pergunta: por que Ivo vai embora? No fim, o jogador conhece o caminho principal, quem mora ali e como investigar. Hoje o objetivo some depois da conversa com Nuno, ainda no cais.

## Percurso

| # | Objetivo na tela | Conclui quando | Quem indica o próximo | Ensina |
| --- | --- | --- | --- | --- |
| 1 | Examine o aviso de embarque no galpão do cais. ✅ | Lê o aviso | C02 ✅ | Examinar |
| 2 | Pergunte a Nuno quando sai o próximo barco. ✅ | `NextBoat` | Nuno: “Fale com Luana, a filha dele. Fica no salão comunitário, no largo.” | Conversar, caderno |
| 3 | Suba ao largo e procure Luana no salão comunitário. | `Helena` | Luana: “Está consertando a escadaria que sobe do largo para a igreja.” | Caminho principal; Rosa e a rede (C03 ✅) |
| 4 | Encontre Ivo na escadaria entre o largo e a igreja. | `IvoDeparture` | Ivo: “Se passar pela horta, diga ao Mauro que o muro dele eu termino antes de ir.” | Escadaria da igreja; usar o que descobriu para abrir outra pergunta |
| 5 | Leve o recado de Ivo a Mauro, na horta. | Dá o recado | Mauro: “Antes de ir... Ele falou assim? Pergunte a Artur por que tanta pressa.” | Onde o lagarto vai aparecer, sem citá-lo |
| 6 | Volte ao cais e procure Artur. | C04 acontece | A folha rasgada abre a M02 ✅ | Caminho de volta |

✅ já existe. As falas novas são propostas. O recado entra no caderno como depoimento de Ivo.

## O que entra

1. **Etapas pelo que o jogador sabe.** O objetivo é sempre a primeira etapa ainda não cumprida. Quem encontra Ivo ou Mauro antes não perde nada nem repete conversa. Nenhum lugar fica bloqueado.
2. **Lara vai na frente** do cais ao largo depois da conversa com Nuno, para se Nilo ficar longe e segue a rotina dela ao chegar. Só nesse trecho.
3. **Lembrete.** O objetivo aparece por 7 s quando muda, ao chegar a um lugar novo e após 40 s de exploração sem avanço. Fica sempre no caderno.
4. **Mapa.** O destino atual ganha um círculo a tinta. Os lugares ganham nome quando são visitados ou citados numa conversa. Entram o salão comunitário e a casa dos Batista, que faltavam.
5. **Relógio correndo.** A volta tem cerca de 300 m, pouco mais de 1 h do jogo só andando. Como ela acaba antes das 11h, **concluir a etapa 5 libera a C04 na hora**. Para quem ignora a missão, vale a janela atual, das 11h às 15h.

## Decisões aprovadas

- **Recado sobre o muro da horta**, como motivo para ir até Mauro. É conteúdo novo, coerente com o ofício de Ivo no GDD.
- **C04 antes das 11h** para quem termina a volta. Sem isso, o jogador espera no cais.
- **Lara como guia** no primeiro trecho. É a parte mais cara; sem ela, as falas, o lembrete e o mapa ainda guiam.

## Correção durante a implementação

A proposta punha Ivo nos degraus do largo, mas a agenda o deixava junto à casa dos Batista. A pedido do usuário (22/12), ele passou a consertar a escadaria que sobe do largo para a igreja, das 6h às 17h (antes, até 14h). Helena costura até as 17h, para os dois continuarem se encontrando em casa. Os textos e o mapa acompanham. “Salão comunitário” é o nome que o jogo já mostra na tela.

## Fora do escopo

A tira azul como evento (E01), que depois se encaixa na etapa 4, a ameaça do possuído, casas do leste, mirante e ilhota, vozes e as missões seguintes.

## Aceite (Play Mode, `Ilha_Principal`)

- Seguindo só os objetivos, a pé e sem F3, o jogador sai do cais, passa pelos quatro lugares e vê a C04. Registrar o tempo; a meta inicial é de 4 a 7 min, a calibrar.
- Falar com Ivo e Mauro fora de ordem, pular C02 e C03 ou ignorar a missão não trava o objetivo nem impede a C04.
- Luana, Ivo e Mauro estão nos lugares citados das 8h às 12h.
- Lara chega ao largo sem travar, espera Nilo e retoma a rotina, inclusive se ele a abandonar.
- Lembrete não aparece durante conversa, cena, leitura ou menu. O mapa marca só o destino atual.
- Nenhum texto cita possessão ou lagarto. Reiniciar zera tudo.
- Testes cobrem a ordem das etapas e a liberação da C04. Console sem erros novos.
