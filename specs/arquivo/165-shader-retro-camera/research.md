# Diagnóstico

F8 selecionava FullResolution e aplicava RetroVisualComparison.shader. A exigência de um alvo e uma RawImage vinha da comparação entre resoluções. O mesmo shader já opera na cor do quadro de origem e pode ser aplicado na etapa nativa de efeitos da câmera, sem redimensionamento explícito.
