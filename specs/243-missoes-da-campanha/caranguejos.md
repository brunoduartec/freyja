# Missão dos caranguejos

**Primeira missão a implementar.** O menino pede que Nilo pegue **cinco caranguejos antes de o tempo acabar**. A recompensa é o chapéu com a planta da mina. O caranguejo já tem modelo, rig e caminhada lateral. [GDD](../../GDD.md#missão-dos-caranguejos)

**Item:** chapéu com a planta · **Desafio:** cinco caranguejos contra o tempo

## Praia e rotina

- Os caranguejos são fauna da costa. Cada um anda de lado, se enterra na areia até sumir, espera e emerge para repetir o ciclo. As fases são alternadas. O grupo se recompõe entre tentativas e continua presente em novas visitas.
- Um gatilho narrativo muda a rotina do menino. A partir daí, ele usa o chapéu e anda pela praia perseguindo caranguejos. Os animais seguem seu ciclo quando ele se aproxima. Nilo pode conversar com ele para aceitar ou tentar de novo.

## O que o jogador faz

1. Encontra o menino na praia. Ele diz que precisa de cinco caranguejos, informa o tempo disponível e indica onde procurar.
2. Quando termina a conversa de aceite, vê o cronômetro e o contador de `0/5` na tela. Entra uma música rápida enquanto o tempo corre. Durante a tentativa, Nilo pode pegar os caranguejos à mostra. Cada captura conta uma vez.
3. A quinta captura dentro do prazo encerra o cronômetro e a música. O objetivo passa a ser voltar ao menino. Nilo entrega os cinco e recebe o chapéu. Ao examiná-lo, registra a planta da mina no caderno.

**Regras propostas para o teste** · O cronômetro mede tempo de jogo ativo e pausa com o menu. Se zerar antes da quinta captura, a música termina e o menino pode oferecer nova tentativa a partir de `0/5`. Depois da troca, ele pode continuar procurando caranguejos na praia, agora de cabeça descoberta.

## Aceite

- Observar o ciclo da fauna fora da missão. Acionar a troca de rotina em teste e encontrar o menino de chapéu perseguindo caranguejos. Conferir a fauna após a entrega e numa nova visita.
- Ao aceitar, o contador e a música começam com o cronômetro. Testar pausa, tempo esgotado com `4/5`, nova tentativa e quinta captura dentro do prazo. Nos dois desfechos, a música rápida termina e o áudio ambiente volta.
- Cumprir a coleta e entregar os cinco concede o chapéu uma vez. Reexaminar o chapéu mantém uma única planta no caderno. Ela indica a entrada da mina na encosta. A [spec da gruta](../235-dungeon-da-mina/spec.md) permite explorar pelos marcos e ainda situa a planta na oficina, origem a conciliar com a troca.

**Em andamento** · Código e conteúdo prontos em 23/12. [Tarefas e evidência](tasks.md)

## Escolhas provisórias, a confirmar

- **Menino:** Tomás Faria, único menino do elenco. As falas ficam em `IslandDialogue.Crabs.cs`.
- **Gatilho:** fim da volta da M01. Troca em `Resources/CrabHunt.asset`, campo `after`.
- **Tempo:** 40 s, no mesmo asset. Um percurso automático, sem hesitar, pega os cinco em 4 a 13 s correndo e em 8 a 27 s andando. Falta medir com gente jogando. À mostra de 5 a 9 s e enterrado de 2,5 a 5 s, no prefab `Resources/Animals/IslandCrabs`.
- **Horário:** Tomás aceita começar até as 17h. Um salto de dia encerra a tentativa. Cenas e pôr do sol esperam o cronômetro.
- **Origem da planta:** Tomás conta que achou o chapéu na oficina em ruínas, pendurado num prego. É depoimento dele. Concilia a 235 com a troca, mas ainda é proposta.
