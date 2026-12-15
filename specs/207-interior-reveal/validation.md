# Evidência e retomada — Interior Reveal

## Artefatos e montagem

- `Freyja/Assets/_Project/Scenes/InteriorRevealPOC.unity` contém a casa de 7,2 × 5,4 m, de um pavimento, com fundação, dois pisos, quatro faces, divisória, duas portas abertas, janelas, mobiliário e duas luzes internas. A estrutura usa primitivas e um telhado em duas águas. Mesa, armário, cama, caixa, papéis e lanterna vêm do B2Modular158. Os bancos vêm de `BenchProvisional.prefab`, com identificadores locais e altura corrigida para o piso.
- `Freyja/Assets/_Project/Art/InteriorRevealPOC/` contém materiais, a malha de empena e a NavMesh local. A ilha, o terreno e os assets originais ficam fora do ensaio.
- `Freyja/Assets/_Project/Scripts/Prototype/InteriorRevealExperiment.cs` é o controlador local. Usa o alvo jogável do rig existente, evita alternância na borda da entrada e na divisória, controla renderizadores sem mover colisores e ajusta o enquadramento temporariamente. O modo por cômodo oculta conteúdo e personagens de teste do recinto adjacente e marca seu piso. O relógio costeiro existente fornece dia e noite. A cena usa o jogador, a sessão de exploração, o rig, o prompt físico, os bancos Smart Objects e Artur com o walker e o driver de animação já existentes.
- Cena e assets foram gravados pelas APIs do Editor via Unity Pipeline. O Editor principal estava sem resposta em `unity status`. A cópia isolada `/tmp/freyja-camera.Q35ULn/Freyja` abriu o projeto, compilou e executou a POC com Unity 6000.3.25f1. Os PNGs foram gravados na pasta desta spec pelo MCP direcionado explicitamente à cópia. Banco e folhas foram reposicionados após interferirem no percurso. A primeira máscara cobria o vizinho na altura do teto e escondia o jogador no vão interno. A versão registrada usa máscara no piso e corte da divisória pelo ângulo.

## Capturas em Play Mode

| Situação | Evidência |
| --- | --- |
| Casa fechada | [01](captures/01-casa-fechada.png) |
| Entrada em transição | [02](captures/02-entrada.png) |
| Paredes oclusoras ocultas | [03](captures/03-corte-completo.png) |
| Paredes rebaixadas | [20 cm](captures/11-mureta-20cm.png) · [50 cm](captures/04-mureta-50cm.png) · [80 cm](captures/12-mureta-80cm.png) |
| Transparência | [05](captures/05-transparencia.png) |
| Sala revelada, quarto oculto | [06](captures/06-primeiro-comodo.png) |
| Porta interna | [07](captures/07-porta-interna.png) |
| Saída em transição | [08](captures/08-saida.png) |
| Dia com e sem sombra estrutural | [09](captures/09-dia-com-sombras.png) · [14](captures/14-dia-sem-sombras.png) |
| Noite com e sem sombra estrutural | [10](captures/10-noite-com-sombras.png) · [13](captures/13-noite-sem-sombras.png) |
| Painel em execução | [15](captures/15-painel.png) |

Câmera real de gameplay, 1280 × 720. Comparativos de tratamento registram o personagem no mesmo ponto da sala, câmera 45°/45° e tamanho ortográfico 5,85, com sombras preservadas. Entrada, porta interna e saída mostram o percurso real e variam em posição e enquadramento. A sequência usou a movimentação do controlador existente. Na entrada, o fade foi capturado em aproximadamente 30% da revelação. Na saída, a casa começou a se fechar assim que o personagem ultrapassou a faixa externa. O painel foi capturado da Game View com a interface visível.

## Matriz comparativa

