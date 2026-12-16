# Plano — 178 Salão comunitário e escola

1. Peças: kit B2Modular158 (paredes, divisórias, telhado, janelas), Cais 171 (estantes, mesas de registro, caderno), Marçal 173 (venezianas e folhas de porta). Da biblioteca de interiores: quadro de aula, fotografia do salão, mesa coletiva 150, banco, armário alto, cabideiro, pia, cadeira. Modelar no script: empena 7,20, carteira, globo, mapa da ilha, mural, arquivo de gavetas, caixas de fotos, vaso (`Source/Blender/Salao178/exportar.py`).
2. Materiais: `Tools/Salao178/ImportMaterials.cs`, só .mat existentes.
3. Montagem: `Tools/Salao178/layout.py` → `montagem.json` → `Assemble.cs` → `Prefabs/Salao_178.prefab`. Entrada dupla com lintel de parede lisa (sem peça nova); vãos internos com `divisoria_vao` deslocada para o centro da porta da planta; porta do arquivo fechada com colisão.
4. Ilha v3: `construcao.modular` no lote do salão (giro 180 para a fachada dar para o chafariz; lote 11,0 × 11,6). Menu "Freyja/Salão 178" sobre o `SetModularLot` da 177.
5. Verificação: Play Mode a pé, vista de cima, fotos de dia e à noite, Console, medidores de uso.
