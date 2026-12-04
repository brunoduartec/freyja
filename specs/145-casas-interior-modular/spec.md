# Casa com interior modular

**Branch** `145-casas-interior-modular`  
**Data** 2026-12-04  
**Status** Aprovada em 2026-12-04

## Cenário e aceite

Como autor da ilha, quero montar uma casa a partir de peças reutilizáveis para criar interiores percorríveis com a linguagem visual da vila.

1. Ao montar a casa piloto, os módulos encaixam sem frestas ou sobreposição visível e preservam proporções, silhueta e aparência externa do modelo escolhido.
2. Em Play Mode, na câmera do jogo, o protagonista atravessa a entrada aberta nos dois sentidos, circula pelo cômodo e é contido pelas paredes. Piso, faces internas e face inferior do telhado ou forro são visíveis de dentro.
3. No editor, parede, telhado, janela, porta e piso podem ser colocados como prefabs independentes. Repetir um painel de parede usando seus pontos de encaixe demonstra o reúso.

## Requisitos

- Derivar a casa piloto de uma cópia editável do modelo `House` da coleção homônima de `Source/Blender/Island023/Island023.blend`. Preservar o arquivo original e os materiais exteriores reaproveitáveis.
- Reaproveitar telhado, porta e conjunto de janela. Criar paredes com espessura, faces internas e variantes lisa, com vão de porta e com vão de janela. Adicionar piso e fechar visualmente a cobertura pelo lado de dentro.
- Alinhar os vãos às esquadrias, usar pivôs coerentes para montagem e posicionar o pivô da folha na dobradiça. Os colisores devem deixar a passagem aberta quando a folha estiver fora do vão.
- Entregar a fonte editável, os prefabs individuais e um prefab de casa montada para inspeção.

## Avaliação de viabilidade

- `House` tem corpo de 6 × 7 × 3,5 m no Blender. Telhado, porta, molduras, janelas e venezianas já são objetos independentes com UVs. O corpo é uma caixa de seis faces e os acessórios ficam sobre a fachada. A adaptação principal é reconstruir o corpo como quatro paredes, abrir os vãos e dar acabamento às superfícies internas.
- `Casas-e-escadas.blend` contém as fachadas B3 e L3. Cada fachada tem cerca de 25 mil faces e um único material de atlas. A alvenaria das escadas está em objetos próprios, mas porta, janela e telhado não aparecem como objetos nomeados independentes. Reaproveitar essas fachadas exigiria inspeção local da topologia e possivelmente reconstrução de detalhes.
- A inspeção foi geométrica no Blender. Escala relativa ao personagem, materiais importados, câmera e colisões ficam para a validação no Unity.

## Escopo e premissas

Um protótipo térreo e vazio. A porta pode ficar aberta para validar a passagem. Interação de abrir e fechar, mobiliário e conversão das residências existentes ficam para entregas posteriores. A casa piloto serve para validar o kit. A escolha das residências ligadas à investigação segue o GDD.
