# Feature Specification: Pacote Universal Animation Library 2 no Studio

**Feature Branch**: a definir (trabalho feito sem trocar de branch: a árvore tem alterações não commitadas da 143)
**Created**: 2026-12-04 · **Status**: Em execução por pedido direto do usuário ("Importe ela no projeto e prepare ela para aparecer no freyja studio").

## Escopo
1. Importar `UAL2_Standard.fbx` (Quaternius, CC0, root motion desligado) em `Assets/ThirdParty/Quaternius/Universal Animation Library 2/`, com `License.txt` e `README.txt`, do mesmo modo que o UAL1.
2. Importer Humanoid (avatar criado do modelo), igual ao UAL1, e `loopTime` nos clipes de ciclo.
3. Registrar a pasta como origem de animações do Studio (`FreyjaStudioFolders.json`, rótulo "Quaternius · Universal Animation Library 2"), para os clipes aparecerem no seletor do catálogo.

## Fora do escopo
- `UAL2_Standard_RM.fbx` (root motion), Mannequin_F, GLB/Blend; preparação em lote dos clipes (é feita no Studio, por personagem); uso dos clipes em ações.

## Critérios
- **SC-001**: Unity importa sem erros no Console; clipes listados e humanoides.
- **SC-002**: o catálogo de origens do Studio lista os clipes do UAL2 sob o rótulo do pacote.
- **SC-003**: nenhuma alteração em C#, cenas ou assets existentes.
