# Quickstart de validação — collect_water

1. Abra `Freyja/` na Unity `6000.3.25f1` e confirme a cena `Assets/_Project/Scenes/Ilha_Principal.unity`.
2. No Schedule Editor, salve para um NPC ativo uma agenda com atividade conhecida antes e depois de `collect_water`; configure fonte e destino de entrega simbólicos e uma janela que permita caminhar e animar em tempo real.
3. Inicie Play Mode com a rotina carregada. Capture Debug Monitor e câmera real durante aproximação/coleta, transporte com fonte disponível, e entrega/atividade seguinte.
4. Confirme que o mesmo prop permanece no attachment durante a caminhada, que a coleta não repete na mesma ocorrência e que a reserva é liberada.
5. Em execuções separadas, cancele durante coleta e transporte e valide cleanup. Teste falha de destino e disputa de slot conforme os fixtures existentes.
6. Rode compilação/Console e testes relevantes Unity EditMode/PlayMode; rode `dotnet run --project Tools/NpcScheduleSimulator -- --test` se houver alteração dos contratos puros.
7. Registre casos CW01–CW12 com PASS/FAIL/BLOCKED/NOT RUN e ligue cada resultado a evidência verdadeira. Testes de harness não substituem a observação de Play Mode.
