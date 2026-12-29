# 244 · Tarefas

## Etapa 1 · Andar juntos (aprovada em 23/12)

- [x] T001 Rastro de Nilo e lugar de cada amigo (`CompanionTrail`), com testes.
- [x] T002 Modo de seguir no `IslandWaypointWalker`, rotina suspensa e passo na velocidade certa.
- [x] T003 `CompanionParty`: seguir, parar, abrir passagem e reaparecer fora da tela.
- [x] T004 Espera nas casas pequenas, na mina e na gruta, com a medida de cada interior.
- [x] T005 Conversa, `E` e cenas.
- [x] T006 Lara guia na M01 e volta ao grupo.
- [x] T007 Compilação, Console e testes de Editor e Play Mode.
- [x] T008 Play Mode com a câmera real: M01, escadas, mirante, farol, interiores, mina e gruta.

### Evidência (23/12, Play Mode na Ilha_Principal, com o jogador andando pelas rotas)

- Do cais ao mirante correndo e de volta: depois que os dois alcançam Nilo, ninguém passa de 12 m dele por mais de 0,3 s.
- Entram com Nilo: Armazém, Salão, Igreja, Costa e Neves. Esperam na porta: Raul, Artur, Gomes, Nogueira, Cecília, Amélia, Seixas, Padaria, Venda, Oficina e farol.
- Mina: esperam na boca da ruína. Na saída pela ilhota, reaparecem ao lado de Nilo no escuro.
- M01: Lara vai na frente até o largo, Breno acompanha Nilo e ela volta ao grupo na chegada.
- Conversa com Ivo: os dois ficam atrás e o quadro continua limpo. Às 18h, voltam à rotina.
- Custo: 0,006 a 0,011 ms por quadro.
- Editor: 401 de 401. Play Mode: 81 de 82, somando a suíte e a repetição de dois testes que a consulta ao editor interrompeu. `CancelDuringEntryLeavesNoProps` já falha na `main`.

### Limites

- Não testados a pé: Batista, Teresa Faria e Joaquim. O Galpão e a casa Modular não abriram passagem no teste.
- A M01 foi testada a partir da etapa de Luana, sem tocar a abertura inteira.
- Buraco ao lado da trilha do farol, em (419, 21, 46): Nilo cai e não sai andando. Já existia.

## Etapa 2 · Dicas

*[Plano](plan.md) e [falas](dicas.md) aprovados em 23/12.*

- [x] T009 Escolha da dica (`CompanionHints`) e leitura do caderno, com testes de cada situação, inclusive fora de ordem.
- [x] T010 Teste das direções contra as agendas e de que nenhuma dica cita o possuído com o lagarto no ombro, nem o segredo de Joaquim.
- [x] T011 Botão: `H`, direcional para cima, símbolo e atalho “Dica” nos primeiros minutos.
- [x] T012 `CompanionVoice`: legenda, dois toques, distância e última dica lembrada.
- [x] T013 Falas espontâneas: 40 s sem avanço no lugar do lembrete, pista esquecida e intervalo de 60 s.
- [x] T014 Compilação, Console e testes de Editor e Play Mode.
- [ ] T015 Play Mode com a câmera real: M01 e M02 até a cura, uma entrega errada, dez minutos parado no mesmo passo, mina, teclado e controle. Falta só jogar as conversas em sequência, sem atalho de teste.

### Evidência (24/12, Play Mode na Ilha_Principal, com a tecla de verdade)

- As duas dicas batem com o objetivo ou o próximo passo do caderno nos 6 passos da M01, nas 9 situações da M02 e no dia 2. `H` e direcional para cima respondem igual.
- Caminho real do lagarto, com as cenas: folha, captura, entrega errada a Mauro, nova captura e cura.
- Dez minutos parado, com o tempo acelerado 10 vezes: falas aos 40, 101 e 222 s e silêncio até um registro novo. Depois dele, a sequência recomeça.
- Passar pelo aviso sem ler rende um comentário, uma vez só. Lara chama para o largo na mesma legenda.
- Na mina, sai “Nilo lembra” com a última dica. Com caderno ou conversa abertos, ninguém fala.
- Com a legenda no maior tamanho e duas linhas, a fala não cobre o aviso do caderno nem a ação do `E`.
- Custo: 0,06 ms por checagem, quatro vezes por segundo.
- Testes novos: 14, com todas as combinações da M02 no dia 1 e as agendas de quem é citado.
- Play Mode: 82 de 82 na branch. Depois de juntar com a etapa 4 da 241: Editor 436 de 436 e as dicas da M02 repetidas no jogo.

### Limites

- Os registros das conversas entraram direto no caderno. A M01 e a M02 não foram jogadas de ponta a ponta, conversa por conversa.
- A noite não tem dica: às 18h o jogo já emenda o pôr do sol e a virada do dia.
- Duas falas mudaram da versão aprovada, porque só valiam se Nilo estivesse no lugar certo: “O aviso está no galpão do cais.” e “O Artur trabalha no cais, perto do galpão.”

## Etapa 3 · Os três dias

- [ ] A planejar depois da avaliação da etapa 2.
