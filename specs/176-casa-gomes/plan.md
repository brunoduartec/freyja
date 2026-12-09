# Plano — Casa dos Gomes (176)

- Mesmo fluxo da Casa Marçal (173): `Tools/CasaGomes176/layout.py` gera
  `Art/Environment/CasaGomes176/montagem.json` a partir de `planta.md`;
  `Tools/CasaGomes176/Assemble.cs` monta `Prefabs/Casa_Gomes_176.prefab`.
- Base 5,4 × 5,4 m, dois pisos de 2,6 m, cumeeira paralela à fachada
  (inclinação 0,49, como a Marçal). Paredes, janelas, pisos, divisórias,
  telhado e móveis de B2; deque, boias e suporte de rede do cais (171);
  porta azul, venezianas, lances de escada, banco e cabideiro da 173.
- Escada externa: dois `lance_interno` (7 espelhos cada) em x 5,4–6,3,
  de y 3,24 a 0, com rampa de colisão. Varanda de 6,3 × 1,2 m com deque do
  cais, postes e guarda-corpo da biblioteca.
- Peças ausentes por `Source/Blender/CasaGomes176/exportar.py`: da biblioteca,
  poste de varanda, guarda-corpo 180 e de retorno 110 e suporte de remos;
  modelados, empena de 5,4 m, guarda inclinada da escada, suporte de varas,
  prego do chapéu e estojo de facas. Materiais só os existentes.
- Janelas no meio dos painéis de 1,8 m (0,9 / 2,7 / 4,5): onde a planta pede
  1,35 e 4,05 a janela fica a 0,45 m. Portas dos quartos em 1,8 e 3,6
  (planta 2,0 e 3,4), no vão da `divisoria_vao`.
- Ilha v3: `layout.json` ganha `construcao.modular` no lote dos Gomes. O
  gerador põe a casa nova ao lado da L3 no mesmo lote, uma ativa e a outra
  desativada, e cria a luz das janelas da casa nova. Menu
  `Freyja/Casa Gomes 176/…` alterna as duas, e a escolha fica gravada no
  `layout.json` para sobreviver à regeneração.
- Validação: andar a pé no Play Mode com o CharacterController do jogador
  (térreo, escada, varanda, sala, dois quartos, descida); vistas de cima
  dos dois pisos sobre a planta; imagens pela `ScreenCapture` com a câmera
  do jogo, de dia e de noite.
