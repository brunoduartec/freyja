# 248 · A fuga do hotel

- [x] T001 [US1] Modelar o cenário em Source/Blender/Hotel248 e exportar para Freyja/Assets/_Project/Resources/Hotel248.
- [x] T002 [US1] Encenação e interação em Freyja/Assets/_Project/Scripts/Prototype/Hotel*.cs.
- [x] T003 [US2] Encadear embarque, tiro e tempestade em Freyja/Assets/_Project/Scripts/Prototype/OpeningSequence.cs e atualizar GDD.md.
- [x] T004 [US2] Validar em Play Mode, registrar resultados e capturas em output/Hotel248.

## Evidência de 27/12/2026

- T001. Hotel.fbx reimportado na escala do elenco. O cenário final tem 11 malhas e 49.342 triângulos. Porta em (0, 0, −0,64). Detalhes.fbx contém xale, arma, quepe e motor. As fontes estão em Source/Blender/Hotel248 e Source/Blender/Prologo248. Os cinco efeitos vêm de Source/Audio/hotel248.py.
- T002. Testes com teclado e controle simulados no Play Mode de Ilha_Principal. Novo jogo, batidas, aviso, aparição, pausa voluntária na corrida, retomada e embarque. Reiniciar e ver abertura voltou ao quarto. Esc no quarto levou à tempestade. A câmera mostrou o rosto de Maura depois do ajuste do xale. Aparição e policiais usam avatares reaproveitados com figurino próprio.
- T003. A última passagem com controle percorreu 26,43 m. O botão de embarque não pulou a sequência. Uma tempestade, 6,5996 s observados. O resgate apareceu após o desembarque e o galo. Nenhum palco do hotel ativo na ilha. A sessão permaneceu modal durante a fuga.
- T004. [Galeria de 16 capturas locais](../../output/Hotel248/index.html). Compilação sem falhas. Ao entrar em Play Mode, o Editor registrou ArgumentOutOfRangeException em UnityEditor.Search.SearchInit.IndexationOnStartup, antes de Novo jogo. Nenhum erro novo entre o início da fuga e o resgate. Mac no mudo, sem avaliação auditiva. Teste termina no resgate.

Para repetir, selecione Novo jogo. Pare de andar na saída da varanda e observe a mão da guia. Retome com W ou o analógico esquerdo. Junto ao bote, pressione E ou o botão inferior do controle uma vez. Confira o disparo, a falha do motor, o clarão e a animação da tempestade sem uma segunda partida do bote.
