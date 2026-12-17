# Spec 221 — Dia de Artur

**Branch** `221-dia-de-artur` · **Data** 17/12/2026 · **Estado** rascunho, aguarda aprovação do Bruno

Primeiro ciclo jogável completo no Unity: um dia com começo, investigação, decisão e consequência. Base: `docs/design/biblia-mecanicas.md` (§1–§4, §8), `matriz-sinais-dia1.md`, `mecanica-conclusao.md` (§4) e o caso `dia1` de `Tools/MysteryWeb`.

## Percursos e aceite

- **P1 · O dia passa e acaba.** "Novo jogo" inicia o Dia 1 às 8h. O relógio corre ao andar e investigar e para em conversa, caderno, inventário, menu e leitura. O HUD avisa "Anoitecendo" às 17h30. Às 18h o dia termina uma única vez. Se uma conversa estiver aberta, o fim espera ela fechar.
- **P1 · Curar Artur.** O jogador percebe sinais, pega a lagarta na horta e a entrega a Artur antes das 18h. Artur volta ao normal, ninguém morre e a tela de fim de dia mostra a cura.
- **P1 · Errar e tentar de novo.** Entregue a outra pessoa, a lagarta escapa e volta à horta, e o relógio avança 1h15 (1/8 do dia, como no protótipo). O inocente fica bem. O jogo não diz quem está possuído.
- **P1 · Falhar e recomeçar.** Sem cura até as 18h, morre fora de cena Raul, Lídia ou Marina, por sorteio. A tela informa o nome e oferece "Recomeçar o dia".

## Requisitos

- **FR-001 Relógio.** Duração real do dia configurável, com 15 min como valor inicial. O F3 continua acelerando e fixando a hora, sem mudar as regras.
- **FR-002 Sinais.** Artur começa o dia possuído. Os quatro sinais do protótipo viram pistas no caderno: folha rasgada no cais (E11), mudança de fala e rotina de Artur (E12), relato de Caio (E22, só após mostrar E23 a ele) e relato de Rosa (E23).
- **FR-003 Caminho até a lagarta.** Rosa (E13), Caio (E14) ou o rastro rosa na horta (E15) indicam o lugar. Joaquim (E24) ou Rosa (E25) contam que ela cura. A lagarta pode ser pega após qualquer uma de E13–E15 e aparece no inventário.
- **FR-004 Entrega.** Com a lagarta em posse, a conversa oferece entregá-la e abre a tela de entrega existente, com peças opcionais do caderno. Duas pistas de origens distintas tornam a escolha "sustentada". Sem elas, a entrega certa também cura e fica registrada como chute.
- **FR-005 Fim e reinício.** Usar a tela de fim de dia existente. Recomeçar zera relógio, caderno, inventário, lagarta, sinais e moradores, com novo sorteio.
- **FR-006 Dados e regras.** Textos e pistas vêm do caso `dia1`. As regras ficam separadas da cena, testáveis em EditMode com semente fixa.

## Fora do escopo

Dias 2 e 3, festa, persistência da morte, luto, as demais pistas do Dia 1, confronto de peças, áudio, save em disco e suporte a controle.

## Verificação

Testes de EditMode: fim do dia único, pausas, entrega certa e errada, sorteio das três vítimas e reinício limpo. Em Play Mode na `Ilha_Principal`: uma partida com cura, uma com erro seguido de cura e uma com morte e reinício, sem erros novos no Console.

## Decisões pendentes do Bruno

1. **Duração do dia.** Proposta: 15 min, a calibrar em playtest.
2. **Recomeçar o dia.** O cânone (v0.7) diz que falhar no Dia 1 não é fim de jogo: a morte persiste e o Dia 2 começa. Proposta: recomeçar só enquanto o Dia 2 não existir.
3. **Ordem em relação ao playtest web (161).** Proposta: rodá-lo antes de implementar, porque pode mudar pistas e custos.
