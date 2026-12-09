# Plano — 179 Ruína da entrada da mina

1. Peças: da biblioteca, painel de ferramentas e contenção com porta; modelar em `Source/Blender/Ruina179/exportar.py` cinco muros de topo irregular (2,5; 3,2; 5,4; 5,2; 3,0 m), entulho, bancada de mineração, tábuas pregadas e lareira caída.
2. Materiais: `Tools/Ruina179/ImportMaterials.cs`, só .mat existentes.
3. Montagem: `Tools/Ruina179/layout.py` → `montagem.json` → `Assemble.cs` → `Prefabs/Ruina_179.prefab` (sem luz; móveis baixos com colisão até 1 m).
4. Ilha v3: `construcao.modular` no lote da ruína (giro 180 para a fachada dar para a trilha) e menu Freyja/Ruína 179.
5. Verificação: Play Mode a pé, vista de cima, três fotos, medidores.
