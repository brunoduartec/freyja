# Plano — 177 Venda do largo

1. Peças: reaproveitar B2Modular158 (paredes, piso, telhado, janelas), CaisModular171 (estantes, caixas, barris, caderno), CasaMarcal173 (venezianas, folha da porta) e CasaGomes176 (empena 5,40). Exportar da biblioteca de interiores só o que falta (`Source/Blender/Venda177/exportar.py`): balcão 210, sacos de grão, expositor 300, caixas de couves/laranjas/tomates, toldo 465 (lona dupla face), estrado 090, balança; modelar as latas de querosene.
2. Materiais: `Tools/Venda177/ImportMaterials.cs` remapeia para .mat existentes (nenhum material novo).
3. Montagem: `Tools/Venda177/layout.py` → `Art/Environment/Venda177/montagem.json` → `Tools/Venda177/Assemble.cs` → `Prefabs/Venda_177.prefab` (luzes internas, marcas "Janela acesa", rampa da entrada).
4. Ilha v3: lote Venda ganha `construcao.modular` no layout.json (6,8 × 7,8, 0,3 m a leste); o gerador põe a venda ao lado do bloco provisório (desativado). Código de troca generalizado (`SetModularLot`) e menu "Freyja/Venda 177"; luzes de janela genéricas para qualquer construção com marcas.
5. Verificação: compilação e Console, percurso a pé no Play Mode, vista de cima, fotos com a câmera do jogo de dia e à noite.
