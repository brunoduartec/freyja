# 227 · Ilha viva em uma build jogável

Proposta de 21/12/2026 · Aguardando aprovação

As três etapas da [226](../226-ilha-viva/validacao.md) já estão na main. Esta avaliação verifica se o jogo mantém a fluidez, a leitura das pistas e o ciclo dia/noite fora do Editor. O Mac é o ambiente de teste local. A escolha de plataformas finais continua aberta.

## Percurso

1. **Movimento.** Caminhar do cais até o largo, passando por uma árvore. Comparar calmaria e brisa, observar a espuma nos pilares e conferir a visibilidade de Nilo sob a copa.
2. **Luz.** Comparar cais e largo à 0h, 6h, 12h, 18h e 21h, com o mesmo enquadramento da 226. Inspecionar o aviso de embarque, conversar com Artur e entrar na venda. Rostos e pista devem continuar legíveis e a névoa deve ficar fora do interior.
3. **Relógio.** Assistir à abertura, pausar e retomar, acompanhar um ciclo completo e testar a virada. A troca de configuração visual deve manter a hora e as rotinas.

## Aceite

- Abrir uma build local para macOS diretamente e jogar o percurso com os três grupos ativos por padrão. Preservar o estado da cena, dos pacotes e das configurações do projeto.
- Comparar os efeitos desligados com cada etapa cumulativa. Registrar equipamento, resolução nativa da janela e qualidade. Medir ao menos 300 quadros por condição após aquecimento, com duas rodadas no mesmo ponto. Informar a mediana, o percentil 95 e o tempo de GPU quando disponível. Identificar quedas reproduzíveis sem presumir uma meta de FPS.
- Conferir o sol, a exposição e os 70 lampiões contra as [medições da 226](../226-ilha-viva/evidencias/ciclos.csv). Preservar as transições individuais entre 5h30 e 6h30 e entre 17h30 e 18h30, a noite plena das 21h às 3h e o retorno às 8h após a abertura e a virada. Usar a prévia visual para comparações fora de ordem.
- Entregar a build local, as medições e capturas comparáveis. Registrar diferenças e recomendar ajustes somente onde houver evidência. Alterações de direção de arte e progressão ficam fora desta avaliação.
