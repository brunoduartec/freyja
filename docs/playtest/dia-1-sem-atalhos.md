# Dia 1 · validação funcional no Unity 6

Base `1db86187`, Editor 6000.3.25f1 no Linux. Partida iniciada pelo título com Novo jogo, controle por teclado e salvamento separado. A avaliação considera somente o funcionamento.

## Primeira partida

| Trecho | Resultado | Evidência |
|---|---|---|
| Fuga e embarque | Passou | Segui a guia com WASD e usei E para embarcar. [Hotel](dia-1/01-hotel.png) · [Embarque](dia-1/02-embarque.png) |
| Tempestade | Falha visual | Surgiram blocos pretos sobre o barco e o remo. A cena prosseguiu. [Captura](dia-1/03-tempestade.png) |
| Chegada | Passou | Os dois vultos apareceram no cais. O grupo entrou na cabine e desembarcou antes do galo. [Convés](dia-1/04-chegada.png) · [Cabine](dia-1/05-cabine.png) · [Cais](dia-1/06-desembarque.png) |
| Resgate de Breno | Passou | A corda escapou, usei H para pedir ajuda e alternei segurar e soltar E conforme os avisos. Artur contou 32 e depois 33. [32](dia-1/07-contagem.png) · [Corda](dia-1/08-resgate.png) · [33](dia-1/09-breno.png) |

## Retomada automática

`ResumeGameTests.TheIslandComesBackAsItWasSaved` passou em Play Mode após as correções. O XML da execução registrou um teste aprovado, zero falhas e zero ignorados.

- Jogo — ao retirar um morador, a campanha mantinha o controlador inativo na lista de rotinas. Agora cancela e remove o registro antes de desativar o objeto.
- Teste — a partida de exemplo omitia uma orientação gerada pela etapa já registrada. A comparação continua exigindo igualdade de todas as pistas.
- Teste — a busca por caminho encontrou o modelo que a campanha preserva desativado. O diagnóstico confirmou que o objeto e o controlador estavam inativos. O teste exige que o modelo exista e verifica diretamente que ele está desativado e inativo na hierarquia.
