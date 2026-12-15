# Pesquisa

- **Pipeline**: Built-in, 6000.3.25f1, forward (`m_RenderingPath: 1`), espaço de cor linear (`m_ActiveColorSpace: 1`). Sem URP/HDRP; sem pacote de pós-processamento no manifesto.
- **Precedente**: `PrototypeDepth` já habilita `Depth | DepthNormals` na câmera da água; `RetroVisualComparison` usa `OnRenderImage` na câmera principal da `Ilha_Principal`. O novo efeito entra em `BeforeImageEffects` para ficar antes dele.
- **Decisão**: efeito próprio via `CommandBuffer` + um shader; descartar pacote Post Processing (proibido pela spec) e `OnRenderImage` (ordem dependente de componente).
- **Alternativas descartadas**: SSAO via mapa de profundidade apenas (perde bordas de normal), bloom Kawase (mais rápido, mas menos controlável para a comparação).
