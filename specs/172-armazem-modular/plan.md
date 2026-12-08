# Plano — armazém modular (172)

## Lote

Planta de 9 × 7,2 m cabe sem alternativa menor: terreno entre 1,9 e 2,1 m,
sem construções vizinhas. Canto sudoeste em (-33,5; -40,65), piso em y 2,09,
porta "píer" ao sul. Deslocado 0,9 m a leste do primeiro cálculo porque o
terreno atravessava o piso no canto noroeste. Artur, que ficaria dentro da
parede, passa 1,5 m ao sul enquanto o modular estiver ativo.

## Montagem

Tabela de peças (RF-002) em `pecas.md`.

- Paredes por lado de 9 m: `1,8 + 0,9 + vão de carga 3,6 + 0,9 + 1,8`.
  Janelas nos painéis de 1,8 m da fachada sul ou norte conforme a planta.
- Paredes de 7,2 m: quatro painéis de 1,8 m.
- Telhado com cumeeira no sentido norte–sul: três fiadas sobrepostas da água
  existente por lado e quatro módulos em profundidade.
- Peças novas só quando não há equivalente: `Art/Environment/ArmazemModular172/`.
- Materiais: o FBX novo é remapeado para os `.mat` de B2 ou do cais; criar
  somente o que não existir.

## Arquivos

- `Source/Blender/ArmazemModular172/` — fonte e script de exportação.
- `Tools/ArmazemModular172/` — `layout.py` (gera `montagem.json`),
  `ImportMaterials.cs`, `Assemble.cs`.
- `Editor/ArmazemModularPilot.cs` — menu ativar, restaurar, abrir e fechar.
- Prefab `Armazem_Modular_172` e `Data/ArmazemModular172/Navegacao.asset`.

A navegação parte da cena atual, com o cais modular ativo.

## Verificação

Compilação e Console; Play Mode com percurso sul → quatro zonas → norte;
vistas pela câmera do jogo; ida e volta da alternância.
