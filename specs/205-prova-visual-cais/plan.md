# Plano — prova visual no cais

**Branch:** `205-prova-visual-cais` · **Spec:** [spec.md](spec.md) · **Pesquisa:** [research.md](research.md)

## Resumo
Montar um Render Lab no cais da ilha v3 para comparar oito camadas de efeito (luz estilizada, AO, contornos, pintura, halftone, névoa, color grading e composição final) e máscaras por categoria, com presets A, B, C e C+ e perfis por hora, tudo no Built-in.

## Contexto técnico
- Unity 6000.3.25f1, Built-in, C# e shaders CG, Input System já presente.
- Sem pacotes novos (ver D2 em `research.md`).
- Cena: `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`, câmera de gameplay real, render direto na resolução da tela (spec 164).
- Ponto de partida: `Scripts/Debug/RetroVisualComparison.cs` e `Resources/RetroVisualComparison.shader` (spec 165), `Scripts/Environment/CoastalDayNight.cs` e o painel F3 `Scripts/Debug/GameplayDebugPanel.cs`.
- Só em Editor ou development build, como o painel F3.

## Constituição
1. Decisões de visual ficam como proposta até o Bruno avaliar a comparação; nada entra no GDD antes disso.
2. Implementação e teste no Unity (MCP quando disponível); sem trabalho em Blender.
3. Render direto na resolução da tela mantido; legibilidade de rostos e pistas validada na câmera do jogo.
4. Não afeta pistas nem deduções; a possessão não pode ser revelada pela imagem (RF-005).
5. Cada tarefa aponta para arquivo, cena ou evidência em `specs/205-prova-visual-cais/evidencias/`.

Sem violações.

## Estrutura
```text
Freyja/Assets/_Project/
├── Scripts/Rendering/RenderLab/
│   ├── RenderLab.cs              # cadeia de camadas na câmera, presets, medição
│   ├── RenderLabLayer.cs         # base: Enabled, parâmetros, ProfilerMarker
│   ├── RenderLabPreset.cs        # ScriptableObject com valores por camada
│   ├── RenderLabMasks.cs         # passe de máscara por categoria
│   └── RenderLabPanel.cs         # painel F4: ligar, ajustar, comparar, buffers, captura
├── Shaders/RenderLab/            # passes de imagem e máscara
├── Shaders/Stylized/             # shader de luz em rampa
├── Materials/RenderLab/          # cópias estilizadas dos materiais do trecho
└── Settings/RenderLab/           # presets A, B, C, C+, dia, entardecer, noite, possessão
specs/205-prova-visual-cais/evidencias/
```

## Etapas
1. Fundação: `RenderLab` assume a cadeia do `RetroVisualComparison` sem mudar a imagem atual (preset A idêntico).
2. Painel F4 com lista de camadas, parâmetros, comparação lado a lado, visualização de buffers, captura por etapa, salvar preset e custo por camada.
3. Máscaras por categoria e marcação dos objetos do trecho.
4. Camadas na ordem de valor: 07 color grading, 01 luz estilizada, 02 AO, 06 névoa, 08 composição, 03 contorno, 04 pintura, 05 halftone.
5. Presets e perfis de hora; preset de teste de possessão só no painel.
6. Capturas, gravações e custos; montar a comparação para o Bruno.

## Riscos
- Custo somado dos passes acima do orçamento: medir camada a camada e cortar as caras.
- Cintilação de contornos e Kuwahara em movimento: registrar e manter fora do preset escolhido.
- Kuwahara borrando rostos e pistas: proteger pela máscara.
- Trocar o `OnRenderImage` atual pode mudar o visual padrão: o preset A precisa bater pixel a pixel com o atual antes das outras camadas.
- Validação depende do Editor Unity; sem ele, as tarefas de verificação ficam abertas.
