# Plano — 186

- Peças ausentes por `Source/Blender/CasaMoura186/exportar.py`: da biblioteca, o cesto de papéis e cadernos; modelados, o quadro de escalas (1,3 × 0,9, grade de 5 × 4 com fichas) e as atas amarradas (três maços com barbante). Materiais remapeados para os existentes por `Tools/CasaMoura186/ImportMaterials.cs`.
- `Tools/CasaMoura186/layout.py` gera `montagem.json`; `Assemble.cs` monta o prefab (pastas b2, cais, a, m, g, s, f = Casa Faria 185, c = Casa Moura 186), 7 luzes internas, 3 marcas de janela acesa, rampas da escada e do degrau.
- Gerador da v3: lote "Moura (Cecília)" ganha `construcao.modular` em `specs/174-terreno-ilha-v3/layout.json`; menu "Freyja/Casa Moura 186" em `BuildTerrain174.CasaGomes176.cs`.
- Validação: percurso a pé com o CharacterController do jogador, fotos com a câmera do jogo, Console, troca pelo menu.
