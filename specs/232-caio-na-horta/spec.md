# 232 · E02 “Caio na horta”

*22/12/2026 · Aguardando aprovação. Continua o [plano de cinematics](../../PLANO-CINEMATICS.md) depois da C04 ([231](../231-folha-rasgada/spec.md)).*

Depois que o pai o manda para o barco, Caio atravessa a ilha sozinho e se ajoelha num canteiro para dar comida ao lagarto rosa. Quem o segue descobre o animal que cura Artur. É o primeiro evento no mundo: o jogador não perde o controle.

## Decisão do usuário (22/12)

A “lagarta rosa” é um **lagarto rosa, que era de Maura**. Os documentos ainda dizem “lagarta” e não citam Maura como dona. Esta entrega corrige GDD, bíblia de mecânicas, plano de cinematics, plano de missões e o texto do painel de entrega. A novela, o protótipo web e os textos de specs antigas ficam como estão, com a divergência registrada em `docs/canon/`. O jogador não ouve o nome de Maura na E02. Essa ligação fica para a M04.

## O que entra

1. **Caio sai do cais.** No fim da C04, o Caio verdadeiro fica onde a cena o deixou e sai andando. Se a C04 acontecer sem câmera, ele parte de onde estiver. Conversar com ele o faz parar, e depois ele segue.
2. **Na horta.** Ele vai até o canteiro de Mauro, ao lado da casa dos Neves, ajoelha-se e fica até as 19h, quando a rotina normal o leva para casa. Os terraços de terra acima não servem: estão vazios e o caminho até eles é incompleto.
3. **O lagarto.** O modelo animado que hoje percorre 11 pontos da ilha passa a ir para esse canteiro e fica por perto. Ainda não pode ser pego (C05).
4. **Caio responde ali:** “O que você está fazendo aqui?” “Dando comida pro lagarto. O rosa. Meu pai diz que é bobagem. Antes ele vinha comigo.” Entra como depoimento.
5. **Rosa indica o caminho**, depois da C04: “Onde está Caio?” “Quando o pai fica assim, ele some pra horta do Mauro.”
6. **Se o jogador perder:** no canteiro ficam pegadas miúdas, a marca de uma cauda e uma fruta mordida, que podem ser examinadas com E em qualquer hora depois disso.

O evento fica num arquivo de dados (cena anterior, morador, destino, gesto, hora final e rastro), para servir também à E01 e à E03.

## O dia precisa ficar mais longo

Do cais à horta são cerca de 118 m. Caio anda a 1,6 m/s e leva 74 s, mas o dia inteiro dura 96 s: ele chegaria 18 horas depois. Correndo, Nilo gasta 22 s só na ida, ou 5h30 do jogo, e ainda precisa voltar a Artur antes das 18h. Proponho **25 s por hora das 6h às 18h** (5 min de dia) e manter os 4 s por hora à noite. Caio chegaria perto das 14h. A janela da C04 passaria de 16 s para 100 s. O valor fica ajustável no Editor.

## Decisões a aprovar

- **Duração do dia**, como acima. Sem ela, o evento não cabe no Dia 1.
- **Lagarto preso à horta** da C04 até o fim do dia. Ele deixa de passear nesse período, para que a pista de Rosa seja verdadeira.

## Fora do escopo

Pegar e entregar o lagarto (C05 e C06), plantar os terraços e a história de Maura. O plano prevê que o animal “se desfaz” na cura; sendo o lagarto de Maura, isso precisa ser revisto na C06.

## Aceite (Play Mode, `Ilha_Principal`)

- Vista, pulada ou sem câmera, a C04 leva Caio à horta uma vez, andando por caminho completo e sem atravessar paredes.
- Ele se ajoelha virado para o canteiro, sem ocupar o lugar de Mauro, e o lagarto aparece perto. Às 19h a rotina normal volta.
- As duas perguntas e o rastro entram no caderno uma vez. Reiniciar zera tudo.
- Os moradores cumprem os turnos com o dia mais longo, e C01 a C04 continuam tocando.
- Testes cobrem o ritmo do relógio e o disparo do evento. Console sem erros novos.
