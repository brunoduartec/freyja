# Validação 213 · 15/12/2026

Unity 6000.3.25f1, Ilha_Principal em Play Mode via MCP. Câmera real, eventos sintéticos do Input System e deslocamentos do CharacterController. Não houve teste em controle físico. Compilação aprovada e Console final do Editor com zero erros e dois avisos.

## Percurso e perspectiva

- [Rua](captures/01-rua.png) → [durante o giro](captures/02-giro.png) → [entrada](captures/03-entrada.png) → [balcão](captures/04-balcao.png) → [estoque](captures/05-estoque.png) → [saída](captures/06-saida.png).
- A vista padrão passou de 45° para 315° e voltou a 45° em três ciclos. Em 83 amostras de caminhada, a projeção permaneceu ortográfica. Inclinação 35,26° e tamanho 4 com desvio máximo inferior a 0,00002. A deriva lateral na travessia reta ficou abaixo de 0,001 m. A porta interna não provocou novo giro.
- Na captura intermediária, a abertura chegou a 43% e a rotação a 6,31°. Recuo adicional com 28% de abertura recuperou a fachada e os 45°. Os quatro vizinhos terminaram sem renderizadores forçados a exibir apenas sombras.
- O primeiro comando manual a 0,72° durante a entrada levou a 90,72°. A saída manteve esse ângulo. Um diálogo de teste com Luana posicionada temporariamente na venda bloqueou o giro e devolveu a vista elevada. Casa Moura manteve a câmera de ombro.

## Comparação dos controles

- [Painel F3](captures/11-painel.png). F3 abre e fecha sem sobrepor o relógio. O giro permaneceu bloqueado com o menu aberto. O teste automatizado alternou o valor do modo diretamente no rig.
- [45°](captures/07-manual-045.png), [135°](captures/08-manual-135.png), [225°](captures/09-manual-225.png) e [315°](captures/03-entrada.png). X e analógico direito virtual avançaram em quartos de volta. Manter o analógico inclinado não repetiu o passo.
- [Giro livre](captures/10-livre.png). Z sustentado e analógico produziram ângulos intermediários. Arraste central de 80 pixels girou 20°. Duplo clique central dentro de 0,3 s restaurou 45°.

## Avaliação e limites

O validador confirmou que o percurso automático a 315° mostra a passagem e o personagem no estoque. Após a revisão, sincronizamos a órbita com a abertura de 0,3 s e passamos a iniciar o giro manual no ângulo efetivamente exibido. As capturas em repouso continuam representativas.

A direção de entrada usa uma faixa livre medida na venda, entre 260° e 345°. A seleção de paredes acompanha a direção da câmera. Perto da vista de perfil, as duas faces opostas baixam para liberar a soleira. O teste de obstrução considera os limites de quatro imóveis e uma linha de visão para o personagem. Um vizinho inteiro pode sumir e reaparecer de forma abrupta. A 45°, o muro de arrimo e o desnível ainda escondem parte do estoque. As estantes também podem encobrir parte do corpo em alguns ângulos. O terreno e os demais prefabs permanecem intactos. A configuração dos vizinhos e da faixa angular exige reavaliação para cada novo imóvel.

O Game Designer recomenda passos de 90° como padrão pela previsibilidade e giro livre para inspeção, especialmente junto à estante. Essa preferência é uma hipótese para avaliação pelo jogador.
