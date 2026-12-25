# 246 · Trinta e dois
Caminhos relativos a `Freyja/Assets/_Project/Scripts/Prototype/`. Após T001, diálogo e resgate podem avançar em paralelo. T006 verifica o conjunto.

- [x] T001 Conferir versão, MCP, cena e integração em `OpeningSequence.cs`.
- [x] T002 [US1] Encurtar abertura e manter chuva até o jogo em `OpeningSequence.cs` e `ArrivalRain.cs`.
- [x] T003 [US1] Corda, elenco e diálogo em `PierRescue.cs`, com falha recuperável e ajuda.
- [x] T004 [P] [US2] Entradas de investigação por Nuno e pelo aviso em `IslandDialogue*.cs`, `FirstMission*.cs` e `IslandInterfacePanels.cs`. Testar cada ordem.
- [x] T005 Testar regras da onda em `Editor/` e verificar compilação.
- [x] T006 Verificar abertura, pulo e investigação na Ilha_Principal e registrar evidências.

## Evidências de 25/12

- Unity 6000.3.25f1, cena Ilha_Principal. Compilação concluída. 164 testes de Edit Mode de Freyja.Prototype.Tests aprovados, incluindo os dois da onda. Os 15 da primeira missão passaram novamente depois de ajustar as falas.
- [Gravação local](../../output/Chegada246/Trinta-e-dois.mp4) de 47 s, 705 quadros a 15 fps, sem áudio. Câmera de jogo, teclado virtual, sem erro. O comando passou a valer em 22,7 s, Artur anunciou a morte por volta de 41 s e o controle livre voltou em 44 s. O relógio ficou às 8h durante o resgate.
- Em Play Mode, teclado simulado segurando além do repuxo, ajuda de Lara e dois acertos. Controle virtual pulou a tempestade e recuperou o bote. Reiniciar pela ação do menu zerou anotações e progresso, com uma chuva ativa. O galpão bloqueou as gotas e a subida encerrou a chuva. Se Nilo ficar no cais, a chuva diminui entre 95 e 125 s de exposição.
- Conversas acionadas no Editor com personagens da cena. Aboard → C02 → NextBoat → LandingRule. Ler E01 depois não repetiu C02. Na outra partida E01 → C02 → IvoListed → NextBoat → BoatDelay. Nuno foi posicionado a 3 m de Nilo e retomou a rotina. Contagem e previsão entraram separadas.
- Console final sem erro de compilação ou execução. Alertas de NavMesh e textura temporária de sombra ao carregar. O Refresh ainda aponta a pasta do UnityGLTF sem metadados. O executor de testes teve uma falha de restauração de cena ao iniciar Play Mode cedo demais. A cena foi reaberta e a rodada repetida com sucesso.
- Falta o teste de compreensão com cinco jogadores. Sem validação da mixagem por escuta ou teste em build.

[Chegada](chuva.jpg) · [Resgate](corda.jpg) · [Artur](artur.jpg) · [Investigação](cais.jpg)
