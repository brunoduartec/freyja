# Plano — 223 Cenário para a câmera isométrica fixa: fundação

## Pontos do código
- **Giro do jogador:** `CaisSessionController.UpdateRotationInput` e `UpdateMiddleButton`. Teclas X/Z (a spec dizia Q/E; corrigido), analógico direito, arrastar com o botão do meio e clique duplo para recentrar. Tudo passa por `CaisCameraRig.CanRotateView` e `RotateView`.
- **Giro automático na entrada:** `CaisCameraRig.EnterOrLeave`, usando `BuildingReveal.AdjustOnEntry` e `LocalViewYaw`. Hoje está ligado só em Moura e Venda.
- **Painel F3:** `GameplayDebugPanel`, com o seletor de giro em passos ou livre e o controle "Rotação horizontal". Ele escreve `ExperimentalYaw` direto e fica como está.
- **Pontos a auditar:** `SmartObject` e `InteractionSlot` (interação e atividades), `NpcLocationPoint` (lugares das rotinas) e as portas das construções com `BuildingReveal`.

## Abordagem
1. **Trava no rig.** Criar o campo `bool PlayerRotation` em `CaisCameraRig` (padrão `false`).
   - Com ele desligado, `UpdateRotationInput` descarta a entrada e o recentrar do botão do meio não age.
   - `EnterOrLeave` registra o prédio ocupado, mas não calcula o giro automático.
   - A câmera começa sempre em 45°.
   - O F3 ganha um seletor "Giro do jogador: desligado/ligado", só para depuração. O campo `AdjustOnEntry` fica serializado e é ignorado, para não mexer nos prefabs agora.
2. **Auditoria.** Novo `Editor/FixedCameraAudit/FixedCameraAudit.cs`, no menu `Freyja/Câmera fixa/Auditar cenário`. Roda na cena aberta, fora do Play Mode, e só lê, sem alterar a cena.
   - **Portas:** a direção de cada porta (`porta`/`door`/`entrada`, sem `portada` e `rampa`) em relação ao centro do interior, classificada como visível (até 60°), de lado (60–120°) ou de costas.
   - **Chão:** amostra de 1,5 m sobre o `TerrainCollider` e o que estiver por cima. Conta chão quase plano, acima do mar e fora dos interiores. Testa um raio em direção à câmera a partir de 1 m de altura e agrega o resultado em células de 15 m.
   - **Pontos:** o mesmo raio a partir de cada `InteractionSlot` e de cada `NpcLocationPoint`, contando os encobertos.
   - **Encobridores:** ranking pela construção (`Construção — *`) ou pelo grupo de topo.
   - **Saída:** o relatório em Markdown vai para `specs/223-camera-portas/auditoria-base.md`, com data, totais, a tabela de portas, o mapa de células e as 15 piores listas. A janela também mostra um resumo curto.
3. **GDD.** Subseção "Câmera" em "Direção visual e sonora", com a decisão e as 6 regras de composição.

## Verificação
- Compilação e Console sem erros novos, pelo Unity MCP.
- **Play Mode com a câmera real:**
  - X/Z, analógico e botão do meio não giram a câmera;
  - entrar na Venda e na Moura não gira;
  - a conversa (215) e o corte de interior (217) seguem iguais;
  - o F3 com giro ligado volta a girar.
- **Auditoria:** rodar o menu e conferir com o diagnóstico da spec: 12/6/4 portas e chão escondido em 7% ±2.

## Riscos
- `CaisVisualProof` e `InteriorRevealExperiment` mexem no yaw por conta própria. São ferramentas de depuração e ficam como estão.
- A amostra de chão depende dos colisores: árvores sem colisor não contam. O relatório registra essa limitação.
