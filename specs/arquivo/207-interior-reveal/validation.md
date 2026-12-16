# Evidência e retomada — Interior Reveal

## Artefatos e montagem

- `Freyja/Assets/_Project/Scenes/InteriorRevealPOC.unity` contém a casa de 7,2 × 5,4 m, de um pavimento, com fundação, dois pisos, quatro faces, divisória, duas portas abertas, janelas, mobiliário e duas luzes internas. A estrutura usa primitivas e um telhado em duas águas. Mesa, armário, cama, caixa, papéis e lanterna vêm do B2Modular158. Os bancos vêm de `BenchProvisional.prefab`, com identificadores locais e altura corrigida para o piso.
- `Freyja/Assets/_Project/Art/InteriorRevealPOC/` contém materiais, a malha de empena e a NavMesh local. A ilha, o terreno e os assets originais ficam fora do ensaio.
- `Freyja/Assets/_Project/Scripts/Prototype/InteriorRevealExperiment.cs` é o controlador local. Usa o alvo jogável do rig existente, evita alternância na borda da entrada e na divisória, controla renderizadores sem mover colisores e ajusta o enquadramento temporariamente. O modo por cômodo oculta conteúdo e personagens de teste do recinto adjacente e marca seu piso. O relógio costeiro existente fornece dia e noite. A cena usa o jogador, a sessão de exploração, o rig, o prompt físico, os bancos Smart Objects e Artur com o walker e o driver de animação já existentes.
- Cena e assets foram gravados pelas APIs do Editor via Unity Pipeline. A primeira série usou uma cópia isolada enquanto o Editor principal estava inacessível. Em 15/12, as 16 capturas e os testes finais foram executados via Unity MCP no projeto principal com Unity 6000.3.25f1. Banco e folhas foram reposicionados após interferirem no percurso. A primeira máscara cobria o vizinho na altura do teto e escondia o jogador no vão interno. A versão registrada usa máscara no piso e corte da divisória pelo ângulo.

## Capturas em Play Mode

| Situação | Evidência |
| --- | --- |
| Casa fechada | [01](captures/01-casa-fechada.png) |
| Entrada em transição | [02](captures/02-entrada.png) |
| Paredes oclusoras ocultas | [03](captures/03-corte-completo.png) |
| Paredes rebaixadas | [20 cm](captures/11-mureta-20cm.png) · [50 cm](captures/04-mureta-50cm.png) · [80 cm](captures/12-mureta-80cm.png) |
| Transparência | [05](captures/05-transparencia.png) |
| Sala revelada, quarto oculto | [Mureta](captures/06-primeiro-comodo.png) · [Corte completo](captures/16-corte-por-comodo.png) |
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

- **Game Designer.** A primeira comparação misturava tratamento e alcance. Para investigação, manter o alcance por cômodo nas duas alternativas, comparar corte total com mureta de 50 cm e só depois mudar para casa inteira. A porta precisa convidar à exploração sem denunciar uma pista por meio da interface. O alcance reduzido dos bancos protege este arranjo específico.

## Preferência após o teste de 15/12/2026

Bruno preferiu **muretas de 20 cm e a casa inteira revelada ao entrar**. Sala e quarto ficam visíveis desde a passagem pela porta externa. Essa combinação passa a ser a referência visual para a próxima avaliação. [Captura 11](captures/11-mureta-20cm.png)

## Validação final em 15/12/2026

[Resultado do teste via MCP](play-mode.json) · [Roteiro](quickstart.md)

- Cada um dos três tratamentos passou nos dois alcances. O CharacterController cruzou os vãos, manteve o cômodo ao recuar na soleira e parou na parede frontal em z = −2,27 m. Nos seis retornos, o exterior voltou ao estado fechado, com zero recuperações de posição. Em teste adicional, a reversão do fade a 27,4% terminou no exterior com o telhado restaurado.
- A 45°, a seleção automática cortou frente e oeste. A −45°, passou para frente e leste. A seleção manual conservou as faces configuradas. Desativar a resposta à entrada manteve o cômodo escolhido ao sair.
- A primeira NavMesh resultou em caminho incompleto. A malha local recalculada usa raio de 0,25 m, altura de 1,70 m, subida de 0,28 m e voxel de 0,075 m. Artur completou sala, quarto e pátio com PathComplete e o jogador no exterior. O NPC sozinho manteve a casa fechada.
- A cama sobrepunha o ponto de aproximação do banco do quarto. Seu z passou de 1,32 para 2,49 m e a NavMesh foi recalculada. Os dois bancos chegaram a InUse e voltaram a Idle. Com alcance de 1,10 m na instância local, o teste não encontrou aviso de interação na soleira interna nem no pátio junto à parede oeste.
- Compilação sem falha e zero erros de Console no fim da verificação e das capturas. O Console registrou dois avisos no teste e três após as capturas. O ensaio usou controle por script para movimentação, interação e opções do painel. A captura 15 mostra a interface em execução. A operação manual pelo teclado e pelo mouse ainda depende da avaliação do usuário.

### Limites

As folhas ficam abertas. Há um único personagem jogável e Artur usa três destinos experimentais. A troca real de personagem, as agendas completas da ilha e uma ação via Action Runtime ficaram fora da cobertura direta. O teste dos bancos cobre Smart Objects. A redução de alcance vale para esta planta. Uma pista junto a outra porta ainda exige verificação de interação e visibilidade. A POC usa transparência Standard como alternativa gradual. Dither e dissolve ficaram como possibilidades para reduzir a sobreposição de superfícies, com risco de ruído e custo de shader próprio.
