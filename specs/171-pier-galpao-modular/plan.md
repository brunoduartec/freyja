# Plano do cais modular

## Fluxo

0. Montar no Blender, pelo MCP, a cena `Cais modular 171` de
   `Source/Blender/CaisModular171/CaisModular.blend` (cópia da biblioteca
   de `Interiores152`) e aguardar a avaliação.
1. Exportar um FBX por módulo usado nessa cena, com
   `materiais.json` e texturas no formato da B2, para
   `Freyja/Assets/_Project/Art/Environment/CaisModular171/`.
2. Montar no Unity por script (`Tools/CaisModular171/`), gerando
   `Assets/_Project/Prefabs/Cais_Modular_171.prefab`.
3. Instalar sob `Island023/Cais e píer`, desativado, com menu
   `Freyja → Piloto Cais` para alternar com o conjunto atual.
4. Validar em Play Mode e capturar as vistas.

Scripts rodam no Editor já aberto em `Freyja/` desta branch
(`unity command --project-path ... script eval --file`). O Editor de
`.utmp/168-polimento-interface` não é usado.

## Layout em coordenadas do mundo (m)

Prefab em (-33,9; 1,82; -63,8), girado 180° em relação à cena do Blender.

| Parte | X | Z |
| --- | --- | --- |
| Braço (6 módulos) | -35,7 a -33,9 | -63,8 a -53,0 |
| Deque principal (4 × 4 módulos) | -37,5 a -30,3 | -53,0 a -45,8 |
| Galpão (3,6 × 3,6) | -35,7 a -32,1 | -50,3 a -46,7 |

Lado de terra do deque sem guarda-corpo. Porta voltada para -Z (braço).
Barcos ao lado do braço: pescador a leste (-32,5; -58,5), bote a oeste
(-36,9; -59,5). Pesca em (-36,73; -52,3). `CaisModularPilot` lista todos os
objetos reposicionados, inclui o início do jogador e o aviso de embarque, e
permite voltar ao cais anterior. Navegação em `Data/CaisModular171/`.
