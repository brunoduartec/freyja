# Revisão independente — 2026-12-02

As seis imagens existentes foram inspecionadas: piso e obstáculos principais são perceptíveis e a cena permanece noturna. Os enquadramentos e NPCs variam, sobretudo no caminho e na praça; as imagens não comprovam identificação de uma pista nem avaliação comparável de rosto. O dia não possui par antes/depois.

No Editor 6000.3.25f1, cena principal limpa e inicialmente parada, uma sessão de Play Mode mostrou o cais pela câmera real à meia-noite. A mudança manual de 10h30 para 00h00 reproduziu `clock_regressed` em `NpcWorldRuntimeDriver.cs:98` (Console seq. 27616); isso evidencia a regressão artificial do relógio, sem comprovar falha no ciclo natural ou associação causal com a alteração de iluminação. O histórico também registra `residual_cleanup_failed` em `NpcActivityController.cs:141,208` após saltos anteriores.

Na segunda entrada em Play Mode, antes de alterar o horário, a Game View exibiu `No cameras rendering` e o Console registrou milhares de exceções repetidas em `NpcActivityController.cs:214` e `CoastalGrass.cs:81`. A sessão foi interrompida; a causa e relação com as alterações não foram estabelecidas. O Console não foi limpo e o Play Mode foi parado.

Permanecem sem aceite: caminhada efetiva, pista e rosto em condições reais, transição contínua e comparação visual diurna, cintilação e desempenho comparável. As medições pontuais de intensidade descritas em `validacao.md` não substituem a observação dessas condições.
