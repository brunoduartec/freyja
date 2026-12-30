# Pesquisa — prova visual no cais

## D1. Pipeline
**Decisão:** manter o Built-in. Cada camada é um passe de imagem encadeado pela câmera de gameplay ou um shader de material.  
**Motivo:** o projeto usa Built-in (`m_CustomRenderPipeline` vazio), tem 13 shaders CG e nenhum HLSLPROGRAM; migrar para URP exigiria converter shaders, água e grama, e o `AGENTS.md` pede respeitar o Built-in.  
**Alternativa rejeitada:** URP com Render Graph, Renderer Features e Volumes, como propôs o ChatGPT. Fica para uma spec própria se a prova mostrar que o Built-in não basta.

## D2. Ambient occlusion, bloom, vinheta e profundidade de campo
**Decisão provisória:** escrever os passes à mão, sem pacote novo.  
**Motivo:** o `AGENTS.md` exige escopo aprovado para mudar dependências, e a spec deixou o Post Processing Stack v2 em aberto.  
**Alternativa:** adicionar `com.unity.postprocessing` (PPv2), que traz SSAO (MSVO), bloom, vinheta, grão e profundidade de campo prontos para o Built-in. Só entra com aprovação do Bruno, registrada nesta pasta.

## D3. Encadeamento dos passes
**Decisão:** um componente `RenderLab` na câmera de gameplay substitui o `OnRenderImage` do `RetroVisualComparison` por uma cadeia ordenada de camadas, com render textures temporárias (`RenderTexture.GetTemporary`). O filtro atual vira a camada "memória em fita", ligada no preset A.  
**Motivo:** um único `OnRenderImage` garante a ordem e permite medir e desligar cada camada.

## D4. Profundidade, normais e máscaras
**Decisão:** `camera.depthTextureMode |= DepthTextureMode.DepthNormals` para AO, contornos e névoa. Máscaras por categoria vêm de um passe extra com `Camera.RenderWithShader` e replacement shader por tag `FreyjaMask` (personagem, pista, cenário, céu), em resolução reduzida.  
**Alternativa:** camadas (layers) e câmeras extras; rejeitada por duplicar câmera e mexer na cena.

## D5. Iluminação estilizada
**Decisão:** shader de superfície CG com função de luz em rampa de 3 faixas, sombra tingida (#6E6A9A de dia) e contorno quente no fim da tarde, aplicado em cópias dos materiais do galpão, de uma casa, do protagonista e de um interlocutor. Os materiais originais ficam intactos; o Render Lab troca entre eles.

## D6. Hora e perfis
**Decisão:** os perfis de dia, entardecer e noite são presets cujos valores o `RenderLab` interpola pela hora de `CoastalDayNight`. O preset de possessão só é aplicado pelo painel do laboratório.

## D7. Medição
**Decisão:** cada camada abre um `ProfilerMarker` próprio e um `CommandBuffer`/`Graphics.Blit` nomeado, para aparecer no Profiler e no Frame Debugger com o mesmo nome.
