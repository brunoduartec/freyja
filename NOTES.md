# Notas — Freyja (16/12/2026)

## Estado
- `Ilha_Principal` usa só a ilha v3. A antiga saiu na 204.
- Câmera isométrica com giro, conversa em coluna (215) e interiores revelados (217).
- Personagem encoberto: círculo nas casas (216) e nas árvores, silhueta em barrancos e muros (218).
- Specs concluídas ficam em `specs/arquivo/`. Spec Kit só para features grandes.
- 16 novos prefabs em NovosMoradores, rotinas em world_integration e 56 pontos de encontro. André e Vítor usam o rig de Raul.
- Play Mode validou 78 trechos e o retorno dos 16 às casas. Troca de rotina aceita deslocamento já concluído.

- Guia móvel das 27 ações em output/pdf/Freyja-Studio-Guia-Mobile.pdf. Fonte em ACOES-FREYJA-STUDIO.md.
- Auditoria em output/pdf/Freyja-Studio-Animacoes-Disponiveis.pdf e no Markdown. Priorizar conversa e rega.
- Revisar apoio dos pés de Ivo em Farm_PlantSeed, Farm_Harvest e Fixing_Kneeling antes de encaixar props.

- Inventário móvel em output/pdf/Freyja-Studio-Inventario-de-Props.pdf. Oito props preparados e 36 modelos para adaptar.
- Freyja-Tripo-Interiores-114-Recortes.pdf reúne os 20 lotes. 114 FBXs com uma malha cada, INT-153 ausente.
- Reaproveitar INT-077, 009 e 036. INT-091 parece carteira de bolso, não a escolar.

- output/Freyja-Props-Tripo-21-23.zip reúne as pranchas e a ordem de recorte. Originais em Referencias/Inventario_Imagens_Freyja/Props-Tripo/.
- Fila dos 12 props em docs/freyja-studio/props-para-acoes.md. Testar Caixa_Mudas com Walk_Carry_Loop antes de gerar.
- Lote 23 inclui peixe e lápis. As fontes GLB de TripoAi/ ficam locais. Os modelos editáveis estão em Source/Blender/NovosMoradores/.

## Pendente
- Avaliação da 218 e do círculo nas árvores (`TreeCover.cs`; árvore nova precisa de malha com Read/Write).
- 199: luminárias e geração em cópia (T006, T009–T012).
- 208, 209 e 210: avaliação em movimento.

## Cuidados
- `BuildTerrain174.Build` apaga NPCs e rotinas colocados à mão.
- Não apagar `Island023Tripo`, os materiais de `Island023` nem `Relevo037`.
- 11 testes de Editor já falhavam antes da 216.
