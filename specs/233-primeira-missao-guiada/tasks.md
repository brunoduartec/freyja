# 233 · Tarefas e validação (22/12)

- [x] Etapas pelo que o jogador sabe (`FirstMission`), usadas pelo objetivo da tela e do caderno.
- [x] Falas de encaminhamento de Nuno, Luana e Ivo, e o recado a Mauro (`MauroMessage`).
- [x] Lembrete: ao mudar de etapa, em lugar novo e a cada 40 s de exploração (`FirstMissionGuide`). O texto quebra linha.
- [x] Mapa: destino circulado, nomes por visita ou citação, salão comunitário e casa dos Batista.
- [x] Lara: sinal `m01_lara_guia` e exceção de rotina até o largo, a 2,4 m/s. Para a 10 m de Nilo, retoma a 6 m e desiste após 45 s.
- [x] C04: `Trigger.EarlyAfter` dispensa a hora inicial quando a volta termina. A exceção de Caio passou a valer desde as 6h, para o caso de a cena tocar antes das 9h.
- [x] Ivo na escadaria do largo (`vida_degrau`), com pedras soltas e caixa de reparos já existentes no projeto. Fala, objetivo e mapa atualizados.
- [x] Colher de pedreiro na mão esquerda de Ivo (`studio_assentar_pedra`, ação só dele; Osvaldo segue em `studio_mureta`). Fonte Sculta e conversor em `Source/Blender/ColherPedreiro/`.
- [x] Degrau torto: a ponta direita do primeiro degrau virou `Degrau solto`, inclinado 7° e girado 6°. Não tem colisor nem altera a NavMesh. Gerar a ilha de novo pelo menu Terreno 174 desfaz a mudança.
- [x] Importar, compilar e testar na 6000.3.25f1, já com a ruína, a mina e o chafariz da `main` nesta branch.
- [x] Terreno: as escadas (1.227 pontos de altura, 147 de pintura) foram levadas para `EncostaMina_Terreno.asset`, usado pela cena com a mina. Não houve sobreposição com o recorte da mina. Malha refeita.
- [x] C04 começa também ao entrar no Armazém do cais (`AlsoInside` no gatilho). O prédio volta a aparecer inteiro durante a cena.
- [ ] Play Mode dos itens de aceite da [spec](spec.md): faltam os casos em "Não testado" e a duração da volta.
- [ ] Integrar à `main`, depois da avaliação.

## Validado no Editor (22/12)

- **Volta completa a pé, sem F3:** cerca de 2 min 30 s em linha reta, abaixo da meta de 4 a 7 min. Etapas, lembretes, caderno e mapa seguem a ordem. A C04 tocou às 10h. [Imagens](playmode-m01.jpg)
- **Final pela porta norte:** com a volta feita, a C04 tocou às 9h ao entrar no Armazém. Nilo e Artur terminam no píer, com a folha no chão. [Imagens](playmode-c04.jpg)
- **Fora de ordem, com C01 a C03 puladas:** Ivo e Mauro antes do aviso, depois Nuno, Luana, Ivo e Mauro. Nada travou nem repetiu pergunta.
- **Lara:** chega ao largo sem travar. Abandonada no cais, espera 45 s e segue a rotina.
- **Ivo:** colher na mão esquerda, dedos no cabo e joelhos a pelo menos 26 cm do degrau solto. A subida ao lado dele fica livre. [Imagens](playmode-ivo.jpg)
- **Subidas ao mirante:** pela escada da encosta e pela trilha leste, sem travar. [Escadas e mina](playmode-subidas.jpg) · [ruína](playmode-ruina.jpg)

- **Testes:** EditMode com 352 de 365, as mesmas 13 falhas antigas. Os 35 da missão, dos eventos e dos gatilhos passaram. No PlayMode, 74 de 82, 4 ignorados e 4 falhas: duas antigas (props da ilha entre testes e Nuno parado) e duas de tempo por quadro, que passam isoladas.
- **Não testado:** `Reiniciar` pelo menu, volta depois das 15h e missão totalmente ignorada até as 15h.

## Pendências encontradas

1. **Pés nos degraus.** Nilo anda sobre o terreno, em média 17 cm abaixo do topo dos degraus, em todas as escadas medidas. O `StairFootPlacement` está desligado na ilha. É anterior a esta branch.
2. **Ruína:** Nilo consegue subir nos muros quebrados, a 1,4 m do chão.
3. **Malha:** moradores ainda desviam da escadaria largo–igreja e de três outras (`largo_norte 1`, `largo_norte 6`, `rota_fundos 1`), como antes.

## Conferido sem o Editor

- Compilação dos scripts contra as bibliotecas da Unity 2021.3, com Input System e UI simulados: nenhum erro nos arquivos alterados. O projeto usa a 6000.3, então falta compilar nele.
- Fora da Unity, com os JSON reais: 28 testes passaram, entre etapas, agendas de Lara e Caio e gatilhos. A janela da C04 foi conferida com os valores do asset.
