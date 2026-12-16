# Plano — 181 Padaria dos Nogueira

1. Peças: da biblioteca, forno de pão 130, grade de resfriamento, pá de pão, tabuleiros de pão e prateleira leve 090; modelar em `Source/Blender/Padaria181/exportar.py` a masseira 220 e a estante de pães 180. Reaproveitar o kit B2, cesto, sacos de grãos (177), quadro de aula (178, como lousa da rota) e lenha (173).
2. Materiais: `Tools/Padaria181/ImportMaterials.cs`, só .mat existentes (tijolo do forno → argila laranja do largo).
3. Montagem: `Tools/Padaria181/layout.py` → `montagem.json` → `Assemble.cs` → `Prefabs/Padaria_181.prefab`, com luz interna, fogo do forno e três marcas de janela acesa; móveis com colisão até 1 m.
4. Ilha v3: `construcao.modular` no lote Padaria (alargado) e menu Freyja/Padaria 181.
5. Verificação: Play Mode a pé, vista de cima, três fotos, medidores.
