# Plano — 187

- Peças ausentes por `Source/Blender/CasaNeves187/exportar.py`: da biblioteca, a caixa de sementes; modelados, rádio de válvulas, enxadas encostadas, chinelos, lata escondida (com a tábua solta) e almanaque. Materiais remapeados para os existentes por `Tools/CasaNeves187/ImportMaterials.cs`.
- `Tools/CasaNeves187/layout.py` gera `montagem.json`; `Assemble.cs` monta o prefab (pastas b2, cais, m, s, p, v, f = Casa Faria 185, n = Casa Neves 187), 8 luzes internas, 3 marcas de janela acesa, rampas da escada e dos dois degraus.
- Gerador da v3: lote "Neves" ganha `construcao.modular` (giro −90) em `specs/174-terreno-ilha-v3/layout.json`; menu "Freyja/Casa Neves 187" em `BuildTerrain174.CasaGomes176.cs`.
- Validação: percurso a pé com o CharacterController do jogador, fotos com a câmera do jogo, Console, troca pelo menu.
