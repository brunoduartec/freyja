# Freyja · Passada de qualidade de 28/12/2026

**[Abrir relatório visual com 52 imagens](output/Qualidade-2812/index.html)** (só neste Mac) · 11 melhorias · Contém revelações da campanha.

O maior risco é o jogador perder a confiança nas pistas. Consegui seguir do resgate à primeira perda, mas o caderno manteve uma tarefa vencida e atribuiu a contagem da chegada ao dia seguinte. Eu corrigiria primeiro os quatro itens de prioridade alta, antes de ajustar a dificuldade ou a duração do dia.

## Alta · Interação e confiança nas pistas

### [1. O foco pula “Examinar” no inventário](output/Qualidade-2812/index.html#bolsa)

Com só o chapéu na bolsa, Enter e A confirmam a linha sem abrir a planta. Baixo pula de 0 (item) para 2 (Voltar). Cima volta a 0. O botão 1 fica dentro da linha, e a navegação descarta áreas sobrepostas. É uma barreira ao acesso à planta da mina. O efeito sobre a conclusão da campanha não foi testado.

**Proposta e verificação** — Fazer a confirmação abrir a ação do item selecionado. Testar com um item e com lista rolável. A planta deve abrir pelo teclado e pelo controle, registrar o papel uma vez e devolver o foco ao chapéu ao fechar.

_IslandDialogue.cs:702–714 · FocusRing.cs:153–182_ · [Sequência no controle](output/Qualidade-2812/controle.txt)

### [2. O livro atribui 33 pessoas à manhã em que Nuno contou 30](output/Qualidade-2812/index.html#registro)

Li a folha rasgada no Dia 1 e adiei a comparação. Marina morreu. No Dia 2, Nuno descontou os dois que dormiram no barco e a ausência de Marina. Às 08h15, no Armazém, “Comparar a folha com o registro” abriu “Registro de hoje” com 33. Às 08h16, “Riscados, mas em terra” também dizia “hoje”. Isso cria uma pista falsa justamente na conta que o jogador precisa entender.

**Proposta e verificação** — Identificar a página como “Manhã da chegada · Dia 1” e datar separadamente a descoberta. Preservar os 33 originais. Comparar nos dois dias, com e sem perda, e conferir também o acesso seguinte ao registro antigo.

_Missions/LureMission.cs:35,62,82–87 · InvestigationNotebook.cs:91–96_

### [3. A isca ocupa o botão de examinar as pegadas](output/Qualidade-2812/index.html#rastro)

Peguei a fruta com Mauro antes de ler o rastro. A cerca de 67 cm da pista, E alternou entre deixar e recolher a fruta. Ao largá-la longe e voltar ao mesmo ponto, E passou a examinar. A ação de deixar usa a posição de Nilo e sempre vence por distância quando está disponível. O raio de leitura de 1,5 m cabe inteiro na área de 3,4 m da isca.

**Proposta e verificação** — Dar prioridade ao rastro ainda não lido ou permitir trocar a ação. Testar chegando com a fruta, sem ela e com a fruta no chão junto às pegadas. O jogador deve conseguir ler, deixar e recuperar a isca sem sair para procurar outro ponto.

_Missions/LureMission.cs:18,65–68 · Missions/MissionSpot.cs:30–33 · IslandInterfacePanels.cs:99–102_

### [4. A horta ainda aparece como tarefa depois da troca de dia](output/Qualidade-2812/index.html#isca)

Com a isca no chão e o rastro lido antes de falar com Caio, H comentou a pegada e depois mandou procurá-lo enquanto o lagarto já seguia o cheiro. Deixei o dia terminar assim. Em Perguntas, a ordem de largar a fruta nos Neves apareceu ao lado da pista da cisterna. A isca já tinha sido usada e a ação pertencia ao dia anterior.

**Proposta e verificação** — Encerrar a instrução da M02 ao anoitecer e manter os fatos já colhidos. Na horta, considerar primeiro a ação em curso antes de apontar outra pessoa. Repetir com a fruta na mão, no chão e após uma fuga. No Dia 2 só a busca vigente deve constar como tarefa do lagarto.

_CompanionHints.cs:69–94,144–147 · Missions/LureMission.cs:90–106,273–286 · InvestigationNotebook.cs:142–152_

## Média · Clareza e continuidade

### [5. A visita a Inês termina numa pergunta sem resposta](output/Qualidade-2812/index.html#ines)

