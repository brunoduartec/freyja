# Plano — Casa Faria (185)

- Mesmo fluxo da Casa Marçal (173), que tem a mesma base 5,4 × 7,2 e escada interna ao fundo: `Tools/CasaFaria185/layout.py` gera `Art/Environment/CasaFaria185/montagem.json`; `Tools/CasaFaria185/Assemble.cs` monta `Prefabs/Casa_Faria_185.prefab`.
- Paredes, janelas, pisos, telhado e móveis do B2; empena de 7,2 m, porta e venezianas azuis e lances de escada da 173; estante da 171; prateleira da 181; armário alto e mesa coletiva da 178.
- Vãos de porta internos: dois trechos de divisória e uma verga por cima (vão de 2,05 m), sem folha, abertos.
- Peças ausentes por `Source/Blender/CasaFaria185/exportar.py`: da biblioteca, grupo de livros, panela e caneca, catre dobrável, tábua de corte, estoque de despensa e potes de conserva; modelados, poltrona e xale.
- Ilha v3: `layout.json` ganha `construcao.modular` no lote "Faria (Teresa)" (lote mais fundo para caber 7,2 m e o degrau). Menu `Freyja/Casa Faria 185/…` alterna as duas casas.
- Validação: a pé no Play Mode com o CharacterController do jogador; fotos com a câmera do jogo; Console.
