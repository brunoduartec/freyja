# Tarefas — separar modelos e criar prefabs

## Preparação
- [x] T001 Ler spec e verificar acesso aos 20 GLBs e CSV em Referencias/Inventario_Imagens_Freyja/.
- [x] T002 Confirmar conexão e projeto no Unity via MCP em Freyja/. Evidência: Editor 6000.3.25f1 pronto, cena Ilha_Principal ativa; erros prévios de meta no pacote UnityGLTF registrados.

## US1 — Objetos individuais
- [x] T003 [US1] Examinar e separar peças identificáveis dos 20 GLBs em Source/Blender/ e exportar assets para Freyja/Assets/_Project/Art/. Evidência: 114 recortes; INT-153 não existe no GLB 03.
- [x] T004 [US1] Criar prefabs individuais de itens verificáveis em Freyja/Assets/_Project/. Evidência: 114 prefabs.
- [ ] T005 [US1] Validar prefabs, materiais e pivôs no editor em Freyja/.

## US2 — Rastreabilidade e revisão
- [x] T006 [US2] Atualizar Referencias/Inventario_Imagens_Freyja/inventario-imagens.csv com caminhos e impedimentos. Evidência: 114 caminhos e ausência INT-153.
- [x] T007 [US2] Guardar imagens de revisão e registrar divergências em specs/199-separar-modelos-prefabs/. Evidência: 114 prévias e cinco pranchas em Source/Blender/Inventario199/revisao/.

## Finalização
- [ ] T008 Registrar evidências, verificar alterações e integrar à main somente após conclusão e validação.

## Evidências e limitações

- Unity MCP: 114 prefabs com malhas e texturas atribuídas; maior malha 52.148 triângulos. Escala, pivô e aparência de todos ainda requerem revisão visual completa. Textos e imagens de pistas podem ser ilegíveis.
- INT-153 poça 140 ausente no GLB original, sem prefab. A cena não foi alterada.
- O Console já apresentava erros de metadados em diretório imutável do pacote UnityGLTF na abertura do Editor.
- 114 prévias individuais e cinco pranchas de contato em Source/Blender/Inventario199/revisao/.
