# Validação — 194 (11/12/2026)

## Resultado
- Prefab `Casa_Marcal_Raul_194`: 173 peças, 3 FBX novos em `Art/Environment/CasaMarcalRaul194/` sem materiais embutidos (models=3, embeddedMaterials=0).
- Lote "Marçal (Raul)": `cabe: true` (casa com varanda ocupa 6,15 × 6,93 m no lote de 7,9 × 7,0 m, sem mudar o lote); nenhum caminho encostado na casa. Menu `Freyja/Casa Marçal Raul 194` volta à B4.
- Teste a pé no Play Mode (`Tools/CasaMarcalRaul194/andar194.cs`, CharacterController do jogador): **PASSOU**, 55 trechos — entrada sob a varanda, sala-cozinha (estante, mesa com o motor, fogão, pia), escada, quarto de Nina (caixa com cadeado, mesinha), porta da varanda, varanda inteira (varal e cadeiras), quarto de Raul (baú, macacão), porta do armário, descida e volta completa por fora. Os dois pontos "deve barrar" (fundo do armário e vão da escada) barraram, como nas casas anteriores.
- Console: só os erros que já existiam (pacote glTF) e o aviso de relógio causado pelas fotos.
- Fotos com a câmera do jogo em `evidencias/`: fachada, varanda, sala-cozinha, motor-na-mesa, quarto-raul, quarto-nina, caixa-com-cadeado, noite, planta-terreo, planta-superior.
- Inventário (spec 184): 161 itens, 139 em uso; CSV, pranchas de quarto e outros e página atualizados (versão 1796984572-367b).

## Desvios da planta
- Folha da porta da varanda com a dobradiça do lado da parede direita (na planta, do lado do meio): aberta como na planta, deixava só 0,5 m até os pés da cama de Nina.
- Caixa de colisão do caixilho da janela de cima da fachada desligada: sobrava 0,37 m para fora e barrava quem passa na varanda.
- Cadeiras da varanda encostadas no guarda-corpo (y −0,85), para sobrar passagem de 0,6 m até a parede.
- Varanda com 1,2 m de fundo (a da Casa Gomes), não 1,1; postes fora do eixo da porta de entrada.
- Mesa da sala sem redimensionar (mesa B2); motor de popa do Armazém com 80% do tamanho.
- Mesinha de Nina: a mesinha da Casa Batista (0,46 m), menor que a da planta (~1 m).
- Armário de cima só se vê da porta, como nas outras casas; lavabo fechado sem interior.

## Pendências
- Sem merge na main e sem push até a avaliação do Bruno.
