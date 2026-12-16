# Notas — Freyja (16/12/2026)

## Estado
- `Ilha_Principal` usa só a ilha v3. A antiga saiu na 204.
- Câmera isométrica com giro, conversa em coluna (215) e interiores revelados (217).
- Personagem encoberto: círculo nas casas (216) e nas árvores, silhueta em barrancos e muros (218).
- Specs concluídas ficam em `specs/arquivo/`. Spec Kit só para features grandes.

## Pendente
- 219 aguarda aprovação da spec. Faltam 16 modelos, incluindo Dalva e Osvaldo.
- André e Vítor vieram sem skin. Rosa está em TripoAi/roda-marcal/.
- Avaliação da 218 e do círculo nas árvores (`TreeCover.cs`; árvore nova precisa de malha com Read/Write).
- 199: luminárias e geração em cópia (T006, T009–T012).
- 208, 209 e 210: avaliação em movimento.

## Cuidados
- `BuildTerrain174.Build` apaga NPCs e rotinas colocados à mão.
- Não apagar `Island023Tripo`, os materiais de `Island023` nem `Relevo037`.
- 11 testes de Editor já falhavam antes da 216.
