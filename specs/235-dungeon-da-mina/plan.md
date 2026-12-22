# A gruta sob a mina

Plano de implementação para avaliação. As imagens são estudos de direção visual. O pátio de tijolos e a entrada de rocha já estão salvos na cena principal. A passagem usa o túnel existente e a barricada provisória está desativada.

## 1. Mapa, escala e orientação

[Projeção sobre o terreno da ilha](06-Mapa-de-Implantacao.png) · [Planta incompleta encontrada na ruína](05-Planta-Antiga.png)

A rede sob terra firme ocupa uma faixa de aproximadamente **40 × 53 m**, cerca de metade da implantação maior estudada. Passa abaixo da região entre a ruína, a igreja, a cisterna e o largo. O lago fica perto do centro. A Câmara dos Veios fica ao sul, abaixo das imediações do largo. Apenas o túnel ao norte cruza sob o estreito. A entrada da encosta e o alçapão conservam suas posições.

| Região | Percurso e orientação | Encaixe no cenário |
|---|---|---|
| Nível das escoras | O primeiro entroncamento leva a dois circuitos. Um passa pelos vagonetes e pela placa. Outro passa pelas Três Escoras e pela Junção do Norte. A polia quebrada e a galeria selada são becos acessíveis que terminam em marcos visíveis. | Piso de referência a −24 m. Preservar os desembarques e o trecho sob o estreito. |
| Nível do lago | A margem se divide entre a ponte baixa e a volta por cima. A varanda atrás da cachoeira reconecta à galeria alta. Passar pela escora certa pode levar ao mesmo poço por outro nível. | Lago de cerca de 20 × 14 m. Piso seco de 1,8–2,2 m de largura. Cota de referência −29,5 m. |
| Câmara dos Veios | A galeria da bomba leva a um ramal inundado que consta na planta. A rota seca contorna o trecho, passa pela câmara e volta ao poço. Esse circuito faz sentido mesmo quando percorrido ao contrário. | Câmara de cerca de 7 × 6 m. Forro mais baixo nos pontos em que uma galeria do nível superior passa por cima. |
| Três ligações | Poço dos Vagonetes, Poço da Bomba e Junção do Norte. Cada um tem geometria e som próprios. Os cruzamentos em planta só conectam o trajeto onde há uma dessas ligações. | Usar rampa ou escada conforme o espaço. Conferir vão livre e espessura de rocha em corte no Blender ou Unity. |

O modelo topológico tem **seis voltas percorríveis**. A estimativa em planta dá cerca de **85 m de travessia direta**, **180 m pela margem baixa** e **210 m passando pela Câmara dos Veios**. As medidas seguem os eixos das galerias, desconsideram rampas e desvios feitos pelo jogador e ainda dependem do blockout no jogo. A travessia direta mantém o lago opcional. O relógio configurado em ciclos de 96 s exige teste de ritmo antes de fechar o tamanho. Medir a rota de cura com e sem a visita e propor qualquer ajuste do relógio separadamente.

### Como o jogador pode se perder e se recuperar

- Dois entroncamentos parecidos com três escoras ficam em níveis diferentes. O de cima tem trilhos secos. O de baixo tem goteira, piso molhado e eco. Os marcos ganham sentido quando vistos pela segunda vez.
- A planta antiga desenha dois poços e a rota anterior ao alagamento. O terceiro poço, a cachoeira, o lago e a Câmara dos Veios entram como notas no caderno quando descobertos. A folha original permanece ampliável.
- O mapa subterrâneo abre sem posição em tempo real e sem seta de destino. Enquanto estiver na mina, o atalho do minimapa abre a cópia da planta quando ela estiver no caderno. O mapa de superfície volta ao sair.
- Uma faixa de lampiões quentes ajuda a localizar a saída perto do alçapão. A cachoeira, os vagonetes e as bombas continuam reconhecíveis do sentido inverso. O brilho dos cristais indica proximidade dos veios e pode atrair para o desvio.
- No primeiro teste com alguém que não conhece o layout, observar se uma escolha faz a pessoa voltar a um marco conhecido. Na volta, ela deve conseguir explicar qual escora ou poço reconheceu e recuperar uma rota sem depender de uma seta. Testar os becos e ambos os acessos para confirmar retorno livre.

