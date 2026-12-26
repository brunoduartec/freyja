# 245 · Dia 1 com desafio

*24/12/2026 · Proposta, aguardando aprovação. Pedido do Bruno: "transforme em um jogo que tenha graça jogar". Regras de base: [conclusão](../../docs/design/mecanica-conclusao.md), [sinais do Dia 1](../../docs/design/matriz-sinais-dia1.md) e [221](../221-dia-de-artur/spec.md).*

O jogador deve sentir que tem um dia para descobrir quem não está em si, que pode errar e que acertar foi mérito dele.

## O que muda

| Hoje | Com a spec |
| --- | --- |
| Ninguém explica o perigo | O jogador sabe cedo que alguém pode morrer às 18h |
| Um recado leva ao outro | Três suspeitos, investigados em qualquer ordem |
| Confrontar e marcar pistas não têm efeito | As pistas se contradizem, destravam falas e sustentam a entrega |
| Errar devolve o lagarto ao mesmo lugar | Errar custa 1h15, e o lagarto se esconde em outro canto da horta |
| Pegar o lagarto é apertar um botão | É preciso se aproximar sem assustá-lo |

## Etapas (cada uma termina com avaliação)

**1 · Perigo, lagarto e erro.**
- Depois da discussão no cais, um morador conta a crença da vila: em certos dias o galo canta, alguém acorda sem ser quem é e, ao pôr do sol, falta uma pessoa. O caderno abre a pergunta "Quem não está em si hoje?".
- Rosa ou Joaquim contam que o lagarto rosa acalma quem não é mais quem era (pistas E25 e E24). Ninguém diz de quem ele era.
- O lagarto foge se Nilo corre a menos de 5 m e se esconde em um de três pontos da horta. Andando, dá para chegar perto. Uma fruta colhida na horta e deixada no chão o atrai.
- A entrega errada adianta o relógio em 1h15. Se passar das 18h, o dia acaba.

**2 · Dedução.**
- **Suspeitos:** Artur, que está possuído; Nuno, que chama moradores pelo número da casa; e Rosa, calada demais. Nuno e Rosa têm, cada um, uma pista que os inocenta.
- **Mentira:** Caio diz que o pai só está cansado. Ele admite a verdade quando Nilo mostra o que Rosa percebeu.
- **Confrontar** responde "Contradiz", "Apoia a mesma leitura" ou "Nada a concluir". O caderno nunca diz quem está possuído.
- **Entrega:** duas pistas de origens distintas sobre a pessoa a tornam sustentada. Um chute certo também cura, como já aprovado. O fim do dia diz se foi prova ou palpite.
- Depois de Nuno, a M01 deixa de indicar uma pessoa por vez e abre Luana, Rosa e Caio juntos.

**3 · Teste com gente de fora.** Três a cinco pessoas jogam o Dia 1 no Unity, sem ajuda. Os valores são ajustados depois disso.

## Aceite

- Em 5 minutos, o jogador sabe dizer o que acontece às 18h.
- Artur pode ser identificado por pelo menos dois caminhos, e nenhuma pista necessária depende só de Raul, Lídia ou Marina.
- Uma partida com cura por prova, uma com erro seguido de cura e uma com morte, em Play Mode e sem erro novo no Console.
- No teste, 3 de 5 pessoas explicam como chegaram a Artur, e 3 de 5 querem jogar o Dia 2.

## Fora desta spec

Dias 2 e 3, sorteio do possuído, arte nova e a festa. A festa é a próxima: hoje basta visitar Joaquim no dia 3 para vencer.

## A decidir

Em 17/12, ficou decidido esperar o playtest do protótipo web antes de levar as regras ao Unity. A etapa 1 não depende dele. **Sugestão:** começar por ela e fazer o playtest web antes da etapa 2, que é a que usa aquelas regras.

*Propostas de autoria desta spec: a fala sobre a crença, a fruta como isca, os três esconderijos e a distância de 5 m.*