Lara sugeriu visitar Inês. O caderno indicou a casa dela. Às 08h18 ninguém atendeu. Às 08h19 encontrei Inês na Casa dos Seixas em visita. Na primeira conversa, ela perguntou “Vocês três estão bem?” e já falou da falta de Marina. Só havia “Mostrar algo” e “Encerrar”. O luto fecha as respostas comuns, mas a apresentação ainda exige uma.

**Proposta e verificação** — Enquanto Inês estiver de visita, indicar uma pista de rotina ou deixar recado à porta. No primeiro encontro em luto, preservar o nome e a fala sobre a luz. Oferecer “Quer que eu fique um pouco?” ou tirar a pergunta inicial. Testar também com Nilo já apresentado a ela.

_IslandDialogue.Loss.cs:18 · IslandDialogue.Returns.cs:18–36,122 · IslandDialogue.Cast.cs:187–190_

### [6. Nilo sabe de quem é o visto antes do jogador](output/Qualidade-2812/index.html#visto)

Ao ler o aviso, pular a discussão e abordar Nuno, a primeira opção foi “O que quer dizer o seu visto no aviso?”. A leitura ampliada e o fato no caderno informavam passageiro e destino. A marca desenhada no papel não identificava Nuno. Mostrar o documento a Nuno ou Luana poderia revelar justamente isso.

**Proposta e verificação** — Antes da confirmação, usar “Quem fez essa marca no aviso?”. Mostrar a marca na leitura ampliada sem atribuir autoria. Depois da confirmação, liberar a pergunta atual. Conferir as ordens Nuno primeiro e Luana primeiro, com e sem pular a cena.

_IslandInterfacePanels.cs:16–17 · Missions/PhotoMission.cs:88–89 · InvestigationNotebook.cs:198–208_

### [7. A primeira dica aponta outra pessoa](output/Qualidade-2812/index.html#dica)

Após pular a discussão, o objetivo pediu para procurar Nuno. O primeiro H trouxe “O que o Artur tanto anota naquele caderno?”. O segundo indicou cargas no cais. Encontrei Nuno no fundo do Armazém. A primeira fala funciona como curiosidade espontânea, mas abre outro assunto quando o jogador pede direção.

**Proposta e verificação** — Após pular a cena, antecipar a orientação no primeiro pedido. Uma opção enquanto ele está ali é “O Nuno de casaco vermelho está no Armazém, junto das caixas”. Validar depois que ele sai do turno. Manter a pergunta sobre Artur para uma pausa na exploração.

_CompanionVoice.cs:104–130 · CompanionHints.cs:103–105_

### [8. A chuva encobre a saída e cessa durante a leitura](output/Qualidade-2812/index.html#chuva)

No instante em que o controle volta, a chuva atravessa a silhueta de Nilo e o texto de Lara. Objetivo, fala, registro, relógio, interação e atalhos dividem a tela. Ao abrir o aviso e passar à leitura ampliada, a luz já mudou para sol. Isso confirma a pendência 3.2 do plano anterior.

**Proposta e verificação** — Reduzir os traços perto do trio e adiar os atalhos até o fim do chamado. Fazer a chuva recuar gradualmente, inclusive se o aviso for aberto de imediato. Comparar com a rota que segue os amigos ao Armazém. A saída do píer e o comando ativo devem ser legíveis nas duas.

_FirstRain.cs:65–84 · PLANO-MELHORIAS.md, lote 3_

### [9. A ajuda do resgate confunde erro e acerto](output/Qualidade-2812/index.html#corda)

Com H ativo, segurei E até a corda escapar. Lara ainda dizia “Solta! Eu seguro!”. Depois de uma puxada válida, com E já solto, ainda aparecia “Solte para firmar”. O bote se aproxima, mas a legenda de Lara se repete em dois resultados distintos. No corte de “Trinta e três”, a palma de Artur cobre parte do rosto.

**Proposta e verificação** — Separar visualmente erro, espera e puxada garantida. Após o acerto, firmar a corda e recuar o corpo de Lara. Na contagem, baixar a palma um pouco antes de Artur falar. Verificar uma falha seguida de dois acertos com a ajuda ligada e desligada, inclusive sem áudio.

_PierRescue.cs:126–144,326–347 · RescueWave.cs:20–39_

### [10. A cadeira de Marina se mistura ao banco](output/Qualidade-2812/index.html#cadeira)

