# Plano: prova visual Memória em fita

## Contexto e limites
Unity 6000.3.25f1, Built-in, cena `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`. Preservar modelos, cena, GUIDs, controles, diálogo e interface. Sem dependências novas ou migração. A constituição pede pixels nas silhuetas: a variante sem pixelização global é apenas experimental, conforme spec aprovada.

## Abordagem
A câmera real apresenta sua imagem numa RenderTexture 480×270 por RawImage. Manter câmera, canvas e enquadramento. Criar prova reversível que permita comparar original, retrô com resolução intermediária e retrô na resolução de apresentação, sem afetar UI; tratamento de cor e filme igual nas duas variantes. Preservar referências e configurações originais ao desativar, e lidar com mudanças de tamanho e recursos. Avaliar custo, legibilidade e cintilação. Usar ajustes sutis de luz e material apenas se reversíveis e justificáveis.

## Verificação e entrega
Editor conectado e cena principal confirmados; capturar câmera real em estados equivalentes e registrar parâmetros, movimento, diálogo, pista, rosto e interface. Verificar compilação e Console; executar Play Mode. Não confundir captura estática com prova em movimento; indicar falhas e limitações. Após validação independente, integrar à main preservando o trabalho local e divergências. Sem contratos externos; detalhes e execução em research.md, data-model.md, quickstart.md e tasks.md.
