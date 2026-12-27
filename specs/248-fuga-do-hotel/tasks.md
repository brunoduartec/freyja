# 248 · A fuga do hotel

- [x] T001 [US1] Modelar o cenário em Source/Blender/Hotel248 e exportar para Freyja/Assets/_Project/Resources/Hotel248.
- [x] T002 [US1] Encenação e interação em Freyja/Assets/_Project/Scripts/Prototype/Hotel*.cs.
- [x] T003 [US2] Encadear embarque, tiro e tempestade em Freyja/Assets/_Project/Scripts/Prototype/OpeningSequence.cs e atualizar GDD.md.
- [x] T004 [US2] Validar em Play Mode, registrar resultados e capturas em output/Hotel248.
- [x] T005 [US1] Estender a fuga pelos quartos e pela recepção em Source/Blender/Hotel248/hotel.py e HotelEscape.cs. Acrescentar a fumaça em HotelEscape.Mist.cs e Resources/Hotel248/FumacaAzul.shader.
- [x] T006 [US1] Pôr o hotel sobre o próprio píer e detalhar o exterior, a pedido do usuário em 27/12 (“A parte de fora está muito simples. O hotel é em no pier”). Fontes em Source/Blender/Hotel248/fachada.py e porto.py, água em Resources/Hotel248/Enseada.shader.
- [x] T007 [US1] Refazer a encenação do elenco, a pedido do usuário em 27/12 (“A qualidade da animação está muito robótica”, “Quando ele embarca o remo dobrou”, quepe desproporcional e “cabelo furando”). HotelActor.cs, HotelEscape.Board.cs, HotelEscape.Rope.cs, HotelEscape.Cap.cs e Editor/Hotel248/HotelCastBuilder.cs.

## Evidência de 27/12/2026

- T001. Hotel.fbx reimportado na escala do elenco. Após a revisão, o cenário tem 17 malhas e 83.222 triângulos. Porta em (0, 4, −32,64). O Blender confirmou a passagem livre em 2.156 pontos e a altura dos 24 degraus. Detalhes.fbx contém xale, arma, quepe e motor. As fontes estão em Source/Blender/Hotel248 e Source/Blender/Prologo248. Os cinco efeitos vêm de Source/Audio/hotel248.py.
- T002. Testes com teclado e controle simulados no Play Mode de Ilha_Principal. Novo jogo, batidas, aviso, aparição, pausa voluntária na corrida, retomada e embarque. Reiniciar e ver abertura voltou ao quarto. Esc no quarto levou à tempestade. A câmera mostrou o rosto de Maura depois do ajuste do xale. Aparição e policiais usam avatares reaproveitados com figurino próprio.
- T003. Na versão inicial, o trecho até o embarque media 26,43 m. O botão de embarque não pulou a sequência. Uma tempestade, 6,5996 s observados. O resgate apareceu após o desembarque e o galo. Nenhum palco do hotel ativo na ilha. A sessão permaneceu modal durante a fuga.
- T004. [Galeria de 16 capturas locais](../../output/Hotel248/index.html). Compilação sem falhas. Ao entrar em Play Mode, o Editor registrou ArgumentOutOfRangeException em UnityEditor.Search.SearchInit.IndexationOnStartup, antes de Novo jogo. Nenhum erro novo entre o início da fuga e o resgate. Mac no mudo, sem avaliação auditiva. Teste termina no resgate.
- T005. [24 capturas da revisão](../../output/Hotel248/AndarSuperior/index.html). Em Play Mode com teclado e controle simulados, o trio parou, voltou alguns degraus e seguiu do andar superior à recepção e ao corredor externo. No último teste com controle foram 58,49 m de avanço, de y=4 a y=0. A fumaça teve até 44 partículas ao redor do xale e 26 no rastro. A tempestade tocou uma vez (6,60 s) e o resgate iniciou sem o hotel ativo. O Editor repetiu a exceção de SearchInit na entrada do Play Mode, sem novos erros durante a execução.
- T006. [29 capturas do exterior](../../output/Hotel248/Pier/index.html). Hotel.fbx com 30 malhas e 151.782 triângulos. Última passada com controle simulado: 58,52 m, volta na escada, uma tempestade de 6,60 s e resgate sem o palco do hotel. A passada com teclado foi feita antes do corte das malhas submersas e da mudança final dos varais, sem mexer em código de entrada depois dela. Esc no quarto levou à tempestade. No Editor, quadro médio de 6,9 ms durante o hotel e pior de 145 ms, com as capturas de tela incluídas. Única exceção: a do SearchInit, ao entrar em Play Mode.
- T007. [Vídeo de 1080p com som](../../output/Hotel248/Video/Abertura-1080p-leve.mp4), do quarto à ilha. Play Mode do quarto ao resgate, com volta na escada. Controle: 58,60 m, quadro médio de 8,4 ms e pior de 146 ms, com capturas. Teclado: 58,44 m, 8,2 ms e 57 ms. Nas duas, uma tempestade de 6,6 s e nenhum palco do hotel na ilha. Esc no quarto levou à tempestade. O pé apoiado desliza de 20% a 27% do avanço. A calibração mostrou de 22% a 25% para os mesmos clipes na velocidade exata, então o resto é do clipe. Única exceção no Console: a do SearchInit. Mãos, punhos, nucas e quepes conferidos de perto, inclusive com a cabeça baixa na mira.

