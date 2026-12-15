# Plano 215

Unity 6000.3.25f1, Built-in, IMGUI já usado pelo diálogo. Sem pacotes nem mudança de cena.

- **Câmera** (`CaisCameraRig`): estado de conversa elevada, com peso de 0 a 1 em 0,45 s sobre a órbita existente. Interpola foco e zoom e preserva projeção, inclinação e rotação. O giro manual fica bloqueado. A exploração atual usa tamanho 4, então a conversa usa 90% do menor valor entre 4 e o zoom vigente (3,6).
- **Enquadramento** (`ConversationFraming`): centraliza a dupla na área livre à direita. Onde a ilha ainda usa a câmera de ombro (interiores sem recorte), mantém o close e o desloca para a área livre. A entrega de provas conserva o close atual.
- **Interface** (`IslandDialogue.Conversation.cs`): histórico da conversa atual, coluna, escolhas, retrato e selo do caderno. As falas e condições ficam em `IslandDialogue.cs`.
- **Retratos**: PNGs renderizados dos modelos dos três moradores em `Resources/IslandUI`, com fundo e luz uniformes.
- **Validação**: Editor próprio desta worktree, sem interromper o que está aberto na pasta principal. Play Mode na `Ilha_Principal`, sem salvar a cena.

Risco: em vista ortográfica, aproximar ou deslocar não remove uma construção entre a câmera e a dupla. Medir nas quatro rotações e registrar os casos, conforme RF-03.
