# Validação — 193 (11/12/2026)

## Resultado
- Prefab `Casa_Seixas_193`: 161 peças, 4 FBX novos em `Art/Environment/CasaSeixas193/` sem materiais embutidos (models=4, embeddedMaterials=0).
- Lote "Seixas": `cabe: true` (casa ocupa 6,47 × 6,52 m num lote de 7,4 × 7,4 m); nenhum caminho encostado na casa. Fachada para o oeste (escolha do gerador, de frente para o caminho), porta do quintal para o sul, galinheiro nos fundos (leste).
- Teste a pé no Play Mode (`Tools/CasaSeixas193/andar193.cs`, CharacterController do jogador): **PASSOU**, 46 trechos — porta da frente, sala, mapa das calhas, cozinha, porta do quintal (saída e volta), escada, quartos de Osvaldo e de Dalva, porta do armário, descida, saída e volta completa por fora. Os dois pontos "deve barrar" (fundo do armário e vão da escada) barraram, como nas casas anteriores.
- Fotos com a câmera do jogo (ScreenCapture em Play Mode) em `evidencias/`: fachada, porta-do-quintal, sala, mapa-das-calhas, cozinha, quarto-osvaldo, quarto-dalva, noite, planta-terreo, planta-superior.
- Inventário (spec 184): 158 itens, 136 em uso; CSV, pranchas de quarto e trabalho/oficina e página atualizados (versão 1796983603-c7cf).

## Desvios da planta
- Mesa da cozinha recuada para y 2,4 e encurtada para 1,2 m: a folha da porta de entrada abre até y 1,04 e a cadeira fechava a passagem para a sala (primeiro teste a pé parou ali).
- Um cesto de ovos (o da biblioteca 152) no lugar de "cestos".
- Prateleira baixa de Osvaldo: estante do cais (171) com metade da altura.
- Lote ampliado de 6 × 7 para 7,4 × 7,4 m por causa da rampa da porta do quintal.
- Porta do quintal para o sul, não para o galinheiro (leste): o gerador põe a fachada para o caminho a oeste; o galinheiro fica atrás da casa, a poucos passos.
- Armário de cima só se vê da porta, como nas outras casas; lavabo fechado sem interior.

## Pendências
- Galinheiro (planta própria) fica para outra entrega.
- Sem merge na main e sem push até a avaliação do Bruno.