No plano da perda, o banco azul ocupa o espaço entre as pernas e as travessas da cadeira. As duas silhuetas se confundem e desviam a atenção da ausência. Na gravação de Raul, o assento vazio se destaca contra a janela. A imagem não comprova interseção física das malhas.

**Proposta e verificação** — Reservar um ponto livre por fachada, deslocar a cadeira ou ocultar o banco só durante o plano. Conferir Marina, Raul e Lídia no enquadramento final. O assento deve ficar legível antes de entrar o nome.

_Play Mode com Marina · gravação 15 com Raul_

## Baixa · Acabamento

### [11. Dar mais tempo de leitura aos objetos nas mãos](output/Qualidade-2812/index.html#gestos)

Nas gravações, o peixe de Caio fica quase da cor do short ao descer na M08. Na M07, o casaco claro se destaca, mas a mão que o segura fica difícil de distinguir no abraço. Nos quadros da perseguição os policiais têm silhuetas e poses semelhantes. O azul de Maura já guia bem a fuga no corredor. Os modelos estão marcados como provisórios.

**Proposta e verificação** — Testar o peixe um pouco mais alto e de perfil antes de baixar. Manter uma ponta do casaco visivelmente presa à mão. Na perseguição, variar o início do passo e fazer um olhar para a lateral quando o outro segue em frente. Rever em movimento antes de mudar os clipes.

_Gravações 28, 32 e 23 · avaliação visual por amostragem_

## Pontos fortes

### [O que já sustenta a investigação](output/Qualidade-2812/index.html#preservar)

O mar e os telhados situam o jogador no título. O mapa mantém a orientação da câmera. Nuno retoma o assunto da hora da entrega no reencontro. O almoço de Luana ganha resposta nos “três degraus” de Ivo. A folha na mão de Artur prepara a pista no chão. O lagarto no ombro e o “Hoje não” do desfecho contam a mudança por gestos curtos.

**Na próxima passada** — Preservar essas relações nas revisões. Na orla, a sequência de repouso, caminhada, corrida, salto, corrida e repouso acionou os clipes esperados. Medi 3,0 m/s andando e 5,4 m/s correndo. Em novo teste, incluir a subida e a descida de escadas com o trio.

_Play Mode · gravações 10 e 34_ · [Amostras de movimento](output/Qualidade-2812/movimento.txt)

## Próximo teste com uma pessoa

Repetir a primeira manhã com alguém que não conhece a ilha. Sem orientar, observar se a pessoa encontra Nuno, explica como sabe de quem é o visto e consegue ler o rastro com a fruta na bolsa. Antes do pôr do sol, perguntar o que ela ainda acha possível fazer. Depois da virada, pedir que explique a diferença entre as duas contagens. Registrar a primeira ação e onde precisou de ajuda.

## Escopo e limites

Unity 6000.3.25f1 · Ilha_Principal · playtest-lote-2 · 72d49170 · 28/12/2026. Teste em Play Mode do título à manhã do Dia 2, com teclado virtual e teste adicional de controle virtual no inventário. Usei a câmera do jogo, pulei parte da abertura e da discussão, pausei entre comandos, reposicionei Nilo entre locais e avancei o relógio. O chapéu foi inserido na sessão para isolar o foco. A visita aos Seixas começou dentro da casa. Não validei o acesso pela porta dos Seixas, uma campanha contínua, áudio, desempenho ou build.

As cenas do hotel, polícia, Raul e missões posteriores vêm de amostras dos vídeos locais de 27/12 em output/Videos-Animacoes. A abertura desta branch começa na tempestade. As gravações não certificam o estado desta cópia. As sugestões de texto, gesto e prioridade são propostas, sem mudança de cânone ou de implementação.

O Editor já tinha 128 erros no Console antes do teste. Nenhum erro novo durante o Play Mode, sem falha de compilação indicada. Na saída, o Console mostrou zero erros e 166 avisos. Predominaram avisos de adaptação de animações entre esqueletos. Também houve um de NavMesh, um da textura de sombra e um de abrigo de Joaquim. Não atribuí defeitos visuais a esses avisos sem reprodução. Play Mode encerrado. Sem alteração de scripts, cenas ou pacotes.

As referências de código partem de `Freyja/Assets/_Project/Scripts/Prototype/`. Esta revisão complementa [o plano de melhorias](PLANO-MELHORIAS.md) e o [teste de estreante](PLAYTEST-ESTREANTE.md). As capturas mostram o estado da partida, inclusive o texto “Teste de foco” usado na inserção do chapéu.