| Opção | Leitura, atmosfera e proximidade da referência | Configuração, custo e escala | Pistas |
| --- | --- | --- | --- |
| A · corte completo | Personagem e móveis ficam mais claros. Fundo e batentes preservam a composição de diorama vista em Rue Valley. O piso ainda delimita a sala, mas parte da fachada deixa de marcar o limite físico. | Configuração mais curta. Alterna renderizadores. Sombras estruturais mantêm trabalho adicional, quando ativadas. Exige separar as peças nas casas maiores. | Em casa inteira, mostra objetos de ambos os cômodos. |
| B · muretas | 20 cm deixa a leitura próxima do corte. 50 cm desenha o contorno sem competir tanto com os móveis. 80 cm pesa no primeiro plano e pode cobrir objetos pequenos. O volume residual distingue o efeito do corte aberto da referência. | Uma representação visual adicional por parede selecionável. Custo de autoria cresce com vãos e geometrias irregulares. Colisores mantêm as dimensões originais. | O contorno ajuda a orientar, mas o modo casa inteira ainda mostra o conteúdo adjacente. |
| C · transparência | A entrada e a saída ganham uma transição contínua. A sobreposição de telhas, paredes e peças transparentes duplica linhas e reduz a leitura de móveis e personagem. A frente atenuada lembra tomadas da referência, com mais interferência no quadro da POC. | Usa instâncias do Standard em Fade. A fila transparente e a ausência de gravação de profundidade nesses materiais podem complicar a ordenação. Preservar sombra durante o fade usa renderização adicional. | Transparência residual permite ver conteúdo através da estrutura se o alcance for a casa inteira. |
| D · por cômodo | A máscara escura conserva a planta e esconde os objetos de referência. Com a divisória cortada onde a câmera pede, a porta e o jogador continuam legíveis na travessia. O cômodo vizinho escuro aproxima o contraste compositivo visto na referência. | Exige autoria dos grupos, limites, iluminação e ocupação em cada cômodo. Escadas, ambientes sobrepostos e fachadas irregulares precisam de casos de teste próprios. | Os objetos não aparecem na captura do vizinho oculto. A elegibilidade de uma interação continua regida pelos sistemas do jogo. |

Na seleção manual, a composição B é previsível e custa poucos grupos por casa. A seleção automática usa orientação de parede e posição do alvo, com margem para evitar instabilidade e sem raycasts por quadro. Uma casa de dois cômodos não mede o custo para todas as construções da ilha. A comparação de custo nesta matriz considera trabalho por renderizador, materiais e autoria. Falta um profiling representativo de múltiplas casas.

De dia, manter as sombras evita o recorte de sol forte dentro da casa. Sem bloqueio, paredes e chão ficam visivelmente mais expostos. À noite, as luzes internas quentes destacam os cômodos e a diferença entre as duas políticas é discreta na câmera da POC. A perda do bloqueio de sombra tem de ser avaliada junto da iluminação local, especialmente com planos transparentes.

## Banca após as capturas

- **Validador.** A tem a leitura mais limpa. A mureta intermediária mantém o limite; 20 cm se aproxima de A e 80 cm pesa no primeiro plano. A transparência persistente introduz linhas duplicadas. A máscara de piso corrigiu a obstrução do jogador na travessia e preservou o vão. Priorizar o bloqueio da luz solar na comparação diurna. O seletor de Smart Objects usa distância planar e, em futuras casas, pode oferecer interações através de divisórias se os pontos estiverem dentro do alcance.
- **Implementador.** Renderizadores e colisores permanecem separados por componente. A é a referência de complexidade. B usa uma forma visual própria interpolada. C usa material Fade local no Built-in. A verificação do seletor encontrou ausência de filtro por cômodo ou linha de visão. Nesta cena os bancos ficam recuados em relação à divisória e o alcance do componente foi ajustado apenas na instância de teste.

A hipótese de comparação para uma entrega futura é **seleção manual + corte total** como referência e **mureta de 50 cm + revelação por cômodo** como concorrente para legibilidade espacial e mistério. Comparar fade curto como acabamento da transição. A decisão permanece aberta ao teste do usuário.

## Estado da validação

- Compilação no Editor terminou sem falhas de C#. O Console já tinha um erro antes da POC. O estado medido após a série de capturas ainda tinha um erro. A investigação de logs e os testes complementares são registrados abaixo conforme concluídos.
- A sequência final de capturas confirmou passagem pelas duas portas com o controlador original, restauração em transição, atualização de cômodo e modos de iluminação. A primeira NavMesh local apresentou caminho incompleto. Foi rebakeada com raio 0,25 m, altura 1,70 m, subida 0,28 m e voxel de 0,075 m para corresponder à escala do ensaio. O reteste de NPC, colisões e bancos está em andamento.
- O alvo do controlador é o personagem acompanhado pelo rig. A cena tem um único personagem jogável, então não há troca real para exercitar no ensaio. Artur tem apenas a rota da POC. A rotina da ilha e a execução de uma ação do Action Runtime ainda carecem de evidência direta desta cena.
- O smoke test temporário está em `/tmp/freyja-207-rue/test.cs` e usa o MCP fixado ao projeto isolado. As saídas de captura e verificação estão em `/tmp/freyja-207-rue/final-captures.log` e `/tmp/freyja-207-rue/verify.log`. Antes de integrar, fechar a segunda banca, registrar o resultado dos testes complementares, verificar diff e integrar somente quando a validação estiver concluída.
