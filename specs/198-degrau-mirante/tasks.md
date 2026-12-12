# Tarefas — 198

- [ ] T1 Spec aprovada pelo Bruno; abrir o Unity do projeto principal e conferir `projectPath` antes de editar
- [ ] T2 Medir o perfil de altura do terreno e dos colisores entre (12; 44) e (10; 50) em `rota_fundos` e `trilha_leste` (raio vertical a cada 0,25 m) e registrar onde está o degrau de ≈ 0,41 m
- [ ] T3 Descobrir qual spec mudou esse relevo (comparar o gerador e `layout.json` com a spec 174, rodada 5)
- [ ] T4 Corrigir no gerador `BuildTerrain174` (patamar ou rampa do mirante, lido de `layout.json`), sem editar o terreno à mão
- [ ] T5 Gerar a v3 de novo: alturas dos 21 lotes e do largo com o mesmo desvio da 174 (≤ 0,10 m de planicidade)
- [ ] T6 Teste a pé cais → largo → igreja → ruína → mirante com o `CaisPlayerController` e input simulado (reativar `ControlEnabled` a cada quadro, a janela perde o foco): 0 travadas, 0 recuperações
- [ ] T7 Console sem erros novos; registrar tempo e evidência na spec; commit local
