# Freyja · Plano de melhorias do playtest

*26/12/2026 · Lote 1 implementado; os outros aguardam as decisões. Origem: [diário do jogador](https://claude.ai/artifact/GcA3mMP9ts8CY1bgk5aC3n), do Dia 1 às 9h40 do Dia 2.*

**Objetivo:** quem joga sempre tem um próximo passo, recebe resposta quando mostra uma prova importante e sente a primeira morte.

**Base:** uma partida, sem som, com teclado simulado e caminhada automática. As causas dos lotes 2 a 4 vieram da leitura do código. Onde está “confirmar”, ainda falta reproduzir.

## Ordem sugerida

| Lote | O que resolve | Tamanho | Fluxo |
| --- | --- | --- | --- |
| 1 | A história não trava, e textos e lugares combinam | Pequeno | Direto |
| 2 | Artur responde, a morte pesa, o caderno mantém o fio | Médio, quase todo texto | Direto, após as decisões 1 a 3 |
| 3 | Começo mais claro e entrada do enigma da voz | Pequeno a médio | Direto |
| 4 | Continuar a partida depois | Grande | Spec completa, após a decisão 4 |

## Lote 1 · Não travar (feito em 26/12, falta 1.6)

**1.1 Caio não chegava à horta.** Causa: no playtest eu pausava o Editor entre as jogadas. O vigia da caminhada contava o tempo parado como falta de avanço, e uma pausa de 8 s derrubou nove moradores no mesmo segundo. A falha virava bloqueio porque a rotina só tenta de novo na troca de turno, e a isca dependia da chegada dele.

- `IslandWaypointWalker`: um congelamento do jogo não conta mais como caminhada parada.
- `WorldEventDirector`: se a caminhada de um evento falhar, o morador tenta de novo.
- `WorldEvent`: a horta abre 1h30 de jogo depois da folha, mesmo sem Caio. Preferi isso às 15h fixas porque a folha pode cair justamente às 15h.
- **Provas em Play Mode:** a mesma pausa manteve nove de nove andando. Uma falha forçada foi retomada na hora. Caio chegou à horta em 57 s, e a isca abriu. Com ele impedido de andar desde as 12h30, a isca abriu às 14h.

**1.2 Registro no Armazém.** Objetivo, dica de Lara e origem dos dois registros agora dizem “Armazém do cais”. A bancada e a manivela continuam no “galpão”.

**1.3 Ivo e 1.4 Tomás: nada a corrigir.** Sem pausas, Ivo estava no degrau e Tomás, na praia.

**1.5 Confronto.** Fechar o caderno encerra a comparação. Falta conferir na tela.

**1.6 O E pegou o objeto, não a pessoa (confirmar à mão).** O jogo já prefere quem está à frente, e minha caminhada automática pode ter virado Nilo para o lado errado. Testar com teclado e controle: Artur e o papel, Ivo e a marmita, Mauro e o lagarto.

**Achado novo:** no teste sem pausa, Duda também desistiu de uma caminhada, no largo, em (414,7; 7,2; 2,0). Fora dos eventos, quem falha segue parado até a próxima troca de turno.

## Lote 2 · Fazer a investigação responder

**2.1 Artur reage às provas.** Das 17 reações a registros em `InvestigationNotebook.ReactionTo`, nenhuma é dele. Escrever cinco: previsão da morte, contagem do resgate, aviso de embarque, folha rasgada e registro de Celina. Ele desvia, corrige a conta ou pergunta as horas, sem confirmar a possessão. Rascunhos, a revisar por [vozes.md](specs/247-dialogos-com-memoria/vozes.md):

> **Previsão:** “Eu disse a hora. Que horas são agora?”
>
> **Folha rasgada:** “Isso é conta minha. Quem te deu?”

**2.2 Cecília e a reunião.** Dar a ela uma reação a “Ninguém levantou a mão”, de Luana. É a ligação mais natural do Dia 1 e hoje fica sem resposta.

**2.3 Trocar “Nenhum comentário sobre essa pista.”** Usar um gesto, como “Cecília lê até o fim e devolve o papel.” O jogador entende que foi ouvido e que ali não há pista.

**2.4 A primeira morte tem rosto.** A vítima do Dia 1 é sorteada entre Raul, Lídia e Marina. Saiu Marina, que eu não conhecia, e só Inês tem fala de luto por ela.

- Sortear primeiro entre as vítimas que Nilo já conheceu (decisão 1).
- Dizer o nome na contagem do cais, na manhã seguinte.
- Fazer Lara ou Breno sugerir uma visita à família.
- Escrever uma fala de alguém de fora da família para cada vítima do Dia 1.
- **Pronto quando:** com qualquer das três vítimas, o jogador ouve o nome e sabe quem procurar até as 9h do Dia 2.

**2.5 O caderno mantém o fio.** `LeadingQuestion` para em “Por que a vila decidiu que Ivo deveria partir?”. Acrescentar perguntas depois da folha rasgada, do registro de Celina, da primeira morte e da voz na escola.

**2.6 A dedução fica com o jogador.** Três missões escrevem uma leitura pronta no campo de hipóteses (`Suppose`). Trocar por perguntas, fora do campo do jogador (decisão 2). Exemplo: “O que mudou na conta no dia em que Celina se foi?”

## Lote 3 · Começo e enigma da voz

- **3.1 Quem é Nilo.** Na abertura, “Nilo, o remo!” toca com Breno em primeiro plano. Enquadrar Nilo nessa fala.
- **3.2 Chuva.** Ler o aviso encerra a pancada na hora (`FirstRain`). Deixar a chuva diminuir aos poucos ou seguir até o Armazém. Aliviar os traços sobre Nilo e as legendas.
- **3.3 Voz no largo.** Lara apresenta a escuta com uma frase antes do primeiro ponto. Tirar de trás do telhado o anel que fica meio escondido.
- **3.4 Objetivo.** A faixa some em 7 segundos, mas o H já repete o próximo passo. Ver no teste com pessoas se elas percebem isso, antes de criar algo novo.

## Lote 4 · Continuar depois

Não achei gravação de partida: o código guarda só preferências. Proponho gravar sozinho a cada amanhecer, com “Continuar” no título. É o item mais caro, porque caderno, inventário, conversas, missões, cenas vistas e mortes precisam voltar juntos. Fazer depois dos lotes 1 e 2.

## Decisões suas

1. **Vítima:** sortear entre as que Nilo já conheceu? *Recomendo sim.* Se não conheceu nenhuma, vale o sorteio atual. Muda uma regra do GDD.
2. **Hipóteses:** o jogo pergunta em vez de concluir? *Recomendo sim.*
3. **Silêncio:** a 247 decidiu que, sem novidade, fica só o retrato. Joguei achando que era erro. *Recomendo manter e juntar um gesto curto*, como “Mauro volta para a enxada.”
4. **Gravação:** entra antes do próximo teste com pessoas? *Recomendo não*, se cada sessão couber em um ou dois dias do jogo.

## O que preservar

A abertura e a ameaça de Artur, Rosa retomando a conversa anterior, as 22 xícaras de Rita, “Pai, eu moro aqui”, a contagem do Dia 2 e a cena da voz na escola.

## Como saber se melhorou

1. Do lote 1, falta jogar da isca à entrega do lagarto em Play Mode.
2. Depois do lote 2, jogar os Dias 1 e 2 inteiros, uma vez com cada vítima.
3. Depois do lote 3, usar o teste com cinco pessoas já previsto para a 246, com som. Perguntar ao fim do Dia 1: “O que você ia fazer agora?” e “Quem morreu?”. Meta: quatro das cinco respondem às duas.