## 2. Arte e montagem

- **Forma da gruta.** Conservar o piso seco de contorno irregular junto do lago, com uma silhueta clara nas duas bordas. O teto tem três níveis e estalactites concentradas ao fundo. Paredões fecham a vista para a ilha sem encobrir protagonista, pontes ou interações. Usar `BuildingReveal` como referência para cortes localizados. Testar o efeito na câmera atual antes de decidir se a gruta precisa de volumes próprios.
- **Modelos.** Montar a gruta com os [modelos e colisores GLB do Sculta](../../output/Dungeon235/GLB/). O kit traz a ponte, a varanda, as três ligações entre pisos e os módulos para compor a galeria alta. Consultar o [guia de encaixes](../../output/Dungeon235/LEIA-ME.md) e as [pranchas de referência](../../output/Dungeon235/Referencias/). Reaproveitar a encosta, as tábuas, o arco e o pé de cabra de `EntradaMina`, além das escoras, trilhos, vagonete, placa, lampião, escada e alçapão de `Tunel183` e `Tunel183Rustico`.
- **Variação.** Começar com três massas de pedra, lajes de margem, uma versão curta e uma longa de estalactites, dois veios e três tamanhos de cristais. Manter pedras grandes nas curvas e reduzir entulho dentro da faixa de caminhada. Instanciar objetos pequenos e compartilhar atlas. O lago usa malha própria e as colisões de caminhada usam superfícies simples.
- **Luz.** Lampiões em âmbar marcam saídas e marcos. Ciano frio vem das paredes molhadas e dos veios. Rochas úmidas ganham brilho só nos planos virados à luz. Os cristais têm máscara de emissão concentrada nas pontas e fendas, com poucos pontos de luz nos grupos principais. A máscara permite que brilho e reflexo mudem juntos, sem depender de dezenas de luzes por cristal.

## 3. Água, reflexos e cascata

1. **Profundidade.** Malha horizontal recortada ao perímetro do lago. Máscara de profundidade a partir da geometria da margem. Transparência suficiente para ver lajes e cristais no raso, azul profundo ao centro. Ondulação lenta com duas direções e amplitude baixa. Controlar a distância da margem com máscara para evitar cintilação nas pedras.
2. **Reflexo real na configuração alta.** Prototipar uma câmera espelhada no plano da água, com recorte abaixo da superfície e renderização apenas da câmara visível. Começar em 512 × 256 e comparar 15 e 30 atualizações por segundo. Compor com distorção de ondas e reflexão mais forte para a vista rasante. Excluir a própria água, HUD e o exterior da captura. Ligar só quando o lago puder ser visto e liberar a textura ao sair.
3. **Configuração leve.** Captura estática das paredes e faixas localizadas de reflexo animado dos minerais e lampiões. Reaproveitar a ideia de posições e cores de `WaterLightReflections`, com plano e lista de luzes locais próprios. O componente do mar está centrado no nível do oceano.
4. **Cachoeira.** Lâmina estreita com fluxo vertical e algumas faixas mais opacas. Espuma e círculos de ondulação na base. Névoa baixa com partículas limitadas à queda. Manter espaço e contraste suficientes para ler o chão seco na varanda. Adicionar cáusticas discretas nos planos próximos da água, sem cobrir o teto todo.
5. **Aceite visual.** Da margem e do alto, identificar a origem de pelo menos um reflexo de cristal e um de lampião. Ver uma ondulação passar pela imagem refletida. Reconhecer a ponte e a saída sem depender do HUD. Comparar versão alta e leve no mesmo enquadramento.

## 4. Energia da possessão e pistas