## Passagem para o Codex · 27/12/2026

O Codex parou às 09:57 com o T006 modelado e sem compilar. O Claude Code terminou e testou. São dois commits, para separar as autorias:

- `da3d2ff5` é o trabalho do Codex como estava, mais a troca de `t` por `swell` no laço das traineiras em HotelEscape.Set.cs (CS0136).
- O commit seguinte, “Assenta a ala dos quartos no píer e limpa a água da enseada (248)”, é do Claude Code:
  - Enseada.shader ganhou o passe ShadowCaster. Sem ele a água não entrava em `_CameraDepthTexture`, e aparecia uma faixa reta no mar.
  - fachada.py: térreo, janelas e telhado da ala dos quartos (z −36 a −17), que ficava suspensa sobre o mar. porto.py: passadiço e estacas até o fundo.
  - porto.py: varais de bandeirinhas mais altos e em z=13,2 e 17,6. Em z=22,44 cobriam o trio no embarque.
  - hotel.py: `finish()` corta as malhas abaixo de y=−1,2 (`SUBMERSO`), porque o contorno desenhava estacas e cascos sob a água.

Depois do vídeo, o usuário achou a animação robótica. O Claude Code refez a encenação (T007), sem mexer no cenário, na tempestade nem na ilha:

- HotelActor.cs é cada intérprete: cadência pela velocidade real, inclinação, olhar, braços e dedos. As velocidades naturais em HotelEscape.cs foram medidas pela ponta do pé apoiado. Ao trocar um clipe, medir de novo, senão o pé patina.
- `Freyja/Hotel 248/Montar elenco` gera Elenco.controller e ElencoF.overrideController. Mudar o construtor, não os arquivos.
- O “remo” era a amarra, uma linha reta de menos de 1 m. Virou corda simulada, com cabeço de verdade, em HotelEscape.Rope.cs.
- Quepe novo, oval, em Source/Blender/Prologo248/figurino.py. HotelEscape.Cap.cs assenta o cabelo sob o aro e separa farda, pele e cabelo. Por isso Artur e RaulMarcal estão com `isReadable: 1`. Alterar só essa linha do .meta: salvar pelo ModelImporter congela o esqueleto e muda a escala do avatar.
- Nada de posicionar pés na escada (decisão do usuário em 23/12).

Em aberto:

- Causa do contorno submerso. Em `BuiltinRenderTextureType.DepthNormals` os pixels de água saem zerados, embora Enseada seja Opaque. O corte das malhas resolve o que se vê, não a causa.
- Mixagem ainda não ouvida. Mac no mudo em todos os testes.
- Avaliação do usuário sobre o exterior e a nova encenação.

O MCP do Unity pode estar ligado ao editor da pasta principal. Para esta cópia, use `unity command … --project-path "$PWD/Freyja"`. O roteiro do teste está em output/Hotel248/Pier/jogar.cs (`padMode` alterna controle e teclado). O do vídeo em 1080p com som está em output/Hotel248/Video/gravar.cs. Antes de rodar, ponha a Game view em 1920×1080.

Para repetir, selecione Novo jogo. Pare no meio da escada, volte alguns degraus e observe a fumaça ao redor de Maura. Retome com W ou o analógico esquerdo. Junto ao bote, pressione E ou o botão inferior do controle uma vez. Confira o disparo, a falha do motor, o clarão e a animação da tempestade sem uma segunda partida do bote.
