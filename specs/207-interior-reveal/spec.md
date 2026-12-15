# POC — Revelação de interiores

**Branch** `207-interior-reveal`

**Data** 2026-12-14

**Estado** Aprovada em 2026-12-14

## Cenários e testes

1. **Entrar e sair (P1).** Aproximar-se de uma casa fechada, atravessar a porta e ver o telhado e as paredes oclusoras darem lugar ao diorama. As paredes posteriores, o piso, o personagem e os móveis devem ser legíveis. Sair pela mesma porta e recuperar a fachada. Repetir o percurso três vezes e inverter a direção durante uma transição.
2. **Comparar em execução (P1).** Usar o painel para alternar tratamentos, alcance da revelação, seleção das paredes e enquadramento no mesmo ponto. Fazer o percurso exterior → primeiro cômodo → porta interna → segundo cômodo → saída nos modos casa inteira e por cômodo. Parar e recuar nas soleiras para verificar estabilidade.
3. **Verificar integração (P1).** Caminhar contra trechos de paredes ocultas e atravessar os vãos em todos os tratamentos nos dois alcances. Exercitar as portas e uma interação existente via Smart Object e Action Runtime quando disponíveis. Na troca de personagem, conferir se o estado acompanha o novo personagem controlado. Se houver NPC de teste, verificar sua travessia pela navegação e que sua ocupação por si só não aciona a revelação.
4. **Julgar o resultado (P1).** Observar a execução pelo MCP do Unity, comparar diurno e noturno na câmera real, revisar o Console e reunir evidência para a avaliação conjunta da banca e para o teste pessoal do usuário.

## Requisitos

- **RF-01.** Uma casa acessível, de um pavimento e dois cômodos, em cena experimental ou área isolada. Incluir fundação, piso, telhado independente, quatro paredes externas independentes, divisória, portas externa e interna, janelas, móveis, iluminação interna e um marco visual por cômodo. Usar dimensões proporcionais ao personagem. Priorizar peças e móveis do projeto, complementados com primitivas e materiais simples.
- **RF-02.** A posição dos pés do personagem controlado determina se a casa está fechada, revelada ou em transição, e qual é o cômodo ativo. Manter o último estado enquanto o personagem estiver na soleira. Ao sair, o exterior volta à aparência original. No modo por cômodo, o cenário adjacente pode ficar encoberto ou escurecido. O caminho até a porta deve continuar legível e os objetos de teste e seus indicadores, se houver interação, devem poder ficar ocultos até a travessia, inclusive com a porta aberta e durante a transição.
- **RF-03.** Comparar quatro alternativas combináveis em que couber. A desabilita apenas os renderizadores selecionados. B usa representações baixas com 20, 50 e 80 cm. C oferece uma transição gradual por dither, dissolve ou transparência, com verificação de ordenação, sombras e profundidade. D restringe a revelação ao cômodo ocupado e permite comparar com a casa inteira. Manter colisores e a geometria de navegação, inclusive nas paredes rebaixadas.
- **RF-04.** Comparar seleção manual e seleção pela câmera com a mesma posição e o mesmo tratamento. A opção automática deve considerar a relação entre a câmera, as paredes e o personagem, preservar as paredes posteriores e evitar alternância espúria nas quinas. Testar a mudança de ângulo sem mover o personagem. Usar raycasts quando a seleção geométrica simples mostrar necessidade. Evitar trabalho caro por quadro.
- **RF-05.** O painel de desenvolvimento permite forçar casa fechada, trocar tratamentos, definir casa inteira ou cômodo, alternar seleção manual/automática e ativar ou desativar a resposta à entrada e à saída. Ajustar em execução duração, altura, transparência, ocultação de telhado e divisória, visibilidade adjacente e preservação de sombras quando compatível. Todos os ajustes operam sem edição de código ou reinício.
- **RF-06.** Usar a câmera experimental existente. Permitir manter o zoom exterior ou aproximar suavemente na entrada e centralizar no personagem ou na casa. As opções são temporárias e reversíveis ao sair.
- **RF-07.** Comparar sombra estrutural preservada e removida em pares diurnos e noturnos quando compatível, incluindo a opção de renderizadores apenas para sombra. Observar incidência solar indevida, desaparecimento de sombras, excesso de luz ambiente e perda de atmosfera. Reaproveitar o ciclo de iluminação para dia/noite e manter luz interna de teste. Registrar combinações incompatíveis e os artefatos observados.
- **RF-08.** Preservar movimento, colisores, interação, troca de personagens, navegação, rotinas dos NPCs, Smart Objects e Action Runtime presentes. Verificar a travessia com um NPC existente se disponível. Registrar quais fluxos puderam ser exercitados e suas limitações. Comparar o Console com o estado de referência.
- **RF-09.** Entregar casa, comportamento funcional e painel, instruções de Play Mode, evidência visual, matriz comparativa, recomendações do Game Designer e avaliação crítica do Validador. A banca confronta suas propostas antes da implementação e volta a comparar evidências depois da validação visual. A recomendação sobre uma futura implementação segue aberta ao teste do usuário.
- **RF-10.** Escopo de uma casa. Excluir reconstrução das demais, reorganização da ilha, alterações de terreno, Tripo, editor definitivo, geração procedural, mudanças no Freyja Studio, alterações definitivas de câmera ou iluminação, substituição dos sistemas de gameplay e avanço para outras features.

## Critérios de sucesso

- **CS-01.** Três ciclos completos e uma reversão no limiar terminam com o estado visual correto. Nos quatro tratamentos o personagem cruza ambos os vãos, encontra os limites físicos intactos e pode reconhecer o caminho de saída.
- **CS-02.** Todas as técnicas, as duas seleções de parede e os controles solicitados são experimentáveis na mesma execução. Em modo por cômodo, o objeto de referência adjacente pode ficar oculto até a travessia da porta interna, inclusive durante a transição.
- **CS-03.** Dez situações capturadas em execução via fluxo do MCP do Unity. Casa fechada, entrada, corte completo, mureta, dissolução ou transparência, primeiro cômodo com segundo oculto, travessia interna, saída, dia e noite. Manter câmera, resolução, posição e luz equivalentes nas comparações aplicáveis e registrar os ajustes e as exceções de trajetória e hora.
- **CS-04.** A matriz compara qualidade visual, proximidade do efeito de Rue Valley, leitura de personagem e móveis, limites espaciais, mistério, exposição de pistas, configuração, complexidade, desempenho e aplicação a casas maiores e à ilha. Registrar observações no mesmo cenário e tratar generalizações de escala como hipóteses.
- **CS-05.** Compilação e Play Mode sem novos erros de Console atribuíveis à POC. O usuário consegue repetir a comparação pelas instruções entregues.

## Premissas

- A câmera B da spec 206 é o ponto de partida para capturas equivalentes. Os demais ajustes continuam experimentáveis. A validação anterior dessa câmera teve cobertura parcial em Play Mode.
- O mobiliário e os marcos de teste representam referências fictícias sem efeito narrativo. A experiência por cômodo verifica exposição involuntária de informação sem criar progressão, fog of war ou regras de investigação.
- Uma cena experimental com o personagem, o rig, a iluminação e os fluxos existentes permite comparar os controles em condições repetíveis. Uma área isolada da cena existente também é admissível se necessária para exercer os mesmos fluxos. O mapa jogável principal deve conservar sua configuração.
