# Dia 1 · validação funcional no Unity 6

Base `1db86187`, Editor 6000.3.25f1 no Linux. Partida iniciada pelo título com Novo jogo, controle por teclado e salvamento separado. A avaliação considera somente o funcionamento.

## Primeira partida

| Trecho | Resultado | Evidência |
|---|---|---|
| Fuga e embarque | Passou | Segui a guia com WASD e usei E para embarcar. [Hotel](dia-1/01-hotel.png) · [Embarque](dia-1/02-embarque.png) |
| Tempestade | Falha visual | Surgiram blocos pretos sobre o barco e o remo. A cena prosseguiu. [Captura](dia-1/03-tempestade.png) |
| Chegada | Passou | Os dois vultos apareceram no cais. O grupo entrou na cabine e desembarcou antes do galo. [Convés](dia-1/04-chegada.png) · [Cabine](dia-1/05-cabine.png) · [Cais](dia-1/06-desembarque.png) |
| Resgate de Breno | Passou | A corda escapou, usei H para pedir ajuda e alternei segurar e soltar E conforme os avisos. Artur contou 32 e depois 33. [32](dia-1/07-contagem.png) · [Corda](dia-1/08-resgate.png) · [33](dia-1/09-breno.png) |
| Caderno e registro de Ivo | Passou | Tab abriu os registros do cais. Examinei o aviso com E. [Caderno](dia-1/10-caderno.png) · [Aviso](dia-1/11-aviso.png) |
| Investigação com Nuno | Passou | Nuno explicou a marca no aviso. O caderno registrou o depoimento e o jogo ofereceu seguir até Luana ou procurar Rosa e Caio. Apareceu “Partida salva”. [Conversa](dia-1/12-nuno.png) · [Objetivo](dia-1/13-objetivo.png) |

O objetivo dizia “Armazém do cais” e o lugar se identificava como “Galpão do cais”. Examinar o aviso ali fez a missão avançar. Até essa escolha, não vi instrução explícita para ler a folha de Artur. O aviso que li era o de embarque de Ivo.

A sessão ficou aberta durante uma interrupção e o relógio do jogo avançou até o encerramento da campanha. A parte sem controle do jogador fica fora da validação.

## Retomada manual · nova partida

A opção Continuar do encerramento levou à tempestade e a outro resgate. Repeti a corda, li o aviso de Ivo e conversei com Nuno. Ainda não confirmei a identidade do possuído.

| Verificação | Resultado | Evidência |
|---|---|---|
| Sair para o título | Passou | A pausa confirmou a partida salva e o título mostrou o mesmo dia e horário. [Confirmação](dia-1/15-salvo.png) · [Título](dia-1/16-titulo.png) |
| Continuar | Passou nos itens comparados | Nilo voltou à mesa do aviso. O objetivo, a pergunta sobre Luana, as duas pistas relacionadas e os três registros recentes coincidiram. [Antes](dia-1/14-antes.png) · [Posição](dia-1/17-retomada.png) · [Depois](dia-1/18-depois.png) |
| Orientação junto a Artur | Parcial | O Armazém é outro prédio acima do Galpão. Ao lado de Artur, E oferece conversa. Ao deslocar Nilo junto à mesa, aparece “Ler o registro antigo”. A resposta diz que falta saber qual dia procurar. [Artur](dia-1/19-artur.png) · [Comando](dia-1/20-registro.png) · [Resposta](dia-1/21-resposta.png) |

O aviso no balcão não identifica a folha pelo nome de Artur. Falta verificar se é o mesmo documento pedido mais adiante. A retomada aconteceu de manhã, logo após a primeira escolha de investigação.

## Retomada automática

`ResumeGameTests.TheIslandComesBackAsItWasSaved` passou em Play Mode após as correções. O XML da execução registrou um teste aprovado, zero falhas e zero ignorados.

- Jogo — ao retirar um morador, a campanha mantinha o controlador inativo na lista de rotinas. Agora cancela e remove o registro antes de desativar o objeto.
- Teste — a partida de exemplo omitia uma orientação gerada pela etapa já registrada. A comparação continua exigindo igualdade de todas as pistas.
- Teste — a busca por caminho encontrou o modelo que a campanha preserva desativado. O diagnóstico confirmou que o objeto e o controlador estavam inativos. O teste exige que o modelo exista e verifica diretamente que ele está desativado e inativo na hierarquia.
