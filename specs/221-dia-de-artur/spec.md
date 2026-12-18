# Spec 221 — Dia de Artur

**Branch** `221-dia-de-artur` · **Data** 17/12/2026 · **Estado** decisões respondidas, implementação aguarda o playtest da 161

Primeiro ciclo jogável completo no Unity: um dia com começo, investigação, decisão e consequência. Base: `docs/design/biblia-mecanicas.md` (§1–§4, §8), `matriz-sinais-dia1.md`, `mecanica-conclusao.md` (§4) e o caso `dia1` de `Tools/MysteryWeb`.

## Percursos e aceite

- **P1 · O dia passa e acaba.** "Novo jogo" inicia o Dia 1 às 8h. O relógio corre ao andar e investigar e para em conversa, caderno, inventário, menu e leitura. O HUD avisa "Anoitecendo" às 17h30. Às 18h o dia termina uma única vez. Se uma conversa estiver aberta, o fim espera ela fechar.
- **P1 · Curar Artur.** O jogador percebe sinais, pega o lagarto na horta e o entrega a Artur antes das 18h. Artur volta ao normal, ninguém morre e a tela de fim de dia mostra a cura.
- **P1 · Errar e tentar de novo.** Entregue a outra pessoa, o lagarto escapa e volta à horta, e o relógio avança 1h15 (1/8 do dia, como no protótipo). O inocente fica bem. O jogo não diz quem está possuído.
- **P1 · Falhar e recomeçar.** Sem cura até as 18h, morre fora de cena Raul, Lídia ou Marina, por sorteio. A tela escurece e corta para o corpo da vítima caído, com pouca luz, num ponto sorteado de uma lista cadastrada. Depois aparece "[nome] morreu" e a tela de fim de dia oferece "Começar novo dia", que por ora recomeça o Dia 1.

## Requisitos

- **FR-001 Relógio.** Duração real do dia configurável, com 15 min como valor inicial. O F3 continua acelerando e fixando a hora, sem mudar as regras.
- **FR-002 Sinais.** Artur começa o dia possuído. Os quatro sinais do protótipo viram pistas no caderno: folha rasgada no cais (E11), mudança de fala e rotina de Artur (E12), relato de Caio (E22, só após mostrar E23 a ele) e relato de Rosa (E23).
- **FR-003 Caminho até o lagarto.** Rosa (E13), Caio (E14) ou o rastro rosa na horta (E15) indicam o lugar. Joaquim (E24) ou Rosa (E25) contam que ele cura. O lagarto pode ser pego após qualquer uma de E13–E15 e aparece no inventário.
- **FR-004 Entrega.** Com o lagarto em posse, a conversa oferece entregá-lo e abre a tela de entrega existente, com peças opcionais do caderno. Duas pistas de origens distintas tornam a escolha "sustentada". Sem elas, a entrega certa também cura e fica registrada como chute.
- **FR-005 Fim e reinício.** Usar a tela de fim de dia existente. "Começar novo dia" zera relógio, caderno, inventário, lagarta, sinais e moradores, com novo sorteio.
- **FR-006 Cena do corpo.** Corte curto (alguns segundos, sem controle do jogador) com câmera fixa e luz baixa. Pontos candidatos cadastrados como os do lagarto, longe de paredes e da água. Pose de caído: último quadro de um clipe de morte do pacote de animações, se existir; senão, pose estática feita no Blender. A morte em si nunca aparece.
- **FR-007 Amanhecer do galo.** Todo fim de dia, com ou sem morte, termina numa imagem de "Novo dia" e numa animação curta: a câmera se aproxima da janela do galinheiro e o galo canta em cima dele. Se o amanhecer traz uma possessão (pela bíblia, ela começa no amanhecer), o galo ganha contorno vermelho e o canto é trocado por um som arrepiante. Sem possessão, galo e canto normais. A mesma abertura, já com o galo vermelho, abre o Dia 1 antes das 8h, quando Artur amanhece possuído. Ela vem depois da tempestade e do desembarque dos três (spec 222). Exige modelo e animação do galo, que ainda não existem no Unity, e dois sons, únicos áudios desta spec. A cena do corpo (FR-006) vem antes, quando houver morte.
- **FR-008 Dados e regras.** Textos e pistas vêm do caso `dia1`. As regras ficam separadas da cena, testáveis em EditMode com semente fixa.

## Fora do escopo

Dias 2 e 3, festa, persistência da morte, luto, as demais pistas do Dia 1, confronto de peças, áudio além do galo (FR-007), save em disco e suporte a controle.

## Verificação

Testes de EditMode: fim do dia único, pausas, entrega certa e errada, sorteio das três vítimas e reinício limpo. Em Play Mode na `Ilha_Principal`: uma partida com cura, uma com erro seguido de cura e uma com morte e reinício, sem erros novos no Console.

## Decisões do Bruno (17/12/2026)

1. **Duração do dia.** 15 min como ponto de partida, configurável, a calibrar em playtest.
2. **Recomeçar o dia.** Vale só enquanto o Dia 2 não existir. Depois segue o cânone v0.7: a morte persiste e o jogo continua.
3. **Playtest web (161) antes.** A implementação espera o resultado, que pode mudar pistas e custos.
4. **Corpo da vítima (17/12).** Cena curta às 18h com o corpo caído e pouca luz num ponto sorteado, depois a mensagem e o novo dia. Escolhida a opção mais simples, em vez de o jogador achar o corpo na manhã seguinte.
5. **Galo no amanhecer (17/12).** Todo fim de dia mostra "Novo dia" e o zoom na janela do galinheiro com o galo cantando em cima. Com possessão, o galo tem contorno vermelho e o som é arrepiante. A abertura também inicia o Dia 1. Modelo do galo feito por Bruno no Tripo.
