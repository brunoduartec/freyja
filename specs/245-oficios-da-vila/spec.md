# 245 · Ofícios da vila

*24/12/2026 · Aprovada em 24/12, com as duas escolhas recomendadas. Pedido do Bruno: rever as rotinas de todos, acabar com os bandos e fazer cada um focar na própria função, com animações bem tocadas e posicionadas, e peças e efeitos onde faltar. Diagnóstico e tabela dos 30 moradores: [revisão das rotinas](../../REVISAO-ROTINAS.md).*

Hoje, à tarde, a maioria da vila se junta no galpão, no salão e no largo, e seis moradores passam horas conversando com o mesmo gesto. Com esta spec, quem olha para um morador entende o ofício dele sem ler nada. A vila fica ocupada por inteiro, e só dois moradores passam o dia andando.

## Etapas (cada uma termina com avaliação)

**1 · Cada um no seu lugar, sem cortes.**
- Agendas novas: um ofício e um posto por morador, no máximo dois por dia, como na tabela da revisão. Trocas em horários desencontrados.
- Conversar deixa de ser turno de trabalho. Fica para Ivo e Helena em casa, às 17h.
- Só Caio (cais e venda) e Inês (visitas) andam longe. Joana faz uma entrega por dia.
- Transição suave entre clipes, laços, entrada e saída. O último passo até o posto é andado, não teleportado.
- Postura natural para quem está em pé, com os clipes que já temos.

**2 · Cais.** Artur, Nuno, Lídia, Raul, André, Vítor, Rosa e Caio com gesto, ferramenta e efeito próprios.

**3 · Largo, padaria e salão.** Bento, Rita, Joana, Dalva, Tomás, Bia, Duda, Sara, Luana, Amélia, Teresa e Cecília.

**4 · Oficina, casas, encosta e ilhota.** Nina, Marina, Osvaldo, Clara, Elisa, Mauro, Ivo, Helena, Inês e Joaquim.

**5 · Roça do leste** (pedido de 24/12: “uma plantação bem maior”). Nenhum lugar plano da ilha comporta um campo. A ilha cresce uns 12 m a leste, no platô atrás dos Seixas, com 18 × 14 m de cenoura, couve, abóbora, tomate, milho e mudas no chão, cerca e trilha. Duda colhe e Mauro capina e rega ali.

## Como cada ofício é feito

- O gesto é um ciclo curto com começo, trabalho e pausa: Joana empurra, dobra, polvilha farinha e recomeça. A mão acompanha o trabalho, em vez de ficar presa a um ponto.
- Gestos próprios são criados no Blender sobre o esqueleto que já usamos. Clipes atuais que funcionam ficam: pesca e rega.
- As peças que faltam são pequenas e modeladas no Blender, sem gastar créditos no Tripo.
- Os efeitos são discretos e saem no momento do gesto: farinha quando a massa bate, faísca quando a chave gira. Só existem perto de Nilo.

## Aceite

- Das 8h às 18h, no máximo quatro moradores num raio de 6 m, fora da aula (hoje, sete), e no máximo dois trocam de posto no mesmo minuto.
- Em toda emenda, a mão se move no máximo o que já se move no quadro mais rápido do próprio clipe (hoje, saltos de até 70 cm).
- Ninguém muda de lugar sem dar passos.
- Cada ofício é visto de perto e na câmera do jogo: ferramenta na mão, mão a até 3 cm do trabalho, pés no chão e nada atravessando o corpo. Uma captura de cada, para o Bruno julgar.
- Voltas da M01 à C04 e da E02 sem mudança: Luana e o mural no salão, Ivo nos degraus, Nuno e Artur no cais, Caio na horta depois da C04.
- Testes sem falha nova. Tempo de quadro igual ao de antes, com margem de 1 ms, no largo e no cais.

## Fora desta spec

Noite e madrugada, Lara e Breno (244), fumaça das chaminés e fogo do forno (242), vozes, sons dos ofícios, modelos novos de moradores e as missões M03 a M08.

## Limite

Agendas, código, gestos e peças podem ser feitos na nuvem. Importar no Unity, ajustar os encaixes e validar em Play Mode dependem do Mac do Bruno. Nenhuma etapa conta como pronta sem isso.

## Decidido em 24/12

1. **Artur e Caio deixam de amarrar cordas** para focar no caderno e nas entregas. A corda não tem peça nem gesto que convença.
2. **Teresa vai para uma mesa à porta do salão**, e **Rosa, para o varal da praia**. Isso tira duas pessoas dos lugares mais cheios sem mudar o ofício delas.
