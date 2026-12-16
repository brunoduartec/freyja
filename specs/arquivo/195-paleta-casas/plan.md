# Plano — 195 Paleta das casas (Etapa 1)

- **Dados:** os 10 prefabs `Casa_*` (Gomes 176, Neves 187, Batista 189, Costa 190, Nogueira 192, Seixas 193, Faria 185, Moura 186, Marçal 173 [Artur], Marçal Raul 194). O gerador `BuildTerrain174` instancia esses prefabs nos lotes, então a mudança é feita nos prefabs e sobrevive a uma nova geração da ilha.
- **Interior preservado:** `parede_lisa`, `parede_janela`, `parede_porta` e as empenas usam um único material nas duas faces. O script gera cópias dessas malhas em `Art/Environment/PaletaCasas195/Malhas/`, com as faces externas (±z local) num submesh próprio. Cada peça recebe a cópia cujo lado externo aponta para fora da casa, com reboco creme por dentro e a variante por fora. As divisórias não mudam.
- **Texturas (64 px, Point, sem compressão):** são geradas por `Tools/PaletaCasas195/texturas.py`: caiado, ocre, rosa pálido, terracota clara, pedra, creme manchado, creme gasto, creme esverdeado, barra azul e vermelho-óxido. Verde = `madeira_oliva`, madeira natural = `madeira_castanha` e escura = `madeira_escura`, todas já existentes.
- **Telhas:** são materiais só de cor no lugar de `largo_argila_laranja`/`tostada` em `agua`, `cumeeira` e `telhado_uma_agua`. Os potes e caixas do interior não mudam.
- **Chaminé:** no "lado trocado", a peça é espelhada em x em torno do centro das paredes; em "sem", ela é desativada. A posição original fica na tabela do script, por isso a aplicação é reaplicável.
- **Aplicação:** `Tools/PaletaCasas195/Aplicar.cs` (script_eval). Ele lê a tabela por casa, carrega cada prefab com `LoadPrefabContents`, define malhas e materiais por slot e salva o prefab. Rodá-lo de novo dá o mesmo resultado.
- **Verificação:** Console, Play Mode e quadros da rua (16) e do mirante (02) com as poses do estudo (`.utmp/paleta-195/pose_*.cs`).
- **Risco:** `Casa_Marcal_173` também tem uma instância na `Island023` antiga, que muda junto.
