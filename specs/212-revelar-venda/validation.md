# Validação da venda · 15/12/2026

Unity 6000.3.25f1, Ilha_Principal, Play Mode via MCP, câmera de exploração real. Imagens sem interface. O teste usou posicionamento inicial fora da venda e deslocamentos pelo CharacterController com colisões, sem simular teclado.

| Situação | Observação |
|---|---|
| [Exterior](captures/01-exterior.png) e [saída](captures/06-saida.png) | Três ciclos entre z local −1,05 e 0,83 m. Progresso 0 → 1 → 0, câmera ortográfica, 40 peças só com sombra no interior e zero ao sair. Inversão adicional a 29% voltou a zero. |
| [Entrada](captures/02-entrada.png) | Revelação simultânea. Quatro muretas de 0,20 m, sem colisor próprio. A altura muda em 0,3 s. Telhas e detalhes somem no início e reaparecem no fechamento. |
| [Balcão de dia](captures/03-balcao.png) e [às 21h](captures/04-noite.png) | Mesma posição e lente. Piso sombreado, luz quente nas janelas e balcão. Menos contraste no estoque à noite. |
| [Estoque](captures/05-estoque.png) | Chegada a x 6,35 e z 4,40 pelo vão, sem troca de câmera. Balcão e barris continuam bloqueando avanço direto. Retorno testado na primeira rodada. |

A revisão independente identificou o telhado vizinho sobre o estoque a 69°. A 75° confirmou leitura da passagem, do personagem e dos móveis. Ainda há sobreposição na borda e a vista alta encurta a silhueta. Avaliar o movimento da câmera pessoalmente antes de ampliar.

Bento sozinho dentro da loja deixou a revelação em zero. Ele não tem conversa no IslandDialogue. Na rodada de 69°, Luana foi posicionada temporariamente por script na loja para testar TryExplorationAction. O diálogo abriu em perspectiva e o retorno recuperou a vista ortográfica com a loja aberta. A travessia autônoma de NPC não foi demonstrada. NavMesh.SamplePosition com raio de 0,6 m encontrou o exterior, sem resposta nos pontos testados na loja e no estoque. Não houve alteração na malha nem nas rotinas.

Casa Moura manteve a câmera de ombro no térreo. A padaria continuou ortográfica no ponto equivalente, sem detecção de cobertura pela física. Ambas sem BuildingReveal.

Compilação sem falhas. A primeira rodada registrou erros ao retroceder a hora e consultar agente indisponível, além de mensagens de rotina e UnityGLTF. A rodada dia/noite avançando o horário e a rodada final de três ciclos sem manipulação do relógio terminaram com 0 erros e 2 avisos cada no Console do Editor. Nenhuma alteração de pacote.

## Reutilização

Usar primeiro em térreos modulares como a padaria, medindo vizinhos, vãos e anexos por prefab. Configurar volume local, renderizadores e pivôs no piso com malha unitária em Y, altura inicial de 2,6 m e escala dos pais unitária. Seleção manual depende do azimute padrão. O rig consulta os volumes ativos a cada quadro. Medir custo antes de ampliar. Sobrado Moura, escada externa dos Gomes e igreja exigem validação própria de pavimentos, cobertura e altura. A abertura integral expõe objetos de ambos os cômodos. Rever a posição de pistas antes de adotar em casas de investigação.
