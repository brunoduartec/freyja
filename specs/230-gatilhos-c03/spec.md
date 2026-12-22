# 230 · Gatilhos de cinematic e C03 “A rede de Celina”

Etapa 3 do [plano de cinematics](../../PLANO-CINEMATICS.md), sobre o formato da 229. Hoje cada cena é disparada à mão no código: a C01 pela `OpeningSequence` depois do galo e a C02 pelo `IslandInterfacePanels` quando o aviso fecha pela primeira vez. O objetivo é que o próprio roteiro diga quando a cena toca, e a C03 é a primeira cena a usar isso.

## O que entra

1. **O roteiro passa a ter um gatilho.** O `CinematicScript` ganha campos opcionais:
   - **Lugar:** um centro e um raio, ou o `PlaceName` de um prédio.
   - **Janela de horário:** por exemplo, das 8h às 12h.
   - **Cena anterior:** o id de uma cena que precisa ter tocado antes.
   - **Objetivo de reserva:** uma linha que vai para o caderno se o jogador pular a cena.

   A cena dispara quando todas as condições preenchidas valem ao mesmo tempo. C01 e C02 continuam com os disparos atuais.
2. **Um diretor na cena** (`CinematicDirector`) carrega os roteiros que têm gatilho e confere as condições quatro vezes por segundo, sem alocar memória. Ele espera enquanto houver um diálogo, um menu, outra cena ou a virada do dia acontecendo. Quando a cena dispara, ele:
   - toca a cena pelo `CinematicTake`;
   - pausa o relógio;
   - aceita o pulo, como a abertura.

   Cada cena toca uma única vez por partida. A opção “Reiniciar e ver abertura” zera esse registro.
3. **C03 “A rede de Celina”**, com 8 a 10 segundos:
   - **Gatilho:** a primeira entrada no largo depois de M01_DiscussaoNoCais, das 7h às 17h.
   - **Cena:** Rosa Marçal, uma cópia como nas cenas anteriores, dobra uma rede perto do chafariz com o `Fishing01_Loop` (a conferir). Ela para, gira para Nilo, Lara e Breno e diz: “A Celina deixou essa por terminar. Era um dia de sol como hoje.” Celina é a irmã falecida de Rosa e tia de Caio (`Lore/snowflake/03_personagens.json`, ainda em avaliação). A fala do plano, “A Celina também chegou num dia de sol”, dava a entender que ela era visitante.
   - **Fim:** a cena devolve o controle com Rosa visível no enquadramento isométrico.
4. **Consequência da C03:** abre uma pergunta nova a Rosa sobre Celina, que leva ao caso de M04. Se o jogador pular a cena, o caderno anota: “Rosa falou de uma Celina. Pergunte a ela.”

## Propostas a aprovar

- **Resposta de Rosa:** “Minha irmã. Fazia rede melhor do que eu. Essa ficou com a última carreira por terminar, e eu não tive coragem de acabar.” A resposta não diz como Celina morreu nem a liga a Artur. O caderno de Artur e a contagem do caso de Celina (31 em terra de manhã e 30 à tarde) ficam para a M04.
- **A rede:** o projeto tem só o prefab `SuporteRede` e o material `Praia191_Rede`, nenhuma rede solta. Proponho usar um pano dobrado simples feito em Blender, sem Tripo. A outra opção é Rosa apenas gesticular sobre o suporte.

## Fora do escopo

- As cenas C04 em diante e os eventos E01 a E03.
- Animações novas: a cena usa os gestos UAL e os clipes que já existem.
- Vozes. A trilha da 228 continua tocando por baixo.

## Aceite (Play Mode, cena Ilha_Principal)

- Entrar no largo antes da C02 não dispara nada. Depois da C02, a C03 toca uma vez, e entrar de novo no largo não a repete.
- Durante uma conversa no largo, a cena só toca quando a conversa termina.
- O relógio fica parado durante a cena, e não aparecem varas soltas nem Nilo em dobro.
- Pular a cena deixa o objetivo no caderno, e a pergunta a Rosa aparece nos dois casos.
- Um teste do diretor cobre a janela de horário e a cena anterior, porque a C03 sozinha não cobre o horário sem um lugar.
- Compilação e Console sem erros novos. Um contact sheet da C03 fica em `specs/230-gatilhos-c03/`.
