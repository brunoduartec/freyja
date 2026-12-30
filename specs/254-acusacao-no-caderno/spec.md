# 254 · Acusação no caderno

*30/12/2026 · Aprovada pelo Bruno em 30/12, com “A família se fecha” como preço do chute. Parte do teste 3D no navegador (`Game.accuse`) e completa a etapa 2 da [245](../245-dia1-com-desafio/spec.md).*

O jogador deve chegar à entrega já sabendo de quem suspeita e por quê. Hoje as peças só são pedidas na hora de entregar o lagarto, em uma lista com o caderno inteiro, e quase nada muda por escolhê-las bem.

## Como funciona

1. **Acusar.** Na aba Hipóteses, o jogador escolhe um dos rostos que já conheceu e duas peças do caderno. A acusação fica escrita na página: "Desconfio de Rosa. Dalva contou. Caio também." Pode ser trocada até a entrega e não gasta tempo.
2. **Discutir.** Ao fechar a acusação, Lara ou Breno aponta o defeito dela, se houver, em uma frase: as duas peças vêm da mesma pessoa, a peça é fala do próprio acusado ou não é sobre ele. Se não houver, Lara diz só que dá para defender a ideia. **Ninguém diz se a pessoa é a certa.**
3. **Entregar.** Ao entregar ao acusado, a tela mostra as duas peças já escolhidas e pede só a confirmação. Entregar sem acusação ou a outra pessoa continua possível, com a lista de hoje.
4. **Consequência.** O erro custa 1h15, como hoje, e a página recebe um risco: aquela acusação caiu. Na cura provada, a última página passa a dizer por quê: "Dia 1: Rosa voltou a si. Dalva e Caio me fizeram ver."

## O preço do chute

*Pedido do Bruno em 30/12: "Se for chute, não seria interessante ter alguma consequência?"*

O chute certo salva a vida, mas ninguém entende como Nilo sabia, e a família de quem voltou a si se fecha.

- **Antes:** se as peças não passam na conferência dos amigos, Lara avisa na tela de entrega que vão perguntar como ele sabia. O jogador arrisca sabendo. O aviso olha só as peças, então não revela se a pessoa é a certa.
- **Depois:** a casa da pessoa recusa o convite para a mesa do Dia 3: Marçal por Artur ou Rosa, Pires por Nuno, Nogueira por Rita, Batista por Luana ou Ivo. Se já tinha aceitado, volta atrás. Sem todas as casas, a maldição continua.
- **Como reparar:** ir até a pessoa curada, admitir que foi palpite e ouvir o que ela lembra daquele dia. Isso adianta o relógio em 1h15, o mesmo preço do erro, e a casa volta a aceitar. Dá para reparar desde o dia da cura. Quem chuta no fim da tarde do Dia 3 pode ficar sem tempo.
- **Se a pessoa não estiver ao alcance**, alguém da mesma casa ouve no lugar dela.

## Regras

- "Prova" continua como está em `Campaign.Sustained`: dois sinais da pessoa, de origens distintas, que não sejam fala dela.
- O comentário dos amigos confere só origem, autoria e assunto. Ele vale igual para inocentes: uma acusação bem montada contra a pessoa errada também recebe "dá para defender". É assim que o jogador pode errar com convicção.
- A acusação vale para o dia. Ao amanhecer, a página nova começa em branco e a anterior continua legível.
- A acusação é salva com a partida (245).

## O que muda no código

- `Campaign`: de quem cada registro fala, também para os inocentes de cada dia.
- `InvestigationNotebook`: a página da acusação, ao lado do texto livre, que continua.
- `IslandInterfacePanels`: a entrega já preenchida.
- `Reckoning`: o motivo da cura. `SavedGame`: a acusação de cada dia.
- `FeastMission`: a recusa por chute, ao lado das recusas que já existem.
- Cerca de oito falas novas de Lara e Breno, de até 85 caracteres, e uma recusa e uma conversa de reparo por família, para o Bruno ler antes de entrarem.

## Etapas (cada uma termina com avaliação)

1. **Acusar e entregar**, com teclado e controle, nos três dias.
2. **Discutir, preço do chute e última página**, com as falas novas.

## Aceite

- Testes de Editor: acusação provada, acusação bem montada contra inocente, duas peças da mesma pessoa, fala do próprio acusado, e a volta pelo save.
- Nenhum texto antes da entrega diferencia o possuído de um inocente com peças do mesmo tipo.
- Em cada dia, uma cura por chute fecha a casa certa, e o reparo a reabre, inclusive com vítimas na família e depois de continuar uma partida salva.
- Play Mode: em cada dia, uma cura provada pela acusação. No Dia 1, também um erro com acusação seguido de cura.
- A página cabe em 1280×720 com os 32 rostos possíveis, só com controle.

## Fora desta spec

Seguir suspeitos, sorteio nos Dias 2 e 3, confronto em público e pistas novas.

## Decidido

Palpite certo continua curando, agora com o preço acima. O Bruno escolheu esse preço em 30/12.
