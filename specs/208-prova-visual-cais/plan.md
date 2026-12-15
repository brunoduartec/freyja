# Plano — prova visual no cais

**Branch**: `208-prova-visual-cais` · **Spec**: `spec.md`

## Abordagem

Um componente `CaisVisualProof` (namespace `Freyja.Debugging`) na câmera principal da `Ilha_Principal`, instalado como o `RetroVisualComparison` (RuntimeInitializeOnLoadMethod), **desligado por padrão**. Ele injeta um `CommandBuffer` em `CameraEvent.BeforeImageEffects`, de modo que AO e bloom rodem **antes** do acabamento retro (`OnRenderImage`) independentemente da ordem dos componentes. Um shader único (`Hidden/Freyja/CaisVisualProof`) com passes de AO, desfoque, extração, desfoque separável do bloom e composição. Sem pacote, sem alterar a cena, o terreno ou `Packages/`.

## Arquivos

- `Freyja/Assets/_Project/Resources/CaisVisualProof.shader` (novo)
- `Freyja/Assets/_Project/Scripts/Debug/CaisVisualProof.cs` (novo: efeito, painel IMGUI, medição)
- `Freyja/Assets/_Project/Tests/…` apenas se já houver assembly de PlayMode utilizável; senão, verificação por MCP.
- Evidência em `specs/208-prova-visual-cais/evidencias/`.

## Decisões técnicas

- **AO**: amostragem em hemisfério/espiral sobre `_CameraDepthNormalsTexture` (`DepthTextureMode.DepthNormals`), 8/12/16 amostras (qualidade), reconstrução de posição a partir da profundidade, bias e intensidade; desfoque bilateral leve por profundidade; aplicado multiplicando a cor. Em ortográfica, reconstrução linear de profundidade sem divisão de perspectiva.
- **Bloom**: limiar suave (knee) → redução a ½ e ¼ → desfoque gaussiano separável (9 taps) → composição aditiva. Amostragem em ponto na extração para preservar o pixel das silhuetas, bilinear só nos desfoques.
- **Estado**: `Mode { Off, AO, Bloom, AOBloom }`; Off remove o buffer da câmera e libera os RTs, garantindo imagem idêntica à original.
- **Painel**: tecla F4 (F3 pertence ao painel de gameplay), só no Editor ou build de desenvolvimento; botões de modo, sliders, botão "copiar valores", custo de quadro médio por modo (`Time.unscaledDeltaTime` em janela de 120 quadros).
- **Ciclo de vida**: RTs temporários via `GetTemporaryRT`/`ReleaseTemporaryRT` no buffer; reconstrução ao mudar resolução ou câmera; `OnDisable`/`OnDestroy` removem o buffer e destroem o material.

## Verificações

Compilação e Console; Play Mode na `Ilha_Principal` com as quatro combinações, câmera original e experimental (ortográfica e perspectiva), dia e noite; ciclos repetidos de Play Mode; `git diff` sem alterações em `Packages/`. Validador independente revisa o diff e as capturas.

## Riscos

- Normais de profundidade com água/transparências: AO pode escurecer a água; registrar e, se preciso, limitar por distância.
- Halos nas bordas pixeladas: mitigar com bilateral e limite de raio.
- Custo em resolução alta: medir e registrar; qualidade ajustável.
