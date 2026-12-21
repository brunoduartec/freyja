# Freyja · Banca crítica de 19/12/2026

**Veredito** — Eu voltaria para ouvir Ivo. Ainda preciso descobrir se o jogo me deixa chegar sozinho à pergunta que quero fazer a ele.

Cinco pareceres sobre a versão local da ilha em Unity. A banca examinou código, documentação, [captura da ilha](output/Minimapa-Gatos.png) e registros de testes anteriores. Não houve nova partida. As previsões sobre jogadores são hipóteses.

## 1. Game design · Quanto vale investigar?

Na [campanha escrita](GDD.md#ciclo-diário-da-possessão), Artur é sempre o primeiro possuído. A [proposta do Dia 1](specs/221-dia-de-artur/spec.md) distingue um chute de uma conclusão sustentada, mas ambos salvam a vítima. Quem já conhece a resposta pode buscar o rastro na horta e correr até Artur. Isso pode ser uma boa recompensa por ter aprendido na partida anterior. O risco maior é o novato acertar por acaso e terminar o dia sem entender o que aconteceu.

**Teste quando o ciclo estiver disponível** — Antes da entrega, pergunte em particular ao jogador o que ele espera que aconteça e por quê. Compare a justificativa à classificação do jogo. Quem deduziu sem anexar provas também merece crédito.

## 2. Gameplay · O preço de uma olhada no mapa

Com o mapa aberto por M, repetir M ou pressionar Esc leva a Perguntas. Durante a abertura, Esc fecha o caderno inteiro. Imagine tentar seguir um morador que acabou de virar a esquina. O jogador precisa descobrir em qual tela caiu antes de voltar a andar. [Entrada do teclado](Freyja/Assets/_Project/Scripts/Prototype/IslandDialogue.cs#L135).

**Teste agora** — Peça que consultem o mapa e sigam até a padaria. Observe tentativas de andar com o caderno aberto. Se houver atrito, experimente fazer M fechar o mapa quando ele foi aberto diretamente por M.

## 3. Defesa · Uma despedida disfarçada de manutenção

Nuno fala do embarque. Luana conta que a mãe queria o pai por perto no parto. Ivo diz que quer deixar os degraus em ordem para Helena e Luana. Depois dos dois relatos, surge outra pergunta para ele. A mesma tarefa que parecia um serviço de rotina pode passar a ser lida como uma despedida. É a melhor razão para voltar a alguém que o jogador já encontrou. [Falas](Freyja/Assets/_Project/Scripts/Prototype/IslandDialogue.cs#L104) e [condição da pergunta](Freyja/Assets/_Project/Scripts/Prototype/IslandDialogue.cs#L316).

**O que preservar** — Deixe o jogador ouvir Ivo antes de descobrir o embarque. Ao fim, pergunte de qual gesto ele se lembra.

## 4. Estado atual · Até onde vai a evidência?

A [entrega 225](specs/225-vida-na-ilha/tasks.md) documenta 60 entradas de agenda vistas em execução e seis interações testadas. Na captura do cais, telhados quentes, água clara e moradores conversando dão ao lugar um ar de férias que combina com a chegada dos amigos. O pedido de Artur para consertar o bote enquanto há luz fica mais inquietante nesse cenário.

A abertura e a virada já tiveram testes separados. A ligação automática às 18h e a progressão da possessão seguem pendentes segundo as [notas](NOTES.md). Ver moradores trabalhando comprova que há uma rotina para observar. Ainda falta demonstrar que alguém de fora percebe um desvio e age a tempo.

## 5. Crítica cética · O caderno sabe antes de mim

Abrir o [caderno vazio](Freyja/Assets/_Project/Scripts/Prototype/InvestigationNotebook.cs#L238) já pode mostrar “Por que Ivo precisa partir antes do nascimento?”. A [pergunta inicial](Freyja/Assets/_Project/Scripts/Prototype/InvestigationNotebook.cs#L143) pressupõe a ligação que Nuno e Luana ajudam a descobrir. A tira azul é uma observação registrável, mas não entra na condição que libera a pergunta a Ivo. Posso acabar procurando as duas conversas que o roteiro exige depois de o jogo já ter feito a conexão por mim.

**Primeiro experimento** — Compare a versão atual com uma abertura em que o caderno só pergunta por que há tanta pressa para os visitantes partirem. Revele a questão de Ivo conforme surgirem evidências. Observe se a curiosidade aumenta ou se os jogadores ficam sem rumo.

## Decisão da banca

Faça primeiro uma sessão curta com cinco jogadores novos, sem mencionar Ivo. Diga apenas “Explore o cais e descubra o que está acontecendo”. Anote quando abrem o caderno, a primeira suspeita espontânea e a primeira volta voluntária a um morador. Ao final, pergunte “O que você viu, o que alguém contou e o que você concluiu?”.

Se lembrarem da pergunta do caderno, mas não conseguirem atribuir os relatos, reveja a ordem das revelações. Se conseguirem explicar a situação e quiserem voltar a Ivo, preserve esse percurso e passe ao teste do Dia de Artur.