O primeiro brilho é bonito e discreto. No ramal, o jogador vê uma fenda pulsar antes de ouvir a água. Na Câmara dos Veios, a emissão cresce em ondas lentas e localizadas, com um toque violeta em alguns planos molhados. Evitar flashes, tremor de câmera ou efeitos que prejudiquem a orientação.

| Tipo | Registro no caderno | Origem |
|---|---|---|
| Observação | Os veios pulsam e os reflexos repetem a mesma variação. | Examinar a parede na Câmara dos Veios |
| Testemunho escrito | Um mineiro descreveu oscilações parecidas e deixou horários e marcas no desenho. | Nota perto da placa, texto final a definir |
| Hipótese | Os cristais podem reforçar uma manifestação que já existe na ilha. | Cruzar a observação com a nota ou com outro indício aprovado |
| Revelação | Os cristais intensificam a energia da possessão ligada à maldição de Maura. | Evidência narrativa posterior, cuja cena deve ser escolhida com o roteiro |

O brilho de base existe com ou sem possessão. Propor que a pulsação aumente nos períodos em que o roteiro já sinaliza uma manifestação. Ler o estado existente sem sorteio, cálculo de vítimas ou condição de cura novos. O diário evita revelar de antemão a identidade do possuído. A busca dos cristais funciona como investigação opcional e a conclusão não entra no caderno até haver evidência suficiente.

## 5. Ordem de implementação

| Etapa | Entrega jogável | Verificação antes de avançar |
|---|---|---|
| 1 · Blockout | Galerias, câmaras, alturas, faixa segura, ponte, retornos e conexão com o túnel na cena principal. Manter a passagem antiga disponível na primeira iteração. | Percorrer a rota direta e os circuitos do lago e dos veios nos dois sentidos. Testar as três ligações e os becos com alguém que ainda não conhece a planta. Medir tempo, ponto de retorno, câmera e spawn. Testar o retorno à ilhota quando a encosta estiver fechada. |
| 2 · Arte do lago | Materiais, rochas, margem, ponte, estalactites, cachoeira, reflexos, luz e som localizado. | Revisão nas três vistas de referência, com câmera de gameplay. Comparar desempenho e legibilidade nas configurações alta e leve. |
| 3 · Interações | Pé de cabra, remoção persistente da barricada, planta, atualização do lago, pistas e observação dos cristais. | Testar ferramenta ausente e presente, reentrada, nova partida, mapa antes e depois da gruta, e ausência de duplicação de pistas. Rodar a rota de cura prevista sem entrar na dungeon. |
| 4 · Integração | Confirmar retornos para o caminho da encosta e a ilhota, iluminação exterior, colisão, áudio e tempo. Concluir após avaliação de arte e roteiro. | Uma passagem completa de dia e à noite. Verificar Console e build Mac. Medir custo do lago com e sem reflexo no mesmo aparelho e perfil. |

## 6. Estrutura e restrições

- Unity 6000.3.25f1, Built-in, mesmo projeto e cena principal. Mundo subterrâneo atrás dos pontos existentes de `PassagemMina`. Manter o alçapão e checar a altitude dos novos volumes contra o fundo do mar, colisões e câmera.
- Manter o cenário modular num prefab de dungeon e os shaders e modelos em `Assets/_Project/Art/Environment`. Guardar fontes em `Source/Blender`. Conectar os modos de câmera, ambiente e caderno por componentes existentes sempre que couber.
- Comparar primeiro com a travessia atual. Para o ensaio Mac, usar como alvos uma média de 60 fps e custo adicional do reflexo planar de até 2 ms de GPU na vista do lago. Se o Mac de referência estiver abaixo de 60 fps na ilha, medir a diferença em ms em vez de inferir regressão pela taxa absoluta.
- A aprovação pendente abrange a cena de confirmação narrativa, a escala final e qualquer mudança do relógio. A validação inicial da arte independe dessas escolhas.

Complementos de implementação em [decisões técnicas](research.md), [estados e persistência](data-model.md), [integração](contracts/integracao.md) e [roteiro de teste](quickstart.md).
